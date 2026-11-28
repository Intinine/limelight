using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Limelight.Models;

namespace Limelight.Services;

public interface IWizService
{
    Task<List<WizLight>> DiscoverLightsAsync(int timeoutMs = 2500, CancellationToken cancellationToken = default);
    Task<WizLight?> QueryDeviceAsync(string ipAddress, CancellationToken cancellationToken = default);
    Task<bool> SetStateAsync(string ipAddress, bool isOn);
    Task<bool> SetBrightnessAsync(string ipAddress, int brightnessPercent);
    Task<bool> SetColorTemperatureAsync(string ipAddress, int kelvin);
    Task<bool> SetRgbColorAsync(string ipAddress, byte r, byte g, byte b);
    Task<bool> SetSceneAsync(string ipAddress, int sceneId, int? speed = null);
    Task<bool> SetSpeedAsync(string ipAddress, int speed);
    Task<bool> PulseLightAsync(string ipAddress);
    Task<bool> RebootLightAsync(string ipAddress);
}
