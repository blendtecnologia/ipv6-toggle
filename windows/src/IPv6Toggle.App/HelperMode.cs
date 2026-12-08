// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
using System.Security.Principal;
using IPv6Toggle.Core;

namespace IPv6Toggle.App;

/// <summary>
/// Modo helper: <c>IPv6Toggle.exe --apply on|off --if 12,15</c>, lançado elevado (UAC) pela bandeja.
/// Valida os argumentos, relê os adaptadores reais e só então aplica. Sem janela; o resultado é o código de saída.
/// </summary>
internal static class HelperMode
{
    public static int Run(string[] args)
    {
        try
        {
            return RunAsync(args).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            Log("Erro inesperado: " + ex.GetType().Name + ": " + ex.Message);
            return HelperExitCodes.PowerShellFailed;
        }
    }

    private static async Task<int> RunAsync(string[] args)
    {
        var parsed = HelperArgs.Parse(args);
        if (!parsed.Ok)
        {
            Log("Argumentos recusados: " + parsed.Error);
            return HelperExitCodes.BadArguments;
        }

        using (var identity = WindowsIdentity.GetCurrent())
        {
            if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
            {
                Log("Não está elevado.");
                return HelperExitCodes.NotAdmin;
            }
        }

        IReadOnlyList<AdapterInfo> real;
        try { real = await PowerShellRunner.QueryAdaptersAsync(); }
        catch (Exception ex) when (ex is InvalidOperationException or FormatException or TimeoutException)
        {
            Log("Falha ao ler adaptadores: " + ex.Message);
            return HelperExitCodes.QueryFailed;
        }

        var cfg = new StateStore(StateStore.DefaultDirectory()).LoadConfig();
        var validation = HelperValidator.Validate(parsed.Request!, real, cfg);
        if (!validation.Ok)
        {
            Log("Validação recusou o pedido: " + validation.Error);
            return HelperExitCodes.ValidationFailed;
        }

        var script = PowerShellScripts.BuildApply(validation.Changes);
        var result = await PowerShellRunner.RunAsync(script, TimeSpan.FromSeconds(60));
        if (result.ExitCode != 0)
        {
            Log("PowerShell falhou (" + result.ExitCode + "): " + PowerShellRunner.FirstLine(result.StdErr));
            return HelperExitCodes.PowerShellFailed;
        }
        Log("OK: " + string.Join("; ", validation.Changes.Select(c => $"{c.Action} #{c.IfIndex} '{c.Name}'")));
        return HelperExitCodes.Ok;
    }

    private static void Log(string line)
    {
        try
        {
            var dir = StateStore.DefaultDirectory();
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "helper.log");
            if (File.Exists(path) && new FileInfo(path).Length > 200_000) File.Delete(path);
            File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
