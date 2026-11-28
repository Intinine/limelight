using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Limelight.Models;
using Limelight.Providers;

namespace Limelight.Services;

public class UniversalLightService
{
    private readonly Dictionary<LightProtocol, ILightProvider> _providers = new();

    public UniversalLightService()
    {
        _providers[LightProtocol.WiZ] = new WizProvider();
        _providers[LightProtocol.Yeelight] = new YeelightProvider();
        _providers[LightProtocol.WLED] = new WledProvider();
        _providers[LightProtocol.LIFX] = new LifxProvider();
        _providers[LightProtocol.PhilipsHue] = new HueProvider();
    }

    public async Task<List<SmartLight>> DiscoverAllAsync(int timeoutMs = 2500, CancellationToken cancellationToken = default)
    {
        var allDiscovered = new Dictionary<string, SmartLight>(StringComparer.OrdinalIgnoreCase);

        var tasks = _providers.Values.Select(async p =>
        {
            try
            {
                var lights = await p.DiscoverAsync(timeoutMs, cancellationToken);
                return lights;
            }
            catch
            {
                return new List<SmartLight>();
            }
        });

        var results = await Task.WhenAll(tasks);
        foreach (var list in results)
        {
            foreach (var light in list)
            {
                if (!allDiscovered.ContainsKey(light.IpAddress))
                {
                    allDiscovered[light.IpAddress] = light;
                }
            }
        }

        return allDiscovered.Values.ToList();
    }

    public async Task<SmartLight?> ProbeDeviceAsync(string ipAddress, LightProtocol? preferred = null, bool fallbackToAll = true, CancellationToken cancellationToken = default)
    {
        if (preferred.HasValue && _providers.TryGetValue(preferred.Value, out var prefProvider))
        {
            try
            {
                var light = await prefProvider.QueryDeviceAsync(ipAddress, cancellationToken);
                if (light != null) return light;
            }
            catch { }

            if (!fallbackToAll)
                return null;
        }

        // Probe all providers in priority order
        var order = new[] { LightProtocol.WiZ, LightProtocol.Yeelight, LightProtocol.WLED, LightProtocol.LIFX, LightProtocol.PhilipsHue };
        foreach (var proto in order)
        {
            if (preferred.HasValue && proto == preferred.Value) continue;

            if (_providers.TryGetValue(proto, out var provider))
            {
                try
                {
                    var light = await provider.QueryDeviceAsync(ipAddress, cancellationToken);
                    if (light != null) return light;
                }
                catch { }
            }
        }

        return null;
    }

    public ILightProvider GetProvider(LightProtocol protocol)
    {
        if (_providers.TryGetValue(protocol, out var provider))
            return provider;
        return _providers[LightProtocol.WiZ];
    }

    public Task<bool> SetStateAsync(SmartLight light, bool isOn)
    {
        return GetProvider(light.Protocol).SetStateAsync(light.IpAddress, isOn);
    }

    public Task<bool> SetBrightnessAsync(SmartLight light, int brightness)
    {
        return GetProvider(light.Protocol).SetBrightnessAsync(light.IpAddress, brightness);
    }

    public Task<bool> SetColorTemperatureAsync(SmartLight light, int kelvin)
    {
        return GetProvider(light.Protocol).SetColorTemperatureAsync(light.IpAddress, kelvin);
    }

    public Task<bool> SetRgbColorAsync(SmartLight light, byte r, byte g, byte b)
    {
        return GetProvider(light.Protocol).SetRgbColorAsync(light.IpAddress, r, g, b);
    }

    public Task<bool> SetSceneAsync(SmartLight light, int sceneId, int? speed = null)
    {
        return GetProvider(light.Protocol).SetSceneAsync(light.IpAddress, sceneId, speed);
    }

    public Task<bool> SetSpeedAsync(SmartLight light, int speed)
    {
        return GetProvider(light.Protocol).SetSpeedAsync(light.IpAddress, speed);
    }

    public Task<bool> PulseLightAsync(SmartLight light)
    {
        return GetProvider(light.Protocol).PulseLightAsync(light.IpAddress);
    }

    public Task<bool> RebootLightAsync(SmartLight light)
    {
        return GetProvider(light.Protocol).RebootLightAsync(light.IpAddress);
    }
}
