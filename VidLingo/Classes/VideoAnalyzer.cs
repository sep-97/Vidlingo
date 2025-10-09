using System;
using System.IO;
using VidLingo.Classes;

namespace VidLingo.Classes
{
    public static class VideoAnalyzer
    {
        public static void AnalyzeVideoFile(string filePath)
        {
            try
            {
                if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                {
                    Logger.LogError($"Video file not found: {filePath}");
                    return;
                }

                var fileInfo = new FileInfo(filePath);
                Logger.LogInfo($"=== VIDEO FILE ANALYSIS ===");
                Logger.LogInfo($"File Path: {filePath}");
                Logger.LogInfo($"File Size: {fileInfo.Length:N0} bytes ({fileInfo.Length / (1024.0 * 1024.0):F2} MB)");
                Logger.LogInfo($"File Extension: {fileInfo.Extension.ToUpper()}");
                Logger.LogInfo($"Created: {fileInfo.CreationTime}");
                Logger.LogInfo($"Modified: {fileInfo.LastWriteTime}");

                // Check common video formats
                var extension = fileInfo.Extension.ToLower();
                var supportedFormats = new[] { ".mp4", ".avi", ".mov", ".wmv", ".mkv", ".webm", ".m4v" };
                var isSupported = Array.Exists(supportedFormats, fmt => fmt == extension);
                Logger.LogInfo($"Format potentially supported: {isSupported}");

                // Try to read first few bytes to check file header
                try
                {
                    using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                    {
                        var buffer = new byte[16];
                        var bytesRead = fs.Read(buffer, 0, buffer.Length);
                        var header = BitConverter.ToString(buffer, 0, bytesRead);
                        Logger.LogInfo($"File header (first {bytesRead} bytes): {header}");
                        
                        // Check for common video file signatures
                        var headerString = System.Text.Encoding.ASCII.GetString(buffer, 0, Math.Min(8, bytesRead));
                        if (headerString.Contains("ftyp"))
                        {
                            Logger.LogInfo("Detected: MP4/MOV container format");
                        }
                        else if (buffer[0] == 0x00 && buffer[1] == 0x00 && buffer[2] == 0x01 && buffer[3] == 0xBA)
                        {
                            Logger.LogInfo("Detected: MPEG container format");
                        }
                        else if (System.Text.Encoding.ASCII.GetString(buffer, 0, 4) == "RIFF")
                        {
                            Logger.LogInfo("Detected: AVI container format");
                        }
                        else
                        {
                            Logger.LogInfo("Unknown or unrecognized video format");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError("Error reading file header", ex);
                }

                Logger.LogInfo($"=== END VIDEO ANALYSIS ===");
            }
            catch (Exception ex)
            {
                Logger.LogError("Error analyzing video file", ex);
            }
        }

        public static void LogMediaElementState(string context, CommunityToolkit.Maui.Views.MediaElement mediaElement)
        {
            try
            {
                Logger.LogInfo($"=== MEDIA ELEMENT STATE ({context}) ===");
                Logger.LogInfo($"Current State: {mediaElement.CurrentState}");
                Logger.LogInfo($"Duration: {mediaElement.Duration}");
                Logger.LogInfo($"Position: {mediaElement.Position}");
                Logger.LogInfo($"Volume: {mediaElement.Volume}");
                Logger.LogInfo($"Width: {mediaElement.Width}");
                Logger.LogInfo($"Height: {mediaElement.Height}");
                Logger.LogInfo($"Source: {mediaElement.Source}");
                Logger.LogInfo($"ShouldAutoPlay: {mediaElement.ShouldAutoPlay}");
                Logger.LogInfo($"ShouldShowPlaybackControls: {mediaElement.ShouldShowPlaybackControls}");
                Logger.LogInfo($"ShouldLoopPlayback: {mediaElement.ShouldLoopPlayback}");
                
                // Check for black screen indicators
                if (mediaElement.CurrentState == CommunityToolkit.Maui.Core.MediaElementState.Playing && 
                    mediaElement.Duration > TimeSpan.Zero)
                {
                    Logger.LogInfo("✓ Video is playing and has valid duration");
                    if (mediaElement.Width > 0 && mediaElement.Height > 0)
                    {
                        Logger.LogInfo("✓ Video has valid dimensions");
                    }
                    else
                    {
                        Logger.LogError("⚠️ BLACK SCREEN ISSUE: Video dimensions are 0x0");
                        Logger.LogError("This usually indicates:");
                        Logger.LogError("1. Hardware acceleration problem");
                        Logger.LogError("2. Video codec not supported");
                        Logger.LogError("3. GPU driver issue");
                        Logger.LogError("4. MAUI MediaElement rendering problem");
                    }
                }
                
                Logger.LogInfo($"=== END MEDIA ELEMENT STATE ===");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error logging media element state for {context}", ex);
            }
        }

        public static void SuggestBlackScreenSolutions()
        {
            Logger.LogInfo("=== BLACK SCREEN SOLUTIONS ===");
            Logger.LogInfo("If you're seeing black screen but hearing audio:");
            Logger.LogInfo("1. Try different video format (MP4 H.264 recommended)");
            Logger.LogInfo("2. Update GPU drivers");
            Logger.LogInfo("3. Disable hardware acceleration");
            Logger.LogInfo("4. Try converting video to different codec");
            Logger.LogInfo("5. Check if video file is corrupted");
            Logger.LogInfo("6. Restart application");
            Logger.LogInfo("=== END SOLUTIONS ===");
        }

        public static async Task<(string VideoCodec, string AudioCodec, string Profile, int BitDepth)> GetVideoCodecInfoAsync(string filePath)
        {
            try
            {
                var ffprobePath = Path.Combine(AppContext.BaseDirectory, "FFmpeg", "ffprobe.exe");
                if (!File.Exists(ffprobePath))
                {
                    Logger.LogError("ffprobe.exe not found in FFmpeg folder");
                    return ("unknown", "unknown", "unknown", 8);
                }

                var startInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = ffprobePath,
                    Arguments = $"-v quiet -print_format json -show_streams \"{filePath}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };

                using var process = System.Diagnostics.Process.Start(startInfo);
                if (process == null)
                {
                    Logger.LogError("Failed to start ffprobe process");
                    return ("unknown", "unknown", "unknown", 8);
                }

                var output = await process.StandardOutput.ReadToEndAsync();
                await process.WaitForExitAsync();

                if (process.ExitCode != 0)
                {
                    Logger.LogError($"ffprobe failed with exit code {process.ExitCode}");
                    return ("unknown", "unknown", "unknown", 8);
                }

                // Parse JSON output
                var json = System.Text.Json.JsonDocument.Parse(output);
                var streams = json.RootElement.GetProperty("streams");

                string videoCodec = "unknown";
                string audioCodec = "unknown";
                string profile = "unknown";
                int bitDepth = 8;

                foreach (var stream in streams.EnumerateArray())
                {
                    var codecType = stream.GetProperty("codec_type").GetString();
                    if (codecType == "video")
                    {
                        videoCodec = stream.GetProperty("codec_name").GetString() ?? "unknown";
                        if (stream.TryGetProperty("profile", out var prof))
                        {
                            profile = prof.GetString() ?? "unknown";
                        }
                        if (stream.TryGetProperty("pix_fmt", out var pixFmt))
                        {
                            var fmt = pixFmt.GetString()?.ToLower() ?? "";
                            if (fmt.Contains("yuv420p10")) bitDepth = 10;
                            else if (fmt.Contains("yuv420p12")) bitDepth = 12;
                            else if (fmt.Contains("yuv422p10")) bitDepth = 10;
                            else if (fmt.Contains("yuv422p12")) bitDepth = 12;
                            else if (fmt.Contains("yuv444p10")) bitDepth = 10;
                            else if (fmt.Contains("yuv444p12")) bitDepth = 12;
                        }
                        
                        if (bitDepth == 8 && stream.TryGetProperty("bits_per_raw_sample", out var bits))
                        {
                            if (int.TryParse(bits.GetString(), out var parsedBits))
                            {
                                bitDepth = parsedBits;
                            }
                        }
                    }
                    else if (codecType == "audio")
                    {
                        audioCodec = stream.GetProperty("codec_name").GetString() ?? "unknown";
                    }
                }

                Logger.LogInfo($"Detected codecs - Video: {videoCodec} ({profile}, {bitDepth}-bit), Audio: {audioCodec}");
                return (videoCodec, audioCodec, profile, bitDepth);
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error detecting codec info: {ex.Message}");
                return ("unknown", "unknown", "unknown", 8);
            }
        }
    }
}
