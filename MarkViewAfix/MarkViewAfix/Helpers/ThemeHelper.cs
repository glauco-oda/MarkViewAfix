using Microsoft.Win32;

namespace MarkViewAfix.Helpers;

public static class ThemeHelper
{
    // AppsUseLightTheme = 0 → dark, 1 (ou ausente) → light
    public static bool IsWindowsDarkTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        }
        catch
        {
            return false;
        }
    }
}
