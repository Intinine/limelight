using System;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Windows.UI;

namespace Limelight.Models;

public partial class WizLight : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    [NotifyPropertyChangedFor(nameof(StatusSummary))]
    private string _ipAddress = string.Empty;

    [ObservableProperty]
    private string _macAddress = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    private string _customName = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    private string _moduleName = "WiZ Smart Light";

    [ObservableProperty]
    private string _firmwareVersion = string.Empty;

    [ObservableProperty]
    private int _rssi = 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusSummary))]
    private bool _isOnline = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusSummary))]
    [NotifyPropertyChangedFor(nameof(PreviewBrushColor))]
    private bool _isOn = false;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusSummary))]
    private int _brightness = 100; // 10 to 100

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusSummary))]
    [NotifyPropertyChangedFor(nameof(PreviewBrushColor))]
    private int _colorTemperature = 2700; // 2200 to 6500 Kelvin

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HexColor))]
    [NotifyPropertyChangedFor(nameof(UiColor))]
    [NotifyPropertyChangedFor(nameof(PreviewBrushColor))]
    private byte _r = 255;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HexColor))]
    [NotifyPropertyChangedFor(nameof(UiColor))]
    [NotifyPropertyChangedFor(nameof(PreviewBrushColor))]
    private byte _g = 255;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HexColor))]
    [NotifyPropertyChangedFor(nameof(UiColor))]
    [NotifyPropertyChangedFor(nameof(PreviewBrushColor))]
    private byte _b = 255;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SceneName))]
    [NotifyPropertyChangedFor(nameof(StatusSummary))]
    private int _currentSceneId = 0;

    [ObservableProperty]
    private int _speed = 100; // 10 to 200

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusSummary))]
    [NotifyPropertyChangedFor(nameof(PreviewBrushColor))]
    private string _currentMode = "White"; // "Color", "Temperature", "Scene", "White"

    public string DisplayName
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(CustomName))
                return CustomName;
            if (!string.IsNullOrWhiteSpace(ModuleName) && ModuleName != "WiZ Smart Light")
                return $"{ModuleName} ({IpAddress})";
            return $"WiZ Light ({IpAddress})";
        }
    }

    public string SceneName
    {
        get
        {
            if (CurrentSceneId <= 0) return "Custom";
            var sc = WizScene.AllScenes.FirstOrDefault(s => s.Id == CurrentSceneId);
            return sc != null ? sc.Name : $"Scene {CurrentSceneId}";
        }
    }

    public string HexColor => $"#{R:X2}{G:X2}{B:X2}";

    public Color UiColor => Color.FromArgb(255, R, G, B);

    public Color PreviewBrushColor
    {
        get
        {
            if (!IsOn)
            {
                return Color.FromArgb(255, 60, 60, 65); // Dim grey when off
            }

            if (CurrentMode == "Color")
            {
                return Color.FromArgb(255, R, G, B);
            }
            else if (CurrentMode == "Temperature" || CurrentMode == "White")
            {
                return KelvinToRgb(ColorTemperature);
            }
            else if (CurrentMode == "Scene" && CurrentSceneId > 0)
            {
                var sc = WizScene.AllScenes.FirstOrDefault(s => s.Id == CurrentSceneId);
                if (sc != null && sc.ColorHex.StartsWith("#") && sc.ColorHex.Length == 7)
                {
                    byte cr = Convert.ToByte(sc.ColorHex.Substring(1, 2), 16);
                    byte cg = Convert.ToByte(sc.ColorHex.Substring(3, 2), 16);
                    byte cb = Convert.ToByte(sc.ColorHex.Substring(5, 2), 16);
                    return Color.FromArgb(255, cr, cg, cb);
                }
            }

            return Color.FromArgb(255, R, G, B);
        }
    }

    public string StatusSummary
    {
        get
        {
            if (!IsOnline)
                return $"Offline • {IpAddress}";

            if (!IsOn)
                return $"Off • {IpAddress}";

            string modeDetail = CurrentMode switch
            {
                "Color" => $"RGB ({HexColor})",
                "Temperature" => $"{ColorTemperature}K",
                "Scene" => SceneName,
                _ => $"{ColorTemperature}K"
            };

            return $"On • {Brightness}% • {modeDetail}";
        }
    }

    /// <summary>
    /// Approximate conversion from Kelvin (2000K-6500K) to RGB color
    /// </summary>
    public static Color KelvinToRgb(int kelvin)
    {
        double temp = kelvin / 100.0;
        double red, green, blue;

        // Red
        if (temp <= 66)
            red = 255;
        else
        {
            red = temp - 60;
            red = 329.698727446 * Math.Pow(red, -0.1332047592);
            red = Math.Clamp(red, 0, 255);
        }

        // Green
        if (temp <= 66)
        {
            green = temp;
            green = 99.4708025861 * Math.Log(green) - 161.1195681661;
            green = Math.Clamp(green, 0, 255);
        }
        else
        {
            green = temp - 60;
            green = 288.1221695283 * Math.Pow(green, -0.0755148492);
            green = Math.Clamp(green, 0, 255);
        }

        // Blue
        if (temp >= 66)
            blue = 255;
        else if (temp <= 19)
            blue = 0;
        else
        {
            blue = temp - 10;
            blue = 138.5177312231 * Math.Log(blue) - 305.0447927307;
            blue = Math.Clamp(blue, 0, 255);
        }

        return Color.FromArgb(255, (byte)red, (byte)green, (byte)blue);
    }
}
