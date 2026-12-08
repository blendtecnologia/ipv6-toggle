// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
namespace IPv6Toggle.Core;

public static class StateEvaluator
{
    /// <summary>On/Off/Partial a partir dos adaptadores gerenciados. Sem adaptadores (ou sem binding): Unknown.</summary>
    public static ToggleState Evaluate(IEnumerable<AdapterInfo> managed)
    {
        int on = 0, off = 0;
        foreach (var a in managed)
        {
            if (a.Ipv6Enabled == true) on++;
            else if (a.Ipv6Enabled == false) off++;
        }
        if (on == 0 && off == 0) return ToggleState.Unknown;
        if (off == 0) return ToggleState.On;
        if (on == 0) return ToggleState.Off;
        return ToggleState.Partial;
    }

    /// <summary>
    /// O que um clique esquerdo faz: On → desliga; Off → liga; Partial → desliga (o objetivo habitual é
    /// não ter IPv6 escapando); Unknown → nada (null).
    /// </summary>
    public static TargetAction? NextAction(ToggleState state) => state switch
    {
        ToggleState.On => TargetAction.Off,
        ToggleState.Off => TargetAction.On,
        ToggleState.Partial => TargetAction.Off,
        _ => null,
    };

    /// <summary>Adaptadores que de fato precisam mudar para chegar ao alvo.</summary>
    public static IReadOnlyList<AdapterInfo> NeedingChange(IEnumerable<AdapterInfo> managed, TargetAction target)
    {
        bool wantEnabled = target == TargetAction.On;
        return managed.Where(a => a.Ipv6Enabled.HasValue && a.Ipv6Enabled.Value != wantEnabled).ToList();
    }

    public static string Describe(ToggleState s) => s switch
    {
        ToggleState.On => "IPv6 ligado",
        ToggleState.Off => "IPv6 desligado",
        ToggleState.Partial => "IPv6 parcial (misto)",
        _ => "IPv6: sem rede ativa",
    };
}
