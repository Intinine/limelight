using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Limelight.Models;

namespace Limelight.Services;

public class WizService : IWizService
{
    public const int WizPort = 38899;

    public async Task<List<WizLight>> DiscoverLightsAsync(int timeoutMs = 2500, CancellationToken cancellationToken = default)
    {
        var discoveredLights = new Dictionary<string, WizLight>(StringComparer.OrdinalIgnoreCase);
        using var udpClient = new UdpClient();
        udpClient.EnableBroadcast = true;
        udpClient.Client.Bind(new IPEndPoint(IPAddress.Any, 0));

        // Discovery payload
        string payload = "{\"method\":\"getPilot\",\"params\":{}}";
        byte[] payloadBytes = Encoding.UTF8.GetBytes(payload);

        // Gather all target broadcast addresses
        var broadcastTargets = GetBroadcastAddresses();

        // Send discovery packet to all broadcast targets
        foreach (var target in broadcastTargets)
        {
            try
            {
                await udpClient.SendAsync(payloadBytes, payloadBytes.Length, new IPEndPoint(target, WizPort));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to send broadcast to {target}: {ex.Message}");
            }
        }

        // Listen for responses until timeout
        using var timeoutCts = new CancellationTokenSource(timeoutMs);
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

        try
        {
            while (!linkedCts.Token.IsCancellationRequested)
            {
                var receiveTask = udpClient.ReceiveAsync(linkedCts.Token).AsTask();
                var result = await receiveTask;

                string ip = result.RemoteEndPoint.Address.ToString();
                string json = Encoding.UTF8.GetString(result.Buffer);

                var light = ParsePilotJson(json, ip);
                if (light != null && !discoveredLights.ContainsKey(ip))
                {
                    discoveredLights[ip] = light;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on timeout
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error receiving discovery response: {ex.Message}");
        }

        // Query system configs in parallel for discovered lights
        var list = new List<WizLight>(discoveredLights.Values);
        var configTasks = new List<Task>();
        foreach (var light in list)
        {
            configTasks.Add(Task.Run(async () =>
            {
                try
                {
                    await PopulateSystemConfigAsync(light);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error querying system config for {light.IpAddress}: {ex.Message}");
                }
            }));
        }

        await Task.WhenAll(configTasks);
        return list;
    }

    public async Task<WizLight?> QueryDeviceAsync(string ipAddress, CancellationToken cancellationToken = default)
    {
        try
        {
            string payload = "{\"method\":\"getPilot\",\"params\":{}}";
            string? response = await SendUdpCommandAsync(ipAddress, payload, 1200, cancellationToken);
            if (string.IsNullOrWhiteSpace(response))
                return null;

            var light = ParsePilotJson(response, ipAddress);
            if (light != null)
            {
                await PopulateSystemConfigAsync(light);
            }
            return light;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error querying device {ipAddress}: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> SetStateAsync(string ipAddress, bool isOn)
    {
        string stateStr = isOn ? "true" : "false";
        string payload = $"{{\"method\":\"setPilot\",\"params\":{{\"state\":{stateStr}}}}}";
        var resp = await SendUdpCommandAsync(ipAddress, payload);
        return resp != null && resp.Contains("\"success\":true");
    }

    public async Task<bool> SetBrightnessAsync(string ipAddress, int brightnessPercent)
    {
        int dimming = Math.Clamp(brightnessPercent, 10, 100);
        string payload = $"{{\"method\":\"setPilot\",\"params\":{{\"dimming\":{dimming}}}}}";
        var resp = await SendUdpCommandAsync(ipAddress, payload);
        return resp != null;
    }

    public async Task<bool> SetColorTemperatureAsync(string ipAddress, int kelvin)
    {
        int temp = Math.Clamp(kelvin, 2200, 6500);
        string payload = $"{{\"method\":\"setPilot\",\"params\":{{\"temp\":{temp}}}}}";
        var resp = await SendUdpCommandAsync(ipAddress, payload);
        return resp != null;
    }

    public async Task<bool> SetRgbColorAsync(string ipAddress, byte r, byte g, byte b)
    {
        string payload = $"{{\"method\":\"setPilot\",\"params\":{{\"r\":{r},\"g\":{g},\"b\":{b}}}}}";
        var resp = await SendUdpCommandAsync(ipAddress, payload);
        return resp != null;
    }

    public async Task<bool> SetSceneAsync(string ipAddress, int sceneId, int? speed = null)
    {
        string payload;
        if (speed.HasValue)
        {
            int s = Math.Clamp(speed.Value, 10, 200);
            payload = $"{{\"method\":\"setPilot\",\"params\":{{\"sceneId\":{sceneId},\"speed\":{s}}}}}";
        }
        else
        {
            payload = $"{{\"method\":\"setPilot\",\"params\":{{\"sceneId\":{sceneId}}}}}";
        }

        var resp = await SendUdpCommandAsync(ipAddress, payload);
        return resp != null;
    }

    public async Task<bool> SetSpeedAsync(string ipAddress, int speed)
    {
        int s = Math.Clamp(speed, 10, 200);
        string payload = $"{{\"method\":\"setPilot\",\"params\":{{\"speed\":{s}}}}}";
        var resp = await SendUdpCommandAsync(ipAddress, payload);
        return resp != null;
    }

    public async Task<bool> PulseLightAsync(string ipAddress)
    {
        // Pulses brightness to help locate light physically
        string payload = "{\"method\":\"pulse\",\"params\":{\"delta\":-50,\"duration\":800}}";
        var resp = await SendUdpCommandAsync(ipAddress, payload);
        return resp != null;
    }

    public async Task<bool> RebootLightAsync(string ipAddress)
    {
        string payload = "{\"method\":\"reboot\",\"params\":{}}";
        var resp = await SendUdpCommandAsync(ipAddress, payload);
        return resp != null;
    }

    private async Task PopulateSystemConfigAsync(WizLight light)
    {
        string payload = "{\"method\":\"getSystemConfig\",\"params\":{}}";
        string? response = await SendUdpCommandAsync(light.IpAddress, payload, 1200);
        if (string.IsNullOrWhiteSpace(response)) return;

        try
        {
            using var doc = JsonDocument.Parse(response);
            if (doc.RootElement.TryGetProperty("result", out var result))
            {
                if (result.TryGetProperty("moduleName", out var modElem))
                    light.ModuleName = modElem.GetString() ?? light.ModuleName;
                if (result.TryGetProperty("fwVersion", out var fwElem))
                    light.FirmwareVersion = fwElem.GetString() ?? light.FirmwareVersion;
                if (result.TryGetProperty("mac", out var macElem))
                    light.MacAddress = macElem.GetString() ?? light.MacAddress;
            }
        }
        catch
        {
            // Ignore system config parse errors
        }
    }

    private WizLight? ParsePilotJson(string json, string ip)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!root.TryGetProperty("result", out var result))
                return null;

            var light = new WizLight
            {
                IpAddress = ip,
                IsOnline = true
            };

            if (result.TryGetProperty("mac", out var mac))
                light.MacAddress = mac.GetString() ?? string.Empty;

            if (result.TryGetProperty("rssi", out var rssi))
                light.Rssi = rssi.GetInt32();

            if (result.TryGetProperty("state", out var state))
                light.IsOn = state.GetBoolean();

            if (result.TryGetProperty("dimming", out var dimming))
                light.Brightness = dimming.GetInt32();

            if (result.TryGetProperty("speed", out var speed))
                light.Speed = speed.GetInt32();

            bool hasScene = false;
            if (result.TryGetProperty("sceneId", out var sceneId))
            {
                light.CurrentSceneId = sceneId.GetInt32();
                if (light.CurrentSceneId > 0)
                {
                    light.CurrentMode = "Scene";
                    hasScene = true;
                }
            }

            bool hasRgb = false;
            if (result.TryGetProperty("r", out var r) &&
                result.TryGetProperty("g", out var g) &&
                result.TryGetProperty("b", out var b))
            {
                light.R = (byte)r.GetInt32();
                light.G = (byte)g.GetInt32();
                light.B = (byte)b.GetInt32();
                hasRgb = (light.R > 0 || light.G > 0 || light.B > 0);
            }

            if (result.TryGetProperty("temp", out var temp))
            {
                light.ColorTemperature = temp.GetInt32();
                if (!hasScene && (!hasRgb || (light.R == 0 && light.G == 0 && light.B == 0)))
                {
                    light.CurrentMode = "Temperature";
                }
            }

            if (!hasScene && hasRgb && light.CurrentMode != "Temperature")
            {
                light.CurrentMode = "Color";
            }

            return light;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to parse pilot json: {ex.Message}");
            return null;
        }
    }

    private async Task<string?> SendUdpCommandAsync(string ipAddress, string payload, int timeoutMs = 800, CancellationToken cancellationToken = default)
    {
        try
        {
            using var udp = new UdpClient();
            byte[] bytes = Encoding.UTF8.GetBytes(payload);
            var endPoint = new IPEndPoint(IPAddress.Parse(ipAddress), WizPort);

            await udp.SendAsync(bytes, bytes.Length, endPoint);

            using var timeoutCts = new CancellationTokenSource(timeoutMs);
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

            var recvTask = udp.ReceiveAsync(linkedCts.Token).AsTask();
            var recvResult = await recvTask;
            return Encoding.UTF8.GetString(recvResult.Buffer);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"UDP Command error to {ipAddress}: {ex.Message}");
            return null;
        }
    }

    private List<IPAddress> GetBroadcastAddresses()
    {
        var list = new List<IPAddress> { IPAddress.Broadcast };

        try
        {
            var interfaces = NetworkInterface.GetAllNetworkInterfaces();
            foreach (var iface in interfaces)
            {
                if (iface.OperationalStatus != OperationalStatus.Up ||
                    iface.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    continue;

                var ipProps = iface.GetIPProperties();
                foreach (var unicast in ipProps.UnicastAddresses)
                {
                    if (unicast.Address.AddressFamily == AddressFamily.InterNetwork && unicast.IPv4Mask != null)
                    {
                        byte[] ipBytes = unicast.Address.GetAddressBytes();
                        byte[] maskBytes = unicast.IPv4Mask.GetAddressBytes();
                        byte[] broadcastBytes = new byte[4];

                        for (int i = 0; i < 4; i++)
                        {
                            broadcastBytes[i] = (byte)(ipBytes[i] | ~maskBytes[i]);
                        }

                        var bcAddress = new IPAddress(broadcastBytes);
                        if (!list.Contains(bcAddress))
                        {
                            list.Add(bcAddress);
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error determining subnet broadcast addresses: {ex.Message}");
        }

        return list;
    }
}
