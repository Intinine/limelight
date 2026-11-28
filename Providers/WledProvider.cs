using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Limelight.Models;

namespace Limelight.Providers;

public class WledProvider : ILightProvider
{
    private static readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromMilliseconds(1200) };

    public LightProtocol Protocol => LightProtocol.WLED;
    public string ProtocolName => "WLED Lightstrip";

    public Task<List<SmartLight>> DiscoverAsync(int timeoutMs = 2000, CancellationToken cancellationToken = default)
    {
        // WLED devices can be added directly by IP or probed via local subnet
        return Task.FromResult(new List<SmartLight>());
    }

    public async Task<SmartLight?> QueryDeviceAsync(string ipAddress, CancellationToken cancellationToken = default)
    {
        try
        {
            string url = $"http://{ipAddress}/json";
            using var cts = new CancellationTokenSource(1200);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, cts.Token);

            var resp = await _httpClient.GetAsync(url, linked.Token);
            if (!resp.IsSuccessStatusCode) return null;

            string json = await resp.Content.ReadAsStringAsync(linked.Token);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (!root.TryGetProperty("info", out var info) || !root.TryGetProperty("state", out var state))
                return null;

            string name = info.TryGetProperty("name", out var n) ? (n.GetString() ?? "WLED Lightstrip") : "WLED Lightstrip";
            string ver = info.TryGetProperty("ver", out var v) ? (v.GetString() ?? "") : "";
            string mac = info.TryGetProperty("mac", out var m) ? (m.GetString() ?? "") : "";

            bool isOn = state.TryGetProperty("on", out var onProp) && onProp.GetBoolean();
            int bri255 = state.TryGetProperty("bri", out var briProp) ? briProp.GetInt32() : 255;
            int brightnessPercent = (int)Math.Round((bri255 / 255.0) * 100);

            byte r = 255, g = 255, b = 255;
            if (state.TryGetProperty("seg", out var seg) && seg.GetArrayLength() > 0)
            {
                var firstSeg = seg[0];
                if (firstSeg.TryGetProperty("col", out var col) && col.GetArrayLength() > 0)
                {
                    var primary = col[0];
                    if (primary.GetArrayLength() >= 3)
                    {
                        r = (byte)primary[0].GetInt32();
                        g = (byte)primary[1].GetInt32();
                        b = (byte)primary[2].GetInt32();
                    }
                }
            }

            return new SmartLight
            {
                Protocol = LightProtocol.WLED,
                IpAddress = ipAddress,
                MacAddress = mac,
                CustomName = name,
                ModuleName = "WLED Lightstrip Controller",
                FirmwareVersion = ver,
                IsOnline = true,
                IsOn = isOn,
                Brightness = Math.Clamp(brightnessPercent, 1, 100),
                R = r,
                G = g,
                B = b,
                CurrentMode = "Color"
            };
        }
        catch { return null; }
    }

    public async Task<bool> SetStateAsync(string ipAddress, bool isOn)
    {
        string json = $"{{\"on\":{(isOn ? "true" : "false")}}}";
        return await PostJsonAsync(ipAddress, json);
    }

    public async Task<bool> SetBrightnessAsync(string ipAddress, int brightnessPercent)
    {
        int bri255 = (int)Math.Round((brightnessPercent / 100.0) * 255);
        string json = $"{{\"bri\":{Math.Clamp(bri255, 1, 255)}}}";
        return await PostJsonAsync(ipAddress, json);
    }

    public async Task<bool> SetColorTemperatureAsync(string ipAddress, int kelvin)
    {
        var col = SmartLight.KelvinToRgb(kelvin);
        return await SetRgbColorAsync(ipAddress, col.R, col.G, col.B);
    }

    public async Task<bool> SetRgbColorAsync(string ipAddress, byte r, byte g, byte b)
    {
        string json = $"{{\"seg\":[{{\"col\":[[{r},{g},{b}]]}}]}}";
        return await PostJsonAsync(ipAddress, json);
    }

    public async Task<bool> SetSceneAsync(string ipAddress, int sceneId, int? speed = null)
    {
        int fx = Math.Clamp(sceneId, 0, 117);
        int sx = speed.HasValue ? Math.Clamp(speed.Value, 0, 255) : 128;
        string json = $"{{\"seg\":[{{\"fx\":{fx},\"sx\":{sx}}}]}}";
        return await PostJsonAsync(ipAddress, json);
    }

    public async Task<bool> SetSpeedAsync(string ipAddress, int speed)
    {
        int sx = Math.Clamp(speed, 0, 255);
        string json = $"{{\"seg\":[{{\"sx\":{sx}}}]}}";
        return await PostJsonAsync(ipAddress, json);
    }

    public async Task<bool> PulseLightAsync(string ipAddress)
    {
        // Flash / identify in WLED
        string json = "{\"seg\":[{\"fx\":1,\"sx\":200}]}";
        return await PostJsonAsync(ipAddress, json);
    }

    public async Task<bool> RebootLightAsync(string ipAddress)
    {
        string json = "{\"rb\":true}";
        return await PostJsonAsync(ipAddress, json);
    }

    private async Task<bool> PostJsonAsync(string ipAddress, string json)
    {
        try
        {
            string url = $"http://{ipAddress}/json/state";
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var resp = await _httpClient.PostAsync(url, content);
            return resp.IsSuccessStatusCode;
        }
        catch { return false; }
    }
}
