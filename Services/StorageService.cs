using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Limelight.Models;

namespace Limelight.Services;

public class SavedDeviceRecord
{
    public string IpAddress { get; set; } = string.Empty;
    public string MacAddress { get; set; } = string.Empty;
    public string CustomName { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public LightProtocol Protocol { get; set; } = LightProtocol.WiZ;
    public string ModelPath { get; set; } = string.Empty;
    public string BulbMeshName { get; set; } = string.Empty;
    public bool IsSquareTile { get; set; } = false;
    public string IconType { get; set; } = "Bulb";
}

public class StorageService
{
    private readonly string _storageDir;
    private readonly string _devicesFile;
    private readonly string _legacyDevicesFile;
    private readonly string _settingsFile;

    public StorageService()
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        _storageDir = Path.Combine(localAppData, "Limelight");
        _devicesFile = Path.Combine(_storageDir, "devices.json");
        _legacyDevicesFile = Path.Combine(localAppData, "WiZLightControl", "devices.json");
        _settingsFile = Path.Combine(_storageDir, "settings.json");
    }

    public async Task<AppSettings> LoadSettingsAsync()
    {
        try
        {
            if (File.Exists(_settingsFile))
            {
                string json = await File.ReadAllTextAsync(_settingsFile);
                var settings = JsonSerializer.Deserialize<AppSettings>(json);
                if (settings != null)
                {
                    if (string.IsNullOrWhiteSpace(settings.ModelDirectory))
                    {
                        settings.ModelDirectory = AppSettings.GetDefaultModelDirectory();
                    }
                    return settings;
                }
            }
        }
        catch { }

        var defaultSettings = new AppSettings
        {
            ModelDirectory = AppSettings.GetDefaultModelDirectory()
        };
        return defaultSettings;
    }

    public async Task SaveSettingsAsync(AppSettings settings)
    {
        try
        {
            if (!Directory.Exists(_storageDir))
            {
                Directory.CreateDirectory(_storageDir);
            }

            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(settings, options);
            await File.WriteAllTextAsync(_settingsFile, json);
        }
        catch { }
    }

    public async Task<List<SavedDeviceRecord>> LoadDevicesAsync()
    {
        try
        {
            string fileToRead = File.Exists(_devicesFile) ? _devicesFile : (File.Exists(_legacyDevicesFile) ? _legacyDevicesFile : string.Empty);
            if (string.IsNullOrEmpty(fileToRead))
                return new List<SavedDeviceRecord>();

            string json = await File.ReadAllTextAsync(fileToRead);
            var records = JsonSerializer.Deserialize<List<SavedDeviceRecord>>(json);
            return records ?? new List<SavedDeviceRecord>();
        }
        catch
        {
            return new List<SavedDeviceRecord>();
        }
    }

    public async Task SaveDevicesAsync(IEnumerable<SavedDeviceRecord> records)
    {
        try
        {
            if (!Directory.Exists(_storageDir))
            {
                Directory.CreateDirectory(_storageDir);
            }

            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(records, options);
            await File.WriteAllTextAsync(_devicesFile, json);
        }
        catch { }
    }
}
