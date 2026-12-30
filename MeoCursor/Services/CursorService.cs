using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace MeoCursor.Services;

internal static class CursorService
{
    private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Settings = @"Software\MeoCursor";

    public static string? Selected => Registry.GetValue(@"HKEY_CURRENT_USER\" + Settings, "Cat", null) as string;
    public static bool AutoStart => Registry.GetValue(@"HKEY_CURRENT_USER\" + Run, "MeoCursor", null) != null;

    public static void Apply(string cat, bool autoStart)
    {
        using var settings = Registry.CurrentUser.CreateSubKey(Settings);
        using var run = Registry.CurrentUser.CreateSubKey(Run);
        string file = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.cur");
        File.WriteAllBytes(file, YarnCursor.Create());
        try
        {
            IntPtr handle = LoadCursorFromFile(file);
            if (handle == IntPtr.Zero || !SetSystemCursor(handle, 32512))
                throw new Win32Exception();
            settings.SetValue("Cat", cat);
            if (autoStart)
                run.SetValue("MeoCursor", $"\"{Environment.ProcessPath}\" --startup");
            else
                run.DeleteValue("MeoCursor", false);
        }
        finally
        {
            File.Delete(file);
        }
    }

    public static void Restore()
    {
        using var settings = Registry.CurrentUser.CreateSubKey(Settings);
        using var run = Registry.CurrentUser.CreateSubKey(Run);
        if (!SystemParametersInfo(0x57, 0, IntPtr.Zero, 0))
            throw new Win32Exception();
        settings.DeleteValue("Cat", false);
        run.DeleteValue("MeoCursor", false);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadCursorFromFile(string file);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetSystemCursor(IntPtr cursor, uint id);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfo(uint action, uint param, IntPtr data, uint flags);
}
