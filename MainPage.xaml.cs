using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using Limelight.Models;
using Limelight.ViewModels;

namespace Limelight;

public sealed partial class MainPage : Page
{
    public MainViewModel ViewModel { get; }
    private SmartLight? _observedLight;

    public MainPage()
    {
        ViewModel = new MainViewModel();
        InitializeComponent();

        Loaded += MainPage_Loaded;
    }

    private void MainPage_Loaded(object sender, RoutedEventArgs e)
    {
        ViewModel.PropertyChanged += (s, args) =>
        {
            if (args.PropertyName == nameof(ViewModel.SelectedLight))
            {
                HookSelectedLight();
                UpdateBrightnessCapsuleVisual();
                UpdateTempCapsuleVisual();
            }
        };

        HookSelectedLight();
        UpdateBrightnessCapsuleVisual();
        UpdateTempCapsuleVisual();
    }

    private void HookSelectedLight()
    {
        if (_observedLight != null)
        {
            _observedLight.PropertyChanged -= ObservedLight_PropertyChanged;
        }
        _observedLight = ViewModel.SelectedLight;
        if (_observedLight != null)
        {
            _observedLight.PropertyChanged += ObservedLight_PropertyChanged;
        }
    }

    private void ObservedLight_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SmartLight.Brightness))
        {
            DispatcherQueue.TryEnqueue(UpdateBrightnessCapsuleVisual);
        }
        else if (e.PropertyName == nameof(SmartLight.ColorTemperature))
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                UpdateBrightnessCapsuleVisual();
                UpdateTempCapsuleVisual();
            });
        }
        else if (e.PropertyName == nameof(SmartLight.ActiveColor) ||
                 e.PropertyName == nameof(SmartLight.R) ||
                 e.PropertyName == nameof(SmartLight.G) ||
                 e.PropertyName == nameof(SmartLight.B) ||
                 e.PropertyName == nameof(SmartLight.CurrentMode) ||
                 e.PropertyName == nameof(SmartLight.IsOn))
        {
            DispatcherQueue.TryEnqueue(UpdateBrightnessCapsuleVisual);
        }
    }

    private void CloseSettings_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.IsSettingsOpen = false;
    }

    private void LightItemToggleSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleSwitch ts && ts.DataContext is SmartLight light && ts.IsOn != light.IsOn)
        {
            _ = ViewModel.SetLightPowerAsync(light, ts.IsOn);
        }
    }

    // --- Light Tiles Drag-to-Reorder & Presets ---
    private async void LightsListView_DragItemsCompleted(ListViewBase sender, DragItemsCompletedEventArgs args)
    {
        await ViewModel.SaveDevicesAsync();
        ViewModel.ShowInfoBar("Light order updated and saved.");
    }

    private void LightTile_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.ContextFlyout is MenuFlyout flyout)
        {
            flyout.ShowAt(fe);
            e.Handled = true;
        }
    }

    private void LightTile_Holding(object sender, HoldingRoutedEventArgs e)
    {
        if (e.HoldingState == Microsoft.UI.Input.HoldingState.Started && sender is FrameworkElement fe && fe.ContextFlyout is MenuFlyout flyout)
        {
            flyout.ShowAt(fe);
            e.Handled = true;
        }
    }

    private void TileMoreButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement btn)
        {
            DependencyObject? current = btn;
            while (current != null && !(current is Grid g && g.ContextFlyout != null))
            {
                current = VisualTreeHelper.GetParent(current);
            }
            if (current is Grid parentGrid && parentGrid.ContextFlyout is MenuFlyout flyout)
            {
                flyout.ShowAt(btn);
            }
        }
    }

    private async void TileMoveUp_Click(object sender, RoutedEventArgs e)
    {
        SmartLight? light = (sender as FrameworkElement)?.DataContext as SmartLight ?? ViewModel.SelectedLight;
        if (light != null)
        {
            await ViewModel.MoveLightUpAsync(light);
        }
    }

    private async void TileMoveDown_Click(object sender, RoutedEventArgs e)
    {
        SmartLight? light = (sender as FrameworkElement)?.DataContext as SmartLight ?? ViewModel.SelectedLight;
        if (light != null)
        {
            await ViewModel.MoveLightDownAsync(light);
        }
    }

    private async void TilePulse_Click(object sender, RoutedEventArgs e)
    {
        SmartLight? light = (sender as FrameworkElement)?.DataContext as SmartLight ?? ViewModel.SelectedLight;
        if (light != null)
        {
            await ViewModel.PulseLightAsync(light);
        }
    }

    private async void TileRemove_Click(object sender, RoutedEventArgs e)
    {
        SmartLight? light = (sender as FrameworkElement)?.DataContext as SmartLight ?? ViewModel.SelectedLight;
        if (light != null)
        {
            await ViewModel.RemoveLightAsync(light);
        }
    }

    private void ColorWheelButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && ColorWheelFlyout != null)
        {
            ColorWheelFlyout.ShowAt(fe);
        }
    }

    // --- Emoji-Style Light Icon Picker Interactions ---
    private SmartLight? _targetLightForIconPicker;

    private void LightIconButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement btn && btn.DataContext is SmartLight light)
        {
            OpenIconPicker(light, btn);
        }
    }

    private void HeaderLightIconButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement btn && ViewModel.SelectedLight != null)
        {
            OpenIconPicker(ViewModel.SelectedLight, btn);
        }
    }

    private void OpenIconPicker(SmartLight light, FrameworkElement anchor)
    {
        _targetLightForIconPicker = light;
        HighlightSelectedIconInPicker(light.IconType);
        LightIconPickerFlyout?.ShowAt(anchor);
    }

    private void HighlightSelectedIconInPicker(string? currentIconId)
    {
        if (IconPickerGrid == null) return;
        string activeId = string.IsNullOrEmpty(currentIconId) ? LightIcons.DefaultIconId : currentIconId;

        foreach (var child in IconPickerGrid.Children)
        {
            if (child is Button b && b.Tag is string tag)
            {
                bool isMatch = string.Equals(tag, activeId, StringComparison.OrdinalIgnoreCase);
                if (isMatch)
                {
                    b.BorderBrush = (Brush)Application.Current.Resources["AccentFillColorDefaultBrush"];
                    b.BorderThickness = new Thickness(2);
                    b.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(45, 124, 77, 255));
                }
                else
                {
                    b.BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
                    b.BorderThickness = new Thickness(1);
                    b.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
                }
            }
        }
    }

    private async void IconPickerItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement elem && elem.Tag is string iconId && _targetLightForIconPicker != null)
        {
            _targetLightForIconPicker.IconType = iconId;
            HighlightSelectedIconInPicker(iconId);
            await ViewModel.SaveDevicesAsync();
            LightIconPickerFlyout?.Hide();
        }
    }

    // --- Modern Track Slider Interactions (Brightness & Temperature) ---
    private bool _isDraggingBrightness = false;
    private bool _isDraggingTemp = false;

    private void BrightnessCapsule_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateBrightnessCapsuleVisual();
    }

    private void TempCapsule_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateTempCapsuleVisual();
    }

    private void UpdateBrightnessCapsuleVisual()
    {
        if (ViewModel.SelectedLight == null || BrightnessCapsule == null || BrightnessFillBar == null) return;
        double w = BrightnessCapsule.ActualWidth;
        if (w <= 0) w = 360;
        double percent = Math.Clamp(ViewModel.SelectedLight.Brightness / 100.0, 0.0, 1.0);
        double fillWidth = Math.Max(0, w * percent);
        BrightnessFillBar.Width = fillWidth;

        // Position circular thumb
        if (BrightnessThumb != null)
        {
            double thumbLeft = Math.Clamp(fillWidth - 11, 0, Math.Max(0, w - 22));
            Canvas.SetLeft(BrightnessThumb, thumbLeft);
        }

        // Dynamically tint the fill bar to the light's current active color without allocating a new brush every frame
        var color = ViewModel.SelectedLight.ActiveColor;
        if (BrightnessFillBar.Background is SolidColorBrush existingBrush)
        {
            existingBrush.Color = color;
        }
        else
        {
            BrightnessFillBar.Background = new SolidColorBrush(color);
        }
    }

    private void UpdateTempCapsuleVisual()
    {
        if (ViewModel.SelectedLight == null || TempCapsule == null || TempThumbBar == null) return;
        double w = TempCapsule.ActualWidth;
        if (w <= 0) w = 360;
        double kelvin = Math.Clamp(ViewModel.SelectedLight.ColorTemperature, 2000, 6500);
        double ratio = (kelvin - 2000.0) / (6500.0 - 2000.0);
        // ratio 0 is left (2000K), ratio 1 is right (6500K)
        double thumbLeft = Math.Clamp((w * ratio) - 11, 0, Math.Max(0, w - 22));
        Canvas.SetLeft(TempThumbBar, thumbLeft);
    }

    private void BrightnessCapsule_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        _isDraggingBrightness = true;
        BrightnessCapsule.CapturePointer(e.Pointer);
        ApplyBrightnessFromPointer(e.GetCurrentPoint(BrightnessCapsule).Position.X);
    }

    private void BrightnessCapsule_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_isDraggingBrightness)
        {
            ApplyBrightnessFromPointer(e.GetCurrentPoint(BrightnessCapsule).Position.X);
        }
    }

    private void BrightnessCapsule_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (_isDraggingBrightness)
        {
            _isDraggingBrightness = false;
            BrightnessCapsule.ReleasePointerCapture(e.Pointer);
        }
    }

    private void BrightnessCapsule_PointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        _isDraggingBrightness = false;
    }

    private void BrightnessCapsule_PointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        if (ViewModel.SelectedLight == null) return;
        int delta = e.GetCurrentPoint(BrightnessCapsule).Properties.MouseWheelDelta;
        int step = delta > 0 ? 5 : -5;
        int newVal = Math.Clamp(ViewModel.SelectedLight.Brightness + step, 1, 100);
        ViewModel.OnBrightnessSliderChanged(ViewModel.SelectedLight, newVal);
        UpdateBrightnessCapsuleVisual();
    }

    private void ApplyBrightnessFromPointer(double x)
    {
        if (ViewModel.SelectedLight == null) return;
        double w = BrightnessCapsule.ActualWidth;
        if (w <= 0) return;
        double ratio = Math.Clamp(x / w, 0.01, 1.0);
        int b = (int)Math.Round(ratio * 100.0);
        ViewModel.OnBrightnessSliderChanged(ViewModel.SelectedLight, b);
        UpdateBrightnessCapsuleVisual();
    }

    private void TempCapsule_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        _isDraggingTemp = true;
        TempCapsule.CapturePointer(e.Pointer);
        ApplyTempFromPointer(e.GetCurrentPoint(TempCapsule).Position.X);
    }

    private void TempCapsule_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_isDraggingTemp)
        {
            ApplyTempFromPointer(e.GetCurrentPoint(TempCapsule).Position.X);
        }
    }

    private void TempCapsule_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (_isDraggingTemp)
        {
            _isDraggingTemp = false;
            TempCapsule.ReleasePointerCapture(e.Pointer);
        }
    }

    private void TempCapsule_PointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        _isDraggingTemp = false;
    }

    private void TempCapsule_PointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        if (ViewModel.SelectedLight == null) return;
        int delta = e.GetCurrentPoint(TempCapsule).Properties.MouseWheelDelta;
        int step = delta > 0 ? 100 : -100;
        int newVal = Math.Clamp(ViewModel.SelectedLight.ColorTemperature + step, 2000, 6500);
        ViewModel.OnColorTemperatureChanged(ViewModel.SelectedLight, newVal);
        UpdateTempCapsuleVisual();
    }

    private void ApplyTempFromPointer(double x)
    {
        if (ViewModel.SelectedLight == null) return;
        double w = TempCapsule.ActualWidth;
        if (w <= 0) return;
        double ratio = Math.Clamp(x / w, 0.0, 1.0);
        int kelvin = (int)Math.Round(2000.0 + ratio * 4500.0);
        kelvin = (kelvin / 50) * 50;
        kelvin = Math.Clamp(kelvin, 2000, 6500);
        ViewModel.OnColorTemperatureChanged(ViewModel.SelectedLight, kelvin);
        UpdateTempCapsuleVisual();
    }

    private void MainColorPicker_ColorChanged(ColorPicker sender, ColorChangedEventArgs args)
    {
        if (ViewModel.SelectedLight != null)
        {
            Color c = args.NewColor;
            var light = ViewModel.SelectedLight;
            if (c.R == light.R && c.G == light.G && c.B == light.B)
                return;

            ViewModel.OnRgbColorChanged(light, c.R, c.G, c.B);
        }
    }

    private void PresetColor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string hex && ViewModel.SelectedLight != null)
        {
            try
            {
                string cleanHex = hex.TrimStart('#');
                if (cleanHex.Length == 8) cleanHex = cleanHex.Substring(2);
                if (cleanHex.Length == 6)
                {
                    byte r = Convert.ToByte(cleanHex.Substring(0, 2), 16);
                    byte g = Convert.ToByte(cleanHex.Substring(2, 2), 16);
                    byte b = Convert.ToByte(cleanHex.Substring(4, 2), 16);
                    ViewModel.OnRgbColorChanged(ViewModel.SelectedLight, r, g, b);
                    MainColorPicker.Color = Color.FromArgb(255, r, g, b);
                }
            }
            catch { }
        }
    }

    private void PresetTemp_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tempStr && int.TryParse(tempStr, out int temp) && ViewModel.SelectedLight != null)
        {
            ViewModel.OnColorTemperatureChanged(ViewModel.SelectedLight, temp);
        }
    }

    private async void SaveRename_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedLight != null)
        {
            await ViewModel.SaveDevicesAsync();
            ViewModel.ShowInfoBar($"Renamed light to {ViewModel.SelectedLight.DisplayName}");
        }
    }

    private void AllBrightnessSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        int newVal = (int)e.NewValue;
        if (newVal != ViewModel.AllLightsBrightness)
        {
            ViewModel.OnAllBrightnessChanged(newVal);
        }
    }
}
