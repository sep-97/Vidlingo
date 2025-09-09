using System;
using System.Collections.Generic;
using FFMpegCore.Enums;

namespace VidLingo.Classes
{
    /// <summary>
    /// مدیریت کدک‌ها و تنظیمات بهینه‌سازی
    /// </summary>
    public static class CodecManager
    {
        /// <summary>
        /// لیست کدک‌های ویدیویی پشتیبانی شده
        /// </summary>
        public static readonly Dictionary<string, CodecProfile> SupportedVideoCodecs = new()
        {
            // H.264 Codecs
            { "h264", new CodecProfile("H.264", true, "libx264", "High quality, wide compatibility") },
            { "avc1", new CodecProfile("H.264 (AVC)", true, "libx264", "Apple/MP4 variant") },
            { "mp4v", new CodecProfile("MPEG-4 Visual", true, "libx264", "Legacy MPEG-4") },
            
            // H.265 / HEVC
            { "hevc", new CodecProfile("H.265/HEVC", true, "libx265", "High efficiency, smaller files") },
            { "h265", new CodecProfile("H.265", true, "libx265", "Next-gen compression") },
            
            // VP8/VP9
            { "vp8", new CodecProfile("VP8", true, "libvpx", "WebM standard") },
            { "vp9", new CodecProfile("VP9", true, "libvpx-vp9", "Google's high-efficiency codec") },
            
            // AV1
            { "av01", new CodecProfile("AV1", true, "libaom-av1", "Latest open-source codec") },
            
            // Legacy codecs
            { "mpeg4", new CodecProfile("MPEG-4", true, "libx264", "Legacy MPEG-4") },
            { "xvid", new CodecProfile("Xvid", true, "libx264", "Open-source MPEG-4") },
            { "divx", new CodecProfile("DivX", true, "libx264", "Commercial MPEG-4") },
            
            // Windows Media
            { "wmv3", new CodecProfile("WMV", true, "libx264", "Windows Media Video") },
            { "vc1", new CodecProfile("VC-1", true, "libx264", "Microsoft's advanced codec") },
            
            // QuickTime
            { "prores", new CodecProfile("ProRes", true, "libx264", "Apple professional codec") },
            
            // Raw/Uncompressed
            { "rawvideo", new CodecProfile("Raw Video", false, "libx264", "Uncompressed video") },
            
            // Animation/Screen Recording
            { "qtrle", new CodecProfile("QuickTime RLE", true, "libx264", "Animation codec") },
            { "utvideo", new CodecProfile("UtVideo", true, "libx264", "Lossless codec") }
        };

        /// <summary>
        /// لیست کدک‌های صوتی پشتیبانی شده
        /// </summary>
        public static readonly Dictionary<string, CodecProfile> SupportedAudioCodecs = new()
        {
            // AAC variants
            { "aac", new CodecProfile("AAC", true, null, "Advanced Audio Coding") },
            { "mp4a", new CodecProfile("AAC (MP4)", true, null, "AAC in MP4 container") },
            
            // MP3
            { "mp3", new CodecProfile("MP3", true, null, "MPEG Audio Layer 3") },
            { "mp2", new CodecProfile("MP2", true, null, "MPEG Audio Layer 2") },
            
            // Opus
            { "opus", new CodecProfile("Opus", true, null, "Modern low-latency codec") },
            
            // Vorbis
            { "vorbis", new CodecProfile("Vorbis", true, null, "Open-source codec") },
            
            // PCM variants
            { "pcm_s16le", new CodecProfile("PCM 16-bit", false, null, "Uncompressed audio") },
            { "pcm_s24le", new CodecProfile("PCM 24-bit", false, null, "High-quality uncompressed") },
            
            // AC-3 / E-AC-3
            { "ac-3", new CodecProfile("Dolby AC-3", true, null, "Dolby Digital") },
            { "eac3", new CodecProfile("E-AC-3", true, null, "Enhanced AC-3") },
            
            // Windows Media Audio
            { "wmav2", new CodecProfile("WMA", true, null, "Windows Media Audio") },
            
            // FLAC
            { "flac", new CodecProfile("FLAC", false, null, "Free Lossless Audio Codec") }
        };

        /// <summary>
        /// دریافت پروفایل بهینه برای کدک
        /// </summary>
        public static OptimizationSettings GetOptimizationSettings(string videoCodec, string? audioCodec = null)
        {
            var settings = new OptimizationSettings();

            // تنظیمات بر اساس کدک ویدیو
            if (SupportedVideoCodecs.TryGetValue(videoCodec.ToLower(), out var videoProfile))
            {
                switch (videoCodec.ToLower())
                {
                    case "h264":
                    case "avc1":
                        settings.UseHardwareAcceleration = true;
                        settings.PreferredDecoder = "h264_cuvid"; // NVIDIA
                        settings.FallbackDecoder = "h264_qsv";    // Intel
                        settings.Scale = "1280:720";
                        settings.FrameRate = 30;
                        break;

                    case "hevc":
                    case "h265":
                        settings.UseHardwareAcceleration = true;
                        settings.PreferredDecoder = "hevc_cuvid";
                        settings.FallbackDecoder = "hevc_qsv";
                        settings.Scale = "1920:1080";
                        settings.FrameRate = 24;
                        break;

                    case "vp9":
                        settings.UseHardwareAcceleration = false; // VP9 HW support limited
                        settings.Scale = "854:480";
                        settings.FrameRate = 30;
                        break;

                    case "av01":
                        settings.UseHardwareAcceleration = false; // AV1 HW support newer
                        settings.Scale = "1280:720";
                        settings.FrameRate = 24;
                        break;

                    default:
                        // تنظیمات پیش‌فرض
                        settings.UseHardwareAcceleration = true;
                        settings.Scale = "854:480";
                        settings.FrameRate = 24;
                        break;
                }
            }

            DebugHelper.LogInfo($"Optimization settings for {videoCodec}: HW Accel={settings.UseHardwareAcceleration}, Scale={settings.Scale}");
            
            return settings;
        }

        /// <summary>
        /// تشخیص کدک از فایل
        /// </summary>
        public static string DetectVideoCodec(string filePath)
        {
            try
            {
                var analysis = FFMpegCore.FFProbe.Analyse(filePath);
                var videoStream = analysis.PrimaryVideoStream;
                
                if (videoStream != null)
                {
                    var codec = videoStream.CodecName.ToLower();
                    DebugHelper.LogVideoInfo($"Detected video codec: {codec}");
                    return codec;
                }
            }
            catch (Exception ex)
            {
                DebugHelper.LogError($"Failed to detect codec for {filePath}: {ex.Message}");
            }

            return "unknown";
        }

        /// <summary>
        /// بررسی پشتیبانی از کدک
        /// </summary>
        public static bool IsCodecSupported(string codec)
        {
            return SupportedVideoCodecs.ContainsKey(codec.ToLower()) || 
                   SupportedAudioCodecs.ContainsKey(codec.ToLower());
        }

        /// <summary>
        /// دریافت توضیحات کدک
        /// </summary>
        public static string GetCodecDescription(string codec)
        {
            if (SupportedVideoCodecs.TryGetValue(codec.ToLower(), out var videoProfile))
                return $"{videoProfile.Name} - {videoProfile.Description}";
            
            if (SupportedAudioCodecs.TryGetValue(codec.ToLower(), out var audioProfile))
                return $"{audioProfile.Name} - {audioProfile.Description}";

            return "Unknown codec";
        }
    }

    /// <summary>
    /// پروفایل کدک
    /// </summary>
    public class CodecProfile
    {
        public string Name { get; set; }
        public bool IsCompressed { get; set; }
        public string? FFmpegCodec { get; set; }
        public string Description { get; set; }

        public CodecProfile(string name, bool isCompressed, string? ffmpegCodec, string description)
        {
            Name = name;
            IsCompressed = isCompressed;
            FFmpegCodec = ffmpegCodec;
            Description = description;
        }
    }

    /// <summary>
    /// تنظیمات بهینه‌سازی
    /// </summary>
    public class OptimizationSettings
    {
        public bool UseHardwareAcceleration { get; set; } = true;
        public string? PreferredDecoder { get; set; }
        public string? FallbackDecoder { get; set; }
        public string Scale { get; set; } = "1280:720";
        public int FrameRate { get; set; } = 30;
        public int BufferSize { get; set; } = 15;
        public bool EnableFastSeek { get; set; } = true;
        public string Quality { get; set; } = "medium";
    }
}
