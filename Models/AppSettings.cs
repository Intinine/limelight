using System;
using System.IO;

namespace Limelight.Models;

public class AppSettings
{
    public string ModelDirectory { get; set; } = string.Empty;
    public int AutoRefreshIntervalSeconds { get; set; } = 10;
    public double BloomIntensity { get; set; } = 1.5;
    public double StudioExposure { get; set; } = 1.0;
    public string StudioBackground { get; set; } = "dark"; // "dark", "studio", "warm"
    public string LastLoadedModelPath { get; set; } = string.Empty;
    public string SelectedBulbMeshName { get; set; } = string.Empty;

    public static string GetDefaultModelDirectory()
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string dir = Path.Combine(localAppData, "Limelight", "Models");
        if (!Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }
        return dir;
    }
}
