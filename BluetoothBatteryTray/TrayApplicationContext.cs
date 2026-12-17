using System.Drawing;
using System.Runtime.InteropServices;

namespace BluetoothBatteryTray;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(30);

    private readonly BluetoothBatteryReader _batteryReader = new();
    private readonly NotifyIcon _trayIcon;
    private readonly Dictionary<string, NotifyIcon> _deviceIcons = [];
    private readonly Dictionary<string, (int? Level, DeviceKind Kind, bool Light)> _deviceLevels = [];
    private readonly BatteryAlertTracker _alertTracker = new();
    private readonly System.Windows.Forms.Timer _refreshTimer;
    private IReadOnlyList<BatteryReading> _readings = [];
    private string? _refreshError;
    private bool _refreshInProgress;

    public TrayApplicationContext()
    {
        _trayIcon = new NotifyIcon
        {
            Icon = BatteryIconRenderer.Render(null, DeviceKind.Other, BatteryIconRenderer.IsLightTaskbar()),
            Text = "Bluetooth battery: loading",
            Visible = true,
        };
        _trayIcon.MouseClick += HandleTrayIconMouseClick;

        _refreshTimer = new System.Windows.Forms.Timer
        {
            Interval = (int)RefreshInterval.TotalMilliseconds,
        };
        _refreshTimer.Tick += HandleRefreshTimerTick;
        _refreshTimer.Start();

        UpdateContextMenu();
        _ = RefreshAsync();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _refreshTimer.Stop();
            _refreshTimer.Dispose();
            foreach (var icon in _deviceIcons.Values)
            {
                DisposeIcon(icon);
            }

            _deviceIcons.Clear();
            DisposeIcon(_trayIcon);
        }

        base.Dispose(disposing);
    }

    private async void HandleRefreshTimerTick(object? sender, EventArgs e)
    {
        await RefreshAsync();
    }

    private void HandleTrayIconMouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && _trayIcon.ContextMenuStrip is { } menu)
        {
            menu.Show(Cursor.Position);
        }
    }

    private async Task RefreshAsync()
    {
        if (_refreshInProgress)
        {
            return;
        }

        _refreshInProgress = true;
        _refreshError = null;
        UpdateContextMenu();

        try
        {
            _readings = await _batteryReader.ReadPairedDevicesAsync();
        }
        catch (Exception exception) when (
            exception is COMException or UnauthorizedAccessException or InvalidOperationException)
        {
            _refreshError = $"Bluetooth scan failed: {exception.Message}";
        }
        finally
        {
            _refreshInProgress = false;
            UpdateContextMenu();
        }
    }

    private void UpdateContextMenu()
    {
        var menu = new ContextMenuStrip();

        var state = _refreshInProgress
            ? "Refreshing Bluetooth devices..."
            : _refreshError ?? GetSummary();
        menu.Items.Add(new ToolStripMenuItem(state) { Enabled = false });
        menu.Items.Add(new ToolStripSeparator());

        foreach (var reading in _readings)
        {
            var level = reading.Percentage is { } percentage
                ? $"{percentage}%"
                : reading.Status;
            menu.Items.Add(new ToolStripMenuItem(
                $"{reading.DeviceName}: {level}")
            {
                Enabled = false,
            });
        }

        if (_readings.Count == 0 && !_refreshInProgress && _refreshError is null)
        {
            menu.Items.Add(new ToolStripMenuItem("No paired Bluetooth LE devices found")
            {
                Enabled = false,
            });
        }

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Refresh now", null, async (_, _) => await RefreshAsync());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());

        var previousMenu = _trayIcon.ContextMenuStrip;
        _trayIcon.ContextMenuStrip = menu;
        _trayIcon.Text = TruncateTooltip(state);
        UpdateDeviceIcons(menu);
        previousMenu?.Dispose();
    }

    /// <summary>
    /// Shows one tray icon per connected device (empty bar when it reports no level). The generic icon is
    /// shown only while no device has a level, so the tray is never empty.
    /// </summary>
    private void UpdateDeviceIcons(ContextMenuStrip menu)
    {
        var wanted = new Dictionary<string, BatteryReading>();
        foreach (var reading in _readings.Where(reading => reading.IsConnected))
        {
            var key = reading.DeviceName;
            for (var suffix = 2; wanted.ContainsKey(key); suffix++)
            {
                key = $"{reading.DeviceName} ({suffix})";
            }

            wanted[key] = reading;
        }

        foreach (var key in _deviceIcons.Keys.Where(key => !wanted.ContainsKey(key)).ToList())
        {
            DisposeIcon(_deviceIcons[key]);
            _deviceIcons.Remove(key);
            _deviceLevels.Remove(key);
        }

        foreach (var (key, reading) in wanted)
        {
            if (!_deviceIcons.TryGetValue(key, out var icon))
            {
                icon = new NotifyIcon { Visible = true };
                icon.MouseClick += HandleTrayIconMouseClick;
                _deviceIcons[key] = icon;
            }

            // Only re-render when something visible changed, to avoid needless icon churn.
            var light = BatteryIconRenderer.IsLightTaskbar();
            var state = (reading.Percentage, reading.Kind, light);
            if (!_deviceLevels.TryGetValue(key, out var shown) || shown != state)
            {
                var previous = icon.Icon;
                icon.Icon = BatteryIconRenderer.Render(reading.Percentage, reading.Kind, light);
                previous?.Dispose();
                _deviceLevels[key] = state;
            }

            icon.Text = TruncateTooltip(reading.Percentage is { } shownLevel
                ? $"{reading.DeviceName}: {shownLevel}%"
                : $"{reading.DeviceName}: battery level not reported");
            icon.ContextMenuStrip = menu;

            if (reading.Percentage is { } level && _alertTracker.Evaluate(key, level) is { } threshold)
            {
                ShowLowBatteryAlert(icon, reading.DeviceName, level, threshold);
            }
        }

        _trayIcon.Visible = wanted.Count == 0;
    }

    private static void ShowLowBatteryAlert(
        NotifyIcon icon,
        string deviceName,
        int level,
        int threshold)
    {
        var (title, toolTipIcon) = threshold switch
        {
            <= 5 => ("Battery critical", ToolTipIcon.Error),
            <= 20 => ("Battery low", ToolTipIcon.Warning),
            _ => ("Battery at half", ToolTipIcon.Info),
        };

        icon.ShowBalloonTip(10_000, title, $"{deviceName} is at {level}%.", toolTipIcon);
    }

    private static void DisposeIcon(NotifyIcon notifyIcon)
    {
        notifyIcon.Visible = false;
        var icon = notifyIcon.Icon;
        notifyIcon.Dispose();
        icon?.Dispose();
    }

    private string GetSummary()
    {
        var connectedCount = _readings.Count(reading => reading.IsConnected);
        return connectedCount == 1
            ? "Bluetooth battery: 1 connected device"
            : $"Bluetooth battery: {connectedCount} connected devices";
    }

    private static string TruncateTooltip(string text) =>
        text.Length <= 63 ? text : text[..60] + "...";
}
