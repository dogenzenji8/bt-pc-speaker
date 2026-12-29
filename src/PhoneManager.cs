namespace BtPcSpeaker;

/// <summary>One phone's audio connection to this PC. Exists so the rules in PhoneManager can be tested without Bluetooth.</summary>
interface IPhoneConnection : IDisposable
{
    bool IsOpen { get; }
    event Action StateChanged;
    Task StartAsync();
}

/// <summary>
/// Decides when each paired phone is armed, released and re-armed, and describes the result.
/// Not thread-safe: call it, and raise StateChanged, on one thread.
/// </summary>
sealed class PhoneManager(Func<string, IPhoneConnection> connect, Action<string> log) : IDisposable
{
    sealed class Phone(string name)
    {
        public string Name => name;
        public IPhoneConnection? Connection; // Null while the phone could not be armed.
        public string? Error;
        public bool IsOpen => Connection?.IsOpen == true;
    }

    const int MaxTooltipLength = 127; // NotifyIcon throws above this.

    readonly Dictionary<string, Phone> _phones = [];

    public event Action? Changed;

    public bool IsConnected => _phones.Values.Any(p => p.IsOpen);

    /// <summary>The connected phones if any, else the first failure, else the phones that are ready.</summary>
    public string Status
    {
        get
        {
            if (_phones.Count == 0) return "No paired phone found";
            if (IsConnected) return $"Connected: {Names(_phones.Values.Where(p => p.IsOpen))}";
            Phone? failed = _phones.Values.FirstOrDefault(p => p.Error != null);
            return failed != null ? $"{failed.Name}: {failed.Error}" : $"Ready for {Names(_phones.Values)}";
        }
    }

    public string Tooltip => Status.Length > MaxTooltipLength ? Status[..MaxTooltipLength] : Status;

    public async Task AddAsync(string id, string name)
    {
        var phone = new Phone(name);
        if (_phones.TryAdd(id, phone)) await ArmAsync(id, phone);
    }

    public void Remove(string id)
    {
        if (!_phones.Remove(id, out Phone? phone)) return;
        Release(phone);
        Changed?.Invoke();
    }

    /// <summary>Gives every known phone a fresh connection, including phones that could not be armed before.</summary>
    public Task RearmAllAsync() => Task.WhenAll(_phones.ToArray().Select(p => ArmAsync(p.Key, p.Value)));

    public void Dispose()
    {
        foreach (string id in _phones.Keys.ToArray()) Remove(id);
    }

    async Task ArmAsync(string id, Phone phone)
    {
        Release(phone);
        IPhoneConnection? connection = null;
        try
        {
            connection = connect(id);
            phone.Connection = connection;
            phone.Error = null;
            connection.StateChanged += () => OnStateChanged(phone, connection);
            await connection.StartAsync();
            if (phone.Connection != connection) return; // Replaced or removed while starting.
            log($"{phone.Name}: armed");
        }
        catch (Exception ex)
        {
            if (phone.Connection != connection) return; // This failure belongs to a connection already replaced or removed.
            Release(phone);
            phone.Error = ex.Message;
            log($"{phone.Name}: could not arm: {ex}");
        }
        Changed?.Invoke();
    }

    void Release(Phone phone)
    {
        if (phone.Connection == null) return;
        phone.Connection.Dispose();
        phone.Connection = null;
        log($"{phone.Name}: disarmed");
    }

    void OnStateChanged(Phone phone, IPhoneConnection connection)
    {
        if (phone.Connection != connection) return;
        log($"{phone.Name}: {(connection.IsOpen ? "Opened" : "Closed")}");
        Changed?.Invoke();
    }

    static string Names(IEnumerable<Phone> phones) => string.Join(", ", phones.Select(p => p.Name));
}
