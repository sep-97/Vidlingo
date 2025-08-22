using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using VidLingo.Controls; // اضافه کردن این خط برای دسترسی به FFmpegMediaView

namespace VidLingo.Controls
{
    public class MediaViewer : ContentView // تغییر از View به ContentView برای اینکه بتواند فرزند داشته باشد
    {
        public event Action PauseRequested;
        public event Action PlayRequested;
        public event Action<TimeSpan> PositionChanged;
        public event Action<TimeSpan> SeekRequested;

        // اضافه کردن یک Property برای FFmpegMediaView
        public FFmpegMediaView FFmpegPlayer { get; private set; }

        public MediaViewer()
        {
            _primarySubtitles = new Dictionary<TimeSpan, string>();
            _secondarySubtitles = new Dictionary<TimeSpan, string>();

            // نمونه‌سازی FFmpegPlayer و اتصال رویدادها
            FFmpegPlayer = new FFmpegMediaView();
            FFmpegPlayer.PositionUpdated += (sender, position) => UpdatePosition(position);
            FFmpegPlayer.DurationUpdated += (sender, duration) => Duration = duration;
            FFmpegPlayer.PlaybackStarted += (sender, args) => CurrentState = MediaElementState.Playing;
            FFmpegPlayer.PlaybackPaused += (sender, args) => CurrentState = MediaElementState.Paused;
            FFmpegPlayer.PlaybackStopped += (sender, args) => CurrentState = MediaElementState.Stopped;
            FFmpegPlayer.PlaybackEnded += (sender, args) => CurrentState = MediaElementState.Stopped;
            FFmpegPlayer.ErrorOccurred += (sender, errorMessage) =>
            {
                System.Diagnostics.Debug.WriteLine($"FFmpeg Playback Error: {errorMessage}");
                CurrentState = MediaElementState.Failed;
            };

            // حالا FFmpegPlayer به عنوان محتوای این MediaViewer اضافه می‌شود
            // Content = FFmpegPlayer; // MediaViewer یک ContentView است، پس می‌تواند فرزند داشته باشد
            // این را می‌توان در XAML یا در Handler مربوط به MediaViewer تنظیم کرد.
            // فعلاً به صورت کامنت باقی می‌ماند و در MainPage.xaml یا Handler مرتبط می‌شود.
        }

        // Boolean property to control auto-play behavior
        public static readonly BindableProperty AutoPlayProperty = BindableProperty.Create(
            nameof(AutoPlay),
            typeof(bool),
            typeof(MediaViewer),
            true);

        public bool AutoPlay
        {
            get => (bool)GetValue(AutoPlayProperty);
            set => SetValue(AutoPlayProperty, value);
        }

        // VideoUrl property - used for direct URL setting
        public static BindableProperty VideoUrlProperty = BindableProperty.Create(
            nameof(VideoUrl),
            typeof(string),
            typeof(MediaViewer),
            "",
            defaultBindingMode: BindingMode.TwoWay,
            propertyChanged: OnVideoUrlChanged);

        private static void OnVideoUrlChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is MediaViewer viewer && newValue is string url && !string.IsNullOrEmpty(url))
            {
                // وقتی URL تغییر می‌کند، FFmpegPlayer را با URL جدید مقداردهی می‌کنیم
                // اگر Source مستقیم ست شود (مثل URI)، ابتدا تبدیل می‌کنیم
                if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
                {
                    viewer.FFmpegPlayer.Source = uri.AbsoluteUri;
                }
                else
                {
                    viewer.FFmpegPlayer.Source = url; // Local file path
                }
            }
        }

        public string VideoUrl
        {
            get => (string)GetValue(VideoUrlProperty);
            set => SetValue(VideoUrlProperty, value);
        }

        // Position property - current playback position
        public static readonly BindableProperty PositionProperty = BindableProperty.Create(
            nameof(Position),
            typeof(TimeSpan),
            typeof(MediaViewer),
            TimeSpan.Zero,
            defaultBindingMode: BindingMode.TwoWay);

        public TimeSpan Position
        {
            get => (TimeSpan)GetValue(PositionProperty);
            set => SetValue(PositionProperty, value);
        }

        // SeekPosition property - used for seeking operations
        private TimeSpan? _seekPosition;
        public TimeSpan? SeekPosition
        {
            get => _seekPosition;
            set => _seekPosition = value;
        }

        // Duration property - total length of the media
        public static readonly BindableProperty DurationProperty = BindableProperty.Create(
            nameof(Duration),
            typeof(TimeSpan),
            typeof(MediaViewer),
            TimeSpan.Zero);

        public TimeSpan Duration
        {
            get => (TimeSpan)GetValue(DurationProperty);
            set => SetValue(DurationProperty, value);
        }

        // CurrentState property - playback state
        public static readonly BindableProperty CurrentStateProperty = BindableProperty.Create(
            nameof(CurrentState),
            typeof(MediaElementState),
            typeof(MediaViewer),
            MediaElementState.None);

        public MediaElementState CurrentState
        {
            get => (MediaElementState)GetValue(CurrentStateProperty);
            set => SetValue(CurrentStateProperty, value);
        }

        // Source property - the media source
        public static readonly BindableProperty SourceProperty = BindableProperty.Create(
            nameof(Source),
            typeof(object),
            typeof(MediaViewer),
            null);
        //
        public object Source
        {
            get => GetValue(SourceProperty);
            set => SetValue(SourceProperty, value);
        }

        // Subtitle properties
        private Dictionary<TimeSpan, string> _primarySubtitles;
        private Dictionary<TimeSpan, string> _secondarySubtitles;

        public string PrimarySubtitleText { get; private set; }
        public string SecondarySubtitleText { get; private set; }

        // Playback control methods
        public void Play()
        {
            FFmpegPlayer.Play();
            PlayRequested?.Invoke();
        }

        public void Pause()
        {
            FFmpegPlayer.Pause();
            PauseRequested?.Invoke();
        }

        public void Stop()
        {
            FFmpegPlayer.Stop();
            PauseRequested?.Invoke();
            // Reset position
            UpdatePosition(TimeSpan.Zero);
        }

        public async Task SeekTo(TimeSpan position)
        {
            SeekPosition = position;
            FFmpegPlayer.Seek(position);
            SeekRequested?.Invoke(position);
        }

        // Position and subtitle update methods
        public void UpdatePosition(TimeSpan position)
        {
            Position = position;
            PositionChanged?.Invoke(position);
            UpdateSubtitles(position);
        }

        public void UpdateSubtitles(TimeSpan position)
        {
            PrimarySubtitleText = GetSubtitleText(_primarySubtitles, position);
            SecondarySubtitleText = GetSubtitleText(_secondarySubtitles, position);

            OnPropertyChanged(nameof(PrimarySubtitleText));
            OnPropertyChanged(nameof(SecondarySubtitleText));
        }

        private string GetSubtitleText(Dictionary<TimeSpan, string> subtitles, TimeSpan position)
        {
            if (subtitles == null || !subtitles.Any())
                return "";

            return subtitles
                .Where(s => s.Key <= position && s.Key + TimeSpan.FromSeconds(5) >= position)
                .OrderByDescending(s => s.Key)
                .Select(s => s.Value)
                .FirstOrDefault() ?? "";
        }

        // Subtitle loading methods
        public void LoadSubtitles(string filePath, bool isPrimary)
        {
            var subtitles = ParseSrtFile(filePath);

            if (isPrimary)
                _primarySubtitles = subtitles;
            else
                _secondarySubtitles = subtitles;

            // Update subtitles immediately for current position
            UpdateSubtitles(Position);
        }

        private Dictionary<TimeSpan, string> ParseSrtFile(string filePath)
        {
            var subtitles = new Dictionary<TimeSpan, string>();

            try
            {
                using var reader = new StreamReader(filePath);
                string line;
                TimeSpan currentStart = TimeSpan.Zero;
                var textBuffer = new List<string>();

                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line))
                    {
                        if (currentStart > TimeSpan.Zero && textBuffer.Count > 0)
                        {
                            subtitles[currentStart] = string.Join(" ", textBuffer);
                            textBuffer.Clear();
                        }
                        continue;
                    }

                    if (line.Contains("-->"))
                    {
                        var parts = line.Split(new[] { " --> " }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length > 0 && TimeSpan.TryParse(parts[0].Replace(',', '.'), out currentStart))
                        {
                            // Start time initialized
                        }
                    }
                    else if (!char.IsDigit(line[0])) // Avoid index lines
                    {
                        textBuffer.Add(line.Trim());
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error parsing SRT file: {ex.Message}");
                return new Dictionary<TimeSpan, string>();
            }

            return subtitles;
        }
    }

    // MediaElementState enum
    public enum MediaElementState
    {
        None,
        Playing,
        Paused,
        Stopped,
        Failed
    }
}
