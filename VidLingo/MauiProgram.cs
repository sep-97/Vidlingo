using CommunityToolkit.Maui;
using VidLingo.Services;
using Microsoft.Extensions.Logging;
using VidLingo.Controls;
#if WINDOWS
using VidLingo.Handlers;
#endif

namespace VidLingo;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseMauiCommunityToolkitMediaElement()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.ConfigureMauiHandlers(handlers =>
        {
#if WINDOWS
            // اضافه کردن handler برای کنترل بهینه شده
            handlers.AddHandler(typeof(HighPerformanceVideoPlayer), typeof(HighPerformanceVideoPlayerHandler));
            // فعلاً کامنت کردیم - handlers.AddHandler(typeof(ModernVideoPlayer), typeof(ModernVideoPlayerHandler));
            // فعلاً کامنت کردیم - handlers.AddHandler(typeof(FFmpegMediaView), typeof(FFmpegMediaViewHandler));
            // فعلاً کامنت کردیم - handlers.AddHandler(typeof(MediaViewer), typeof(MediaViewerHandler));
#endif
        });
  
        builder.Services.AddSingleton<IFolderPicker>(_ =>
        {
            #if WINDOWS
                return new WindowsFolderPicker();
            #else
                throw new PlatformNotSupportedException();
            #endif
        });
        
        return builder.Build();
    }
}
