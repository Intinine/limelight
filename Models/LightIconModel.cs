using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Media;

namespace Limelight.Models;

public partial class LightIconItem : ObservableObject
{
    public string Id { get; set; } = "Bulb";
    public string Name { get; set; } = "Bulb";
    public string Description { get; set; } = "Standard light bulb";
    public string Category { get; set; } = "Lamps & Bulbs";
    public string SvgPath { get; set; } = string.Empty;

    public Geometry CreateGeometry() => LightIcons.CreateGeometry(Id);

    [ObservableProperty]
    private bool _isSelected = false;
}

public static class LightIcons
{
    public const string DefaultIconId = "Bulb";

    private static readonly List<LightIconItem> _allIcons = new();
    private static readonly Dictionary<string, string> _svgPathMap = new(StringComparer.OrdinalIgnoreCase);

    static LightIcons()
    {
        RegisterIcon("Bulb", "Bulb", "Standard light bulb", "General",
            "M12 2C8.13 2 5 5.13 5 9c0 2.38 1.19 4.47 3 5.74V17c0 .55.45 1 1 1h6c.55 0 1-.45 1-1v-2.26c1.81-1.27 3-3.36 3-5.74 0-3.87-3.13-7-7-7zm-2 17h4v1c0 .55-.45 1-1 1h-2c-.55 0-1-.45-1-1v-1z");

        RegisterIcon("TableLamp", "Table", "Table & bedside lamp", "Lamps",
            "M8 3h8l3 7H5l3-7zm3 8v8H9c-.55 0-1 .45-1 1s.45 1 1 1h6c.55 0 1-.45 1-1s-.45-1-1-1h-2v-8h-2z");

        RegisterIcon("FloorLamp", "Floor", "Standing floor lamp", "Lamps",
            "M8 2h8l2 5H6l2-5zm3 6v12H8c-.55 0-1 .45-1 1s.45 1 1 1h8c.55 0 1-.45 1-1s-.45-1-1-1h-3V8h-2z");

        RegisterIcon("CeilingLamp", "Ceiling", "Ceiling pendant lamp", "Ceiling",
            "M11 2v4.1C7.6 6.6 5 9.5 5 13h14c0-3.5-2.6-6.4-6-6.9V2h-2zm-1 13c0 1.1.9 2 2 2s2-.9 2-2h-4z");

        RegisterIcon("DeskLamp", "Desk", "Adjustable task desk lamp", "Lamps",
            "M14.5 2.5l4 3-1.8 2.4-4-3 1.8-2.4zm-2.8 3.8l-4.5 6 1.6 1.2 4.5-6-1.6-1.2zm-3.6 7.4l-3.2 6.3h7.1c.55 0 1 .45 1 1s-.45 1-1 1H4c-.55 0-1-.45-1-1 0-.37.2-.7.5-.9l3.8-7.5 1.8 1.1z");

        RegisterIcon("Chandelier", "Chandelier", "Multi-light chandelier fixture", "Ceiling",
            "M11 2v4c-3.3.4-6 2.7-6 5.5V13h2v-1.5c0-1.7 1.8-3.1 4-3.4V16h2V8.1c2.2.3 4 1.7 4 3.4V13h2v-1.5c0-2.8-2.7-5.1-6-5.5V2h-2zM4 10h4v2H4v-2zm12 0h4v2h-4v-2z");

        RegisterIcon("WallSconce", "Sconce", "Wall-mounted sconce", "Wall",
            "M4 6c-.55 0-1 .45-1 1v10c0 .55.45 1 1 1s1-.45 1-1V7c0-.55-.45-1-1-1zm3 5v2h3v5l7-3V9l-7-3v5H7z");

        RegisterIcon("LightStrip", "Strip", "LED light strip / ribbon", "Accent",
            "M2 9c0-.55.45-1 1-1h18c.55 0 1 .45 1 1v6c0 .55-.45 1-1 1H3c-.55 0-1-.45-1-1V9zm3 2v2h2v-2H5zm4 0v2h2v-2H9zm4 0v2h2v-2h-2zm4 0v2h2v-2h-2z");

        RegisterIcon("Spotlight", "Spotlight", "Recessed ceiling downlight", "Ceiling",
            "M5 4h14v2H5V4zm1 4h12l-2 11H8L6 8zm3 2l1.3 7h3.4L15 10H9z");

        RegisterIcon("Candle", "Candle", "Candle flame & mood lantern", "Ambient",
            "M12 2c-.6.8-1.5 2-1.5 3.3 0 1.2.7 2.2 1.5 2.7.8-.5 1.5-1.5 1.5-2.7C13.5 4 12.6 2.8 12 2zm-4 7v12c0 .55.45 1 1 1h6c.55 0 1-.45 1-1V9H8zm2 2h4v9h-4v-9z");

        RegisterIcon("Nightlight", "Night", "Nightlight / Bedside moon", "Ambient",
            "M12.3 2a10 10 0 0 0-1.9.2 10 10 0 1 0 11.4 11.4A10 10 0 0 1 12.3 2z");

        RegisterIcon("ScreenBar", "Screen", "Monitor light bar / TV backlight", "Accent",
            "M3 4h18c.55 0 1 .45 1 1v2c0 .55-.45 1-1 1H3c-.55 0-1-.45-1-1V5c0-.55.45-1 1-1zm2 6h14v7H5v-7zm5 8h4v2h2v1H8v-1h2v-2z");
    }

    private static void RegisterIcon(string id, string name, string desc, string category, string svgPath)
    {
        _svgPathMap[id] = svgPath;
        _allIcons.Add(new LightIconItem
        {
            Id = id,
            Name = name,
            Description = desc,
            Category = category,
            SvgPath = svgPath
        });
    }

    public static IReadOnlyList<LightIconItem> AllIcons => _allIcons;

    public static string GetSvgPath(string? iconType)
    {
        if (!string.IsNullOrEmpty(iconType) && _svgPathMap.TryGetValue(iconType, out var path))
        {
            return path;
        }
        return _svgPathMap.TryGetValue(DefaultIconId, out var defPath) ? defPath : "";
    }

    public static Geometry CreateGeometry(string? iconType)
    {
        string svg = GetSvgPath(iconType);
        if (string.IsNullOrWhiteSpace(svg))
            return new PathGeometry();

        try
        {
            return (Geometry)Microsoft.UI.Xaml.Markup.XamlBindingHelper.ConvertValue(typeof(Geometry), svg);
        }
        catch
        {
            try
            {
                var dict = (Microsoft.UI.Xaml.ResourceDictionary)Microsoft.UI.Xaml.Markup.XamlReader.Load(
                    $"<ResourceDictionary xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"><Geometry x:Key=\"g\">{svg}</Geometry></ResourceDictionary>"
                );
                return (Geometry)dict["g"];
            }
            catch
            {
                return new PathGeometry();
            }
        }
    }

    public static string GetName(string? iconType)
    {
        var icon = _allIcons.FirstOrDefault(i => string.Equals(i.Id, iconType, StringComparison.OrdinalIgnoreCase));
        return icon?.Name ?? "Bulb";
    }

    public static string GetDescription(string? iconType)
    {
        var icon = _allIcons.FirstOrDefault(i => string.Equals(i.Id, iconType, StringComparison.OrdinalIgnoreCase));
        return icon?.Description ?? "Standard light bulb";
    }
}
