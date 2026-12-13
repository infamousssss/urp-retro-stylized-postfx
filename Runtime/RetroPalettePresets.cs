using System;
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
