using CommunityToolkit.Maui;
using LibVLCSharp.MAUI;
using VidLingo.Controls;
using VidLingo.Services;
#if WINDOWS
using VidLingo.Handlers; // ⚡ اینم اضافه کن چون MediaViewerHandler اونجاست
#endif
namespace VidLingo
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
                .UseLibVLCSharp()
                .UseMauiCommunityToolkit()
                .UseMauiCommunityToolkitMediaElement()
                .ConfigureMauiHandlers(handlers =>
                {
#if WINDOWS
                    handlers.AddHandler<MediaViewer, VidLingo.Handlers.MediaViewerHandler>();
#endif
                });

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
