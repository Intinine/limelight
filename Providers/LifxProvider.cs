using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Limelight.Models;

namespace Limelight.Providers;

public class LifxProvider : ILightProvider
{
    public const int LifxPort = 56700;

    public LightProtocol Protocol => LightProtocol.LIFX;
    public string ProtocolName => "LIFX";

    public async Task<List<SmartLight>> DiscoverAsync(int timeoutMs = 2000, CancellationToken cancellationToken = default)
    {
        var discoveredIps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            using var udp = new UdpClient();
            udp.EnableBroadcast = true;
            udp.Client.Bind(new IPEndPoint(IPAddress.Any, 0));

            // LIFX GetService (type 2) packet (36 bytes)
            byte[] packet = CreateLifxHeader(packetType: 2, payloadLength: 0, tagged: true);
            var ep = new IPEndPoint(IPAddress.Broadcast, LifxPort);
            await udp.SendAsync(packet, packet.Length, ep);

            using var cts = new CancellationTokenSource(timeoutMs);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, cts.Token);

            while (!linked.Token.IsCancellationRequested)
            {
                var res = await udp.ReceiveAsync(linked.Token);
                discoveredIps.Add(res.RemoteEndPoint.Address.ToString());
            }
        }
        catch { }

        var queryTasks = new List<Task<SmartLight?>>();
        foreach (var ip in discoveredIps)
        {
            queryTasks.Add(QueryDeviceAsync(ip, cancellationToken));
        }

        var results = await Task.WhenAll(queryTasks);
        var discovered = new List<SmartLight>();
        foreach (var light in results)
        {
            if (light != null) discovered.Add(light);
        }

        return discovered;
    }

    public async Task<SmartLight?> QueryDeviceAsync(string ipAddress, CancellationToken cancellationToken = default)
    {
        try
        {
            // Send Get (type 101) to bulb
            byte[] packet = CreateLifxHeader(packetType: 101, payloadLength: 0, tagged: false);
            byte[]? resp = await SendUdpAsync(ipAddress, packet, 1000, cancellationToken);
            if (resp == null || resp.Length < 40) return null;

            // Packet type 107 (State): payload has hue (2), sat (2), bri (2), kelvin (2), dim (2), power (2), label (32)
            using var ms = new MemoryStream(resp);
            using var br = new BinaryReader(ms);
            ms.Seek(8, SeekOrigin.Begin);
            byte[] macBytes = br.ReadBytes(6);
            string mac = string.Join(":", Array.ConvertAll(macBytes, b => b.ToString("x2")));

            ms.Seek(32, SeekOrigin.Begin);
            ushort msgType = br.ReadUInt16();

            if (msgType == 107) // State packet
            {
                ms.Seek(36, SeekOrigin.Begin);
                ushort hue = br.ReadUInt16();
                ushort sat = br.ReadUInt16();
                ushort bri = br.ReadUInt16();
                ushort kelvin = br.ReadUInt16();
                ms.Seek(46, SeekOrigin.Begin);
                ushort power = br.ReadUInt16();
                byte[] labelBytes = br.ReadBytes(32);
                string label = System.Text.Encoding.UTF8.GetString(labelBytes).TrimEnd('\0');

                var rgb = HsbToRgb(hue / 65535.0 * 360.0, sat / 65535.0, bri / 65535.0);

                return new SmartLight
                {
                    Protocol = LightProtocol.LIFX,
                    IpAddress = ipAddress,
                    MacAddress = mac,
                    ModuleName = "LIFX Smart Light",
                    CustomName = string.IsNullOrWhiteSpace(label) ? "LIFX Light" : label,
                    IsOnline = true,
                    IsOn = power > 0,
                    Brightness = Math.Clamp((int)Math.Round((bri / 65535.0) * 100), 1, 100),
                    ColorTemperature = Math.Clamp((int)kelvin, 2000, 9000),
                    R = rgb.R,
                    G = rgb.G,
                    B = rgb.B,
                    CurrentMode = sat > 1000 ? "Color" : "Temperature"
                };
            }
        }
        catch { }

        return null;
    }

    public async Task<bool> SetStateAsync(string ipAddress, bool isOn)
    {
        // SetPower (type 117): payload = power (uint16: 0 or 65535), duration (uint32 ms)
        ushort level = isOn ? (ushort)65535 : (ushort)0;
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);
        bw.Write(level);
        bw.Write((uint)300); // 300ms transition

        byte[] header = CreateLifxHeader(packetType: 117, payloadLength: (ushort)ms.Length, tagged: false);
        byte[] fullPacket = Combine(header, ms.ToArray());

        var resp = await SendUdpAsync(ipAddress, fullPacket);
        return resp != null;
    }

    public async Task<bool> SetBrightnessAsync(string ipAddress, int brightnessPercent)
    {
        var light = await QueryDeviceAsync(ipAddress);
        if (light == null) return false;

        ushort bri = (ushort)Math.Clamp((brightnessPercent / 100.0) * 65535, 0, 65535);
        var (h, s, v) = RgbToHsb(light.R, light.G, light.B);
        ushort hue = (ushort)((h / 360.0) * 65535);
        ushort sat = (ushort)(s * 65535);
        return await SendSetColorAsync(ipAddress, 0, hue, sat, bri, (ushort)light.ColorTemperature);
    }

    public async Task<bool> SetColorTemperatureAsync(string ipAddress, int kelvin)
    {
        ushort k = (ushort)Math.Clamp(kelvin, 2000, 9000);
        return await SendSetColorAsync(ipAddress, 0, 0, 0, 65535, k);
    }

    public async Task<bool> SetRgbColorAsync(string ipAddress, byte r, byte g, byte b)
    {
        var (h, s, v) = RgbToHsb(r, g, b);
        ushort hue = (ushort)((h / 360.0) * 65535);
        ushort sat = (ushort)(s * 65535);
        ushort bri = (ushort)(v * 65535);
        return await SendSetColorAsync(ipAddress, 0, hue, sat, bri, 3500);
    }

    public Task<bool> SetSceneAsync(string ipAddress, int sceneId, int? speed = null) => Task.FromResult(true);
    public Task<bool> SetSpeedAsync(string ipAddress, int speed) => Task.FromResult(true);

    public async Task<bool> PulseLightAsync(string ipAddress)
    {
        // Quick toggle off then on
        await SetStateAsync(ipAddress, false);
        await Task.Delay(250);
        await SetStateAsync(ipAddress, true);
        return true;
    }

    public Task<bool> RebootLightAsync(string ipAddress) => Task.FromResult(false);

    private async Task<bool> SendSetColorAsync(string ipAddress, byte reserved, ushort hue, ushort sat, ushort bri, ushort kelvin)
    {
        // SetColor (type 102): reserved (1), hue (2), sat (2), bri (2), kelvin (2), duration (4)
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);
        bw.Write(reserved);
        bw.Write(hue);
        bw.Write(sat);
        bw.Write(bri);
        bw.Write(kelvin);
        bw.Write((uint)300); // 300ms transition

        byte[] header = CreateLifxHeader(packetType: 102, payloadLength: (ushort)ms.Length, tagged: false);
        byte[] packet = Combine(header, ms.ToArray());
        var res = await SendUdpAsync(ipAddress, packet);
        return res != null;
    }

    private byte[] CreateLifxHeader(ushort packetType, ushort payloadLength, bool tagged)
    {
        ushort totalSize = (ushort)(36 + payloadLength);
        byte[] header = new byte[36];
        using var ms = new MemoryStream(header);
        using var bw = new BinaryWriter(ms);

        // Frame
        bw.Write(totalSize);
        ushort originAndTagged = (ushort)(tagged ? 0x3400 : 0x1400); // protocol 1024 + tagged
        bw.Write(originAndTagged);
        bw.Write((uint)12345); // source

        // Frame Address (target: 8 bytes 0 = all/broadcast, reserved 6, ack/res 1, seq 1)
        bw.Write((ulong)0);
        bw.Write(new byte[6]);
        bw.Write((byte)0); // ack/res
        bw.Write((byte)1); // seq

        // Protocol Header
        bw.Write((ulong)0); // reserved
        bw.Write(packetType);
        bw.Write((ushort)0); // reserved

        return header;
    }

    private async Task<byte[]?> SendUdpAsync(string ipAddress, byte[] data, int timeoutMs = 800, CancellationToken cancellationToken = default)
    {
        try
        {
            using var udp = new UdpClient();
            var ep = new IPEndPoint(IPAddress.Parse(ipAddress), LifxPort);
            await udp.SendAsync(data, data.Length, ep);

            using var cts = new CancellationTokenSource(timeoutMs);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, cts.Token);

            var res = await udp.ReceiveAsync(linked.Token);
            return res.Buffer;
        }
        catch { return null; }
    }

    private static byte[] Combine(byte[] a, byte[] b)
    {
        byte[] c = new byte[a.Length + b.Length];
        Buffer.BlockCopy(a, 0, c, 0, a.Length);
        Buffer.BlockCopy(b, 0, c, a.Length, b.Length);
        return c;
    }

    private static (double H, double S, double B) RgbToHsb(byte r, byte g, byte b)
    {
        double rd = r / 255.0, gd = g / 255.0, bd = b / 255.0;
        double max = Math.Max(rd, Math.Max(gd, bd));
        double min = Math.Min(rd, Math.Min(gd, bd));
        double delta = max - min;

        double h = 0;
        if (delta != 0)
        {
            if (max == rd) h = 60 * (((gd - bd) / delta) % 6);
            else if (max == gd) h = 60 * (((bd - rd) / delta) + 2);
            else h = 60 * (((rd - gd) / delta) + 4);
            if (h < 0) h += 360;
        }

        double s = max == 0 ? 0 : delta / max;
        return (h, s, max);
    }

    private static (byte R, byte G, byte B) HsbToRgb(double hue, double saturation, double brightness)
    {
        int hi = Convert.ToInt32(Math.Floor(hue / 60)) % 6;
        double f = hue / 60 - Math.Floor(hue / 60);

        brightness *= 255;
        byte v = (byte)brightness;
        byte p = (byte)(brightness * (1 - saturation));
        byte q = (byte)(brightness * (1 - f * saturation));
        byte t = (byte)(brightness * (1 - (1 - f) * saturation));

        return hi switch
        {
            0 => (v, t, p),
            1 => (q, v, p),
            2 => (p, v, t),
            3 => (p, q, v),
            4 => (t, p, v),
            _ => (v, p, q)
        };
    }
}
