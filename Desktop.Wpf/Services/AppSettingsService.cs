using System;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using SmartSupermarket.POS.Models;
using Wpf.Ui.Appearance;

namespace SmartSupermarket.POS.Services;

public static class AppSettingsService
{
    private static readonly string SettingsDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "SmartSupermarket");

    private static readonly string SettingsFile = Path.Combine(SettingsDir, "pos_settings.json");

    public static PosSettingsModel Current { get; private set; } = Load();

    public static PosSettingsModel Load()
    {
        try
        {
            if (File.Exists(SettingsFile))
            {
                var json = File.ReadAllText(SettingsFile);
                var loaded = JsonSerializer.Deserialize<PosSettingsModel>(json);
                if (loaded != null)
                {
                    Current = loaded;
                    return Current;
                }
            }
        }
        catch { }

        Current = new PosSettingsModel();
        return Current;
    }

    public static (bool Success, string Message) Save(PosSettingsModel settings)
    {
        try
        {
            Directory.CreateDirectory(SettingsDir);
            var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SettingsFile, json);
            Current = settings;
            return (true, "Đã lưu cấu hình quầy thu ngân thành công.");
        }
        catch (Exception ex)
        {
            return (false, $"Không thể lưu cấu hình: {ex.Message}");
        }
    }

    public static (bool Success, string Message) RestoreDefaults()
    {
        var defaults = new PosSettingsModel();
        var res = Save(defaults);
        ApplyTheme(defaults.Theme);
        return res;
    }

    public static void ApplyTheme(string theme)
    {
        bool isDark = string.Equals(theme, "Dark", StringComparison.OrdinalIgnoreCase);
        Current.Theme = isDark ? "Dark" : "Light";

        try
        {
            ApplicationThemeManager.Apply(isDark ? ApplicationTheme.Dark : ApplicationTheme.Light);
        }
        catch { }

        // Update shared SolidColorBrush instances in Application resources for high contrast
        try
        {
            if (Application.Current?.Resources == null) return;
            if (isDark)
            {
                SetBrushColor("AppBackgroundBrush", "#0F172A");
                SetBrushColor("SurfaceBrush", "#1E293B");
                SetBrushColor("SurfaceSecondaryBrush", "#0F172A");
                SetBrushColor("BorderBrush", "#334155");
                SetBrushColor("BorderStrongBrush", "#475569");
                SetBrushColor("TextPrimaryBrush", "#F8FAFC");
                SetBrushColor("TextSecondaryBrush", "#CBD5E1");
                SetBrushColor("TextMutedBrush", "#94A3B8");
                SetBrushColor("SuccessBgBrush", "#064E3B");
                SetBrushColor("WarningBgBrush", "#78350F");
                SetBrushColor("DangerBgBrush", "#7F1D1D");
                SetBrushColor("InfoBgBrush", "#0C4A6E");
            }
            else
            {
                SetBrushColor("AppBackgroundBrush", "#F4F7FB");
                SetBrushColor("SurfaceBrush", "#FFFFFF");
                SetBrushColor("SurfaceSecondaryBrush", "#F8FAFC");
                SetBrushColor("BorderBrush", "#E2E8F0");
                SetBrushColor("BorderStrongBrush", "#CBD5E1");
                SetBrushColor("TextPrimaryBrush", "#0F172A");
                SetBrushColor("TextSecondaryBrush", "#475569");
                SetBrushColor("TextMutedBrush", "#64748B");
                SetBrushColor("SuccessBgBrush", "#ECFDF5");
                SetBrushColor("WarningBgBrush", "#FFFBEB");
                SetBrushColor("DangerBgBrush", "#FEF2F2");
                SetBrushColor("InfoBgBrush", "#E0F2FE");
            }
        }
        catch { }
    }

    private static void SetBrushColor(string key, string hex)
    {
        if (Application.Current?.Resources[key] is SolidColorBrush brush && !brush.IsFrozen)
        {
            brush.Color = (Color)ColorConverter.ConvertFromString(hex);
        }
    }
}
