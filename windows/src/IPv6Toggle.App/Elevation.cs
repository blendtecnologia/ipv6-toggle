// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Silva / Blend Tecnologia
using System.ComponentModel;
using System.Diagnostics;
using IPv6Toggle.Core;

namespace IPv6Toggle.App;

internal enum ElevationOutcome { Ok, Cancelled, Failed }

internal sealed record ElevationResult(ElevationOutcome Outcome, int ExitCode, string Message);

/// <summary>Relança o próprio exe como administrador (UAC) no modo helper.</summary>
internal static class Elevation
{
    private const int ErrorCancelled = 1223; // ERROR_CANCELLED: o usuário negou o UAC

    public static async Task<ElevationResult> ApplyAsync(HelperRequest request)
    {
        var exe = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exe))
            return new ElevationResult(ElevationOutcome.Failed, -1, "Não foi possível localizar o executável.");

        var psi = new ProcessStartInfo(exe, HelperArgs.Format(request))
        {
            UseShellExecute = true,   // necessário para o verbo "runas"
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden,
        };

        try
        {
            using var p = Process.Start(psi);
            if (p is null)
                return new ElevationResult(ElevationOutcome.Failed, -1, "Não foi possível iniciar o helper.");
            await p.WaitForExitAsync().ConfigureAwait(false);
            return p.ExitCode == HelperExitCodes.Ok
                ? new ElevationResult(ElevationOutcome.Ok, 0, "")
                : new ElevationResult(ElevationOutcome.Failed, p.ExitCode, Describe(p.ExitCode));
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
        {
            return new ElevationResult(ElevationOutcome.Cancelled, ErrorCancelled, "Operação cancelada (UAC negado).");
        }
        catch (Win32Exception ex)
        {
            return new ElevationResult(ElevationOutcome.Failed, ex.NativeErrorCode, "Falha ao pedir elevação: " + ex.Message);
        }
    }

    private static string Describe(int code) => code switch
    {
        HelperExitCodes.BadArguments => "O helper recusou os argumentos.",
        HelperExitCodes.NotAdmin => "O helper não recebeu privilégio de administrador.",
        HelperExitCodes.ValidationFailed => "Os adaptadores mudaram ou não são gerenciáveis. Tente de novo.",
        HelperExitCodes.QueryFailed => "O helper não conseguiu ler os adaptadores.",
        HelperExitCodes.PowerShellFailed => "O Windows recusou a alteração (veja %LOCALAPPDATA%\\IPv6Toggle\\helper.log).",
        _ => "O helper terminou com erro " + code + ".",
    };
}
