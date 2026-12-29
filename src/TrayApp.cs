using Microsoft.Win32;
using Windows.Devices.Enumeration;
using Windows.Media.Audio;

namespace BtPcSpeaker;

/// <summary>The tray icon and menu. Passes Windows events to PhoneManager and shows its status.</summary>
sealed class TrayApp : ApplicationContext
{
    readonly SynchronizationContext _ui;
    readonly PhoneManager _phones;
    readonly DeviceWatcher _watcher;
    readonly ToolStripMenuItem _status = new() { Enabled = false };
    readonly NotifyIcon _tray;
    readonly Icon _idleIcon = LoadIcon("ready.ico");
    readonly Icon _connectedIcon = LoadIcon("connected.ico");
    readonly string _logPath = Path.Combine(AppContext.BaseDirectory, "bt-pc-speaker.log");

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
        _tray = new NotifyIcon { ContextMenuStrip = menu, Visible = true };

        _phones = new PhoneManager(id => new BluetoothConnection(id, _ui), Log);
        _phones.Changed += Refresh;
        Refresh();

        ThreadPool.RegisterWaitForSingleObject(exitRequested, (_, _) => _ui.Post(_ => ExitThread(), null), null, Timeout.Infinite, executeOnlyOnce: true);
        SystemEvents.SessionEnding += OnSessionEnding;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;

        // A watcher rather than a one-time lookup, because Bluetooth may not be up yet at login.
        _watcher = DeviceInformation.CreateWatcher(AudioPlaybackConnection.GetDeviceSelector());
        _watcher.Added += (_, device) => _ui.Post(async _ => await _phones.AddAsync(device.Id, device.Name), null);
        _watcher.Removed += (_, device) => _ui.Post(_ => _phones.Remove(device.Id), null);
        _watcher.Updated += (_, _) => { };
        _watcher.Start();
        Log("Started");
    }

    void Refresh()
    {
        _status.Text = _phones.Status;
        _tray.Text = _phones.Tooltip;
        _tray.Icon = _phones.IsConnected ? _connectedIcon : _idleIcon;
    }

    void OnSessionEnding(object sender, SessionEndingEventArgs e) => ExitThread();

    async void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode != PowerModes.Resume) return;

        // Waking restarts the Bluetooth link, so replace connections armed before sleep.
        Log("Resumed from sleep, re-arming");
        await _phones.RearmAllAsync();
    }

    protected override void ExitThreadCore()
    {
        SystemEvents.SessionEnding -= OnSessionEnding;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        if (_watcher.Status is DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted) _watcher.Stop();

        // Close the audio connections before the process goes away.
        _phones.Dispose();
        _tray.Dispose();
        Log("Exited");
        base.ExitThreadCore();
    }

    void Log(string message) => File.AppendAllText(_logPath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}  {message}{Environment.NewLine}");

    static Icon LoadIcon(string name) =>
        new(typeof(TrayApp).Assembly.GetManifestResourceStream(name)!, SystemInformation.SmallIconSize);
}
