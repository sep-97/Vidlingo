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
        private Dictionary<TimeSpan, string> primarySubtitles;
        private Dictionary<TimeSpan, string> secondarySubtitles;
        string videoPath = @"C:\Users\Caroline\Downloads\video.mkv";

        public MainPage()
        {

            InitializeComponent();
            mediaElement.Source = videoPath;
            mediaElement.PositionChanged += MediaElement_PositionChanged; // اضافه کردن این خط
            LoadSubtitles();
        }

        private void LoadSubtitles()
        {
            // اینجا باید فایل‌های زیرنویس خوانده شوند و به دیکشنری تبدیل شوند
            primarySubtitles = new Dictionary<TimeSpan, string>
            {
                { TimeSpan.FromSeconds(1), "Hello world!" },
                { TimeSpan.FromSeconds(5), "This is a test subtitle." }
            };

            secondarySubtitles = new Dictionary<TimeSpan, string>
            {
                { TimeSpan.FromSeconds(1), "سلام دنیا!" },
                { TimeSpan.FromSeconds(5), "این یک زیرنویس آزمایشی است." }
            };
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
