using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace Limelight;

public sealed partial class MainWindow : Window
{
    public static IntPtr CurrentWindowHandle { get; private set; }

    public MainWindow()
    {
        InitializeComponent();
        CurrentWindowHandle = WinRT.Interop.WindowNative.GetWindowHandle(this);

        Title = "Limelight";
        AppWindow.Title = "Limelight";

        try
        {
            SystemBackdrop = new DesktopAcrylicBackdrop();
        }
        catch
        {
            try
            {
                SystemBackdrop = new MicaBackdrop();
            }
            catch { }
        }

        try
        {
            string iconPath = System.IO.Path.Combine(System.AppContext.BaseDirectory, "Assets", "AppIcon.ico");
            if (System.IO.File.Exists(iconPath))
            {
                AppWindow.SetIcon(iconPath);
            }
        }
        catch { }
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1100, 750));

        // Enable Windows 11 Fluent Titlebar extension with custom drag region
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        if (Microsoft.UI.Windowing.AppWindowTitleBar.IsCustomizationSupported())
        {
            var titleBar = AppWindow.TitleBar;
            titleBar.ButtonBackgroundColor = Windows.UI.Color.FromArgb(0, 0, 0, 0);
            titleBar.ButtonInactiveBackgroundColor = Windows.UI.Color.FromArgb(0, 0, 0, 0);
        }

        // Navigate to MainPage
        RootFrame.Navigate(typeof(MainPage));
    }
}
