using CommunityToolkit.Maui.Views;
using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CommunityToolkit.Maui;
using SkiaSharp;
using Microsoft.Maui.Graphics.Skia;

namespace VidLingo
{
    public partial class MainPage : ContentPage
    {
        private string _videoUrl;
        public string VideoUrl
        {
            get => _videoUrl;
            set
            {
                _videoUrl = value;
                OnPropertyChanged();
            }
        }
        private Dictionary<TimeSpan, string> primarySubtitles;
        private Dictionary<TimeSpan, string> secondarySubtitles;
        string videoPath = @"C:\Users\Caroline\Downloads\video.mkv";
        private string primarySubtitlePath = @"C:\Users\Caroline\Downloads\Friends\first.srt";
        private string secondarySubtitlePath = @"C:\Users\Caroline\Downloads\Friends\second.srt";

        public MainPage()
        {

            InitializeComponent();
            BindingContext = this;
            mediaElement.Source = MediaSource.FromFile(videoPath);
            mediaElement.PositionChanged += MediaElement_PositionChanged;
            //LoadSubtitles();
        }

        private void LoadSubtitles()
        {
            try
            {
                // مقداردهی اولیه دیکشنری‌ها حتی اگر فایل وجود نداشته باشد
                primarySubtitles = new Dictionary<TimeSpan, string>();
                secondarySubtitles = new Dictionary<TimeSpan, string>();

                if (File.Exists(primarySubtitlePath))
                    primarySubtitles = ParseSrtFile(primarySubtitlePath);

                if (File.Exists(secondarySubtitlePath))
                    secondarySubtitles = ParseSrtFile(secondarySubtitlePath);
            }
            catch (Exception ex)
            {
                DisplayAlert("خطا", $"خطا در بارگذاری زیرنویس: {ex.Message}", "باشه");
            }
        }
        // افزودن این متدها به کلاس MainPage
        private void OnPlayPauseClicked(object sender, EventArgs e)
        {
            if (mediaElement.CurrentState == CommunityToolkit.Maui.Core.Primitives.MediaElementState.Playing)
            {
                mediaElement.Pause();
                playButton.Text = "▶";
            }
            else
            {
                mediaElement.Play();
                playButton.Text = "⏸";
            }
        }

        private void OnStopClicked(object sender, EventArgs e)
        {
            mediaElement.Stop();
            playButton.Text = "▶";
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
                            // مقداردهی زمان شروع
                        }
                    }
                    else if (!char.IsDigit(line[0])) // جلوگیری از خطوط شماره
                    {
                        textBuffer.Add(line.Trim());
                    }
                }
            }
            catch
            {
                // در صورت خطا دیکشنری خالی برگردانید
                return new Dictionary<TimeSpan, string>();
            }

            return subtitles;
        }
        private void MediaElement_PositionChanged(object sender, EventArgs e)
        {
            if (mediaElement == null || primarySubtitles == null || secondarySubtitles == null)
                return;

            var position = mediaElement.Position;
            primarySubtitleLabel.Text = GetSubtitleText(primarySubtitles, position);
            secondarySubtitleLabel.Text = GetSubtitleText(secondarySubtitles, position);
        }

        private string GetSubtitleText(Dictionary<TimeSpan, string> subtitles, TimeSpan position)
        {
            // بررسی null بودن subtitles
            if (subtitles == null || !subtitles.Any())
                return "";

            // اضافه کردن شرط اضافی برای محدوده زمانی
            return subtitles
                .Where(s => s.Key <= position && s.Key + TimeSpan.FromSeconds(5) >= position)
                .OrderByDescending(s => s.Key)
                .Select(s => s.Value)
                .FirstOrDefault() ?? "";
        }
        private async void BrowseButton_Clicked(object sender, EventArgs e)
        {
            try
            {
                var result = await FilePicker.Default.PickAsync(new PickOptions
                {
                    PickerTitle = "انتخاب فایل ویدیویی",
                    FileTypes = new FilePickerFileType(
                        new Dictionary<DevicePlatform, IEnumerable<string>>
                        {
                    { DevicePlatform.WinUI, new[] { ".mp4", ".mkv", ".webm" } },
                    { DevicePlatform.Android, new[] { "video/*" } },
                    { DevicePlatform.iOS, new[] { "public.movie" } }
                        })
                });

                if (result != null)
                {
                    mediaElement.Source = result.FullPath;
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("خطا", $"خطا در انتخاب فایل: {ex.Message}", "باشه");
            }
        }

        private void LoadFromUrl(string url)
        {
            if (Uri.IsWellFormedUriString(url, UriKind.Absolute))
            {
                mediaElement.Source = MediaSource.FromUri(url);
            }
            else
            {
                DisplayAlert("خطا", "لینک وارد شده معتبر نیست", "باشه");
            }
        }

     

       
        private void HandleUrlEntered(object sender, EventArgs e)
        {
            if (Uri.IsWellFormedUriString(VideoUrl, UriKind.Absolute))
            {
                mediaElement.Source = MediaSource.FromUri(new Uri(VideoUrl));
            }
            else
            {
                DisplayAlert("خطا", "لینک وارد شده معتبر نیست", "باشه");
            }
        }
        private void OnSubtitleTapped(object sender, TappedEventArgs e)
        {
            if (sender is Label label && e.GetPosition(label) is Point tapPosition)
            {
                var tappedWord = GetTappedWord(label.Text, tapPosition, label);
                DisplayAlert("کلمه انتخاب شده", tappedWord, "باشه");
            }
        }

        private string GetTappedWord(string text, Point tapPosition, Label label)
        {
            string[] words = Array.Empty<string>(); // تعریف اولیه خارج از بلوک try

            try
            {
                // اندازه‌گیری متن
                var formattedString = new FormattedString();
                formattedString.Spans.Add(new Span { Text = text, FontSize = label.FontSize });

                var textSize = label.Measure(
                    label.Width,
                    double.PositiveInfinity,
                    MeasureFlags.IncludeMargins
                );

                // محاسبه موقعیت نسبی
                var x = tapPosition.X - (label.Width - textSize.Request.Width) / 2;
                var y = tapPosition.Y - (label.Height - textSize.Request.Height) / 2;

                // پیدا کردن کلمه بر اساس موقعیت
                words = text.Split(' '); // مقداردهی داخل try
                var currentX = 0.0;

                using var picture = new SKPictureRecorder();
                using var canvas = picture.BeginRecording(SKRect.Create(0, 0, 1000, 1000));
                var paint = new SKPaint { TextSize = (float)label.FontSize };

                foreach (var word in words)
                {
                    var wordWidth = paint.MeasureText(word + " ");
                    if (x >= currentX && x <= currentX + wordWidth)
                    {
                        return word;
                    }
                    currentX += wordWidth;
                }
            }
            catch
            {
                // در صورت خطا اولین کلمه برگردانده شود
            }

            return words.Length > 0 ? words[0] : "";
        }
        private async void SelectPrimarySubtitle_Clicked(object sender, EventArgs e)
        {
            await PickSubtitleFile(isPrimary: true);
        }

        private async void SelectSecondarySubtitle_Clicked(object sender, EventArgs e)
        {
            await PickSubtitleFile(isPrimary: false);
        }

        private async Task PickSubtitleFile(bool isPrimary)
        {
            try
            {
                var result = await FilePicker.Default.PickAsync(new PickOptions
                {
                    PickerTitle = "انتخاب فایل زیرنویس",
                    FileTypes = new FilePickerFileType(
                        new Dictionary<DevicePlatform, IEnumerable<string>>
                        {
                    { DevicePlatform.WinUI, new[] { ".srt" } },
                    { DevicePlatform.Android, new[] { "text/plain" } },
                    { DevicePlatform.iOS, new[] { "public.plain-text" } }
                        })
                });

                if (result != null)
                {
                    if (Path.GetExtension(result.FileName).ToLower() != ".srt")
                    {
                        await DisplayAlert("خطا", "فایل باید از نوع SRT باشد", "باشه");
                        return;
                    }

                    var subtitles = ParseSrtFile(result.FullPath);

                    if (isPrimary)
                    {
                        primarySubtitles = subtitles;
                        primarySubtitlePath = result.FullPath;
                        primarySubtitlePathLabel.Text = Path.GetFileName(result.FullPath);
                    }
                    else
                    {
                        secondarySubtitles = subtitles;
                        secondarySubtitlePath = result.FullPath;
                        secondarySubtitlePathLabel.Text = Path.GetFileName(result.FullPath);
                    }

                    await DisplayAlert("موفق", "زیرنویس با موفقیت بارگذاری شد", "باشه");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("خطا", $"خطا در انتخاب فایل: {ex.Message}", "باشه");
            }
        }
    }
}
