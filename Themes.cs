// Starlit Jump List Order - colour themes.
// Window.xaml names its colours by key ("Panel", "TextDim"...); this file gives each key a value for
// each theme. To add a theme, add a palette with the same keys and a button in Window.xaml.

using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace StarlitJump
{
    public enum ThemeChoice { System, Light, Dark, Nebula }

    public sealed class Palette
    {
        public bool IsDark;
        public string Font;
        public string Caption;          // title bar colour
        public string CaptionText;
        public string[,] Colors;        // key, "#RRGGBB" or "#from>#to" for a left-to-right blend
    }

    public static class Themes
    {
        private const string SystemFont = "Segoe UI Variable Text, Segoe UI";

        public static readonly Palette Light = new Palette
        {
            IsDark = false, Font = SystemFont, Caption = "#F3F3F3", CaptionText = "#1B1B1B",
            Colors = new string[,]
            {
                { "Bg", "#F3F3F3" }, { "Panel", "#FFFFFF" }, { "Edge", "#DDDDDD" }, { "Field", "#FFFFFF" }, { "FieldEdge", "#8A8A8A" },
                { "Text", "#1B1B1B" }, { "TextDim", "#5A5A5A" }, { "Hint", "#6B6B6B" }, { "Heading", "#0F5CA8" },
                { "Hover", "#F0F0F0" }, { "Selection", "#CDE3F8" }, { "SelText", "#1B1B1B" }, { "SelDim", "#3F4B57" },
                { "Button", "#F9F9F9" }, { "ButtonEdge", "#C4C4C4" }, { "Glow", "#000000" }, { "Glyph", "#3A3A3A" }, { "Grip", "#8A8A8A" },
                { "Accent", "#0F6CBD" }, { "AccentEdge", "#0F5CA8" }, { "OnAccent", "#FFFFFF" }, { "Focus", "#0F6CBD" },
                { "Caret", "#1B1B1B" }, { "TextSelection", "#0F6CBD" },
                { "Thumb", "#C2C2C2" }, { "ThumbHover", "#9A9A9A" }, { "ThumbDrag", "#7A7A7A" },
                { "Danger", "#C4262E" }, { "DangerCross", "#A4161E" },
                { "TipBack", "#FFFFFF" }, { "TipEdge", "#C4C4C4" },
                { "TopLine", "#0F6CBD" }, { "HeadingLine", "#DDDDDD" },
                { "Good", "#0E7038" }, { "Bad", "#B3202A" }, { "Note", "#855400" }
            }
        };

        public static readonly Palette Dark = new Palette
        {
            IsDark = true, Font = SystemFont, Caption = "#1F1F1F", CaptionText = "#F2F2F2",
            Colors = new string[,]
            {
                { "Bg", "#1F1F1F" }, { "Panel", "#2A2A2A" }, { "Edge", "#3B3B3B" }, { "Field", "#1C1C1C" }, { "FieldEdge", "#7A7A7A" },
                { "Text", "#F2F2F2" }, { "TextDim", "#B5B5B5" }, { "Hint", "#9A9A9A" }, { "Heading", "#7DB8F0" },
                { "Hover", "#353535" }, { "Selection", "#1D4E7E" }, { "SelText", "#FFFFFF" }, { "SelDim", "#C9DCEE" },
                { "Button", "#363636" }, { "ButtonEdge", "#4C4C4C" }, { "Glow", "#FFFFFF" }, { "Glyph", "#D6D6D6" }, { "Grip", "#858585" },
                { "Accent", "#1F6FBF" }, { "AccentEdge", "#4A94DE" }, { "OnAccent", "#FFFFFF" }, { "Focus", "#6CB2F2" },
                { "Caret", "#F2F2F2" }, { "TextSelection", "#1F6FBF" },
                { "Thumb", "#555555" }, { "ThumbHover", "#6F6F6F" }, { "ThumbDrag", "#8C8C8C" },
                { "Danger", "#E5646C" }, { "DangerCross", "#FFFFFF" },
                { "TipBack", "#2F2F2F" }, { "TipEdge", "#565656" },
                { "TopLine", "#1F6FBF" }, { "HeadingLine", "#454545" },
                { "Good", "#74D195" }, { "Bad", "#FF9096" }, { "Note", "#EFC56E" }
            }
        };

        public static readonly Palette Nebula = new Palette
        {
            IsDark = true, Font = "Lato, Segoe UI", Caption = "#080811", CaptionText = "#E0E3F5",
            Colors = new string[,]
            {
                { "Bg", "#080811" }, { "Panel", "#121121" }, { "Edge", "#24233F" }, { "Field", "#080811" }, { "FieldEdge", "#29294D" },
                { "Text", "#E0E3F5" }, { "TextDim", "#8C91B8" }, { "Hint", "#7F85B2" }, { "Heading", "#AD94FF" },
                { "Hover", "#1C1B32" }, { "Selection", "#3C3594" }, { "SelText", "#F5F6FF" }, { "SelDim", "#C2CCFF" },
                { "Button", "#1C1B32" }, { "ButtonEdge", "#29294D" }, { "Glow", "#FFFFFF" }, { "Glyph", "#C2CCFF" }, { "Grip", "#6B70A0" },
                { "Accent", "#6659FF" }, { "AccentEdge", "#8C8CFF" }, { "OnAccent", "#FFFFFF" }, { "Focus", "#8C8CFF" },
                { "Caret", "#8CE0FF" }, { "TextSelection", "#6659FF" },
                { "Thumb", "#29294D" }, { "ThumbHover", "#3C3594" }, { "ThumbDrag", "#6659FF" },
                { "Danger", "#F2598C" }, { "DangerCross", "#FFFFFF" },
                { "TipBack", "#121121" }, { "TipEdge", "#3C3594" },
                { "TopLine", "#3885FF>#C757F2" }, { "HeadingLine", "#3885FF>#6E3C93" },
                { "Good", "#6BD999" }, { "Bad", "#F2598C" }, { "Note", "#E8C27A" }
            }
        };

        // Windows' own light or dark setting for apps. Light when it has never been set, as Windows does.
        public static bool WindowsUsesDark()
        {
            try
            {
                object value = Microsoft.Win32.Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
                return value is int && (int)value == 0;
            }
            catch { return false; }
        }

        public static Palette Resolve(ThemeChoice choice, bool windowsUsesDark)
        {
            if (choice == ThemeChoice.Light) return Light;
            if (choice == ThemeChoice.Dark) return Dark;
            if (choice == ThemeChoice.Nebula) return Nebula;
            return windowsUsesDark ? Dark : Light;
        }

        public static Color ParseColor(string text)
        {
            int value = Convert.ToInt32(text.Substring(1), 16);
            return Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
        }

        private static Brush MakeBrush(string text)
        {
            Brush brush;
            int split = text.IndexOf('>');
            if (split < 0)
                brush = new SolidColorBrush(ParseColor(text));
            else
                brush = new LinearGradientBrush(ParseColor(text.Substring(0, split)), ParseColor(text.Substring(split + 1)), new Point(0, 0), new Point(1, 0));
            brush.Freeze();
            return brush;
        }

        // Puts a palette into effect. Everything in the window that names a key changes at once.
        public static void Apply(Palette palette, ResourceDictionary target)
        {
            for (int i = 0; i < palette.Colors.GetLength(0); i++)
                target[palette.Colors[i, 0]] = MakeBrush(palette.Colors[i, 1]);
            target["UiFont"] = new FontFamily(palette.Font);
        }

        // ---- remembering the choice

        private static string SettingsFile() { return Path.Combine(Core.DataFolder(), "settings.txt"); }

        public static ThemeChoice LoadChoice()
        {
            try
            {
                if (File.Exists(SettingsFile()))
                {
                    string[] lines = File.ReadAllLines(SettingsFile());
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i].Trim();
                        if (!line.StartsWith("theme=", StringComparison.OrdinalIgnoreCase)) continue;
                        string name = line.Substring(6).Trim();
                        foreach (ThemeChoice choice in Enum.GetValues(typeof(ThemeChoice)))
                            if (string.Equals(choice.ToString(), name, StringComparison.OrdinalIgnoreCase)) return choice;
                    }
                }
            }
            catch { }
            return ThemeChoice.System;
        }

        public static void SaveChoice(ThemeChoice choice)
        {
            try
            {
                Directory.CreateDirectory(Core.DataFolder());
                File.WriteAllText(SettingsFile(), "theme=" + choice + "\r\n");
            }
            catch (Exception ex) { Core.Log("ERROR in saving the theme: " + ex.Message); }
        }
    }
}
