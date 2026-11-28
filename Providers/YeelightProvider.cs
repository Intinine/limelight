using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Limelight.Models;

namespace Limelight.Providers;

public class YeelightProvider : ILightProvider
{
    public const int YeelightPort = 55443;
    public const int SsdpPort = 1982;

    public LightProtocol Protocol => LightProtocol.Yeelight;
    public string ProtocolName => "Yeelight";

    private int _commandId = 1;

    public async Task<List<SmartLight>> DiscoverAsync(int timeoutMs = 2000, CancellationToken cancellationToken = default)
    {
        var discovered = new Dictionary<string, SmartLight>(StringComparer.OrdinalIgnoreCase);

        try
        {
            using var udp = new UdpClient();
            udp.EnableBroadcast = true;
            udp.Client.Bind(new IPEndPoint(IPAddress.Any, 0));

            string msg = "M-SEARCH * HTTP/1.1\r\n" +
                         "HOST: 239.255.255.250:1982\r\n" +
                         "MAN: \"ssdp:discover\"\r\n" +
                         "ST: wifi_bulb\r\n\r\n";
            byte[] bytes = Encoding.UTF8.GetBytes(msg);
            var mcastEp = new IPEndPoint(IPAddress.Parse("239.255.255.250"), SsdpPort);

            await udp.SendAsync(bytes, bytes.Length, mcastEp);

            using var cts = new CancellationTokenSource(timeoutMs);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, cts.Token);

            while (!linked.Token.IsCancellationRequested)
            {
                var res = await udp.ReceiveAsync(linked.Token);
                string text = Encoding.UTF8.GetString(res.Buffer);
                var light = ParseSsdpResponse(text, res.RemoteEndPoint.Address.ToString());
                if (light != null && !discovered.ContainsKey(light.IpAddress))
                {
                    discovered[light.IpAddress] = light;
                }
            }
        }
        catch { }

        return new List<SmartLight>(discovered.Values);
    }

    public async Task<SmartLight?> QueryDeviceAsync(string ipAddress, CancellationToken cancellationToken = default)
    {
        try
        {
            string cmd = $"{{\"id\":{Interlocked.Increment(ref _commandId)},\"method\":\"get_prop\",\"params\":[\"power\",\"bright\",\"ct\",\"rgb\",\"name\",\"model\"]}}\r\n";
            string? resp = await SendTcpCommandAsync(ipAddress, cmd, 1200, cancellationToken);
            if (string.IsNullOrWhiteSpace(resp)) return null;

            using var doc = JsonDocument.Parse(resp);
            if (doc.RootElement.TryGetProperty("result", out var result) && result.ValueKind == JsonValueKind.Array)
            {
                var light = new SmartLight
                {
                    Protocol = LightProtocol.Yeelight,
                    IpAddress = ipAddress,
                    IsOnline = true,
                    ModuleName = "Yeelight Smart Bulb"
                };

                int idx = 0;
                foreach (var item in result.EnumerateArray())
                {
                    string str = item.ValueKind == JsonValueKind.String ? (item.GetString() ?? string.Empty) : item.ToString();
                    if (idx == 0) light.IsOn = str.Equals("on", StringComparison.OrdinalIgnoreCase);
                    else if (idx == 1 && int.TryParse(str, out int bri)) light.Brightness = bri;
                    else if (idx == 2 && int.TryParse(str, out int ct)) light.ColorTemperature = ct;
                    else if (idx == 3 && int.TryParse(str, out int rgb))
                    {
                        light.R = (byte)((rgb >> 16) & 0xFF);
                        light.G = (byte)((rgb >> 8) & 0xFF);
                        light.B = (byte)(rgb & 0xFF);
                    }
                    else if (idx == 4 && !string.IsNullOrWhiteSpace(str)) light.CustomName = str;
                    else if (idx == 5 && !string.IsNullOrWhiteSpace(str)) light.ModuleName = $"Yeelight {str}";
                    idx++;
                }

                return light;
            }
        }
        catch { }

        return null;
    }

    public async Task<bool> SetStateAsync(string ipAddress, bool isOn)
    {
        string p = isOn ? "on" : "off";
        string cmd = $"{{\"id\":{Interlocked.Increment(ref _commandId)},\"method\":\"set_power\",\"params\":[\"{p}\",\"smooth\",500]}}\r\n";
        var res = await SendTcpCommandAsync(ipAddress, cmd);
        return res != null && res.Contains("\"result\":[\"ok\"]");
    }

    public async Task<bool> SetBrightnessAsync(string ipAddress, int brightnessPercent)
    {
        int b = Math.Clamp(brightnessPercent, 1, 100);
        string cmd = $"{{\"id\":{Interlocked.Increment(ref _commandId)},\"method\":\"set_bright\",\"params\":[{b},\"smooth\",500]}}\r\n";
        var res = await SendTcpCommandAsync(ipAddress, cmd);
        return res != null;
    }

    public async Task<bool> SetColorTemperatureAsync(string ipAddress, int kelvin)
    {
        int ct = Math.Clamp(kelvin, 1700, 6500);
        string cmd = $"{{\"id\":{Interlocked.Increment(ref _commandId)},\"method\":\"set_ct_abx\",\"params\":[{ct},\"smooth\",500]}}\r\n";
        var res = await SendTcpCommandAsync(ipAddress, cmd);
        return res != null;
    }

    public async Task<bool> SetRgbColorAsync(string ipAddress, byte r, byte g, byte b)
    {
        int rgb = (r << 16) | (g << 8) | b;
        string cmd = $"{{\"id\":{Interlocked.Increment(ref _commandId)},\"method\":\"set_rgb\",\"params\":[{rgb},\"smooth\",500]}}\r\n";
        var res = await SendTcpCommandAsync(ipAddress, cmd);
        return res != null;
    }

    public async Task<bool> SetSceneAsync(string ipAddress, int sceneId, int? speed = null)
    {
        // Yeelight scene/flow
        string cmd = $"{{\"id\":{Interlocked.Increment(ref _commandId)},\"method\":\"set_scene\",\"params\":[\"color\",16711680,100]}}\r\n";
        var res = await SendTcpCommandAsync(ipAddress, cmd);
        return res != null;
    }

    public Task<bool> SetSpeedAsync(string ipAddress, int speed) => Task.FromResult(true);

    public async Task<bool> PulseLightAsync(string ipAddress)
    {
        // Pulses using color flow (500ms red, 500ms off)
        string cmd = $"{{\"id\":{Interlocked.Increment(ref _commandId)},\"method\":\"start_cf\",\"params\":[2,1,\"500,2,2700,10,500,2,2700,100\"]}}\r\n";
        var res = await SendTcpCommandAsync(ipAddress, cmd);
        return res != null;
    }

    public Task<bool> RebootLightAsync(string ipAddress) => Task.FromResult(false);

    private SmartLight? ParseSsdpResponse(string packet, string senderIp)
    {
        try
        {
            var lines = packet.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var line in lines)
            {
                int colon = line.IndexOf(':');
                if (colon > 0)
                {
                    headers[line.Substring(0, colon).Trim()] = line.Substring(colon + 1).Trim();
                }
            }

            string ip = senderIp;
            if (headers.TryGetValue("Location", out var loc) && loc.StartsWith("yeelight://"))
            {
                var uriPart = loc.Substring("yeelight://".Length);
                int colonIdx = uriPart.IndexOf(':');
                if (colonIdx > 0) ip = uriPart.Substring(0, colonIdx);
            }

            var light = new SmartLight
            {
                Protocol = LightProtocol.Yeelight,
                IpAddress = ip,
                IsOnline = true,
                ModuleName = "Yeelight Bulb"
            };

            if (headers.TryGetValue("model", out var model)) light.ModuleName = $"Yeelight {model}";
            if (headers.TryGetValue("id", out var id)) light.MacAddress = id;
            if (headers.TryGetValue("name", out var name) && !string.IsNullOrWhiteSpace(name)) light.CustomName = name;
            if (headers.TryGetValue("power", out var power)) light.IsOn = power.Equals("on", StringComparison.OrdinalIgnoreCase);
            if (headers.TryGetValue("bright", out var bright) && int.TryParse(bright, out int b)) light.Brightness = b;
            if (headers.TryGetValue("ct", out var ct) && int.TryParse(ct, out int c)) light.ColorTemperature = c;
            if (headers.TryGetValue("rgb", out var rgbStr) && int.TryParse(rgbStr, out int rgb))
            {
                light.R = (byte)((rgb >> 16) & 0xFF);
                light.G = (byte)((rgb >> 8) & 0xFF);
                light.B = (byte)(rgb & 0xFF);
            }

            return light;
        }
        catch { return null; }
    }

    private async Task<string?> SendTcpCommandAsync(string ipAddress, string command, int timeoutMs = 1000, CancellationToken cancellationToken = default)
    {
        try
        {
            using var tcp = new TcpClient();
            using var timeoutCts = new CancellationTokenSource(timeoutMs);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

            await tcp.ConnectAsync(IPAddress.Parse(ipAddress), YeelightPort, linked.Token);

            var stream = tcp.GetStream();
            byte[] bytes = Encoding.UTF8.GetBytes(command);
            await stream.WriteAsync(bytes, 0, bytes.Length, linked.Token);

            byte[] buffer = new byte[2048];
            int read = await stream.ReadAsync(buffer, 0, buffer.Length, linked.Token);
            return read > 0 ? Encoding.UTF8.GetString(buffer, 0, read) : null;
        }
        catch { return null; }
    }
}
