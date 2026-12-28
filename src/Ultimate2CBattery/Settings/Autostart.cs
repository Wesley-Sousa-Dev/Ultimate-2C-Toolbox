using Microsoft.Win32;

namespace Ultimate2CBattery;

/// <summary>"Start with Windows" for the current user, through the Run registry key.</summary>
public static class Autostart
{
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "Ultimate2CBattery";
    public static bool Enabled
    {
        get { using var k = Registry.CurrentUser.OpenSubKey(Key); return k?.GetValue(Name) is string; }
        set
        {
            using var k = Registry.CurrentUser.CreateSubKey(Key);
            if (value) k.SetValue(Name, $"\"{Environment.ProcessPath}\""); else k.DeleteValue(Name, false);
        }
    }

    public static void Set(string exe) { using var k = Registry.CurrentUser.CreateSubKey(Key); k.SetValue(Name, $"\"{exe}\""); }
}
