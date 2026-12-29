using Windows.Media.Audio;

namespace BtPcSpeaker;

/// <summary>
/// The real connection. StartAsync lets the phone connect to this PC as a speaker; the phone then opens
/// and closes the audio itself, so OpenAsync is never needed.
/// </summary>
sealed class BluetoothConnection : IPhoneConnection
{
    readonly AudioPlaybackConnection _connection;

    /// <param name="ui">Where StateChanged is raised, because WinRT raises its event on a background thread.</param>
    public BluetoothConnection(string id, SynchronizationContext ui)
    {
        _connection = AudioPlaybackConnection.TryCreateFromId(id)
            ?? throw new InvalidOperationException("Windows refused to create the audio connection");
        _connection.StateChanged += (_, _) => ui.Post(_ => StateChanged?.Invoke(), null);
    }

    public event Action? StateChanged;

    public bool IsOpen => _connection.State == AudioPlaybackConnectionState.Opened;

    public Task StartAsync() => _connection.StartAsync().AsTask();

    public void Dispose() => _connection.Dispose();
}
