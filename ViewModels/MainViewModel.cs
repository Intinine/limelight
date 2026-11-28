using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Windows.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Limelight.Models;
using Limelight.Services;

namespace Limelight.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly UniversalLightService _lightService;
    private readonly StorageService _storageService;
    private readonly DispatcherQueue _dispatcherQueue;

    private Timer? _debounceBrightnessTimer;
    private Timer? _debounceTempTimer;
    private Timer? _debounceColorTimer;
    private Timer? _debounceAllBrightnessTimer;
    private DispatcherTimer? _autoRefreshTimer;
    private int _isRefreshing;


    [ObservableProperty]
    private ObservableCollection<SmartLight> _lights = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedLight))]
    private SmartLight? _selectedLight;

    [ObservableProperty]
    private bool _isScanning;

    [ObservableProperty]
    private string _scanStatusText = "Ready";

    [ObservableProperty]
    private string _infoBarMessage = string.Empty;

    [ObservableProperty]
    private bool _isInfoBarOpen = false;

    [ObservableProperty]
    private string _manualIpInput = string.Empty;

    [ObservableProperty]
    private int _allLightsBrightness = 100;

    [ObservableProperty]
    private bool _hasLights = false;

    // --- Settings State ---
    [ObservableProperty]
    private AppSettings _settings = new();

    [ObservableProperty]
    private bool _isSettingsOpen = false;


    public bool HasSelectedLight => SelectedLight != null;
    public IReadOnlyList<WizScene> AvailableScenes => WizScene.AllScenes;

    public MainViewModel()
    {
        _lightService = new UniversalLightService();
        _storageService = new StorageService();
        _dispatcherQueue = DispatcherQueue.GetForCurrentThread();

        Lights.CollectionChanged += (s, e) => HasLights = Lights.Count > 0;

        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        // 1. Load Settings
        Settings = await _storageService.LoadSettingsAsync();

        // 2. Load saved devices
        var savedRecords = await _storageService.LoadDevicesAsync();
        foreach (var rec in savedRecords)
        {
            if (!string.IsNullOrWhiteSpace(rec.IpAddress))
            {
                Lights.Add(new SmartLight
                {
                    Protocol = rec.Protocol,
                    IpAddress = rec.IpAddress,
                    MacAddress = rec.MacAddress,
                    CustomName = rec.CustomName,
                    ModuleName = string.IsNullOrWhiteSpace(rec.ModuleName) ? $"{rec.Protocol} Light" : rec.ModuleName,
                    ModelPath = rec.ModelPath,
                    BulbMeshName = rec.BulbMeshName,
                    IsSquareTile = rec.IsSquareTile,
                    IconType = string.IsNullOrWhiteSpace(rec.IconType) ? LightIcons.DefaultIconId : rec.IconType,
                    IsOnline = false
                });
            }
        }

        if (Lights.Count > 0)
        {
            SelectedLight = Lights[0];
            ScanStatusText = $"Loaded {Lights.Count} saved device(s). Syncing...";
        }

        // 3. Discover lights on network across all smart lighting standards
        await ScanNetworkAsync();

        // 4. Start auto-refresh timer
        int intervalSec = Math.Max(5, Settings.AutoRefreshIntervalSeconds);
        _autoRefreshTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(intervalSec)
        };
        _autoRefreshTimer.Tick += async (s, e) =>
        {
            await RefreshAllStatusesAsync();
        };
        _autoRefreshTimer.Start();
    }

    // --- Settings Actions ---
    [RelayCommand]
    public void OpenSettings()
    {
        IsSettingsOpen = true;
    }

    [RelayCommand]
    public async Task SaveSettingsAsync()
    {
        await _storageService.SaveSettingsAsync(Settings);
        IsSettingsOpen = false;

        // Update auto-refresh timer interval if changed
        int intervalSec = Math.Max(5, Settings.AutoRefreshIntervalSeconds);
        if (_autoRefreshTimer != null)
        {
            _autoRefreshTimer.Interval = TimeSpan.FromSeconds(intervalSec);
        }

        ShowInfoBar("Settings saved successfully.");
    }

    [RelayCommand]
    public void ResetSettings()
    {
        Settings = new AppSettings();
        ShowInfoBar("Settings reset to defaults.");
    }

    // --- Multi-Protocol Light Discovery & Control ---
    [RelayCommand]
    public async Task ScanNetworkAsync()
    {
        if (IsScanning) return;

        IsScanning = true;
        ScanStatusText = "Scanning network for WiZ, Yeelight, LIFX, WLED & Hue devices...";

        try
        {
            var discovered = await _lightService.DiscoverAllAsync(timeoutMs: 3000);

            foreach (var found in discovered)
            {
                var existing = Lights.FirstOrDefault(l =>
                    (!string.IsNullOrEmpty(l.MacAddress) && l.MacAddress.Equals(found.MacAddress, StringComparison.OrdinalIgnoreCase)) ||
                    l.IpAddress == found.IpAddress);

                if (existing != null)
                {
                    existing.Protocol = found.Protocol;
                    existing.IpAddress = found.IpAddress;
                    existing.MacAddress = found.MacAddress;
                    existing.ModuleName = found.ModuleName;
                    existing.FirmwareVersion = found.FirmwareVersion;
                    existing.Rssi = found.Rssi;
                    existing.IsOnline = true;
                    existing.IsOn = found.IsOn;
                    existing.Brightness = found.Brightness;
                    existing.ColorTemperature = found.ColorTemperature;
                    existing.R = found.R;
                    existing.G = found.G;
                    existing.B = found.B;
                    existing.CurrentSceneId = found.CurrentSceneId;
                    existing.Speed = found.Speed;
                    existing.CurrentMode = found.CurrentMode;
                }
                else
                {
                    Lights.Add(found);
                }
            }

            if (SelectedLight == null && Lights.Count > 0)
            {
                SelectedLight = Lights[0];
            }

            ScanStatusText = Lights.Count == 0
                ? "No devices found on Wi-Fi"
                : $"Connected to {Lights.Count} smart device(s)";

            await SaveDevicesAsync();
        }
        catch (Exception ex)
        {
            ScanStatusText = $"Discovery error: {ex.Message}";
        }
        finally
        {
            IsScanning = false;
        }
    }

    [RelayCommand]
    public async Task RefreshAllStatusesAsync()
    {
        if (IsScanning || Interlocked.CompareExchange(ref _isRefreshing, 1, 0) != 0)
            return;

        try
        {
            var lightsCopy = Lights.ToList();
            var tasks = lightsCopy.Select(async light =>
            {
                try
                {
                    var updated = await _lightService.ProbeDeviceAsync(light.IpAddress, light.Protocol, fallbackToAll: false);
                    _dispatcherQueue.TryEnqueue(() =>
                    {
                        if (updated != null)
                        {
                            light.IsOnline = true;
                            light.IsOn = updated.IsOn;
                            light.Brightness = updated.Brightness;
                            light.ColorTemperature = updated.ColorTemperature;
                            light.R = updated.R;
                            light.G = updated.G;
                            light.B = updated.B;
                            light.CurrentSceneId = updated.CurrentSceneId;
                            light.Speed = updated.Speed;
                            light.CurrentMode = updated.CurrentMode;
                            if (!string.IsNullOrEmpty(updated.MacAddress)) light.MacAddress = updated.MacAddress;
                            if (!string.IsNullOrEmpty(updated.ModuleName)) light.ModuleName = updated.ModuleName;
                        }
                        else
                        {
                            light.IsOnline = false;
                        }
                    });
                }
                catch
                {
                    _dispatcherQueue.TryEnqueue(() => light.IsOnline = false);
                }
            });

            await Task.WhenAll(tasks);
        }
        finally
        {
            Interlocked.Exchange(ref _isRefreshing, 0);
        }
    }

    [RelayCommand]
    public async Task AddLightByIpAsync()
    {
        string ip = ManualIpInput?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(ip) || !IPAddress.TryParse(ip, out _))
        {
            ShowInfoBar("Please enter a valid IPv4 address (e.g. 192.168.1.100).");
            return;
        }

        ScanStatusText = $"Probing {ip} for supported smart lighting protocols...";
        var light = await _lightService.ProbeDeviceAsync(ip);

        if (light != null)
        {
            var existing = Lights.FirstOrDefault(l => l.IpAddress == ip);
            if (existing != null)
            {
                SelectedLight = existing;
                ShowInfoBar($"{light.ProtocolDisplayName} device at {ip} is already active.");
            }
            else
            {
                Lights.Add(light);
                SelectedLight = light;
                await SaveDevicesAsync();
                ShowInfoBar($"Identified and connected {light.ProtocolDisplayName} device at {ip}!");
            }
            ManualIpInput = string.Empty;
            ScanStatusText = $"Connected to {light.ProtocolDisplayName} ({ip})";
        }
        else
        {
            ShowInfoBar($"Could not reach a supported smart light at {ip}. Ensure the device is powered on and connected to this Wi-Fi network.");
            ScanStatusText = "Device unreachable.";
        }
    }

    public async Task SetLightPowerAsync(SmartLight? light, bool isOn)
    {
        if (light == null) return;
        light.IsOn = isOn;
        bool success = await _lightService.SetStateAsync(light, isOn);
        if (!success)
        {
            light.IsOn = !isOn;
        }
    }

    [RelayCommand]
    public async Task ToggleLightPowerAsync(SmartLight? light)
    {
        if (light == null) return;
        await SetLightPowerAsync(light, !light.IsOn);
    }

    [RelayCommand]
    public async Task TurnAllOnAsync()
    {
        var tasks = Lights.Select(l =>
        {
            l.IsOn = true;
            return _lightService.SetStateAsync(l, true);
        });
        await Task.WhenAll(tasks);
    }

    [RelayCommand]
    public async Task TurnAllOffAsync()
    {
        var tasks = Lights.Select(l =>
        {
            l.IsOn = false;
            return _lightService.SetStateAsync(l, false);
        });
        await Task.WhenAll(tasks);
    }

    [RelayCommand]
    public async Task SetAllBrightnessAsync()
    {
        int b = Math.Clamp(AllLightsBrightness, 1, 100);
        var tasks = Lights.ToList().Select(l =>
        {
            l.Brightness = b;
            return _lightService.SetBrightnessAsync(l, b);
        });
        await Task.WhenAll(tasks);
    }

    public void OnAllBrightnessChanged(int newBrightness)
    {
        int b = Math.Clamp(newBrightness, 1, 100);
        AllLightsBrightness = b;
        var targets = Lights.ToList();
        foreach (var light in targets)
        {
            light.Brightness = b;
        }

        _debounceAllBrightnessTimer?.Dispose();
        _debounceAllBrightnessTimer = new Timer(async _ =>
        {
            var tasks = targets.Select(l => _lightService.SetBrightnessAsync(l, b));
            await Task.WhenAll(tasks);
        }, null, 150, Timeout.Infinite);
    }

    public void OnBrightnessSliderChanged(SmartLight light, int newBrightness)
    {
        if (light == null) return;
        light.Brightness = newBrightness;

        _debounceBrightnessTimer?.Dispose();
        _debounceBrightnessTimer = new Timer(async _ =>
        {
            await _lightService.SetBrightnessAsync(light, newBrightness);
        }, null, 150, Timeout.Infinite);
    }

    public void OnColorTemperatureChanged(SmartLight light, int newTemp)
    {
        if (light == null) return;
        light.ColorTemperature = newTemp;
        light.CurrentMode = "Temperature";

        _debounceTempTimer?.Dispose();
        _debounceTempTimer = new Timer(async _ =>
        {
            await _lightService.SetColorTemperatureAsync(light, newTemp);
        }, null, 150, Timeout.Infinite);
    }

    public void OnRgbColorChanged(SmartLight light, byte r, byte g, byte b)
    {
        if (light == null) return;
        light.R = r;
        light.G = g;
        light.B = b;
        light.CurrentMode = "Color";

        _debounceColorTimer?.Dispose();
        _debounceColorTimer = new Timer(async _ =>
        {
            await _lightService.SetRgbColorAsync(light, r, g, b);
        }, null, 150, Timeout.Infinite);
    }

    [RelayCommand]
    public async Task ApplySceneAsync(WizScene scene)
    {
        if (SelectedLight == null || scene == null) return;

        SelectedLight.CurrentSceneId = scene.Id;
        SelectedLight.CurrentMode = "Scene";
        SelectedLight.IsOn = true;

        await _lightService.SetSceneAsync(SelectedLight, scene.Id, SelectedLight.Speed);
    }

    public void OnSpeedChanged(SmartLight light, int newSpeed)
    {
        if (light == null) return;
        light.Speed = newSpeed;

        if (light.CurrentSceneId > 0)
        {
            _ = _lightService.SetSpeedAsync(light, newSpeed);
        }
    }

    [RelayCommand]
    public async Task PulseLightAsync(SmartLight? light)
    {
        if (light == null) return;
        await _lightService.PulseLightAsync(light);
        ShowInfoBar($"Identification signal sent to {light.DisplayName}. Look for a quick pulse!");
    }

    [RelayCommand]
    public async Task RebootLightAsync(SmartLight? light)
    {
        if (light == null) return;
        await _lightService.RebootLightAsync(light);
        ShowInfoBar($"Restart command sent to {light.DisplayName}.");
    }

    [RelayCommand]
    public async Task RemoveLightAsync(SmartLight? light)
    {
        if (light == null) return;
        Lights.Remove(light);
        if (SelectedLight == light)
        {
            SelectedLight = Lights.FirstOrDefault();
        }
        await SaveDevicesAsync();
        ShowInfoBar($"Removed {light.DisplayName}.");
    }

    [ObservableProperty]
    private bool _isColorWheelOpen = false;

    [RelayCommand]
    public void ToggleColorWheel()
    {
        IsColorWheelOpen = !IsColorWheelOpen;
    }

    [RelayCommand]
    public async Task MoveLightUpAsync(SmartLight? light)
    {
        if (light == null) return;
        int idx = Lights.IndexOf(light);
        if (idx > 0)
        {
            Lights.Move(idx, idx - 1);
            await SaveDevicesAsync();
        }
    }

    [RelayCommand]
    public async Task MoveLightDownAsync(SmartLight? light)
    {
        if (light == null) return;
        int idx = Lights.IndexOf(light);
        if (idx >= 0 && idx < Lights.Count - 1)
        {
            Lights.Move(idx, idx + 1);
            await SaveDevicesAsync();
        }
    }

    public async Task SaveDevicesAsync()
    {
        var records = Lights.Select(l => new SavedDeviceRecord
        {
            Protocol = l.Protocol,
            IpAddress = l.IpAddress,
            MacAddress = l.MacAddress,
            CustomName = l.CustomName,
            ModuleName = l.ModuleName,
            ModelPath = l.ModelPath,
            BulbMeshName = l.BulbMeshName,
            IsSquareTile = l.IsSquareTile,
            IconType = l.IconType
        });
        await _storageService.SaveDevicesAsync(records);
    }

    private DispatcherTimer? _infoBarDismissTimer;

    public void ShowInfoBar(string message)
    {
        _dispatcherQueue?.TryEnqueue(() =>
        {
            InfoBarMessage = message;
            IsInfoBarOpen = true;

            _infoBarDismissTimer?.Stop();
            _infoBarDismissTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(3)
            };
            _infoBarDismissTimer.Tick += (s, e) =>
            {
                _infoBarDismissTimer?.Stop();
                IsInfoBarOpen = false;
            };
            _infoBarDismissTimer.Start();
        });
    }
}
