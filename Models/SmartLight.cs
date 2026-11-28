using System;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Windows.UI;
using Microsoft.UI.Xaml.Media;

namespace Limelight.Models;

public enum LightProtocol
{
    WiZ,
    Yeelight,
    LIFX,
    WLED,
    PhilipsHue
}

public partial class SmartLight : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProtocolDisplayName))]
    [NotifyPropertyChangedFor(nameof(ProtocolBadgeColor))]
    private LightProtocol _protocol = LightProtocol.WiZ;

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
    private string _moduleName = "Smart Light";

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
    [NotifyPropertyChangedFor(nameof(IconForegroundBrush))]
    private bool _isOn = false;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusSummary))]
    [NotifyPropertyChangedFor(nameof(BrightnessDisplayText))]
    private int _brightness = 100; // 1 to 100

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusSummary))]
    [NotifyPropertyChangedFor(nameof(PreviewBrushColor))]
    [NotifyPropertyChangedFor(nameof(ColorTemperatureDisplayText))]
    [NotifyPropertyChangedFor(nameof(ActiveColor))]
    [NotifyPropertyChangedFor(nameof(IconForegroundBrush))]
    private int _colorTemperature = 2700; // 2000 to 6500 Kelvin

    public string BrightnessDisplayText => $"{Brightness}%";
    public string ColorTemperatureDisplayText => $"{ColorTemperature} K";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HexColor))]
    [NotifyPropertyChangedFor(nameof(UiColor))]
    [NotifyPropertyChangedFor(nameof(PreviewBrushColor))]
    [NotifyPropertyChangedFor(nameof(ActiveColor))]
    [NotifyPropertyChangedFor(nameof(IconForegroundBrush))]
    private byte _r = 255;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HexColor))]
    [NotifyPropertyChangedFor(nameof(UiColor))]
    [NotifyPropertyChangedFor(nameof(PreviewBrushColor))]
    [NotifyPropertyChangedFor(nameof(ActiveColor))]
    [NotifyPropertyChangedFor(nameof(IconForegroundBrush))]
    private byte _g = 255;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HexColor))]
    [NotifyPropertyChangedFor(nameof(UiColor))]
    [NotifyPropertyChangedFor(nameof(PreviewBrushColor))]
    [NotifyPropertyChangedFor(nameof(ActiveColor))]
    [NotifyPropertyChangedFor(nameof(IconForegroundBrush))]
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
    [NotifyPropertyChangedFor(nameof(ActiveColor))]
    [NotifyPropertyChangedFor(nameof(IconForegroundBrush))]
    private string _currentMode = "White"; // "Color", "Temperature", "Scene", "White"

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IconDisplayName))]
    [NotifyPropertyChangedFor(nameof(IconDescription))]
    [NotifyPropertyChangedFor(nameof(IconTooltip))]
    [NotifyPropertyChangedFor(nameof(IconForegroundBrush))]
    private string _iconType = LightIcons.DefaultIconId;

    public string IconDisplayName => LightIcons.GetName(IconType);
    public string IconDescription => LightIcons.GetDescription(IconType);
    public string IconTooltip => $"Change icon: {IconDisplayName}";

    public Brush IconForegroundBrush
    {
        get
        {
            if (!IsOn)
            {
                return new SolidColorBrush(Color.FromArgb(200, 205, 205, 215));
            }

            Color c = ActiveColor;
            double luminance = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
            if (luminance > 0.65)
            {
                return new SolidColorBrush(Color.FromArgb(255, 24, 24, 28));
            }
            return new SolidColorBrush(Color.FromArgb(255, 255, 255, 255));
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCustomModel))]
    [NotifyPropertyChangedFor(nameof(ModelDisplayName))]
    private string _modelPath = string.Empty;

    [ObservableProperty]
    private string _bulbMeshName = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TilePresetText))]
    [NotifyPropertyChangedFor(nameof(TilePresetToggleIcon))]
    [NotifyPropertyChangedFor(nameof(TilePresetTooltip))]
    private bool _isSquareTile = false;

    public string TilePresetText => IsSquareTile ? "Square Preset" : "Standard Preset";
    public string TilePresetToggleIcon => IsSquareTile ? "\uE73F" : "\uE740";
    public string TilePresetTooltip => IsSquareTile ? "Switch to standard rectangular tile" : "Enlarge to square tile";

    public bool HasCustomModel => !string.IsNullOrWhiteSpace(ModelPath);
    public string ModelDisplayName => HasCustomModel ? System.IO.Path.GetFileNameWithoutExtension(ModelPath) : "Default Studio Lamp";

    public string ProtocolDisplayName => Protocol switch
    {
        LightProtocol.WiZ => "WiZ",
        LightProtocol.Yeelight => "Yeelight",
        LightProtocol.LIFX => "LIFX",
        LightProtocol.WLED => "WLED",
        LightProtocol.PhilipsHue => "Hue",
        _ => "Smart Light"
    };

    public Color ProtocolBadgeColor => Protocol switch
    {
        LightProtocol.WiZ => Color.FromArgb(255, 124, 77, 255),       // Deep Purple / Violet
        LightProtocol.Yeelight => Color.FromArgb(255, 255, 82, 82),    // Coral Red
        LightProtocol.LIFX => Color.FromArgb(255, 0, 188, 212),       // Cyan / Teal
        LightProtocol.WLED => Color.FromArgb(255, 255, 152, 0),       // Orange / Amber
        LightProtocol.PhilipsHue => Color.FromArgb(255, 33, 150, 243),// Blue
        _ => Color.FromArgb(255, 120, 120, 120)
    };

    public string DisplayName
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(CustomName))
                return CustomName;
            if (!string.IsNullOrWhiteSpace(ModuleName) && ModuleName != "Smart Light" && ModuleName != "WiZ Smart Light")
                return $"{ModuleName} ({IpAddress})";
            return $"{ProtocolDisplayName} Light ({IpAddress})";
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

    public Color ActiveColor
    {
        get
        {
            if (CurrentMode == "Temperature" || CurrentMode == "White")
            {
                return KelvinToRgb(ColorTemperature);
            }
            return Color.FromArgb(255, R, G, B);
        }
    }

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
