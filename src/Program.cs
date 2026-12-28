using System.Diagnostics;

namespace BtPcSpeaker;

static class Program
{
    /// <summary>Runs the tray app. With --exit, asks the running copy to close cleanly and waits for it.</summary>
    [STAThread]
    static void Main(string[] args)
    {
        // One named event does two jobs: whoever creates it is the only running copy, and setting it asks that copy to exit.
        using var exitRequested = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\BtPcSpeaker.Exit", out bool isFirst);
        bool exitOther = args.Contains("--exit");

        if (exitOther && !isFirst)
        {
            exitRequested.Set();
            foreach (Process other in Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName))
                if (other.Id != Environment.ProcessId) other.WaitForExit(5000);
        }
        if (exitOther || !isFirst) return;

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApp(exitRequested));
    }
}
