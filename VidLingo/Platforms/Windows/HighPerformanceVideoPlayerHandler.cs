using Microsoft.Maui.Handlers;
using VidLingo.Controls;
using VidLingo.Classes;

namespace VidLingo.Handlers
{
    /// <summary>
    /// Handler برای HighPerformanceVideoPlayer در Windows
    /// </summary>
    public class HighPerformanceVideoPlayerHandler : ContentViewHandler
    {
        public HighPerformanceVideoPlayerHandler() : base(Mapper)
        {
        }

        public static new PropertyMapper<HighPerformanceVideoPlayer, HighPerformanceVideoPlayerHandler> Mapper = 
            new PropertyMapper<HighPerformanceVideoPlayer, HighPerformanceVideoPlayerHandler>(ContentViewHandler.Mapper);
    }
}
