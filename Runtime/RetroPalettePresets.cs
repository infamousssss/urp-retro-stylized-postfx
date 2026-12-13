using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace RetroStylizedPostFX
{
    public enum RetroPalettePreset
    {
        Fantasy = 0,          // Fantasy 16-bit RPG (SNES / GBA) / 奇幻物语
        RetroSciFi = 1,       // Retro Sci-Fi (PC-98 / DOS Alien Cyber) / 复古科幻
        CozyVintage = 2,      // Cozy Vintage (Warm Storybook / Film) / 怀旧暖阳
        ClassicHandheld = 3,  // Classic Handheld 8-step Olive LCD (Game Boy) / 经典掌机
        Custom = 4            // User-defined custom palette / 自定义色板
    }

    public static class RetroPalettePresets
    {
        public const int MaxColors = 32;

        private static readonly string[] FantasyHex =
        {
            "#181425", "#262B44", "#3A283A", "#4B3028", "#6E3F2C", "#8F563B", "#B57449", "#D49664",
            "#C79B58", "#E5BE74", "#F5DBA0", "#FFF4D2", "#1E4D38", "#2E6F40", "#4B963B", "#78BA3E",
            "#A8D84E", "#D7EB72", "#A65E24", "#D18A2E", "#F0B943", "#4E4A52", "#78747A", "#A5A2A6",
            "#CFD0D4", "#8B9BB4", "#B8C7D9", "#DCE6EE", "#EEF7FA", "#FFFFFF"
        };

        private static readonly string[] RetroSciFiHex =
        {
            "#0B0D1C", "#161B33", "#22254A", "#2E204A", "#482D66", "#6B3C7A", "#964E8A", "#C46A9A",
            "#E699B8", "#0D3845", "#145B66", "#1C8585", "#2EB8A0", "#5CE0B8", "#9EF5C8", "#D4FFE4",
            "#D9B66C", "#F5DC93", "#2A364F", "#425675", "#647D9E", "#7E7B9E", "#8FAAC7", "#A5A6C7",
            "#BED6EB", "#C8CEE3", "#DCEEF8", "#EBF7FF", "#FFFFFF"
        };

        private static readonly string[] CozyVintageHex =
        {
            "#241D1B", "#3B2E2A", "#523E35", "#6B5041", "#85614A", "#A3795B", "#BF9470", "#D6B28B",
            "#C9AD82", "#DEC79E", "#E3CCA0", "#EDE0C2", "#F7F1E1", "#3D4F35", "#566B43", "#748A52",
            "#95A864", "#9EB36B", "#D3DB9A", "#9E663B", "#BF844B", "#D9A762", "#7D7872", "#A19C94",
            "#C2BEB6", "#D9D6CE", "#EAE7DF"
        };

        private static readonly string[] ClassicHandheldHex =
        {
            "#0F2117", "#1E3D26", "#2F5B33", "#467A3F", "#649A4B", "#87B95D", "#B0D47C", "#D7EBAD"
        };

        private static Color[] s_FantasyColors;
        private static Color[] s_RetroSciFiColors;
        private static Color[] s_CozyVintageColors;
        private static Color[] s_ClassicHandheldColors;

        public static Color[] GetPresetColors(RetroPalettePreset preset)
        {
            switch (preset)
            {
                case RetroPalettePreset.Fantasy:
                    return s_FantasyColors ??= ParseHexList(FantasyHex);
                case RetroPalettePreset.RetroSciFi:
                    return s_RetroSciFiColors ??= ParseHexList(RetroSciFiHex);
                case RetroPalettePreset.CozyVintage:
                    return s_CozyVintageColors ??= ParseHexList(CozyVintageHex);
                case RetroPalettePreset.ClassicHandheld:
                    return s_ClassicHandheldColors ??= ParseHexList(ClassicHandheldHex);
                default:
                    return Array.Empty<Color>();
            }
        }

        public static int FillPaletteBuffers(
            RetroPalettePreset preset,
            Color[] customColors,
            Vector4[] linearOut,
            Vector4[] oklabOut)
        {
            Color[] source = preset == RetroPalettePreset.Custom
                ? customColors
                : GetPresetColors(preset);

            if (source == null || source.Length == 0)
                return 0;

            int count = Mathf.Min(source.Length, MaxColors);
            for (int i = 0; i < count; i++)
            {
                Color lin = source[i].linear;
                linearOut[i] = new Vector4(lin.r, lin.g, lin.b, 1f);
                oklabOut[i] = LinearRGBToOklab(lin.r, lin.g, lin.b);
            }
            for (int i = count; i < MaxColors; i++)
            {
                linearOut[i] = Vector4.zero;
                oklabOut[i] = Vector4.zero;
            }
            return count;
        }

        /// <summary>
        /// Extracts up to MaxColors distinct opaque colors from a readable Texture2D.
        /// </summary>
        public static Color[] ExtractReadableTextureColors(Texture2D texture)
        {
            if (texture == null || !texture.isReadable)
                return Array.Empty<Color>();

            return ExtractUniqueColors(texture.GetPixels32(), MaxColors);
        }

        /// <summary>
        /// Collects unique opaque colors from pixel data and uniformly samples down to maxColors if exceeded.
        /// </summary>
        public static Color[] ExtractUniqueColors(Color32[] pixels, int maxColors = MaxColors)
        {
            if (pixels == null || pixels.Length == 0 || maxColors <= 0)
                return Array.Empty<Color>();

            var unique = new List<Color>();
            var seen = new HashSet<int>();
            int step = Mathf.Max(1, pixels.Length / 16384);

            for (int i = 0; i < pixels.Length; i += step)
            {
                Color32 p = pixels[i];
                if (p.a < 16)
                    continue;

                int key = (p.r << 16) | (p.g << 8) | p.b;
                if (seen.Add(key))
                {
                    unique.Add(new Color(p.r / 255f, p.g / 255f, p.b / 255f, 1f));
                    if (unique.Count >= 2048)
                        break;
                }
            }

            if (unique.Count <= maxColors)
                return unique.ToArray();

            var sampled = new Color[maxColors];
            for (int i = 0; i < maxColors; i++)
            {
                int idx = Mathf.Min(unique.Count - 1, Mathf.RoundToInt(i * (unique.Count - 1f) / Mathf.Max(1, maxColors - 1)));
                sampled[i] = unique[idx];
            }
            return sampled;
        }

        /// <summary>
        /// Parses Lospec / plain hex color lists (#RRGGBB or RRGGBB, one or more per line).
        /// </summary>
        public static Color[] ParseHexText(string text)
        {
            if (string.IsNullOrEmpty(text))
                return Array.Empty<Color>();

            var list = new List<Color>();
            var seen = new HashSet<int>();
            var matches = Regex.Matches(text, @"(?:^|[\s,;])#?([0-9A-Fa-f]{6})(?:[0-9A-Fa-f]{2})?(?=$|[\s,;])", RegexOptions.Multiline);
            foreach (Match m in matches)
            {
                string hex = "#" + m.Groups[1].Value;
                if (ColorUtility.TryParseHtmlString(hex, out Color c))
                {
                    AddUniqueColor(list, seen, c);
                    if (list.Count >= MaxColors)
                        break;
                }
            }
            return list.ToArray();
        }

        /// <summary>
        /// Parses GIMP / Aseprite .gpl palette files.
        /// </summary>
        public static Color[] ParseGplText(string text)
        {
            return ParseRgbTripletLines(text);
        }

        /// <summary>
        /// Parses JASC-PAL .pal palette files.
        /// </summary>
        public static Color[] ParseJascPalText(string text)
        {
            return ParseRgbTripletLines(text);
        }

        private static Color[] ParseRgbTripletLines(string text)
        {
            if (string.IsNullOrEmpty(text))
                return Array.Empty<Color>();

            var list = new List<Color>();
            var seen = new HashSet<int>();
            string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#"))
                    continue;

                Match m = Regex.Match(line, @"^(\d{1,3})\s+(\d{1,3})\s+(\d{1,3})(?:\s|$)");
                if (!m.Success)
                    continue;

                if (int.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int r) &&
                    int.TryParse(m.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int g) &&
                    int.TryParse(m.Groups[3].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int b) &&
                    r >= 0 && r <= 255 && g >= 0 && g <= 255 && b >= 0 && b <= 255)
                {
                    AddUniqueColor(list, seen, new Color(r / 255f, g / 255f, b / 255f, 1f));
                    if (list.Count >= MaxColors)
                        break;
                }
            }
            return list.ToArray();
        }

        private static void AddUniqueColor(List<Color> list, HashSet<int> seen, Color c)
        {
            Color32 c32 = c;
            int key = (c32.r << 16) | (c32.g << 8) | c32.b;
            if (seen.Add(key))
            {
                c.a = 1f;
                list.Add(c);
            }
        }

        private static Color[] ParseHexList(string[] hexList)
        {
            Color[] result = new Color[hexList.Length];
            for (int i = 0; i < hexList.Length; i++)
            {
                if (!ColorUtility.TryParseHtmlString(hexList[i], out result[i]))
                    result[i] = Color.magenta;
            }
            return result;
        }

        private static float SafeCbrt(float x)
        {
            return x >= 0f ? Mathf.Pow(Mathf.Max(x, 1e-7f), 1f / 3f) : -Mathf.Pow(Mathf.Max(-x, 1e-7f), 1f / 3f);
        }

        private static Vector4 LinearRGBToOklab(float r, float g, float b)
        {
            r = Mathf.Max(r, 0f);
            g = Mathf.Max(g, 0f);
            b = Mathf.Max(b, 0f);

            float l = 0.4122214708f * r + 0.5363325363f * g + 0.0514459929f * b;
            float m = 0.2119034982f * r + 0.6806995451f * g + 0.1073969566f * b;
            float s = 0.0883024619f * r + 0.2817188376f * g + 0.6299787005f * b;

            float l_ = SafeCbrt(l);
            float m_ = SafeCbrt(m);
            float s_ = SafeCbrt(s);

            return new Vector4(
                0.2104542553f * l_ + 0.7936177850f * m_ - 0.0040720468f * s_,
                1.9779984951f * l_ - 2.4285922050f * m_ + 0.4505937099f * s_,
                0.0259040371f * l_ + 0.7827717662f * m_ - 0.8086757660f * s_,
                0f);
        }
    }
}
