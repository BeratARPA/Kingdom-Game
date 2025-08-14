using System.Collections.ObjectModel;
using System.Windows;

namespace WPFUI.Services
{
    public static class DebugConsoleService
    {
        private static readonly ObservableCollection<string> _logs = new();
        private static readonly object _lockObject = new();
        private static int _maxLogs = 1000;

        public static ObservableCollection<string> Logs => _logs;

        public static void Log(string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            var logEntry = $"[{timestamp}] {message}";

            Application.Current?.Dispatcher.Invoke(() =>
            {
                lock (_lockObject)
                {
                    _logs.Add(logEntry);

                    // Çok fazla log varsa eskilerini sil
                    if (_logs.Count > _maxLogs)
                    {
                        _logs.RemoveAt(0);
                    }
                }
            });

            // Ayrıca Visual Studio Output'a da yaz
            System.Diagnostics.Debug.WriteLine(logEntry);
        }

        public static void LogError(string message)
        {
            Log($"ERROR: {message}");
        }

        public static void LogWarning(string message)
        {
            Log($"WARNING: {message}");
        }

        public static void LogInfo(string message)
        {
            Log($"INFO: {message}");
        }

        public static void Clear()
        {
            Application.Current?.Dispatcher.Invoke(() =>
            {
                lock (_lockObject)
                {
                    _logs.Clear();
                }
            });
        }

        public static void SetMaxLogs(int maxLogs)
        {
            _maxLogs = maxLogs;
        }
    }
}
