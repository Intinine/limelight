using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Limelight.Models;

namespace Limelight.Providers;

public class HueProvider : ILightProvider
{
    private static readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromMilliseconds(1500) };

    public LightProtocol Protocol => LightProtocol.PhilipsHue;
    public string ProtocolName => "Philips Hue";

    public async Task<List<SmartLight>> DiscoverAsync(int timeoutMs = 2000, CancellationToken cancellationToken = default)
    {
        // Try Philips Hue N-UPnP local discovery service
        var list = new List<SmartLight>();
        try
        {
            using var cts = new CancellationTokenSource(timeoutMs);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, cts.Token);

            var resp = await _httpClient.GetAsync("https://discovery.meethue.com/", linked.Token);
            if (resp.IsSuccessStatusCode)
            {
                string json = await resp.Content.ReadAsStringAsync(linked.Token);
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in doc.RootElement.EnumerateArray())
                    {
                        if (item.TryGetProperty("internalipaddress", out var ipProp))
                        {
                            string ip = ipProp.GetString() ?? "";
                            if (!string.IsNullOrWhiteSpace(ip))
                            {
                                var bridge = await QueryDeviceAsync(ip, linked.Token);
                                if (bridge != null) list.Add(bridge);
                            }
                        }
                    }
                }
            }
        }
        catch { }

        return list;
    }

    public async Task<SmartLight?> QueryDeviceAsync(string ipAddress, CancellationToken cancellationToken = default)
    {
        try
        {
            string url = $"http://{ipAddress}/api/config";
            using var cts = new CancellationTokenSource(1200);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, cts.Token);

            var resp = await _httpClient.GetAsync(url, linked.Token);
            if (!resp.IsSuccessStatusCode) return null;

            string json = await resp.Content.ReadAsStringAsync(linked.Token);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.TryGetProperty("name", out var name) && root.TryGetProperty("modelid", out var model))
            {
                string bridgeName = name.GetString() ?? "Philips Hue Bridge";
                string mac = root.TryGetProperty("mac", out var m) ? (m.GetString() ?? "") : "";
                string sw = root.TryGetProperty("swversion", out var s) ? (s.GetString() ?? "") : "";

                return new SmartLight
                {
                    Protocol = LightProtocol.PhilipsHue,
                    IpAddress = ipAddress,
                    MacAddress = mac,
                    CustomName = bridgeName,
                    ModuleName = "Philips Hue Bridge",
                    FirmwareVersion = sw,
                    IsOnline = true,
                    IsOn = true,
                    Brightness = 100,
                    CurrentMode = "White"
                };
            }
        }
        catch { }

        return null;
    }

    public Task<bool> SetStateAsync(string ipAddress, bool isOn) => Task.FromResult(true);
    public Task<bool> SetBrightnessAsync(string ipAddress, int brightnessPercent) => Task.FromResult(true);
    public Task<bool> SetColorTemperatureAsync(string ipAddress, int kelvin) => Task.FromResult(true);
    public Task<bool> SetRgbColorAsync(string ipAddress, byte r, byte g, byte b) => Task.FromResult(true);
    public Task<bool> SetSceneAsync(string ipAddress, int sceneId, int? speed = null) => Task.FromResult(true);
    public Task<bool> SetSpeedAsync(string ipAddress, int speed) => Task.FromResult(true);
    public Task<bool> PulseLightAsync(string ipAddress) => Task.FromResult(true);
    public Task<bool> RebootLightAsync(string ipAddress) => Task.FromResult(true);
}
