#if WINDOWS
using Windows.Storage.Pickers;
using WinRT.Interop;
using Microsoft.UI.Xaml;
using Microsoft.UI.Windowing;
using VidLingo.Classes;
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
                Logger.LogInfo("WindowsFolderPicker.PickFolder started");
                
                // ایجاد شیء FolderPicker
                var folderPicker = new FolderPicker();
                Logger.LogInfo("FolderPicker created");

                // دریافت هندل پنجره
                var app = Microsoft.Maui.Controls.Application.Current;
                if (app?.Windows == null || app.Windows.Count == 0)
                {
                    Logger.LogError("No windows available in Application.Current.Windows");
                    return string.Empty;
                }

                var window = app.Windows[0]?.Handler?.PlatformView as MauiWinUIWindow;
                if (window == null)
                {
                    Logger.LogError("Could not get MauiWinUIWindow from handler");
                    return string.Empty;
                }

                var hwnd = window.WindowHandle;
                if (hwnd == IntPtr.Zero)
                {
                    Logger.LogError("Could not get valid window handle");
                    return string.Empty;
                }

                Logger.LogInfo("Window handle obtained successfully");

                // مقداردهی اولیه با هندل پنجره
                InitializeWithWindow.Initialize(folderPicker, hwnd);

                // تنظیمات اولیه
                folderPicker.FileTypeFilter.Add("*");
                folderPicker.ViewMode = PickerViewMode.List;
                folderPicker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
                Logger.LogInfo("FolderPicker configured");

                // نمایش دیالوگ انتخاب پوشه
                var folder = await folderPicker.PickSingleFolderAsync();
                Logger.LogInfo($"Folder selection result: {folder?.Path ?? "null"}");

                return folder?.Path ?? string.Empty;
            }
            catch (Exception ex)
            {
                Logger.LogError("Error in WindowsFolderPicker.PickFolder", ex);
                return string.Empty;
            }

#endif
            Logger.LogError("WindowsFolderPicker called on unsupported platform");
            throw new NotSupportedException();
        }
    }
}