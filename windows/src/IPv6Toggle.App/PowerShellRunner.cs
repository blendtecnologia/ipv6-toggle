// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Silva / Blend Tecnologia
using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using IPv6Toggle.Core;

namespace IPv6Toggle.App;

/// <summary>Executa o Windows PowerShell 5.1 (sempre presente no Windows 10/11) de forma oculta.</summary>
internal static class PowerShellRunner
{
    public sealed record Result(int ExitCode, string StdOut, string StdErr);

    public static async Task<Result> RunAsync(string script, TimeSpan timeout)
    {
        var psi = new ProcessStartInfo(PowerShellExe(),
            "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + PowerShellScripts.ToEncodedCommand(script))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        using var proc = new Process { StartInfo = psi };
        proc.Start();
        var outTask = proc.StandardOutput.ReadToEndAsync();
        var errTask = proc.StandardError.ReadToEndAsync();

        using var cts = new CancellationTokenSource(timeout);
        try
        {
            await proc.WaitForExitAsync(cts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            try { proc.Kill(entireProcessTree: true); } catch (Exception ex) when (ex is InvalidOperationException or Win32Exception) { }
            throw new TimeoutException("O PowerShell demorou demais para responder.");
        }
        return new Result(proc.ExitCode, await outTask.ConfigureAwait(false), await errTask.ConfigureAwait(false));
    }

    /// <summary>Lê todos os adaptadores (sem privilégio de administrador).</summary>
    public static async Task<IReadOnlyList<AdapterInfo>> QueryAdaptersAsync()
    {
        var r = await RunAsync(PowerShellScripts.QueryAdapters, TimeSpan.FromSeconds(30)).ConfigureAwait(false);
        if (r.ExitCode != 0)
            throw new InvalidOperationException("Falha ao listar adaptadores: " + FirstLine(r.StdErr));
        return AdapterParser.Parse(r.StdOut);
    }

    private static string PowerShellExe()
    {
        var sys = Environment.GetFolderPath(Environment.SpecialFolder.System); // C:\Windows\System32
        var full = Path.Combine(sys, "WindowsPowerShell", "v1.0", "powershell.exe");
        return File.Exists(full) ? full : "powershell.exe";
    }

    internal static string FirstLine(string s)
    {
        var line = s.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? "";
        return line.Length > 300 ? line[..300] : line;
    }
}
