// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
using System.Globalization;

namespace IPv6Toggle.Core;

public sealed record HelperAction(TargetAction Action, IReadOnlyList<int> IfIndexes);

public sealed record HelperRequest(IReadOnlyList<HelperAction> Actions);

public sealed record HelperParseResult(HelperRequest? Request, string? Error)
{
    public bool Ok => Request is not null;
}

/// <summary>Códigos de saída do modo helper elevado (<c>IPv6Toggle.exe --apply ...</c>).</summary>
public static class HelperExitCodes
{
    public const int Ok = 0;
    public const int BadArguments = 2;
    public const int NotAdmin = 3;
    public const int ValidationFailed = 4;
    public const int PowerShellFailed = 5;
    public const int QueryFailed = 6;
}

/// <summary>
/// Gramática estrita da linha de comando do helper elevado. Só aceita números (ifIndex):
/// <code>--apply on|off --if 12,15 [--apply off|on --if 7]</code>
/// Nada de nomes nem texto livre vira parte de comando algum, o que elimina injeção por construção.
/// </summary>
public static class HelperArgs
{
    public const string ApplyFlag = "--apply";
    public const string IfFlag = "--if";
    public const int MaxIndexesPerGroup = 32;

    public static bool IsHelperInvocation(string[] args) =>
        args.Length > 0 && args[0] == ApplyFlag;

    public static HelperParseResult Parse(string[] args)
    {
        if (args is null || args.Length == 0)
            return Fail("Nenhum argumento.");
        if (args.Length % 4 != 0 || args.Length > 8)
            return Fail("Formato esperado: --apply on|off --if <lista> [--apply on|off --if <lista>].");

        var actions = new List<HelperAction>();
        var seenActions = new HashSet<TargetAction>();
        var seenIndexes = new HashSet<int>();

        for (int i = 0; i < args.Length; i += 4)
        {
            if (args[i] != ApplyFlag) return Fail("Esperado " + ApplyFlag + ".");
            TargetAction action;
            switch (args[i + 1])
            {
                case "on": action = TargetAction.On; break;
                case "off": action = TargetAction.Off; break;
                default: return Fail("Ação inválida (use on ou off).");
            }
            if (!seenActions.Add(action)) return Fail("Ação repetida.");

            if (args[i + 2] != IfFlag) return Fail("Esperado " + IfFlag + " logo após " + ApplyFlag + ".");

            var list = ParseIndexList(args[i + 3], out var err);
            if (list is null) return Fail(err!);
            foreach (var idx in list)
                if (!seenIndexes.Add(idx)) return Fail("ifIndex repetido: " + idx.ToString(CultureInfo.InvariantCulture));

            actions.Add(new HelperAction(action, list));
        }
        return new HelperParseResult(new HelperRequest(actions), null);
    }

    /// <summary>Monta a linha de comando (só dígitos, vírgulas e flags fixas) para o ShellExecute runas.</summary>
    public static string Format(HelperRequest request)
    {
        var parts = new List<string>();
        foreach (var g in request.Actions)
        {
            if (g.IfIndexes.Count == 0 || g.IfIndexes.Count > MaxIndexesPerGroup || g.IfIndexes.Any(i => i <= 0))
                throw new ArgumentException("Grupo de ifIndex inválido.", nameof(request));
            parts.Add(ApplyFlag);
            parts.Add(g.Action == TargetAction.On ? "on" : "off");
            parts.Add(IfFlag);
            parts.Add(string.Join(",", g.IfIndexes.Select(i => i.ToString(CultureInfo.InvariantCulture))));
        }
        if (parts.Count == 0) throw new ArgumentException("Pedido vazio.", nameof(request));
        return string.Join(" ", parts);
    }

    private static List<int>? ParseIndexList(string s, out string? error)
    {
        error = null;
        if (string.IsNullOrEmpty(s) || s.Length > 512)
        {
            error = "Lista de ifIndex vazia ou longa demais.";
            return null;
        }
        var result = new List<int>();
        foreach (var token in s.Split(','))
        {
            // só dígitos ASCII, 1 a 9 deles, sem sinal, espaço ou zeros à esquerda estranhos
            if (token.Length is < 1 or > 9 || !token.All(c => c is >= '0' and <= '9'))
            {
                error = "ifIndex inválido: apenas números inteiros positivos.";
                return null;
            }
            var n = int.Parse(token, NumberStyles.None, CultureInfo.InvariantCulture);
            if (n <= 0)
            {
                error = "ifIndex deve ser maior que zero.";
                return null;
            }
            result.Add(n);
        }
        if (result.Count > MaxIndexesPerGroup)
        {
            error = "ifIndex demais.";
            return null;
        }
        return result;
    }

    private static HelperParseResult Fail(string error) => new(null, error);
}
