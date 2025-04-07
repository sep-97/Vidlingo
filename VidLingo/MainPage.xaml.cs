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
using VidLingo.Extensions;
using VidLingo.Services;
#if WINDOWS
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Input;
using WinRT.Interop;  
#endif 

namespace VidLingo
{
    public partial class MainPage : ContentPage
    {
        private bool _isFullScreen = false;
        private bool _isPlaying = false;
        private string _savePathFile = string.Empty;
        private string _videoUrl;
        private readonly IFolderPicker _folderPicker;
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

        public MainPage()
        {

            InitializeComponent();
            BindingContext = this;
            mediaElement.PositionChanged += MediaElement_PositionChanged;
            //SetupMediaElementEvents();
            _folderPicker = new WindowsFolderPicker();

        }
        private void ToggleFullScreen_Clicked(object sender, EventArgs e)
        {
            _isFullScreen = !_isFullScreen;

        #if WINDOWS
        var window = App.Current.Windows.FirstOrDefault();
        if (window?.Handler?.PlatformView is Microsoft.UI.Xaml.Window winUIWindow)
        {
            winUIWindow.DispatcherQueue.TryEnqueue(() =>
            {
                var windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(winUIWindow);
                var appWindow = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(
                    Microsoft.UI.Win32Interop.GetWindowIdFromWindow(windowHandle)
                );

                appWindow.SetPresenter(_isFullScreen
                    ? Microsoft.UI.Windowing.AppWindowPresenterKind.FullScreen
                    : Microsoft.UI.Windowing.AppWindowPresenterKind.Overlapped);
            });

            // بررسی اگر قبلاً تنظیم نشده باشد
            if (!_isFullScreen)
            {  
                        var rootFrame = winUIWindow.Content as FrameworkElement;
                        rootFrame.KeyDown += (s, args) =>
                        {
                            if (args.Key == Windows.System.VirtualKey.Escape)
                            {
                                ToggleFullScreen_Clicked(this, EventArgs.Empty);
                            }
                        };
            }
        } 
        #endif


            // تغییر اندازه مدیا پلیر و نمایش زیرنویس در تمام صفحه
            if (_isFullScreen)
            {
                mediaElement.WidthRequest = DeviceDisplay.MainDisplayInfo.Width;
                mediaElement.HeightRequest = DeviceDisplay.MainDisplayInfo.Height;
                controlBars.IsVisible = false;
            }
            else
            {
                mediaElement.WidthRequest = -1;
                mediaElement.HeightRequest = -1;
                controlBars.IsVisible = true;
            }
        }

        private void PlayPause_Clicked(object sender, EventArgs e)
        {
            if (_isPlaying)
            {
                mediaElement.Pause();
                ((Button)sender).Text = "▶";
            }
            else
            {
                mediaElement.Play();
                ((Button)sender).Text = "⏸";
            }
            _isPlaying = !_isPlaying;
        }
        private void Play_Clicked(object sender, EventArgs e) => mediaElement.Play();
        private void Pause_Clicked(object sender, EventArgs e) => mediaElement.Pause();
        private void Stop_Clicked(object sender, EventArgs e) => mediaElement.Stop();

        //private void SeekForward_Clicked(object sender, EventArgs e)
        //{
        //    if (mediaElement.Duration.HasValue)
        //    {
        //        var newPosition = mediaElement.Position + TimeSpan.FromSeconds(10);
        //        mediaElement.Position = newPosition > mediaElement.Duration ? mediaElement.Duration : newPosition;
        //    }
        //}

        private void OnPlayPauseClicked(object sender, EventArgs e)
        {
            if (mediaElement.CurrentState == CommunityToolkit.Maui.Core.Primitives.MediaElementState.Playing)
            {
                mediaElement.Pause();
                //playButton.Text = "▶";
            }
            else
            {
                mediaElement.Play();
                //playButton.Text = "⏸";
            }
        }


        private void OnStopClicked(object sender, EventArgs e)
        {
            mediaElement.Stop();
            // playButton.Text = "▶";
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
        private void MediaElement_PositionChanged(TimeSpan position)
        {
            // Update any UI elements based on position
            Device.BeginInvokeOnMainThread(() =>
            {
                currentTimeLabel.Text = position.ToString(@"mm\:ss");
                if (mediaElement.Duration > TimeSpan.Zero)
                {
                    progressSlider.Value = position.TotalSeconds / mediaElement.Duration.TotalSeconds;
                }
            });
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
        private void OnSubtitleTapped(object sender, Microsoft.Maui.Controls.TappedEventArgs e)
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
                var videoPath = (mediaElement.Source as FileMediaSource)?.Path;
                var defaultFileName = GenerateFileName(videoPath);

                // Define the file path - adjust as needed for your application
                string fileName = defaultFileName??"clicked_words.txt";
                string filePath = string.IsNullOrEmpty(_savePathFile) ?  FileHelper.GetFilePath(fileName) : Path.Combine(_savePathFile , fileName);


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
                    Color = Microsoft.Maui.Graphics.Colors.Transparent
                };

                // Create a frame for the popup content
                var frame = new Frame
                {
                    BackgroundColor = Microsoft.Maui.Graphics.Colors.DarkGray,
                    CornerRadius = 10,
                    Padding = new Microsoft.Maui.Thickness(15),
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
                    TextColor = Microsoft.Maui.Graphics.Colors.White,
                    HorizontalOptions = LayoutOptions.Center,
                    Margin = new Microsoft.Maui.Thickness(0, 0, 0, 10)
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
                        Margin = new Microsoft.Maui.Thickness(5),
                        FontSize = 14
                    };

                    button.Clicked += (s, e) =>
                    {
                        var translation = Translator.TranslateText(word.RemoveSpecialCharacters());
                        DisplayAlert("ترجمه", $"{word.RemoveSpecialCharacters()} ➔ {translation}", "تایید");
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
                    TextColor = Microsoft.Maui.Graphics.Colors.White,
                    BackgroundColor = Microsoft.Maui.Graphics.Colors.DarkRed,
                    Margin = new Microsoft.Maui.Thickness(0, 10, 0, 0)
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
        // متد برای به روزرسانی خودکار موقعیت
        private void SetupMediaElementEvents()
        {
            // حذف ثبت قبلی برای جلوگیری از تکرار
            mediaElement.PositionChanged -= MediaElement_PositionChanged;
            mediaElement.PositionChanged += (sender, e) =>
            {
                Device.BeginInvokeOnMainThread(() =>
                {
                    currentTimeLabel.Text = mediaElement.Position.ToString(@"mm\:ss");
                    if (mediaElement.Duration > TimeSpan.Zero)
                    {
                        progressSlider.Value = mediaElement.Position.TotalSeconds / mediaElement.Duration.TotalSeconds;
                    }
                });
            };

            mediaElement.MediaOpened += (sender, e) =>
            {
                Device.BeginInvokeOnMainThread(() =>
                {
                    if (mediaElement.Duration > TimeSpan.Zero)
                    {
                        durationLabel.Text = mediaElement.Duration.ToString(@"mm\:ss");
                        progressSlider.Maximum = mediaElement.Duration.TotalSeconds;
                    }
                });
            };
        }

        // متد تغییر موقعیت با Slider
        private async void OnProgressSliderValueChanged(object sender, ValueChangedEventArgs e)
        {
            if (mediaElement.Duration> TimeSpan.Zero)
            {
                var newPosition = TimeSpan.FromSeconds(e.NewValue * mediaElement.Duration.TotalSeconds);
                await mediaElement.SeekTo(newPosition);
            }
        }

        private async void SeekForward_Clicked(object sender, EventArgs e)
        {
            if (mediaElement.Duration > TimeSpan.Zero)
            {
                var newPosition = mediaElement.Position + TimeSpan.FromSeconds(10);
                await mediaElement.SeekTo(newPosition > mediaElement.Duration ? mediaElement.Duration : newPosition);
            }
        }

        private async void SeekBackward_Clicked(object sender, EventArgs e)
        {
            var newPosition = mediaElement.Position - TimeSpan.FromSeconds(10);
            await mediaElement.SeekTo(newPosition < TimeSpan.Zero ? TimeSpan.Zero : newPosition);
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

                if (label.HorizontalTextAlignment == Microsoft.Maui.TextAlignment.End)
                {
                    // For RTL text, normalize position from right to left
                    normalizedPosition = 1.0 - (relativeX / labelWidth);
                }
                else if (label.HorizontalTextAlignment == Microsoft.Maui.TextAlignment.Center)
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
        private async void SelectSaveFile_Clicked(object sender, EventArgs e)
        {
            try
            {
                _savePathFile =  await _folderPicker.PickFolder();

                if (!string.IsNullOrEmpty(_savePathFile))
                {
                    await DisplayAlert("موفق", $"پوشه انتخاب شده: {_savePathFile}", "باشه");
                    // ذخیره مسیر یا انجام عملیات دیگر
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("خطا", $"خطا در انتخاب پوشه: {ex.Message}", "باشه");
            }
        }
        private async void SelectPrimarySubtitle_Clicked(object sender, EventArgs e)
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

                    mediaElement.LoadSubtitles(result.FullPath, true);
                    await DisplayAlert("موفق", "زیرنویس با موفقیت بارگذاری شد", "باشه");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("خطا", $"خطا در انتخاب فایل: {ex.Message}", "باشه");
            }
        }

        private async void SelectSecondarySubtitle_Clicked(object sender, EventArgs e)
        {
            await PickSubtitleFile(isPrimary: false);
        }
        private string GenerateFileName(string videoPath, string defaultName = "words")
        {
            if (string.IsNullOrEmpty(videoPath))
                return $"{defaultName}_{DateTime.Now:yyyyMMdd_HHmmss}.txt";

            var fileName = Path.GetFileNameWithoutExtension(videoPath);
            var cleanFileName = Regex.Replace(fileName, @"[^\w\-]", "");
            return $"{cleanFileName}_words.txt";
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
                        //primarySubtitlePathLabel.Text = Path.GetFileName(result.FullPath);
                    }
                    else
                    {
                        secondarySubtitles = subtitles;
                        // secondarySubtitlePathLabel.Text = Path.GetFileName(result.FullPath);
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
