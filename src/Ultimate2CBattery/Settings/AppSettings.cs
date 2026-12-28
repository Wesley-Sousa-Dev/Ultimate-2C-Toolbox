using System.IO;
using System.Text.Json;

namespace Ultimate2CBattery;

/// <summary>User preferences, stored in %LOCALAPPDATA%\Ultimate2CBattery\config.json.</summary>
public sealed class AppSettings
{
    public double Top { get; set; } = 130;      // below the NVIDIA and Steam notifications in the top right corner
    public double Right { get; set; } = 24;
    public double Scale { get; set; } = 1.0;
    public int PollSeconds { get; set; } = 30;
    public bool ShowInSteamMenu { get; set; } = true;
    public bool FirstRunDone { get; set; }
    /// <summary>Id of the theme in use (see <see cref="ThemeStore"/>).</summary>
    public string Theme { get; set; } = ThemePresets.Default;
    public PaddleConfig? L4 { get; set; }
    public PaddleConfig? R4 { get; set; }

    public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Ultimate2CBattery");
    public static readonly string Themes = Path.Combine(Folder, "themes");
    static readonly string FilePath = Path.Combine(Folder, "config.json");
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static AppSettings Load()
    {
        try { return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new(); }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return new(); }
    }

    public void Save()
    {
        try { Directory.CreateDirectory(Folder); File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Options)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
