using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace RetroStylizedPostFX
{
    public enum RetroPalettePreset
    {
        Fantasy = 0,
        RetroSciFi = 1,
        CozyVintage = 2,
        ClassicHandheld = 3,
        Custom = 4,
        HardcoreFantasy = 5,
        HardcoreVintage = 6
    }

    public static class RetroPalettePresets
    {
        public const int MaxColors = 64;

        public static IReadOnlyList<RetroPalettePreset> MultiColorPresets { get; } = Array.AsReadOnly(new[]
        {
            RetroPalettePreset.Fantasy,
            RetroPalettePreset.CozyVintage,
            RetroPalettePreset.RetroSciFi
        });

        public static IReadOnlyList<RetroPalettePreset> HardcorePresets { get; } = Array.AsReadOnly(new[]
        {
            RetroPalettePreset.HardcoreFantasy,
            RetroPalettePreset.HardcoreVintage,
            RetroPalettePreset.ClassicHandheld
        });

        public static int GetPresetColorCount(RetroPalettePreset preset) => GetPresetColors(preset).Length;

        private static readonly Color[] FantasyColors = ParseHexList(new[]
        {
            // Indigo shadows
            "#22213B", "#303052", "#464363", "#5D5874",
            // Water and waterfalls
            "#21527D", "#246B9A", "#2588B2", "#32A7C9", "#46BED8", "#69D7E9", "#9CECF4",
            // Glacier, snow and foam
            "#6DA4C8", "#9ACDE6", "#CDE9F5", "#FFFFFF",
            // Spring foliage
            "#34704C", "#4A905B", "#69AE60", "#8AC665", "#A8DC79", "#C8EB96",
            // Summer foliage
            "#234F38", "#36723E", "#508E36", "#6BA432", "#86B83A", "#A5CD4A",
            // Dry meadow and autumn leaves
            "#6D702E", "#929237", "#B1AA4A", "#C9B951", "#996A2D", "#BA822F", "#D49F37", "#E8B753",
            // Blossom, berries and maple
            "#8C3657", "#B84B70", "#D86B92", "#EC92B3", "#FFC4D8", "#FFE0E9", "#963F32", "#BE5031",
            "#DB6A38", "#F38F52",
            // Cool and warm stone
            "#4E596C", "#6B788B", "#8996A4", "#AAB6C0", "#CCD0CD", "#77665E", "#A18C7B", "#C2AC96",
            // Dirt, wood and sand
            "#493128", "#664630", "#82563A", "#9E6A45", "#B68154", "#CE9A65", "#E0B87D", "#EDCF92",
            "#F5E0AF", "#FFF0CD", "#785748",
        });

        private static readonly Color[] RetroSciFiColors = ParseHexList(new[]
        {
            // Indigo and steel
            "#131729", "#1E2942", "#2E4064", "#415879", "#587495", "#7490AE", "#96ADC6", "#B9C9DB",
            "#D6E3EE", "#FFFFFF",
            // Blue and aqua water
            "#154C74", "#196896", "#2086AD", "#24AAC4", "#3BCAD9", "#70E5ED", "#A7F6F7",
            // Phosphor foliage
            "#204939", "#306247", "#408351", "#59A35B", "#7FC36F", "#A5D984", "#C4EA9C",
            // Violet and magenta
            "#38294D", "#55335F", "#754274", "#975585", "#BA6E9F", "#DE8FBA", "#F4B9D2",
            // Brass, signal lights and hot accents
            "#593A3B", "#794D42", "#9C633E", "#BD8246", "#DAA356", "#EDC36E", "#F6DD98", "#9A404E",
            "#C6535D", "#EC786D",
            // Ceramic and alloy
            "#4E4F60", "#6C6874", "#8F8180", "#AC9C91", "#C7B8A7", "#E8D9C0", "#F8EEE5",
        });

        private static readonly Color[] CozyVintageColors = ParseHexList(new[]
        {
            // Cool tinted shadows
            "#292836", "#403A49", "#554858", "#6C5862",
            // Verdigris water
            "#2C596F", "#37778C", "#4292A5", "#56ADBA", "#7CC9CE", "#A7DFDF",
            // Ice, snow and foam
            "#7D9EB5", "#A4C0CD", "#CDDDE1", "#F2F2E9", "#FFFFFF",
            // Foliage
            "#354A39", "#486345", "#5C7C4F", "#759657", "#93AF65", "#B4C780", "#CCD79E",
            // Dry grass and ochre
            "#69663C", "#868047", "#A49A53", "#C0AA5D", "#D1B16C", "#E1C184",
            // Maple, berry and blossom
            "#864130", "#A9553B", "#C66D48", "#D98B5D", "#8E4457", "#AC5A71", "#C97A8A", "#E29DA8",
            "#F3BCC2", "#FADAE0",
            // Stone and tile
            "#57515A", "#726A6B", "#8B817B", "#A79B8E", "#C3B6A7", "#DDD0BD", "#687986", "#8897A1",
            // Earth, wood and sand
            "#49352E", "#624637", "#79543E", "#90674B", "#A98159", "#C3986C", "#D6AD81", "#E5C69A",
            "#F0D6AE", "#F9E9CB",
        });

        private static readonly Color[] ClassicHandheldColors = ParseHexList(new[]
        {
            // Classic olive LCD
            "#0F2117", "#1E3D26", "#2F5B33", "#467A3F", "#649A4B", "#87B95D", "#B0D47C", "#D7EBAD",
        });

        private static readonly Color[] HardcoreFantasyColors = ParseHexList(new[]
        {
            // Indigo and slate
            "#25243E", "#464661", "#677B91", "#9AADB9",
            // Water and waterfalls
            "#205A85", "#237FA9", "#36ADCB", "#76DBEA",
            // Glacier, snow and foam
            "#80BDD9", "#C3E4F1", "#FFFFFF",
            // Foliage
            "#27533A", "#38744A", "#55963C", "#80B648", "#AFD677", "#767B36", "#ABA345",
            // Maple, berry and blossom
            "#943E52", "#C45F83", "#FFC2D6", "#A84A31", "#DB713F", "#EDB64F",
            // Earth, stone, wood and sand
            "#533829", "#795039", "#A16D44", "#C18F59", "#DCAB73", "#EFCF93", "#F8E6B9", "#9D8673",
        });

        private static readonly Color[] HardcoreVintageColors = ParseHexList(new[]
        {
            // Cool shadows and stone
            "#302B39", "#514652", "#776C70", "#9E9694", "#C6BDB0",
            // Verdigris water
            "#305D75", "#3C869A", "#56ADB9", "#89D1D5",
            // Glacier, snow and foam
            "#8BAABC", "#BFD1D9", "#FFFFFF",
            // Foliage
            "#394F3C", "#56734B", "#7B9C59", "#A4BC70", "#C9D19A", "#878047",
            // Maple, berry and blossom
            "#8D4554", "#BC6A75", "#F2B8BE", "#A1553B", "#CD7952", "#DCB26B",
            // Earth, wood and sand
            "#4F3A31", "#704E3D", "#946A4D", "#B88D62", "#D2A87E", "#E9CA9C", "#F5E4C6", "#D9CCB9",
        });

        public static Color[] CreateStarterPalette()
        {
            return ParseHexList(new[]
            {
                "#303052", "#82563A", "#E0B87D", "#508E36", "#8AC665",
                "#246B9A", "#32A7C9", "#69D7E9", "#F8B5CB", "#FFFFFF"
            });
        }

        public static Color[] GetPresetColors(RetroPalettePreset preset)
        {
            switch (preset)
            {
                case RetroPalettePreset.Fantasy: return FantasyColors;
                case RetroPalettePreset.RetroSciFi: return RetroSciFiColors;
                case RetroPalettePreset.CozyVintage: return CozyVintageColors;
                case RetroPalettePreset.ClassicHandheld: return ClassicHandheldColors;
                case RetroPalettePreset.HardcoreFantasy: return HardcoreFantasyColors;
                case RetroPalettePreset.HardcoreVintage: return HardcoreVintageColors;
                default: return Array.Empty<Color>();
            }
        }

        public static int FillPaletteBuffers(
            RetroPalettePreset preset,
            Color[] customColors,
            Vector4[] linearOut,
            Vector4[] oklabOut)
        {
            Color[] source = preset == RetroPalettePreset.Custom ? customColors : GetPresetColors(preset);
            int capacity = Mathf.Min(MaxColors, Mathf.Min(linearOut.Length, oklabOut.Length));
            int count = Mathf.Min(source?.Length ?? 0, capacity);
            for (int i = 0; i < count; i++)
            {
                Color color = source[i];
                Color linear = new Color(Mathf.Clamp01(color.r), Mathf.Clamp01(color.g), Mathf.Clamp01(color.b)).linear;
                linearOut[i] = new Vector4(linear.r, linear.g, linear.b, 1f);
                Vector4 lab = LinearRGBToOklab(linear.r, linear.g, linear.b);
                lab.w = Mathf.Sqrt(lab.y * lab.y + lab.z * lab.z);
                oklabOut[i] = lab;
            }
            Array.Clear(linearOut, count, capacity - count);
            Array.Clear(oklabOut, count, capacity - count);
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
            var result = new Color[hexList.Length];
            for (int i = 0; i < hexList.Length; i++)
            {
                if (!ColorUtility.TryParseHtmlString(hexList[i], out result[i]))
                    result[i] = Color.magenta;
            }
            return result;
        }

        // Keep the matrices and input clamp identical to RetroStylizedPalette.shader.
        public static Vector4 LinearRGBToOklab(float r, float g, float b)
        {
            r = Mathf.Max(r, 0f);
            g = Mathf.Max(g, 0f);
            b = Mathf.Max(b, 0f);

            float l = Mathf.Pow(0.4122214708f * r + 0.5363325363f * g + 0.0514459929f * b, 1f / 3f);
            float m = Mathf.Pow(0.2119034982f * r + 0.6806995451f * g + 0.1073969566f * b, 1f / 3f);
            float s = Mathf.Pow(0.0883024619f * r + 0.2817188376f * g + 0.6299787005f * b, 1f / 3f);

            return new Vector4(
                0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s,
                1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s,
                0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s,
                0f);
        }

        public static Color OklabToLinearRGB(Vector3 lab)
        {
            float l = lab.x + 0.3963377774f * lab.y + 0.2158037573f * lab.z;
            float m = lab.x - 0.1055613458f * lab.y - 0.0638541728f * lab.z;
            float s = lab.x - 0.0894841775f * lab.y - 1.2914855480f * lab.z;
            l = l * l * l;
            m = m * m * m;
            s = s * s * s;

            return new Color(
                 4.0767416621f * l - 3.3077115913f * m + 0.2309699292f * s,
                -1.2684380046f * l + 2.6097574011f * m - 0.3413193965f * s,
                -0.0041960863f * l - 0.7034186147f * m + 1.7076147010f * s);
        }
    }
}
