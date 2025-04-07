using LibVLCSharp.Shared;
using System.Diagnostics;

namespace VidLingo
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
            // Initialize LibVLC
            Core.Initialize();
            MainPage = new AppShell();

        }
        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception exception = (Exception)e.ExceptionObject;
            Debug.WriteLine($"Unhandled Exception: {exception.Message}");
        }

        private void OnUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            Exception exception = e.Exception;
            Debug.WriteLine($"Unobserved Task Exception: {exception.Message}");
            e.SetObserved();
        }
    }
}
