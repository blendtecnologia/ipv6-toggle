// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Silva / Blend Tecnologia
using System.Net.NetworkInformation;
using IPv6Toggle.Core;
using Microsoft.Win32;

namespace IPv6Toggle.App;

/// <summary>Ícone da área de notificação: clique esquerdo alterna, direito abre o menu.</summary>
internal sealed class TrayApp : ApplicationContext
{
    private const string Title = "IPv6 Toggle";
    private const int RefreshIntervalMs = 20_000;

    private readonly NotifyIcon _tray;
    private readonly ContextMenuStrip _menu = new();
    private readonly System.Windows.Forms.Timer _timer = new();
    private readonly Control _ui = new(); // só para marshalling de eventos de rede (threadpool) para a thread da UI
    private readonly StateStore _store = new(StateStore.DefaultDirectory());
    private readonly Dictionary<ToggleState, Icon> _icons = new();

    private IReadOnlyList<AdapterInfo> _all = Array.Empty<AdapterInfo>();
    private AppConfig _config = AppConfig.Default;
    private ToggleState _state = ToggleState.Unknown;
    private string? _lastError;
    private bool _configErrorShown;
    private bool _busy;
    private bool _disposed;

    public TrayApp()
    {
        _ = _ui.Handle; // força a criação do handle na thread da UI

        _tray = new NotifyIcon
        {
            Icon = IconFor(ToggleState.Unknown),
            Text = Title,
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                _ = ToggleAsync();
        };
        _menu.Opening += (_, _) =>
        {
            RebuildMenu();
            _ = RefreshAsync(); // atualiza em segundo plano; o menu é reconstruído ao terminar
        };

        _timer.Interval = 300; // primeira leitura logo após o início do loop de mensagens
        _timer.Tick += async (_, _) =>
        {
            _timer.Interval = RefreshIntervalMs;
            await RefreshAsync();
        };
        _timer.Start();

        NetworkChange.NetworkAddressChanged += OnNetworkChanged;
        NetworkChange.NetworkAvailabilityChanged += OnNetworkChanged;
    }

    // ---------- estado ----------

    private void OnNetworkChanged(object? sender, EventArgs e)
    {
        if (_disposed || !_ui.IsHandleCreated) return;
        try
        {
            _ui.BeginInvoke(() =>
            {
                if (_disposed) return;
                _timer.Stop();
                _timer.Interval = 1500; // debounce
                _timer.Start();
            });
        }
        catch (InvalidOperationException) { }
    }

    private async Task RefreshAsync()
    {
        if (_busy || _disposed) return;
        try
        {
            var all = await PowerShellRunner.QueryAdaptersAsync();
            _all = all;
            _config = _store.LoadConfig();
            _state = StateEvaluator.Evaluate(AdapterPolicy.SelectManaged(all, _config));
            _lastError = null;
        }
        catch (Exception ex) when (ex is InvalidOperationException or FormatException or TimeoutException or System.ComponentModel.Win32Exception)
        {
            _state = ToggleState.Unknown;
            _lastError = ex.Message;
        }
        if (_disposed) return;
        ApplyVisuals();
        if (_menu.Visible) RebuildMenu();

        if (_config.Error is not null && !_configErrorShown)
        {
            _configErrorShown = true;
            Balloon(_config.Error, ToolTipIcon.Warning);
        }
    }

    private void ApplyVisuals()
    {
        _tray.Icon = IconFor(_state);
        var text = Title + ": " + StateEvaluator.Describe(_state);
        if (_lastError is not null) text += " (erro)";
        _tray.Text = text.Length > 127 ? text[..127] : text;
    }

    private Icon IconFor(ToggleState s)
    {
        if (!_icons.TryGetValue(s, out var icon))
        {
            icon = TrayIcons.Create(s, SystemInformation.SmallIconSize.Width);
            _icons[s] = icon;
        }
        return icon;
    }

    // ---------- ações ----------

    private async Task ToggleAsync()
    {
        if (_busy) return;
        _busy = true;
        try
        {
            var (managed, _) = await ReadManagedAsync();
            if (managed is null) return;
            var action = StateEvaluator.NextAction(StateEvaluator.Evaluate(managed));
            if (action is null)
            {
                Balloon("Nenhum adaptador de rede físico ativo foi encontrado.", ToolTipIcon.Warning);
                return;
            }
            await ApplyTargetAsync(action.Value, managed);
        }
        finally
        {
            _busy = false;
            await RefreshAsync();
        }
    }

    private async Task SetTargetAsync(TargetAction target)
    {
        if (_busy) return;
        _busy = true;
        try
        {
            var (managed, _) = await ReadManagedAsync();
            if (managed is null) return;
            if (managed.Count == 0)
            {
                Balloon("Nenhum adaptador de rede físico ativo foi encontrado.", ToolTipIcon.Warning);
                return;
            }
            await ApplyTargetAsync(target, managed);
        }
        finally
        {
            _busy = false;
            await RefreshAsync();
        }
    }

    private async Task<(IReadOnlyList<AdapterInfo>? Managed, IReadOnlyList<AdapterInfo>? All)> ReadManagedAsync()
    {
        try
        {
            var all = await PowerShellRunner.QueryAdaptersAsync();
            _all = all;
            _config = _store.LoadConfig();
            return (AdapterPolicy.SelectManaged(all, _config), all);
        }
        catch (Exception ex) when (ex is InvalidOperationException or FormatException or TimeoutException or System.ComponentModel.Win32Exception)
        {
            Balloon("Não foi possível ler os adaptadores: " + ex.Message, ToolTipIcon.Error);
            return (null, null);
        }
    }

    private async Task ApplyTargetAsync(TargetAction target, IReadOnlyList<AdapterInfo> managed)
    {
        var changes = StateEvaluator.NeedingChange(managed, target);
        if (changes.Count == 0)
        {
            Balloon(target == TargetAction.On ? "O IPv6 já está ligado." : "O IPv6 já está desligado.", ToolTipIcon.Info);
            return;
        }
        if (changes.Count > HelperArgs.MaxIndexesPerGroup)
        {
            Balloon("Adaptadores demais para alterar de uma vez.", ToolTipIcon.Error);
            return;
        }

        // Guarda o estado original antes do primeiro "desligar" (feito aqui, sem admin: o perfil do usuário
        // pode ser outro dentro do processo elevado).
        if (target == TargetAction.Off && !_store.HasSnapshot())
        {
            try { _store.SaveSnapshot(OriginalSnapshot.From(managed, DateTime.UtcNow)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Balloon("Não consegui salvar o estado original: " + ex.Message, ToolTipIcon.Warning);
            }
        }

        var request = new HelperRequest(new[] { new HelperAction(target, changes.Select(a => a.IfIndex).ToList()) });
        var result = await Elevation.ApplyAsync(request);
        ReportResult(result, target == TargetAction.On ? "IPv6 ligado." : "IPv6 desligado.");
    }

    private async Task RestoreAsync()
    {
        if (_busy) return;
        _busy = true;
        try
        {
            var snapshot = _store.LoadSnapshot();
            if (snapshot is null)
            {
                Balloon("Não há estado original salvo.", ToolTipIcon.Info);
                return;
            }
            var (_, all) = await ReadManagedAsync();
            if (all is null) return;

            var plan = RestorePlan.Build(snapshot, AdapterPolicy.SelectEligible(all, _config));
            if (plan.IsEmpty)
            {
                _store.DeleteSnapshot();
                Balloon("Os adaptadores já estão no estado original.", ToolTipIcon.Info);
                return;
            }

            var groups = new List<HelperAction>();
            if (plan.ToEnable.Count > 0) groups.Add(new HelperAction(TargetAction.On, plan.ToEnable.Select(a => a.IfIndex).ToList()));
            if (plan.ToDisable.Count > 0) groups.Add(new HelperAction(TargetAction.Off, plan.ToDisable.Select(a => a.IfIndex).ToList()));

            var result = await Elevation.ApplyAsync(new HelperRequest(groups));
            if (result.Outcome == ElevationOutcome.Ok) _store.DeleteSnapshot();
            ReportResult(result, "Estado original restaurado.");
        }
        finally
        {
            _busy = false;
            await RefreshAsync();
        }
    }

    private void ReportResult(ElevationResult r, string okMessage)
    {
        switch (r.Outcome)
        {
            case ElevationOutcome.Ok: Balloon(okMessage, ToolTipIcon.Info); break;
            case ElevationOutcome.Cancelled: Balloon(r.Message, ToolTipIcon.Warning); break;
            default: Balloon(r.Message, ToolTipIcon.Error); break;
        }
    }

    // ---------- menu ----------

    private void RebuildMenu()
    {
        _menu.SuspendLayout();
        foreach (ToolStripItem item in _menu.Items) item.Dispose();
        _menu.Items.Clear();

        _menu.Items.Add(new ToolStripLabel(StateEvaluator.Describe(_state)) { Font = new Font(_menu.Font, FontStyle.Bold) });
        if (_lastError is not null)
            _menu.Items.Add(new ToolStripLabel("Erro: " + Truncate(_lastError, 80)) { ForeColor = Color.Firebrick });
        _menu.Items.Add(new ToolStripSeparator());

        var eligible = AdapterPolicy.SelectEligible(_all, _config);
        if (eligible.Count == 0)
            _menu.Items.Add(new ToolStripLabel("Nenhum adaptador físico encontrado") { Enabled = false });
        foreach (var a in eligible)
        {
            var v6 = a.Ipv6Enabled == true ? "IPv6 ligado" : "IPv6 desligado";
            var text = a.IsUp ? $"{a.Name}: {v6}" : $"{a.Name}: {v6} (desconectado)";
            _menu.Items.Add(new ToolStripLabel(Truncate(text, 70)) { ToolTipText = a.Description, ForeColor = a.IsUp ? SystemColors.ControlText : SystemColors.GrayText });
        }

        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(new ToolStripMenuItem("Ligar IPv6", null, (_, _) => _ = SetTargetAsync(TargetAction.On)));
        _menu.Items.Add(new ToolStripMenuItem("Desligar IPv6", null, (_, _) => _ = SetTargetAsync(TargetAction.Off)));
        _menu.Items.Add(new ToolStripMenuItem("Restaurar estado original", null, (_, _) => _ = RestoreAsync())
        {
            Enabled = _store.HasSnapshot(),
        });
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(new ToolStripMenuItem("Iniciar com o Windows", null, (_, _) => ToggleAutostart())
        {
            Checked = IsAutostartEnabled(),
        });
        _menu.Items.Add(new ToolStripMenuItem("Sair", null, (_, _) => ExitThread()));
        _menu.ResumeLayout();
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";

    // ---------- iniciar com o Windows (HKCU\...\Run) ----------

    private static bool IsAutostartEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(Autostart.RunKeyPath);
            return Autostart.PointsTo(key?.GetValue(Autostart.ValueName) as string, Environment.ProcessPath ?? "");
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }

    private void ToggleAutostart()
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(Autostart.RunKeyPath, writable: true);
            if (IsAutostartEnabled())
            {
                key.DeleteValue(Autostart.ValueName, throwOnMissingValue: false);
                Balloon("O IPv6 Toggle não inicia mais com o Windows.", ToolTipIcon.Info);
            }
            else
            {
                key.SetValue(Autostart.ValueName, Autostart.BuildCommand(Environment.ProcessPath ?? ""), RegistryValueKind.String);
                Balloon("O IPv6 Toggle vai iniciar com o Windows.", ToolTipIcon.Info);
            }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException or ArgumentException)
        {
            Balloon("Não foi possível alterar a inicialização: " + ex.Message, ToolTipIcon.Error);
        }
    }

    // ---------- util ----------

    private void Balloon(string text, ToolTipIcon icon)
    {
        if (_disposed) return;
        _tray.ShowBalloonTip(4000, Title, text, icon);
    }

    protected override void ExitThreadCore()
    {
        if (!_disposed)
        {
            _disposed = true;
            NetworkChange.NetworkAddressChanged -= OnNetworkChanged;
            NetworkChange.NetworkAvailabilityChanged -= OnNetworkChanged;
            _timer.Stop();
            _timer.Dispose();
            _tray.Visible = false;
            _tray.Dispose();
            _menu.Dispose();
            _ui.Dispose();
            foreach (var i in _icons.Values) i.Dispose();
        }
        base.ExitThreadCore();
    }
}
