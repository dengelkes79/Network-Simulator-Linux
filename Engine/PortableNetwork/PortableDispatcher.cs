using System.Collections.Concurrent;
using System.Diagnostics;

namespace System.Windows
{
    internal enum MessageBoxButton { OK }
    internal enum MessageBoxImage { Error }

    internal static class MessageBox
    {
        internal static void Show(string text, string title, MessageBoxButton button, MessageBoxImage image) =>
            throw new InvalidOperationException(title + ": " + text);
    }

    internal sealed class Application
    {
        private static readonly AsyncLocal<Application?> Active = new();
        internal static Application? Current => Active.Value;
        internal Threading.Dispatcher Dispatcher { get; } = new();

        internal void Run(Action action)
        {
            var previous = Active.Value;
            Active.Value = this;
            try { action(); }
            finally { Active.Value = previous; }
        }
    }
}

namespace System.Windows.Threading
{
    internal enum DispatcherPriority { Background }

    internal sealed class Dispatcher
    {
        private readonly ConcurrentQueue<Action> queue = new();
        internal HashSet<DispatcherTimer> Timers { get; } = new();
        internal void BeginInvoke(Action action, DispatcherPriority priority) => queue.Enqueue(action);

        internal void Tick()
        {
            while (queue.TryDequeue(out var action)) action();
            foreach (var timer in Timers.ToArray()) timer.TickIfDue();
        }
    }

    internal sealed class DispatcherTimer
    {
        private Dispatcher? dispatcher;
        private long started;
        internal TimeSpan Interval { get; set; }
        internal bool IsEnabled { get; private set; }
        internal event EventHandler? Tick;

        internal void Start()
        {
            if (IsEnabled) return;
            dispatcher = Application.Current?.Dispatcher
                ?? throw new InvalidOperationException("No active network simulator dispatcher.");
            dispatcher.Timers.Add(this);
            started = Stopwatch.GetTimestamp();
            IsEnabled = true;
        }

        internal void Stop()
        {
            IsEnabled = false;
            dispatcher?.Timers.Remove(this);
            dispatcher = null;
        }

        internal void TickIfDue()
        {
            if (!IsEnabled || Stopwatch.GetElapsedTime(started) < Interval) return;
            started = Stopwatch.GetTimestamp();
            Tick?.Invoke(this, EventArgs.Empty);
        }
    }
}

namespace CertExamStudio_V2._0
{
    internal static class AppDiagnostics
    {
        internal static string LogPath => "the application trace";
        internal static void Record(string context, Exception error) => Trace.TraceError("{0}: {1}", context, error);
    }
}

