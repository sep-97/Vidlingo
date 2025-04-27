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

            // Don't initialize LibVLC here, it's done in MauiProgram.cs
            MainPage = new AppShell();
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception exception = (Exception)e.ExceptionObject;
            Debug.WriteLine($"Unhandled Exception: {exception.Message}");
            Debug.WriteLine($"Stack Trace: {exception.StackTrace}");

            // You could add UI-based error reporting here
            if (MainPage != null)
            {
                MainPage.Dispatcher.Dispatch(async () =>
                {
                    await MainPage.DisplayAlert("Application Error",
                        $"An unhandled exception occurred: {exception.Message}", "OK");
                });
            }
        }

        private void OnUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            Exception exception = e.Exception;
            Debug.WriteLine($"Unobserved Task Exception: {exception.Message}");
            Debug.WriteLine($"Stack Trace: {exception.StackTrace}");
            e.SetObserved();
        }
    }
}
