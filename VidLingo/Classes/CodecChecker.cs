using System;
using System.Diagnostics;
using System.IO;
using VidLingo.Classes;

namespace VidLingo.Classes
{
    public static class CodecChecker
    {
        public static VideoCodecInfo CheckVideoCodec(string videoPath)
        {
            var info = new VideoCodecInfo();
            
            try
            {
                Logger.LogInfo($"🔍 Checking codec for: {Path.GetFileName(videoPath)}");
                
                // Use FFprobe to get codec information
                var ffprobePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "FFmpeg", "ffprobe.exe");
                
                var startInfo = new ProcessStartInfo
                {
                    FileName = ffprobePath,
                    Arguments = $"-v quiet -select_streams v:0 -show_entries stream=codec_name,profile,pix_fmt,width,height -of csv=p=0 \"{videoPath}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using (var process = Process.Start(startInfo))
                {
                    if (process != null)
                    {
                        var output = process.StandardOutput.ReadToEnd();
                        process.WaitForExit();

                        if (!string.IsNullOrEmpty(output))
                        {
                            var parts = output.Trim().Split(',');
                            if (parts.Length >= 5)
                            {
                                info.CodecName = parts[0];
                                info.Profile = parts[1];
                                info.PixelFormat = parts[2];
                                info.Width = int.TryParse(parts[3], out int w) ? w : 0;
                                info.Height = int.TryParse(parts[4], out int h) ? h : 0;
                            }
                        }
                    }
                }

                // Determine compatibility
                info.IsCompatible = DetermineCompatibility(info.CodecName, info.Profile, info.PixelFormat);
                info.RecommendedAction = GetRecommendedAction(info);

                Logger.LogInfo($"📊 Codec Analysis:");
                Logger.LogInfo($"   - Codec: {info.CodecName}");
                Logger.LogInfo($"   - Profile: {info.Profile}");
                Logger.LogInfo($"   - Pixel Format: {info.PixelFormat}");
                Logger.LogInfo($"   - Dimensions: {info.Width}x{info.Height}");
                Logger.LogInfo($"   - Compatible: {info.IsCompatible}");
                Logger.LogInfo($"   - Recommended Action: {info.RecommendedAction}");

            }
            catch (Exception ex)
            {
                Logger.LogError($"Error checking codec: {ex.Message}");
                info.CodecName = "Unknown";
                info.IsCompatible = false;
                info.RecommendedAction = "Unable to determine codec compatibility";
            }

            return info;
        }

        private static bool DetermineCompatibility(string codecName, string profile, string pixelFormat)
        {
            // MediaElement compatibility rules
            switch (codecName?.ToLower())
            {
                case "h264":
                    return true; // H.264 is widely supported

                case "hevc":
                case "h265":
                    // HEVC 10-bit is problematic in MediaElement
                    if (pixelFormat?.Contains("10") == true || pixelFormat?.Contains("p010") == true)
                    {
                        Logger.LogInfo("⚠️ HEVC 10-bit detected - incompatible with MediaElement");
                        return false;
                    }
                    // HEVC Main10 profile is also problematic
                    if (profile?.ToLower().Contains("main 10") == true || profile?.ToLower().Contains("main10") == true)
                    {
                        Logger.LogInfo("⚠️ HEVC Main10 profile detected - incompatible with MediaElement");
                        return false;
                    }
                    Logger.LogInfo("✅ HEVC 8-bit detected - should work with MediaElement");
                    return true; // 8-bit HEVC should work

                case "vp9":
                    return true; // VP9 is supported

                case "vp8":
                    return true; // VP8 is supported

                case "av1":
                    Logger.LogInfo("⚠️ AV1 detected - limited support in MediaElement");
                    return false;

                default:
                    Logger.LogInfo($"⚠️ Unknown codec: {codecName}");
                    return false;
            }
        }

        private static string GetRecommendedAction(VideoCodecInfo info)
        {
            if (info.IsCompatible)
            {
                return "✅ Video should play normally with MediaElement";
            }

            switch (info.CodecName?.ToLower())
            {
                case "hevc":
                case "h265":
                    if (info.PixelFormat?.Contains("10") == true || info.PixelFormat?.Contains("p010") == true)
                    {
                        return "🎬 Using LibVLC for HEVC 10-bit support";
                    }
                    if (info.Profile?.ToLower().Contains("main 10") == true || info.Profile?.ToLower().Contains("main10") == true)
                    {
                        return "🎬 Using LibVLC for HEVC Main10 profile support";
                    }
                    return "🎬 Using LibVLC for better HEVC compatibility";

                case "av1":
                    return "🎬 Using LibVLC for AV1 codec support";

                default:
                    return "🎬 Using LibVLC for advanced codec support";
            }
        }
    }

    public class VideoCodecInfo
    {
        public string CodecName { get; set; } = string.Empty;
        public string Profile { get; set; } = string.Empty;
        public string PixelFormat { get; set; } = string.Empty;
        public int Width { get; set; }
        public int Height { get; set; }
        public bool IsCompatible { get; set; }
        public string RecommendedAction { get; set; } = string.Empty;
    }
}
