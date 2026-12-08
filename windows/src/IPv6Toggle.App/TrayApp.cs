// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
using System.Diagnostics;
using System.Net.NetworkInformation;
using IPv6Toggle.Core;
using Microsoft.Win32;

namespace IPv6Toggle.App;

/// <summary>
/// Ícone da área de notificação: clique esquerdo alterna, direito abre o menu.
/// Os textos ficam em <see cref="UiText"/> (IPv6Toggle.Core).
/// </summary>
internal sealed class TrayApp : ApplicationContext
{
    private const int RefreshIntervalMs = 20_000;
    private static readonly Color OnColor = Color.FromArgb(38, 162, 105);
    private static readonly Color OffColor = Color.FromArgb(198, 70, 0);
    private static readonly Color PartialColor = Color.FromArgb(176, 120, 0);

    private readonly NotifyIcon _tray;
    private readonly ContextMenuStrip _menu = new() { ShowCheckMargin = true, ShowImageMargin = false };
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
            Text = UiText.Tooltip(ToggleState.Unknown, false),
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
            Balloon(UiText.ConfigInvalid, ToolTipIcon.Warning);
        }
    }

    private void ApplyVisuals()
    {
        _tray.Icon = IconFor(_state);
        _tray.Text = UiText.Tooltip(_state, _lastError is not null);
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

    private Task ToggleAsync() => RunExclusiveAsync(async () =>
    {
        var managed = await ReadManagedAsync();
        if (managed is null) return;
        var action = StateEvaluator.NextAction(StateEvaluator.Evaluate(managed));
        if (action is null)
        {
            Balloon(UiText.NoAdapters, ToolTipIcon.Warning);
            return;
        }
        await ApplyTargetAsync(action.Value, managed);
    });

    private Task SetTargetAsync(TargetAction target) => RunExclusiveAsync(async () =>
    {
        var managed = await ReadManagedAsync();
        if (managed is null) return;
        if (managed.Count == 0)
        {
            Balloon(UiText.NoAdapters, ToolTipIcon.Warning);
            return;
        }
        await ApplyTargetAsync(target, managed);
    });

    private async Task RunExclusiveAsync(Func<Task> body)
    {
        if (_busy) return;
        _busy = true;
        _tray.Text = UiText.AppName + ": " + UiText.Busy;
        try { await body(); }
        finally
        {
            _busy = false;
            await RefreshAsync();
        }
    }

    private async Task<IReadOnlyList<AdapterInfo>?> ReadManagedAsync()
    {
        try
        {
            var all = await PowerShellRunner.QueryAdaptersAsync();
            _all = all;
            _config = _store.LoadConfig();
            return AdapterPolicy.SelectManaged(all, _config);
        }
        catch (Exception ex) when (ex is InvalidOperationException or FormatException or TimeoutException or System.ComponentModel.Win32Exception)
        {
            _lastError = ex.Message;
            Balloon(UiText.ReadFailed, ToolTipIcon.Error);
            return null;
        }
    }

    private async Task ApplyTargetAsync(TargetAction target, IReadOnlyList<AdapterInfo> managed)
    {
        var changes = StateEvaluator.NeedingChange(managed, target);
        if (changes.Count == 0) return; // já está como pedido
        if (changes.Count > HelperArgs.MaxIndexesPerGroup)
        {
            _lastError = $"{changes.Count} adaptadores > limite {HelperArgs.MaxIndexesPerGroup}";
            Balloon(UiText.ErrorMessage(target), ToolTipIcon.Error);
            return;
        }

        // Guarda o estado original antes do primeiro "desligar" (feito aqui, sem admin: o perfil do usuário
        // pode ser outro dentro do processo elevado).
        if (target == TargetAction.Off && !_store.HasSnapshot())
        {
            try { _store.SaveSnapshot(OriginalSnapshot.From(managed, DateTime.UtcNow)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _lastError = "original-state.json: " + ex.Message;
            }
        }

        var request = new HelperRequest(new[] { new HelperAction(target, changes.Select(a => a.IfIndex).ToList()) });
        var result = await Elevation.ApplyAsync(request);
        Report(result, UiText.ErrorMessage(target));
    }

    private Task RestoreAsync() => RunExclusiveAsync(async () =>
    {
        var snapshot = _store.LoadSnapshot();
        if (snapshot is null)
        {
            Balloon(UiText.NoSnapshot, ToolTipIcon.Info);
            return;
        }
        if (await ReadManagedAsync() is null) return;

        var plan = RestorePlan.Build(snapshot, AdapterPolicy.SelectEligible(_all, _config));
        if (plan.IsEmpty)
        {
            _store.DeleteSnapshot();
            Balloon(UiText.AlreadyOriginal, ToolTipIcon.Info);
            return;
        }

        var groups = new List<HelperAction>();
        if (plan.ToEnable.Count > 0) groups.Add(new HelperAction(TargetAction.On, plan.ToEnable.Select(a => a.IfIndex).ToList()));
        if (plan.ToDisable.Count > 0) groups.Add(new HelperAction(TargetAction.Off, plan.ToDisable.Select(a => a.IfIndex).ToList()));

        var result = await Elevation.ApplyAsync(new HelperRequest(groups));
        if (result.Outcome == ElevationOutcome.Ok)
        {
            _store.DeleteSnapshot();
            Balloon(UiText.Restored, ToolTipIcon.Info);
        }
        else
        {
            Report(result, UiText.RestoreFailed);
        }
    });

    private void Report(ElevationResult r, string failureMessage)
    {
        switch (r.Outcome)
        {
            case ElevationOutcome.Ok:
                _lastError = null;
                break;
            case ElevationOutcome.Cancelled:
                Balloon(UiText.Cancelled, ToolTipIcon.Warning);
                break;
            default:
                _lastError = r.Message;
                Balloon(failureMessage, ToolTipIcon.Error);
                break;
        }
    }

    // ---------- menu ----------

    private void RebuildMenu()
    {
        _menu.SuspendLayout();
        foreach (ToolStripItem item in _menu.Items) item.Dispose();
        _menu.Items.Clear();

        // 1) interruptor + explicação
        var isOn = UiText.SwitchIsOn(_state);
        _menu.Items.Add(new ToolStripMenuItem(UiText.SwitchLabel, null, (_, _) => _ = SetTargetAsync(isOn ? TargetAction.Off : TargetAction.On))
        {
            Checked = isOn,
            Enabled = !_busy,
            Font = new Font(_menu.Font, FontStyle.Bold),
            AccessibleName = UiText.Title(_state),
        });
        _menu.Items.Add(new ToolStripLabel(_busy ? UiText.Busy : UiText.Explanation(_state))
        {
            ForeColor = _state switch
            {
                ToggleState.On => OnColor,
                ToggleState.Off => OffColor,
                ToggleState.Partial => PartialColor,
                _ => SystemColors.GrayText,
            },
            Padding = new Padding(0, 0, 0, 4),
        });

        // 2) suas redes
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(new ToolStripLabel(UiText.NetworksTitle)
        {
            Font = new Font(_menu.Font.FontFamily, _menu.Font.Size * 0.9f, FontStyle.Bold),
            ForeColor = SystemColors.GrayText,
        });
        var eligible = AdapterPolicy.SelectEligible(_all, _config);
        if (eligible.Count == 0)
            _menu.Items.Add(new ToolStripLabel(UiText.NoNetworks) { ForeColor = SystemColors.GrayText });
        foreach (var a in eligible)
        {
            var text = UiText.NetworkRow(a);
            _menu.Items.Add(new ToolStripLabel(Truncate(text, 70))
            {
                ToolTipText = a.Description,
                ForeColor = a.IsUp ? SystemColors.ControlText : SystemColors.GrayText,
                AccessibleName = text,
            });
        }

        // 3) detalhes técnicos (submenu)
        _menu.Items.Add(new ToolStripSeparator());
        var details = new ToolStripMenuItem(UiText.DetailsTitle);
        foreach (var line in UiText.TechnicalLines(_all, _config, _state, _store.HasSnapshot(), _lastError))
            details.DropDownItems.Add(new ToolStripLabel(Truncate(line, 110)) { ToolTipText = line, Font = new Font(FontFamily.GenericMonospace, _menu.Font.Size * 0.9f) });
        details.DropDownItems.Add(new ToolStripSeparator());
        details.DropDownItems.Add(new ToolStripMenuItem(UiText.OpenLog, null, (_, _) => OpenLog()));
        details.DropDownItems.Add(new ToolStripMenuItem(UiText.OpenConfigFolder, null, (_, _) => OpenFolder(_store.Directory)));
        details.DropDownItems.Add(new ToolStripMenuItem(UiText.Refresh, null, (_, _) => _ = RefreshAsync()));
        // versão (do assembly) e autor: abrem o site da Blend Tecnologia
        details.DropDownItems.Add(new ToolStripSeparator());
        details.DropDownItems.Add(new ToolStripMenuItem(UiText.VersionLine(typeof(TrayApp).Assembly.GetName().Version), null, (_, _) => OpenSite()));
        details.DropDownItems.Add(new ToolStripMenuItem(UiText.AuthorLine, null, (_, _) => OpenSite()));
        _menu.Items.Add(details);

        // 4) opções
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(new ToolStripMenuItem(UiText.Restore, null, (_, _) => _ = RestoreAsync()) { Enabled = _store.HasSnapshot() && !_busy });
        _menu.Items.Add(new ToolStripMenuItem(UiText.Autostart, null, (_, _) => ToggleAutostart()) { Checked = IsAutostartEnabled() });
        _menu.Items.Add(new ToolStripMenuItem(UiText.Quit, null, (_, _) => ExitThread()));
        _menu.ResumeLayout();
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";

    private void OpenSite()
    {
        try { Process.Start(new ProcessStartInfo(UiText.AuthorUrl) { UseShellExecute = true }); }
        catch (Exception) { Balloon(UiText.SiteOpenFailed, ToolTipIcon.Warning); }
    }

    private void OpenLog()
    {
        var path = Path.Combine(_store.Directory, "helper.log");
        if (!File.Exists(path))
        {
            Balloon(UiText.LogMissing, ToolTipIcon.Info);
            return;
        }
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            _lastError = "abrir log: " + ex.Message;
        }
    }

    private void OpenFolder(string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo("explorer.exe", "\"" + dir + "\"") { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            _lastError = "abrir pasta: " + ex.Message;
        }
    }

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
                Balloon(UiText.AutostartOff, ToolTipIcon.Info);
            }
            else
            {
                key.SetValue(Autostart.ValueName, Autostart.BuildCommand(Environment.ProcessPath ?? ""), RegistryValueKind.String);
                Balloon(UiText.AutostartOn, ToolTipIcon.Info);
            }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException or ArgumentException)
        {
            _lastError = "Run: " + ex.Message;
            Balloon(UiText.AutostartFailed, ToolTipIcon.Error);
        }
    }

    // ---------- util ----------

    private void Balloon(string text, ToolTipIcon icon)
    {
        if (_disposed) return;
        _tray.ShowBalloonTip(4000, UiText.AppName, text, icon);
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
