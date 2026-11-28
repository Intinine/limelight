using System.Collections.Generic;

namespace Limelight.Models;

public class WizScene
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "General";
    public string IconGlyph { get; set; } = "\uE781"; // Segoe MDL2 / Fluent icon
    public string ColorHex { get; set; } = "#FFB300";

    public static readonly List<WizScene> AllScenes = new()
    {
        // Ambiances & Dynamic
        new() { Id = 6, Name = "Cozy", Category = "Relax", IconGlyph = "\uE708", ColorHex = "#FFA726" },
        new() { Id = 16, Name = "Relax", Category = "Relax", IconGlyph = "\uE811", ColorHex = "#FFCC80" },
        new() { Id = 29, Name = "Candlelight", Category = "Relax", IconGlyph = "\uEA80", ColorHex = "#FF9800" },
        new() { Id = 5, Name = "Fireplace", Category = "Relax", IconGlyph = "\uEBD2", ColorHex = "#F4511E" },
        new() { Id = 18, Name = "TV Time", Category = "Relax", IconGlyph = "\uE7F4", ColorHex = "#7E57C2" },
        new() { Id = 14, Name = "Night Light", Category = "Relax", IconGlyph = "\uEC46", ColorHex = "#5C6BC0" },

        // White / Tasks
        new() { Id = 11, Name = "Warm White", Category = "White", IconGlyph = "\uE706", ColorHex = "#FFE082" },
        new() { Id = 30, Name = "Golden White", Category = "White", IconGlyph = "\uE706", ColorHex = "#FFD54F" },
        new() { Id = 12, Name = "Daylight", Category = "White", IconGlyph = "\uE706", ColorHex = "#FFF9C4" },
        new() { Id = 13, Name = "Cool White", Category = "White", IconGlyph = "\uE706", ColorHex = "#E0F7FA" },
        new() { Id = 15, Name = "Focus", Category = "White", IconGlyph = "\uE82D", ColorHex = "#80DEEA" },
        new() { Id = 17, Name = "True Colors", Category = "White", IconGlyph = "\uE790", ColorHex = "#FFFFFF" },

        // Nature & Mood
        new() { Id = 3, Name = "Sunset", Category = "Mood", IconGlyph = "\uE706", ColorHex = "#FF5722" },
        new() { Id = 1, Name = "Ocean", Category = "Mood", IconGlyph = "\uE953", ColorHex = "#0288D1" },
        new() { Id = 7, Name = "Forest", Category = "Mood", IconGlyph = "\uEC0A", ColorHex = "#2E7D32" },
        new() { Id = 23, Name = "Deep Dive", Category = "Mood", IconGlyph = "\uE953", ColorHex = "#1565C0" },
        new() { Id = 24, Name = "Jungle", Category = "Mood", IconGlyph = "\uEC0A", ColorHex = "#388E3C" },
        new() { Id = 25, Name = "Mojito", Category = "Mood", IconGlyph = "\uEC0A", ColorHex = "#8BC34A" },
        new() { Id = 20, Name = "Spring", Category = "Mood", IconGlyph = "\uE781", ColorHex = "#81C784" },
        new() { Id = 21, Name = "Summer", Category = "Mood", IconGlyph = "\uE706", ColorHex = "#FFD54F" },
        new() { Id = 22, Name = "Fall", Category = "Mood", IconGlyph = "\uE708", ColorHex = "#E65100" },
        new() { Id = 19, Name = "Plant Growth", Category = "Mood", IconGlyph = "\uEC0A", ColorHex = "#AB47BC" },

        // Party & Play
        new() { Id = 2, Name = "Romance", Category = "Party", IconGlyph = "\uEB52", ColorHex = "#E91E63" },
        new() { Id = 4, Name = "Party", Category = "Party", IconGlyph = "\uE789", ColorHex = "#9C27B0" },
        new() { Id = 26, Name = "Club", Category = "Party", IconGlyph = "\uE789", ColorHex = "#673AB7" },
        new() { Id = 8, Name = "Pastel Colors", Category = "Party", IconGlyph = "\uE790", ColorHex = "#F48FB1" },
        new() { Id = 31, Name = "Pulse", Category = "Party", IconGlyph = "\uEC1A", ColorHex = "#00E676" },
        new() { Id = 32, Name = "Steampunk", Category = "Party", IconGlyph = "\uE713", ColorHex = "#8D6E63" },
        new() { Id = 27, Name = "Christmas", Category = "Party", IconGlyph = "\uE734", ColorHex = "#D32F2F" },
        new() { Id = 28, Name = "Halloween", Category = "Party", IconGlyph = "\uE708", ColorHex = "#FF6F00" },
        new() { Id = 33, Name = "Diwali", Category = "Party", IconGlyph = "\uEA80", ColorHex = "#FFB300" },
        new() { Id = 9, Name = "Wake Up", Category = "Routine", IconGlyph = "\uE706", ColorHex = "#FFE082" },
        new() { Id = 10, Name = "Bedtime", Category = "Routine", IconGlyph = "\uEC46", ColorHex = "#3F51B5" }
    };
}
