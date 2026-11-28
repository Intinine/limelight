# Limelight — Universal Smart Lighting Studio for Windows

**Limelight** is a modern, native Windows 11 desktop application designed to discover, control, and harmonize smart lighting across multiple protocols without requiring cloud connections, subscription keys, or proprietary hardware hubs.

Built with **WinUI 3**, **Windows App SDK**, and native **Mica transparency**.

---

## Supported Smart Lighting Standards

Limelight uses a modular, provider-based architecture ([`UniversalLightService.cs`](file:///c:/Users/ankus/Downloads/lightcontrol/Services/UniversalLightService.cs)) that communicates directly with smart lights over your local Wi-Fi:

1. **WiZ Connected** (`WizProvider.cs`)
   - Direct local UDP on port `38899`.
   - Supports all WiZ bulbs, Philips Smart LED with WiZ Connected, downlights, and lightstrips.
   - Complete 33 WiZ factory scenes catalog with dynamic animation speed.
2. **Yeelight / Xiaomi** (`YeelightProvider.cs`)
   - SSDP discovery on multicast `239.255.255.250:1982` + TCP JSON-RPC on port `55443`.
   - Smooth dimming, RGB color flows, and Kelvin temperature (1700K–6500K).
3. **LIFX** (`LifxProvider.cs`)
   - Direct binary UDP protocol on port `56700`.
   - High-precision HSBK color space control and sub-millisecond local latency.
4. **WLED** (`WledProvider.cs`)
   - Direct local HTTP JSON API on port `80`.
   - Addressable LED strip control (NeoPixel, WS2812b, SK6812) with custom RGB segments and 100+ effects.
5. **Philips Hue** (`HueProvider.cs`)
   - Local LAN bridge detection via N-UPnP / SSDP.

---

## Features

- **Multi-Protocol Discovery**: Discover all lights across all protocols with a single scan.
- **Direct Connect by IP**: Automatically probes and identifies the light's protocol when adding manually by IP.
- **Protocol Tag Badges**: Visual badges (`[WiZ]`, `[Yeelight]`, `[LIFX]`, `[WLED]`, `[Hue]`) for every device.
- **Master Controls**: Turn all lights on or off simultaneously, or apply global room dimming.
- **Color Spectrum Studio**: Interactive WinUI 3 `ColorPicker` with hex input, RGB channels, and curated vibrant palette presets.
- **White & Ambiance**: 2000K–6500K Kelvin gradient slider with 6 one-click standard presets (*Candle*, *Warm White*, *Soft White*, *Neutral*, *Daylight*, *Cool*).
- **Scenes & Effects**: Factory dynamic scenes with animation speed sliders.
- **Device Diagnostics**: Hardware module ID, MAC address, firmware version, RSSI Wi-Fi signal, "Identify" pulse, and restart tool.
- **Mica Transparency & Fluent Titlebar**: Native Windows 11 Fluent design with window caption button blending.

---

## Quick Launch

Double-click `run.bat` in the repository folder:
```cmd
run.bat
```
