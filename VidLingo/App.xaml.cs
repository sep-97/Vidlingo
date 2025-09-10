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
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception exception = (Exception)e.ExceptionObject;
            Debug.WriteLine($"Unhandled Exception: {exception.Message}");
            Debug.WriteLine($"Stack Trace: {exception.StackTrace}");

            // Log error using debug helper
            try
            {
                if (Windows?.Count > 0 && Windows[0]?.Page != null)
                {
                    Windows[0].Page.Dispatcher.Dispatch(async () =>
                    {
                        await Windows[0].Page.DisplayAlert("Application Error",
                            $"An unhandled exception occurred: {exception.Message}", "OK");
                    });
                }
            }
            catch
            {
                // If UI display fails, just log it
                Debug.WriteLine("Failed to display error dialog");
            }
        }

        private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            Exception exception = e.Exception;
            Debug.WriteLine($"Unobserved Task Exception: {exception.Message}");
            Debug.WriteLine($"Stack Trace: {exception.StackTrace}");
            e.SetObserved();
        }
    }
}
