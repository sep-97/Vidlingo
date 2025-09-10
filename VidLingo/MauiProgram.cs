using CommunityToolkit.Maui;
using VidLingo.Services;
using Microsoft.Extensions.Logging;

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
            // No custom handlers needed for MediaElement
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
