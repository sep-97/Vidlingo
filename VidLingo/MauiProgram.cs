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
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        // Register custom handlers
        builder.ConfigureMauiHandlers(handlers =>
        {
#if WINDOWS
            handlers.AddHandler(typeof(FFmpegMediaView), typeof(FFmpegMediaViewHandler));
            handlers.AddHandler(typeof(MediaViewer), typeof(MediaViewerHandler));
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
