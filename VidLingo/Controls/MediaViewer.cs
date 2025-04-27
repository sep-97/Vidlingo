namespace VidLingo.Controls
{
    public class MediaViewer : View
    {
        public event Action PauseRequested;
        public event Action PlayRequested;
        public event Action<TimeSpan> PositionChanged;
        public event Action<TimeSpan> SeekRequested;

        // Existing VideoUrl property
        public static BindableProperty VideoUrlProperty = BindableProperty.Create(
            nameof(VideoUrl),
            typeof(string),
            typeof(MediaViewer),
            "",
            defaultBindingMode: BindingMode.TwoWay);

        public string VideoUrl
        {
            get => (string)GetValue(VideoUrlProperty);
            set => SetValue(VideoUrlProperty, value);
        }
        public TimeSpan? SeekPosition { get; set; }
        // Position property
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

        // Duration property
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

        // Current state property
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

        // Source property
        public static readonly BindableProperty SourceProperty = BindableProperty.Create(
            nameof(Source),
            typeof(object),
            typeof(MediaViewer),
            null);

        public object Source
        {
            get => GetValue(SourceProperty);
            set => SetValue(SourceProperty, value);
        }

        public MediaViewer()
        {
        }

        public void Pause()
        {
            PauseRequested?.Invoke();
        }

        public void Play()
        {
            PlayRequested?.Invoke();
        }

        public async Task SeekTo(TimeSpan position)
        {
            SeekRequested?.Invoke(position);
        }

        public void Stop()
        {
            PauseRequested?.Invoke();
        }

        // Method that platform handlers can call to update the current position
        public void UpdatePosition(TimeSpan position)
        {
            Position = position;
            PositionChanged?.Invoke(position);
        }

        // Add support for subtitle handling
        internal Dictionary<TimeSpan, string> PrimarySubtitles { get; set; }
        internal Dictionary<TimeSpan, string> SecondarySubtitles { get; set; }

        public string PrimarySubtitleText { get; private set; }
        public string SecondarySubtitleText { get; private set; }

        // Method to update subtitles based on current position
        public void UpdateSubtitles(TimeSpan position)
        {
            PrimarySubtitleText = GetSubtitleText(PrimarySubtitles, position);
            SecondarySubtitleText = GetSubtitleText(SecondarySubtitles, position);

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

        // Method to load subtitles
        public void LoadSubtitles(string filePath, bool isPrimary)
        {
            var subtitles = ParseSrtFile(filePath);

            if (isPrimary)
                PrimarySubtitles = subtitles;
            else
                SecondarySubtitles = subtitles;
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
            catch
            {
                return new Dictionary<TimeSpan, string>();
            }

            return subtitles;
        }
    }

    // Define MediaElementState enum if not already defined
    public enum MediaElementState
    {
        None,
        Playing,
        Paused,
        Stopped
    }
}