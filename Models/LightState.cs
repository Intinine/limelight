using System;
using Windows.UI;

namespace Limelight.Models;

public class LightState
{
    public bool IsOn { get; set; } = true;
    public byte Brightness { get; set; } = 254; // 0 - 254
    public Color LightColor { get; set; } = Color.FromArgb(255, 255, 255, 255); // RGB
    public int ColorTemperatureKelvin { get; set; } = 2700; // 2000K - 6500K

    public static LightState FromSmartLight(SmartLight light)
    {
        // SmartLight brightness is 1-100, scale to 0-254
        byte brightness254 = (byte)Math.Clamp((int)Math.Round(light.Brightness * 254.0 / 100.0), 0, 254);
        Color color = light.CurrentMode switch
        {
            "Color" => Color.FromArgb(255, light.R, light.G, light.B),
            "Temperature" or "White" => SmartLight.KelvinToRgb(light.ColorTemperature),
            _ => Color.FromArgb(255, light.R, light.G, light.B)
        };

        return new LightState
        {
            IsOn = light.IsOn,
            Brightness = brightness254,
            LightColor = color,
            ColorTemperatureKelvin = Math.Clamp(light.ColorTemperature, 2000, 6500)
        };
    }

    public void ApplyToSmartLight(SmartLight light)
    {
        light.IsOn = IsOn;
        light.Brightness = Math.Clamp((int)Math.Round(Brightness * 100.0 / 254.0), 1, 100);
        light.R = LightColor.R;
        light.G = LightColor.G;
        light.B = LightColor.B;
        light.ColorTemperature = Math.Clamp(ColorTemperatureKelvin, 2000, 6500);
    }
}
