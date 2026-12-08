// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
using IPv6Toggle.Core;

namespace IPv6Toggle.App;

internal static class Program
{
    private const string MutexName = @"Local\br.com.blendtecnologia.ipv6toggle";

    [STAThread]
    private static int Main(string[] args)
    {
        // Modo helper (elevado): sem interface, o resultado é o código de saída.
        if (HelperArgs.IsHelperInvocation(args))
            return HelperMode.Run(args);

        using var mutex = new Mutex(initiallyOwned: true, MutexName, out bool isFirst);
        if (!isFirst)
            return 0; // já está rodando na bandeja

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApp());
        GC.KeepAlive(mutex);
        return 0;
    }
}
