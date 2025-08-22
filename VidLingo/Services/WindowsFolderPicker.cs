#if WINDOWS
using Windows.Storage.Pickers;
using WinRT.Interop;
using Microsoft.UI.Xaml;
using Microsoft.UI.Windowing;
using MAUIApp = Microsoft.Maui.Controls.Application;
using WinUIApp = Microsoft.UI.Xaml.Application;
#endif

namespace VidLingo.Services
{
    public class WindowsFolderPicker : IFolderPicker
    {
        public async Task<string> PickFolder()
        {
#if WINDOWS
            try
            {
                // ایجاد شیء FolderPicker
                var folderPicker = new FolderPicker();

                // دریافت هندل پنجره
                var window = Microsoft.Maui.Controls.Application.Current.Windows[0].Handler.PlatformView as MauiWinUIWindow;
                var hwnd = window?.WindowHandle ?? IntPtr.Zero;

                // مقداردهی اولیه با هندل پنجره
                InitializeWithWindow.Initialize(folderPicker, hwnd);

                // تنظیمات اولیه
                folderPicker.FileTypeFilter.Add("*");
                folderPicker.ViewMode = PickerViewMode.List;
                folderPicker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;

                // نمایش دیالوگ انتخاب پوشه
                var folder = await folderPicker.PickSingleFolderAsync();

                return folder?.Path ?? string.Empty;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"خطا در انتخاب پوشه: {ex.Message}");
                return string.Empty;
            }

#endif
            throw new NotSupportedException();
        }
    }
}