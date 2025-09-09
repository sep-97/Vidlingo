using Microsoft.Maui.Controls;
using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Diagnostics;
using Windows.Storage.Streams;
using FFMpegCore;
using FFMpegCore.Enums;
using FFMpegCore.Arguments;
using VidLingo.Classes;
using System.Runtime.CompilerServices;
using System.Drawing;

namespace VidLingo.Controls
{
    public class FFmpegMediaView : View
    {
        public Microsoft.UI.Xaml.Controls.Image PlatformImage { get; set; }

        private CancellationTokenSource _playbackCts;
        private string _currentVideoPath;
        private bool _isPlayingInternal = false;
        private TimeSpan _currentPosition = TimeSpan.Zero;
        private TimeSpan _totalDuration = TimeSpan.Zero;
        private IMediaAnalysis _mediaAnalysis;

        public FFmpegMediaView()
        {
            PlatformImage = new Microsoft.UI.Xaml.Controls.Image();

            // Log system information
            DebugHelper.LogInfo("FFmpegMediaView constructor called");
            DebugHelper.LogFFmpegPath();

            // Check and configure FFmpeg path
            var ffmpegPath = Path.Combine(AppContext.BaseDirectory, "FFmpeg", "ffmpeg.exe");
            var ffprobePath = Path.Combine(AppContext.BaseDirectory, "FFmpeg", "ffprobe.exe");

            if (File.Exists(ffmpegPath) && File.Exists(ffprobePath))
            {
                GlobalFFOptions.Configure(options => options.BinaryFolder = Path.Combine(AppContext.BaseDirectory, "FFmpeg"));
                DebugHelper.LogInfo("FFmpeg binaries found and configured successfully.");
            }
            else
            {
                DebugHelper.LogError("FFmpeg binaries not found!");
                DebugHelper.LogError("Please place ffmpeg.exe and ffprobe.exe in the FFmpeg folder.");
                
                // Trigger error event
                Task.Run(() => ErrorOccurred?.Invoke(this, 
                    "FFmpeg binaries not found. Please download and place ffmpeg.exe and ffprobe.exe in the FFmpeg folder."));
            }
        }

        public static readonly BindableProperty SourceProperty =
            BindableProperty.Create(
                nameof(Source),
                typeof(string),
                typeof(FFmpegMediaView),
                default(string),
                propertyChanged: OnSourceChanged);

        public string? Source
        {
            get => (string?)GetValue(SourceProperty);
            set => SetValue(SourceProperty, value);
        }

        private static void OnSourceChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is FFmpegMediaView player)
            {
                DebugHelper.LogVideoInfo($"Source changed from '{oldValue}' to '{newValue}'");
                player._currentVideoPath = newValue as string;
                _ = player.InitializeVideoAsync(player._currentVideoPath);
            }
        }

        // رویدادها
        public event EventHandler PlaybackStarted;
        public event EventHandler PlaybackPaused;
        public event EventHandler PlaybackStopped;
        public event EventHandler<TimeSpan> PositionUpdated;
        public event EventHandler<TimeSpan> DurationUpdated;
        public event EventHandler PlaybackEnded;
        public event EventHandler<string> ErrorOccurred;

        public enum PlaybackState
        {
            None,
            Loading,
            Playing,
            Paused,
            Stopped,
            Error
        }

        private PlaybackState _currentState = PlaybackState.None;
        public PlaybackState CurrentState
        {
            get => _currentState;
            private set
            {
                if (_currentState != value)
                {
                    _currentState = value;
                    OnPropertyChanged(nameof(CurrentState));
                }
            }
        }

        // متدهای کنترل پخش
        public async void Play()
        {
            if (_isPlayingInternal) 
            {
                DebugHelper.LogWarning("Play requested but already playing");
                return;
            }

            DebugHelper.LogVideoInfo("FFmpegMediaView: Play requested.");
            _playbackCts = new CancellationTokenSource();
            _isPlayingInternal = true;
            CurrentState = PlaybackState.Playing;
            PlaybackStarted?.Invoke(this, EventArgs.Empty);

            await StartOptimizedPlaybackAsync(_currentVideoPath, _playbackCts.Token, _currentPosition);
        }

        private async Task StartOptimizedPlaybackAsync(string videoPath, CancellationToken token, TimeSpan startPosition)
        {
            if (string.IsNullOrEmpty(videoPath) || _mediaAnalysis == null) return;

            // افزایش frame rate برای smooth playback - 15 فریم در ثانیه
            var targetFrameRate = 15;
            var frameInterval = TimeSpan.FromSeconds(1.0 / targetFrameRate);
            var currentTime = startPosition;

            Debug.WriteLine($"Starting optimized playback at {targetFrameRate} FPS");

            while (!token.IsCancellationRequested && currentTime < _totalDuration)
            {
                try
                {
                    // نمایش فریم فعلی با resolution کم
                    await UpdateOptimizedFrameAsync(currentTime);

                    _currentPosition = currentTime;
                    PositionUpdated?.Invoke(this, _currentPosition);

                    await Task.Delay(frameInterval, token);
                    currentTime = currentTime.Add(frameInterval);
                }
                catch (OperationCanceledException)
                {
                    Debug.WriteLine("Playback cancelled.");
                    break;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Playback error: {ex.Message}");
                    ErrorOccurred?.Invoke(this, $"Playback error: {ex.Message}");
                    Stop();
                    break;
                }
            }

            if (currentTime >= _totalDuration)
            {
                PlaybackEnded?.Invoke(this, EventArgs.Empty);
                Stop();
            }
        }

        private async Task UpdateOptimizedFrameAsync(TimeSpan position)
        {
            if (string.IsNullOrEmpty(_currentVideoPath)) return;

            try
            {
                var tempOutputPath = Path.Combine(Path.GetTempPath(), $"ffmpeg_opt_{position.Ticks}.jpg");

                // استفاده از JPEG به جای PNG برای سرعت بیشتر و فایل کوچک‌تر
                // Resolution متوسط برای کیفیت و سرعت بهتر: 640x480
                await FFMpeg.SnapshotAsync(_currentVideoPath, tempOutputPath, new System.Drawing.Size(640, 480), position);
                await DisplayFrameAsync(tempOutputPath);

                // پاک کردن فایل موقت
                if (File.Exists(tempOutputPath))
                {
                    File.Delete(tempOutputPath);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error updating optimized frame: {ex.Message}");
                // نادیده گرفتن خطا و ادامه پخش
            }
        }

        public void Pause()
        {
            if (!_isPlayingInternal) return;

            Debug.WriteLine("FFmpegMediaView: Pause requested.");
            _playbackCts?.Cancel();
            _isPlayingInternal = false;
            CurrentState = PlaybackState.Paused;
            PlaybackPaused?.Invoke(this, EventArgs.Empty);
        }

        public void Stop()
        {
            Debug.WriteLine("FFmpegMediaView: Stop requested.");
            _playbackCts?.Cancel();
            _isPlayingInternal = false;
            CurrentState = PlaybackState.Stopped;
            _currentPosition = TimeSpan.Zero;
            PlaybackStopped?.Invoke(this, EventArgs.Empty);

            if (PlatformImage != null)
            {
                PlatformImage.Source = null;
            }
        }

        public async void Seek(TimeSpan position)
        {
            Debug.WriteLine($"FFmpegMediaView: Seek requested to {position}.");
            _currentPosition = position;

            if (_isPlayingInternal)
            {
                Pause();
                Play();
            }
            else
            {
                await UpdateOptimizedFrameAsync(position);
            }
        }

        private async Task InitializeVideoAsync(string videoPath)
        {
            if (string.IsNullOrEmpty(videoPath) || !File.Exists(videoPath))
            {
                var errorMsg = string.IsNullOrEmpty(videoPath) ? "Video path is empty" : $"Video file not found: {videoPath}";
                Debug.WriteLine($"ERROR: {errorMsg}");
                ErrorOccurred?.Invoke(this, errorMsg);
                CurrentState = PlaybackState.Error;
                return;
            }

            CurrentState = PlaybackState.Loading;
            Debug.WriteLine($"Initializing video: {videoPath}");

            try
            {
                // Check if FFmpeg is properly configured
                var ffmpegPath = Path.Combine(AppContext.BaseDirectory, "FFmpeg", "ffmpeg.exe");
                if (!File.Exists(ffmpegPath))
                {
                    throw new FileNotFoundException("FFmpeg executable not found. Please ensure ffmpeg.exe is in the FFmpeg folder.");
                }

                Debug.WriteLine("Starting video analysis...");
                _mediaAnalysis = await FFProbe.AnalyseAsync(videoPath);
                _totalDuration = _mediaAnalysis.Duration;
                DurationUpdated?.Invoke(this, _totalDuration);
                CurrentState = PlaybackState.None;

                Debug.WriteLine($"Video analysis complete. Duration: {_totalDuration}");
                Debug.WriteLine($"Video format: {_mediaAnalysis.Format.FormatName}");
                Debug.WriteLine($"Video resolution: {_mediaAnalysis.PrimaryVideoStream?.Width}x{_mediaAnalysis.PrimaryVideoStream?.Height}");

                // Display first frame
                await UpdateOptimizedFrameAsync(TimeSpan.Zero);
                
                Debug.WriteLine("Video initialization complete");
            }
            catch (Exception ex)
            {
                var errorMsg = $"Failed to analyze video: {ex.Message}";
                Debug.WriteLine($"ERROR: {errorMsg}");
                Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                ErrorOccurred?.Invoke(this, errorMsg);
                CurrentState = PlaybackState.Error;
            }
        }

        private async Task DisplayFrameAsync(string imagePath)
        {
            if (string.IsNullOrEmpty(imagePath) || !File.Exists(imagePath)) return;

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                try
                {
                    using (var fileStream = File.OpenRead(imagePath))
                    {
                        var bitmap = new BitmapImage();
                        await bitmap.SetSourceAsync(fileStream.AsRandomAccessStream());
                        PlatformImage.Source = bitmap;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error displaying frame: {ex.Message}");
                    ErrorOccurred?.Invoke(this, $"Error displaying frame: {ex.Message}");
                }
            });
        }

        protected override void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            base.OnPropertyChanged(propertyName);
        }
    }
}