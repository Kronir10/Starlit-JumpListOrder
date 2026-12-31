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
    public enum ThemeChoice { System, Light, Dark, Nebula, Glass, Void }

    public sealed class Palette
    {
        public bool IsDark;
        public Starlight Look = Starlight.Plain();
        public string Font;
        public string Caption;          // title bar colour
        public string CaptionText;
        public string[,] Colors;        // key, "#RRGGBB", "#AARRGGBB" or "#from>#to" for a left-to-right blend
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
                { "Header", "#FFFFFF" }, { "RowSel", "#CDE3F8" }, { "RowSelEdge", "#CDE3F8" },
                { "TopLine", "#0F6CBD" },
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
                { "Header", "#2A2A2A" }, { "RowSel", "#1D4E7E" }, { "RowSelEdge", "#1D4E7E" },
                { "TopLine", "#1F6FBF" },
                { "Good", "#74D195" }, { "Bad", "#FF9096" }, { "Note", "#EFC56E" }
            }
        };

        public static readonly Palette Nebula = new Palette
        {
            IsDark = true, Font = "Lato, Segoe UI", Caption = "#080811", CaptionText = "#E0E3F5",
            Look = Starlight.Night("#3885FF", "#C9C4FF", "#C757F2", "#5B4BE0", "#6E5CC8", "#8C91B8", true),
            Colors = new string[,]
            {
                { "Bg", "#080811" }, { "Panel", "#121121" }, { "Edge", "#24233F" }, { "Field", "#080811" }, { "FieldEdge", "#6B70A0" },
                { "Text", "#E0E3F5" }, { "TextDim", "#8C91B8" }, { "Hint", "#7F85B2" }, { "Heading", "#AD94FF" },
                { "Hover", "#1C1B32" }, { "Selection", "#3C3594" }, { "SelText", "#F5F6FF" }, { "SelDim", "#C2CCFF" },
                { "Button", "#1C1B32" }, { "ButtonEdge", "#29294D" }, { "Glow", "#FFFFFF" }, { "Glyph", "#C2CCFF" }, { "Grip", "#6B70A0" },
                { "Accent", "#6659FF" }, { "AccentEdge", "#8C8CFF" }, { "OnAccent", "#FFFFFF" }, { "Focus", "#8C8CFF" },
                { "Caret", "#8CE0FF" }, { "TextSelection", "#6659FF" },
                { "Thumb", "#29294D" }, { "ThumbHover", "#3C3594" }, { "ThumbDrag", "#6659FF" },
                { "Danger", "#F2598C" }, { "DangerCross", "#FFFFFF" },
                { "TipBack", "#121121" }, { "TipEdge", "#3C3594" },
                { "Header", "#121121" }, { "RowSel", "#2B2760" }, { "RowSelEdge", "#8C8CFF" },
                { "TopLine", "#3885FF>#C757F2" },
                { "Good", "#6BD999" }, { "Bad", "#F2598C" }, { "Note", "#FF8CCB" }
            }
        };

        // Bg is what the window has behind it while it is in use; GlassAtRest takes over when it isn't, because
        // Windows turns its own glass plain gray for windows in the background. It is also what this theme looks
        // like where Windows has no glass: Windows 10, or with transparency effects switched off.
        public const string GlassAtRest = "#162149";
        public static readonly Palette Glass = new Palette
        {
            IsDark = true, Font = "Lato, Segoe UI", Caption = "#101833", CaptionText = "#F4F7FF",
            Look = Starlight.Night("#6FC3FF", "#F0E8FF", "#E3B4FF", "#5B4BE0", "#B0AEDCFF", "#C8D0E6", true),
            Colors = new string[,]
            {
                { "Bg", "#A0101A3C" }, { "Panel", "#17FFFFFF" }, { "Edge", "#2EFFFFFF" }, { "Field", "#400A1028" }, { "FieldEdge", "#80FFFFFF" },
                { "Text", "#F4F7FF" }, { "TextDim", "#C8D0E6" }, { "Hint", "#B9C3DE" }, { "Heading", "#AEDCFF" },
                { "Hover", "#1FFFFFFF" }, { "Selection", "#663F7FE0" }, { "SelText", "#FFFFFF" }, { "SelDim", "#DCE6FA" },
                { "Button", "#24FFFFFF" }, { "ButtonEdge", "#4DFFFFFF" }, { "Glow", "#FFFFFF" }, { "Glyph", "#F4F7FF" }, { "Grip", "#A6FFFFFF" },
                { "Accent", "#2C6FD1" }, { "AccentEdge", "#7FB4FF" }, { "OnAccent", "#FFFFFF" }, { "Focus", "#AEDCFF" },
                { "Caret", "#FFFFFF" }, { "TextSelection", "#2C6FD1" },
                { "Thumb", "#55FFFFFF" }, { "ThumbHover", "#77FFFFFF" }, { "ThumbDrag", "#99FFFFFF" },
                { "Danger", "#FF7A9C" }, { "DangerCross", "#FFFFFF" },
                { "TipBack", "#1B2750" }, { "TipEdge", "#5C79B8" },
                { "Header", "#17FFFFFF" }, { "RowSel", "#6B3F7FE0" }, { "RowSelEdge", "#AEDCFF" },
                { "TopLine", "#8FD3FF>#E3B4FF" },
                { "Good", "#A6F0C6" }, { "Bad", "#FFB0B8" }, { "Note", "#F5B5F0" }
            }
        };

        // For OLED screens: true black, which those switch off, and nothing but grays, so the red, green and
        // blue parts of the screen wear evenly. Only warnings have a colour.
        public static readonly Palette Void = new Palette
        {
            IsDark = true, Font = "Lato, Segoe UI", Caption = "#000000", CaptionText = "#C8C8C8",
            Look = Starlight.Night("#6A6A6A", "#C8C8C8", "#ACACAC", null, "#4A4A4A", "#7C7C7C", false),
            Colors = new string[,]
            {
                { "Bg", "#000000" }, { "Panel", "#000000" }, { "Edge", "#262626" }, { "Field", "#000000" }, { "FieldEdge", "#666666" },
                { "Text", "#C8C8C8" }, { "TextDim", "#8C8C8C" }, { "Hint", "#8C8C8C" }, { "Heading", "#AFAFAF" },
                { "Hover", "#141414" }, { "Selection", "#2E2E2E" }, { "SelText", "#E2E2E2" }, { "SelDim", "#B0B0B0" },
                { "Button", "#0D0D0D" }, { "ButtonEdge", "#363636" }, { "Glow", "#FFFFFF" }, { "Glyph", "#C8C8C8" }, { "Grip", "#666666" },
                { "Accent", "#4C4C4C" }, { "AccentEdge", "#7C7C7C" }, { "OnAccent", "#F0F0F0" }, { "Focus", "#A8A8A8" },
                { "Caret", "#C8C8C8" }, { "TextSelection", "#4C4C4C" },
                { "Thumb", "#303030" }, { "ThumbHover", "#4A4A4A" }, { "ThumbDrag", "#636363" },
                { "Danger", "#E07F86" }, { "DangerCross", "#F0F0F0" },
                { "TipBack", "#0D0D0D" }, { "TipEdge", "#404040" },
                { "Header", "#000000" }, { "RowSel", "#1E1E1E" }, { "RowSelEdge", "#7C7C7C" },
                { "TopLine", "#444444" },
                { "Good", "#E2E2E2" }, { "Bad", "#E07F86" }, { "Note", "#D29A5C" }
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

        // Windows' own "Transparency effects" setting. Glass has nothing to show without it.
        public static bool WindowsUsesGlass()
        {
            try
            {
                object value = Microsoft.Win32.Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1);
                return !(value is int) || (int)value != 0;
            }
            catch { return true; }
        }

        public static Palette Resolve(ThemeChoice choice, bool windowsUsesDark)
        {
            if (choice == ThemeChoice.Light) return Light;
            if (choice == ThemeChoice.Dark) return Dark;
            if (choice == ThemeChoice.Nebula) return Nebula;
            if (choice == ThemeChoice.Glass) return Glass;
            if (choice == ThemeChoice.Void) return Void;
            return windowsUsesDark ? Dark : Light;
        }

        public static Color ParseColor(string text)
        {
            uint value = Convert.ToUInt32(text.Substring(1), 16);
            byte alpha = text.Length > 7 ? (byte)(value >> 24) : (byte)255;
            return Color.FromArgb(alpha, (byte)(value >> 16), (byte)(value >> 8), (byte)value);
        }

        public static Brush MakeBrush(string text)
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
            ResourceDictionary set = new ResourceDictionary();
            for (int i = 0; i < palette.Colors.GetLength(0); i++)
                set[palette.Colors[i, 0]] = MakeBrush(palette.Colors[i, 1]);
            set["UiFont"] = new FontFamily(palette.Font);
            set["DialogBg"] = MakeBrush(palette == Glass ? GlassAtRest : palette.Colors[0, 1]);     // the question window has no glass

            // the night sky look needs a little more room under the title, for the horizon
            Starlight look = palette.Look;
            set["Look"] = look;
            set["HeaderBack"] = look.On ? Brushes.Transparent : set["Header"];
            set["HeaderPad"] = new Thickness(22, 12, 22, look.On ? 26 : 12);
            set["IntroPad"] = new Thickness(22, look.On ? 5 : 12, 22, 12);
            set["TopLineHeight"] = look.On ? 0.0 : 3.0;
            set["RailShown"] = look.On ? Visibility.Visible : Visibility.Collapsed;
            set["RailPad"] = new Thickness(look.On ? -6 : 0, 0, 0, 0);      // room for the glow around the star
            if (look.On)
            {
                set["RailLine"] = look.Line;
                set["RailKnot"] = look.Knot;
                set["RailGlow"] = look.Glow;
            }

            // as one set, so the window is drawn again once and not for every colour
            if (target.MergedDictionaries.Count == 0) target.MergedDictionaries.Add(set);
            else target.MergedDictionaries[0] = set;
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
