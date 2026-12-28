using System.Drawing.Drawing2D;
using Microsoft.Win32;
using Windows.Devices.Enumeration;
using Windows.Media.Audio;

namespace BtPcSpeaker;

/// <summary>
/// Keeps every paired phone armed with StartAsync so it can connect to this PC as a speaker.
/// The phone opens and closes the audio itself, so OpenAsync is never needed.
/// </summary>
sealed class TrayApp : ApplicationContext
{
    sealed record Phone(string Name, AudioPlaybackConnection Connection);

    readonly SynchronizationContext _ui;
    readonly Dictionary<string, Phone> _phones = [];
    readonly DeviceWatcher _watcher;
    readonly ToolStripMenuItem _status = new() { Enabled = false };
    readonly NotifyIcon _tray;
    readonly Icon _idleIcon = DrawIcon(Color.Gray);
    readonly Icon _connectedIcon = DrawIcon(Color.LimeGreen);
    readonly string _logPath = Path.Combine(AppContext.BaseDirectory, "bt-pc-speaker.log");
    string? _error;

    public TrayApp(WaitHandle exitRequested)
    {
        // WinRT raises events on background threads; everything is posted back here, so no locks are needed.
        _ui = new WindowsFormsSynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(_ui);

        File.WriteAllText(_logPath, "");
        var menu = new ContextMenuStrip();
        menu.Items.Add(_status);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
        _tray = new NotifyIcon { ContextMenuStrip = menu, Icon = _idleIcon, Visible = true };
        Refresh();

        ThreadPool.RegisterWaitForSingleObject(exitRequested, (_, _) => _ui.Post(_ => ExitThread(), null), null, Timeout.Infinite, executeOnlyOnce: true);
        SystemEvents.SessionEnding += OnSessionEnding;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;

        // A watcher rather than a one-time lookup, because Bluetooth may not be up yet at login.
        _watcher = DeviceInformation.CreateWatcher(AudioPlaybackConnection.GetDeviceSelector());
        _watcher.Added += (_, device) => _ui.Post(_ => Arm(device.Id, device.Name), null);
        _watcher.Removed += (_, device) => _ui.Post(_ => Disarm(device.Id), null);
        _watcher.Updated += (_, _) => { };
        _watcher.Start();
        Log("Started");
    }

    async void Arm(string id, string name)
    {
        if (_phones.ContainsKey(id)) return;
        try
        {
            AudioPlaybackConnection connection = AudioPlaybackConnection.TryCreateFromId(id)
                ?? throw new InvalidOperationException("Windows refused to create the audio connection");
            _phones[id] = new Phone(name, connection);
            connection.StateChanged += (_, _) => _ui.Post(_ => OnStateChanged(id), null);
            await connection.StartAsync();
            _error = null;
            Log($"{name}: armed");
        }
        catch (Exception ex)
        {
            Disarm(id);
            _error = $"{name}: {ex.Message}";
            Log($"{name}: could not arm: {ex}");
        }
        Refresh();
    }

    void Disarm(string id)
    {
        if (!_phones.Remove(id, out Phone? phone)) return;
        phone.Connection.Dispose();
        Log($"{phone.Name}: disarmed");
        Refresh();
    }

    void OnStateChanged(string id)
    {
        if (!_phones.TryGetValue(id, out Phone? phone)) return;
        Log($"{phone.Name}: {phone.Connection.State}");
        Refresh();
    }

    void Refresh()
    {
        string[] connected = [.. _phones.Values.Where(p => p.Connection.State == AudioPlaybackConnectionState.Opened).Select(p => p.Name)];
        string text = connected.Length > 0 ? $"Connected: {string.Join(", ", connected)}"
            : _error ?? (_phones.Count > 0 ? $"Ready for {string.Join(", ", _phones.Values.Select(p => p.Name))}" : "No paired phone found");

        _status.Text = text;
        _tray.Text = text.Length > 127 ? text[..127] : text; // NotifyIcon throws above 127 characters.
        _tray.Icon = connected.Length > 0 ? _connectedIcon : _idleIcon;
    }

    void OnSessionEnding(object sender, SessionEndingEventArgs e) => ExitThread();

    void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode != PowerModes.Resume) return;

        // A connection armed before sleep can still open after waking, but play no sound.
        Log("Resumed from sleep, re-arming");
        foreach ((string id, Phone phone) in _phones.ToArray())
        {
            Disarm(id);
            Arm(id, phone.Name);
        }
    }

    protected override void ExitThreadCore()
    {
        SystemEvents.SessionEnding -= OnSessionEnding;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        if (_watcher.Status is DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted) _watcher.Stop();

        // Closing the connection matters: Windows can keep a dead stream if the process just disappears.
        foreach (string id in _phones.Keys.ToArray()) Disarm(id);
        _tray.Dispose();
        Log("Exited");
        base.ExitThreadCore();
    }

    void Log(string message) => File.AppendAllText(_logPath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}  {message}{Environment.NewLine}");

    static Icon DrawIcon(Color color)
    {
        using var bitmap = new Bitmap(32, 32);
        using (Graphics g = Graphics.FromImage(bitmap))
        using (var brush = new SolidBrush(color))
        using (var pen = new Pen(color, 3))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillPolygon(brush, [new Point(2, 11), new Point(8, 11), new Point(17, 3), new Point(17, 29), new Point(8, 21), new Point(2, 21)]);
            g.DrawArc(pen, 14, 10, 10, 12, -60, 120);
            g.DrawArc(pen, 14, 4, 16, 24, -60, 120);
        }
        return Icon.FromHandle(bitmap.GetHicon());
    }
}
