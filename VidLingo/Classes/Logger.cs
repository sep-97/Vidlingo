using System;
using System.IO;
using System.Text;

namespace VidLingo.Classes
{
    public static class Logger
    {
        private static readonly string LogFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            "VidLingo_Error_Log.txt");

        public static void LogError(string message, Exception? exception = null)
        {
            try
            {
                var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                var logEntry = new StringBuilder();
                
                logEntry.AppendLine($"[{timestamp}] ERROR: {message}");
                
                if (exception != null)
                {
                    logEntry.AppendLine($"Exception Type: {exception.GetType().Name}");
                    logEntry.AppendLine($"Exception Message: {exception.Message}");
                    logEntry.AppendLine($"Stack Trace: {exception.StackTrace}");
                    
                    // Inner exceptions
                    var innerException = exception.InnerException;
                    int level = 1;
                    while (innerException != null)
                    {
                        logEntry.AppendLine($"Inner Exception {level}: {innerException.Message}");
                        logEntry.AppendLine($"Inner Stack Trace {level}: {innerException.StackTrace}");
                        innerException = innerException.InnerException;
                        level++;
                    }
                }
                
                logEntry.AppendLine(new string('-', 80));
                
                File.AppendAllText(LogFilePath, logEntry.ToString(), Encoding.UTF8);
                
                // Also write to console/debug
                System.Diagnostics.Debug.WriteLine(logEntry.ToString());
                Console.WriteLine(logEntry.ToString());
            }
            catch (Exception ex)
            {
                // If logging fails, at least try to write to debug output
                System.Diagnostics.Debug.WriteLine($"Failed to write to log file: {ex.Message}");
            }
        }

        public static void LogInfo(string message)
        {
            try
            {
                var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                var logEntry = $"[{timestamp}] INFO: {message}\n";
                
                File.AppendAllText(LogFilePath, logEntry, Encoding.UTF8);
                System.Diagnostics.Debug.WriteLine(logEntry);
                Console.WriteLine(logEntry);
            }
            catch
            {
                // Ignore logging errors for info messages
            }
        }

        public static void ClearLog()
        {
            try
            {
                if (File.Exists(LogFilePath))
                {
                    File.Delete(LogFilePath);
                }
                LogInfo("Log file cleared and logging started.");
            }
            catch
            {
                // Ignore
            }
        }
    }
}
