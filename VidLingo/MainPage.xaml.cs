using CommunityToolkit.Maui.Views;
using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CommunityToolkit.Maui;
using SkiaSharp;
using Microsoft.Maui.Graphics.Skia;
using VidLingo.Classes;
using Microsoft.Maui.Layouts;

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
            mediaElement.Pause();
            if (sender is Label label && !string.IsNullOrEmpty(label.Text))
            {
                ShowWordSelectionPopup(label.Text);
            }
            mediaElement.Pause();
        }
        private async Task SaveWordToFile(string word)
        {
            try
            {
                // Define the file path - adjust as needed for your application
                string fileName = "clicked_words.txt";
                string filePath = FileHelper.GetFilePath(fileName);


                // Append to file (create if it doesn't exist)
                using (StreamWriter writer = new StreamWriter(filePath, true))
                {
                    // Add timestamp if desired
                    string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    await writer.WriteLineAsync($"[{timestamp}] {word}");
                }

                // Log the file path for debugging
                System.Diagnostics.Debug.WriteLine($"Word saved to: {filePath}");
            }
            catch (Exception ex)
            {
                await DisplayAlert("خطا", $"خطا در ذخیره کلمه: {ex.Message}", "باشه");
            }
        }
        private async void ShowWordSelectionPopup(string subtitleText)
        {
            try
            {
                // Split the subtitle text into words
                var words = subtitleText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0)
                    return;

                // Create a popup dialog with the CommunityToolkit.Maui.Views
                var popup = new Popup
                {
                    Size = new Size(320, 400),
                    Color = Colors.Transparent
                };

                // Create a frame for the popup content
                var frame = new Frame
                {
                    BackgroundColor = Colors.DarkGray,
                    CornerRadius = 10,
                    Padding = new Thickness(15),
                    HasShadow = true
                };

                // Content layout
                var layout = new VerticalStackLayout
                {
                    Spacing = 10
                };

                // Title
                layout.Add(new Label
                {
                    Text = "انتخاب کلمه برای ترجمه",
                    FontSize = 18,
                    TextColor = Colors.White,
                    HorizontalOptions = LayoutOptions.Center,
                    Margin = new Thickness(0, 0, 0, 10)
                });

                // Words container
                var wordsContainer = new FlexLayout
                {
                    Wrap = FlexWrap.Wrap,
                    JustifyContent = FlexJustify.SpaceAround
                };

                foreach (var word in words)
                {
                    var button = new Button
                    {
                        Text = word,
                        WidthRequest = 80,
                        Margin = new Thickness(5),
                        FontSize = 14
                    };

                    button.Clicked += (s, e) =>
                    {
                        var translation = Translator.TranslateText(word);
                        DisplayAlert("ترجمه", $"{word} ➔ {translation}", "تایید"); 
                        SaveWordToFile($"{word} ➔ {translation}");
                        popup.Close();
                    };

                    wordsContainer.Add(button);
                }

                // Add scrolling if needed
                var scrollView = new ScrollView
                {
                    Content = wordsContainer,
                    HeightRequest = 300
                };

                layout.Add(scrollView);

                // Close button
                var closeButton = new Button
                {
                    Text = "بستن",
                    TextColor = Colors.White,
                    BackgroundColor = Colors.DarkRed,
                    Margin = new Thickness(0, 10, 0, 0)
                };

                closeButton.Clicked += (s, e) => popup.Close();
                layout.Add(closeButton);

                // Set the content
                frame.Content = layout;
                popup.Content = frame;

                // Show the popup
                await this.ShowPopupAsync(popup);
            }
            catch (Exception ex)
            {
                await DisplayAlert("خطا", $"خطا در نمایش پنجره انتخاب کلمه: {ex.Message}", "باشه");
            }
        }
        private string GetTappedWord(string text, Point tapPosition, Label label)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            try
            {
                // Split the text into words
                string[] words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0)
                    return "";

                // Get the relative position within the label
                double relativeX = tapPosition.X;
                double labelWidth = label.Width;

                // Simple approximation based on relative position and text alignment
                double normalizedPosition;

                if (label.HorizontalTextAlignment == TextAlignment.End)
                {
                    // For RTL text, normalize position from right to left
                    normalizedPosition = 1.0 - (relativeX / labelWidth);
                }
                else if (label.HorizontalTextAlignment == TextAlignment.Center)
                {
                    // For centered text, offset from center
                    normalizedPosition = (relativeX - (labelWidth / 2)) / labelWidth + 0.5;
                }
                else
                {
                    // Default LTR alignment
                    normalizedPosition = relativeX / labelWidth;
                }

                // Clamp to valid range
                normalizedPosition = Math.Max(0, Math.Min(1, normalizedPosition));

                // Estimate word index based on normalized position
                int estimatedIndex = (int)(normalizedPosition * words.Length);

                // Ensure the index is within bounds
                estimatedIndex = Math.Max(0, Math.Min(words.Length - 1, estimatedIndex));

                // Translate the estimated word
                var translation = Translator.TranslateText(words[estimatedIndex]); 
                return $"{words[estimatedIndex]} ➔ {translation}";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetTappedWord: {ex.Message}");

                // Fallback - return first word translation
                if (text.Length > 0)
                {
                    var firstWord = text.Split(' ').FirstOrDefault() ?? text;
                    var translation = Translator.TranslateText(firstWord);
                    return $"{firstWord} ➔ {translation}";
                }

                return "No text selected";
            }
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
