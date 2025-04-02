using CommunityToolkit.Maui;
using VidLingo.Services;

namespace VidLingo
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .UseMauiCommunityToolkitMediaElement(); // Add this line to initialize MediaElement
            builder.Services.AddSingleton<IFolderPicker>(_ =>
            {
                #if ANDROID
                                throw new PlatformNotSupportedException();
                #elif WINDOWS
                                return new WindowsFolderPicker();
                #else
                                throw new PlatformNotSupportedException();
                #endif
            });
            return builder.Build();
        }
    }
}
