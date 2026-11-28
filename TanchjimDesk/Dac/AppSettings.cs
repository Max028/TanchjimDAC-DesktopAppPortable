using System.IO;
using System.Text.Json;

namespace TanchjimDesk.Dac;

/// <summary>Persisted user settings. Portable: lives next to the exe when that folder is writable.</summary>
public sealed class AppSettings
{
    public int MaxVolumeIndex { get; set; } = 60;
    /// <summary>UI language code (one of Languages); empty follows the Windows display language.</summary>
    public string Language { get; set; } = "";

    /// <summary>Closing the window keeps the app running in the notification area.</summary>
    public bool CloseToTray { get; set; }
    /// <summary>System-wide Ctrl+Alt+Up/Down change the DAC volume.</summary>
    public bool VolumeHotkeys { get; set; }

    /// <summary>Order matches the arguments of L.T.</summary>
    public static readonly string[] Languages = { "it", "en", "zh", "ja", "fr", "de", "es", "pt" };

    static string FilePath => Path.Combine(DataFolder, "settings.json");

    public static readonly string DataFolder = ResolveDataFolder();

    public static AppSettings Load()
    {
        try
        {
            var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllBytes(FilePath)) ?? new AppSettings();
            s.MaxVolumeIndex = Math.Clamp(s.MaxVolumeIndex, 10, 60);
            if (!Languages.Contains(s.Language)) s.Language = "";
            return s;
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(DataFolder);
        var temp = FilePath + ".tmp";
        File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(this, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, FilePath, overwrite: true);
    }

    static string ResolveDataFolder()
    {
        var portable = Path.Combine(AppContext.BaseDirectory, "TanchjimData");
        try
        {
            Directory.CreateDirectory(portable);
            var probe = Path.Combine(portable, ".write-test");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return portable;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TanchjimDesk");
        }
    }
}
