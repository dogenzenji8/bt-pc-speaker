using Xunit;

namespace BtPcSpeaker.Tests;

public class PhoneManagerTests
{
    /// <summary>A connection the test controls. StartAsync succeeds at once unless Start is replaced.</summary>
    sealed class FakeConnection : IPhoneConnection
    {
        public Task Start = Task.CompletedTask;
        public int DisposeCount;
        public bool IsOpen { get; private set; }
        public event Action? StateChanged;

        public Task StartAsync() => Start;
        public void Dispose() => DisposeCount++;

        public void SetOpen(bool open)
        {
            IsOpen = open;
            StateChanged?.Invoke();
        }
    }

    readonly List<FakeConnection> _created = [];
    readonly Queue<FakeConnection> _prepared = [];
    readonly PhoneManager _manager;

    public PhoneManagerTests()
    {
        _manager = new PhoneManager(_ =>
        {
            FakeConnection connection = _prepared.TryDequeue(out FakeConnection? next) ? next : new FakeConnection();
            _created.Add(connection);
            return connection;
        }, _ => { });
    }

    static FakeConnection Failing() => new() { Start = Task.FromException(new InvalidOperationException("Bluetooth is off")) };

    [Fact]
    public void With_no_phones_it_says_so()
    {
        Assert.Equal("No paired phone found", _manager.Status);
        Assert.False(_manager.IsConnected);
    }

    [Fact]
    public async Task An_added_phone_is_armed_and_ready()
    {
        await _manager.AddAsync("a", "Phone A");

        Assert.Single(_created);
        Assert.Equal("Ready for Phone A", _manager.Status);
        Assert.False(_manager.IsConnected);
    }

    [Fact]
    public async Task Adding_the_same_phone_twice_arms_it_once()
    {
        await _manager.AddAsync("a", "Phone A");
        await _manager.AddAsync("a", "Phone A");

        Assert.Single(_created);
    }

    [Fact]
    public async Task Status_follows_the_phone_opening_and_closing_the_audio()
    {
        await _manager.AddAsync("a", "Phone A");
        await _manager.AddAsync("b", "Phone B");
        int changes = 0;
        _manager.Changed += () => changes++;

        _created[1].SetOpen(true);
        Assert.True(_manager.IsConnected);
        Assert.Equal("Connected: Phone B", _manager.Status);

        _created[1].SetOpen(false);
        Assert.False(_manager.IsConnected);
        Assert.Equal("Ready for Phone A, Phone B", _manager.Status);
        Assert.Equal(2, changes);
    }

    [Fact]
    public async Task Removing_a_phone_closes_its_connection()
    {
        await _manager.AddAsync("a", "Phone A");
        _manager.Remove("a");

        Assert.Equal(1, _created[0].DisposeCount);
        Assert.Equal("No paired phone found", _manager.Status);
    }

    [Fact]
    public async Task Disposing_closes_every_connection()
    {
        await _manager.AddAsync("a", "Phone A");
        await _manager.AddAsync("b", "Phone B");
        _manager.Dispose();

        Assert.All(_created, c => Assert.Equal(1, c.DisposeCount));
    }

    [Fact]
    public async Task Rearming_replaces_the_connection()
    {
        await _manager.AddAsync("a", "Phone A");
        await _manager.RearmAllAsync();

        Assert.Equal(2, _created.Count);
        Assert.Equal(1, _created[0].DisposeCount);
        Assert.Equal(0, _created[1].DisposeCount);
        Assert.Equal("Ready for Phone A", _manager.Status);
    }

    [Fact]
    public async Task A_failure_is_shown_and_its_connection_closed()
    {
        _prepared.Enqueue(Failing());
        await _manager.AddAsync("a", "Phone A");

        Assert.Equal("Phone A: Bluetooth is off", _manager.Status);
        Assert.Equal(1, _created[0].DisposeCount);
    }

    [Fact]
    public async Task A_phone_that_failed_is_retried_when_rearming()
    {
        _prepared.Enqueue(Failing());
        await _manager.AddAsync("a", "Phone A");
        await _manager.RearmAllAsync();

        Assert.Equal(2, _created.Count);
        Assert.Equal("Ready for Phone A", _manager.Status);
    }

    [Fact]
    public async Task One_phone_arming_does_not_hide_another_phones_failure()
    {
        _prepared.Enqueue(Failing());
        await _manager.AddAsync("a", "Phone A");
        await _manager.AddAsync("b", "Phone B");

        Assert.Equal("Phone A: Bluetooth is off", _manager.Status);
    }

    [Fact]
    public async Task A_late_failure_does_not_remove_the_connection_that_replaced_it()
    {
        var start = new TaskCompletionSource();
        _prepared.Enqueue(new FakeConnection { Start = start.Task });
        Task firstAttempt = _manager.AddAsync("a", "Phone A");

        await _manager.RearmAllAsync();
        start.SetException(new ObjectDisposedException("connection"));
        await firstAttempt;

        Assert.Equal(2, _created.Count);
        Assert.Equal(0, _created[1].DisposeCount);
        Assert.Equal("Ready for Phone A", _manager.Status);
    }

    [Fact]
    public async Task A_phone_removed_while_arming_stays_removed()
    {
        var start = new TaskCompletionSource();
        _prepared.Enqueue(new FakeConnection { Start = start.Task });
        Task attempt = _manager.AddAsync("a", "Phone A");

        _manager.Remove("a");
        start.SetException(new ObjectDisposedException("connection"));
        await attempt;

        Assert.Equal("No paired phone found", _manager.Status);
        Assert.Equal(1, _created[0].DisposeCount);
    }

    [Fact]
    public async Task Events_from_a_replaced_connection_are_ignored()
    {
        await _manager.AddAsync("a", "Phone A");
        await _manager.RearmAllAsync();
        _created[0].SetOpen(true);

        Assert.False(_manager.IsConnected);
    }

    [Fact]
    public async Task A_long_status_is_cut_to_fit_the_tooltip()
    {
        await _manager.AddAsync("a", new string('x', 200));

        Assert.Equal(127, _manager.Tooltip.Length);
        Assert.True(_manager.Status.Length > 127);
    }
}
