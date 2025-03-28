using CommunityToolkit.Maui.Views;
using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CommunityToolkit.Maui;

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
            LoadSubtitles();
        }

        private void LoadSubtitles()
        {
            try
            {
                primarySubtitles = ParseSrtFile(primarySubtitlePath);
                secondarySubtitles = ParseSrtFile(secondarySubtitlePath);
            }
            catch (Exception ex)
            {
                DisplayAlert("خطا", $"خطا در بارگذاری زیرنویس: {ex.Message}", "باشه");
            }
    
        }

        private Dictionary<TimeSpan, string> ParseSrtFile(string filePath)
        {
            var subtitles = new Dictionary<TimeSpan, string>();

            if (!File.Exists(filePath))
                throw new FileNotFoundException("فایل زیرنویس پیدا نشد");

            var lines = File.ReadAllLines(filePath);
            TimeSpan currentTime = TimeSpan.Zero;
            string currentText = string.Empty;

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (TimeSpan.TryParse(line.Split(" --> ")[0].Replace(',', '.'), out TimeSpan time))
                {
                    currentTime = time;
                }
                else if (currentTime > TimeSpan.Zero)
                {
                    currentText += line + " ";
                }

                if (!string.IsNullOrEmpty(currentText) && currentTime > TimeSpan.Zero)
                {
                    subtitles[currentTime] = currentText.Trim();
                    currentText = string.Empty;
                }
            }

            return subtitles;
        }

        private void MediaElement_PositionChanged(object sender, EventArgs e)
        {
            if (mediaElement != null)
            {
                var position = mediaElement.Position;
                primarySubtitleLabel.Text = GetSubtitleText(primarySubtitles, position);
                secondarySubtitleLabel.Text = GetSubtitleText(secondarySubtitles, position);
            }
        }

        private string GetSubtitleText(Dictionary<TimeSpan, string> subtitles, TimeSpan position)
        {
            return subtitles.Where(s => s.Key <= position).OrderByDescending(s => s.Key).Select(s => s.Value).FirstOrDefault() ?? "";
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
        private void OnSubtitleTapped(object sender, EventArgs e)
        {
            if (sender is Microsoft.Maui.Controls.Label label)
            {
                var tappedWord = GetTappedWord(label.Text);
                DisplayAlert("Word Selected", tappedWord, "OK");
            }
        }

        private string GetTappedWord(string text)
        {
            var words = text.Split(' ');
            return words.Length > 0 ? words[0] : ""; // اینجا باید مکان دقیق کلیک شده محاسبه شود
        }
    }
}
