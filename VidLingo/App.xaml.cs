using System.Diagnostics;
using VidLingo.Classes;

namespace VidLingo
{
    public partial class App : Application
    {
        public App()
        {
            try
            {
                Logger.ClearLog();
                Logger.LogInfo("Application starting...");
                
                InitializeComponent();
                Logger.LogInfo("InitializeComponent completed successfully");
                
                AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
                TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
                
                Logger.LogInfo("Exception handlers registered");
            }
            catch (Exception ex)
            {
                Logger.LogError("Error in App constructor", ex);
                throw;
            }
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            try
            {
                Logger.LogInfo("CreateWindow called");
                var window = new Window(new AppShell());
                Logger.LogInfo("Window created successfully");
                return window;
            }
            catch (Exception ex)
            {
                Logger.LogError("Error in CreateWindow", ex);
                throw;
            }
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception exception = (Exception)e.ExceptionObject;
            Logger.LogError("Unhandled Exception occurred", exception);

            // Log error using debug helper
            try
            {
                if (Windows?.Count > 0 && Windows[0]?.Page != null)
                {
                    Windows[0].Page.Dispatcher.Dispatch(async () =>
                    {
                        try
                        {
                            await Windows[0].Page.DisplayAlert("Application Error",
                                $"An unhandled exception occurred: {exception.Message}\n\nCheck Desktop for VidLingo_Error_Log.txt", "OK");
                        }
                        catch (Exception displayEx)
                        {
                            Logger.LogError("Failed to display error dialog", displayEx);
                        }
                    });
                }
            }
            catch (Exception logEx)
            {
                Logger.LogError("Failed to display error dialog", logEx);
            }
        }

        private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            Exception exception = e.Exception;
            Logger.LogError("Unobserved Task Exception occurred", exception);
            e.SetObserved();
        }
    }
}
