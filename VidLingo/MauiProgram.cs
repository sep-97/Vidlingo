using CommunityToolkit.Maui;
using VidLingo.Services;
using Microsoft.Extensions.Logging;
using VidLingo.Controls;
using FFMpegCore;
#if WINDOWS
using VidLingo.Handlers;
#endif

namespace VidLingo;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        // تنظیم مسیر FFmpeg - چندین مسیر ممکن را بررسی می‌کنیم
        var possiblePaths = new[]
        {
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "FFmpeg"),
            Path.Combine(Directory.GetCurrentDirectory(), "FFmpeg"),
            Path.Combine(Environment.CurrentDirectory, "FFmpeg"),
            @"d:\VidLingo\VidLingo\FFmpeg"
        };

        string? ffmpegPath = null;
        foreach (var path in possiblePaths)
        {
            if (Directory.Exists(path) && File.Exists(Path.Combine(path, "ffmpeg.exe")))
            {
                ffmpegPath = path;
                break;
            }
        }

        if (ffmpegPath != null)
        {
            GlobalFFOptions.Configure(new FFOptions { BinaryFolder = ffmpegPath });
            System.Diagnostics.Debug.WriteLine($"FFmpeg path set to: {ffmpegPath}");
        }
        else
        {
            System.Diagnostics.Debug.WriteLine("Warning: FFmpeg not found in expected locations");
        }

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
