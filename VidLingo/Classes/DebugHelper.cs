using System.Diagnostics;

namespace VidLingo.Classes
{
    public static class DebugHelper
    {
        public static void LogInfo(string message)
        {
            Debug.WriteLine($"[INFO] {DateTime.Now:HH:mm:ss.fff} - {message}");
            Console.WriteLine($"[INFO] {DateTime.Now:HH:mm:ss.fff} - {message}");
        }

        public static void LogError(string message, Exception? ex = null)
        {
            Debug.WriteLine($"[ERROR] {DateTime.Now:HH:mm:ss.fff} - {message}");
            Console.WriteLine($"[ERROR] {DateTime.Now:HH:mm:ss.fff} - {message}");
            
            if (ex != null)
            {
                Debug.WriteLine($"[ERROR] Exception: {ex}");
                Console.WriteLine($"[ERROR] Exception: {ex}");
            }
        }

        public static void LogWarning(string message)
        {
            Debug.WriteLine($"[WARNING] {DateTime.Now:HH:mm:ss.fff} - {message}");
            Console.WriteLine($"[WARNING] {DateTime.Now:HH:mm:ss.fff} - {message}");
        }

        public static void LogVideoInfo(string message)
        {
            Debug.WriteLine($"[VIDEO] {DateTime.Now:HH:mm:ss.fff} - {message}");
            Console.WriteLine($"[VIDEO] {DateTime.Now:HH:mm:ss.fff} - {message}");
        }

        public static void LogFFmpegPath()
        {
            var baseDir = AppContext.BaseDirectory;
            var ffmpegDir = Path.Combine(baseDir, "FFmpeg");
            var ffmpegExe = Path.Combine(ffmpegDir, "ffmpeg.exe");
            var ffprobeExe = Path.Combine(ffmpegDir, "ffprobe.exe");

            LogInfo($"Base Directory: {baseDir}");
            LogInfo($"FFmpeg Directory: {ffmpegDir}");
            LogInfo($"FFmpeg Exe: {ffmpegExe} - Exists: {File.Exists(ffmpegExe)}");
            LogInfo($"FFprobe Exe: {ffprobeExe} - Exists: {File.Exists(ffprobeExe)}");

            if (Directory.Exists(ffmpegDir))
            {
                var files = Directory.GetFiles(ffmpegDir);
                LogInfo($"Files in FFmpeg directory: {string.Join(", ", files.Select(Path.GetFileName))}");
            }
            else
            {
                LogWarning($"FFmpeg directory does not exist: {ffmpegDir}");
            }
        }
    }
}
