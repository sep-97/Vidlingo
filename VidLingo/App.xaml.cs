using LibVLCSharp.Shared;

namespace VidLingo
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            // Initialize LibVLC
            Core.Initialize();
            MainPage = new AppShell();
        }
    }
}
