using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Shapes;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace Limelight;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : Application
{
    private Window? _window;
    
    /// <summary>
    /// Initializes the singleton application object.  This is the first line of authored code
    /// executed, and as such is the logical equivalent of main() or WinMain().
    /// </summary>
    public App()
    {
        InitializeComponent();

        string logPath = System.IO.Path.Combine(System.AppContext.BaseDirectory, "app_crash.log");

        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            try
            {
                System.IO.File.AppendAllText(logPath, $"[{System.DateTime.Now}] AppDomain.UnhandledException:\n{e.ExceptionObject}\n\n");
            }
            catch { }
        };

        System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (s, e) =>
        {
            try
            {
                System.IO.File.AppendAllText(logPath, $"[{System.DateTime.Now}] TaskScheduler.UnobservedTaskException:\n{e.Exception}\n\n");
            }
            catch { }
        };

        UnhandledException += (s, e) =>
        {
            try
            {
                System.IO.File.AppendAllText(logPath, $"[{System.DateTime.Now}] WinUI.UnhandledException:\n{e.Message}\n{e.Exception}\n\n");
            }
            catch { }
        };
    }

    public static MainWindow? MainWindowInstance { get; private set; }

    /// <summary>
    /// Invoked when the application is launched.
    /// </summary>
    /// <param name="args">Details about the launch request and process.</param>
    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        string logPath = System.IO.Path.Combine(System.AppContext.BaseDirectory, "app_crash.log");
        try
        {
            System.IO.File.AppendAllText(logPath, $"[{System.DateTime.Now}] Entering OnLaunched...\n");
            MainWindowInstance = new MainWindow();
            _window = MainWindowInstance;
            _window.Activate();
            System.IO.File.AppendAllText(logPath, $"[{System.DateTime.Now}] MainWindow activated successfully.\n");
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText(logPath, $"[{System.DateTime.Now}] Exception in OnLaunched:\n{ex}\n\n");
        }
    }
}
