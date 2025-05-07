using CommunityToolkit.Maui;
using VidLingo.Services;
using Microsoft.Extensions.Logging;
using VidLingo.Controls;



namespace VidLingo;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit();
  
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
