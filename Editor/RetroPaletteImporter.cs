using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RetroStylizedPostFX.Editor
{
    /// <summary>
    /// Editor helpers to extract up to <see cref="RetroPalettePresets.MaxColors"/> retro palette colors from any Texture2D
    /// (even without Read/Write Enabled) or import .hex, .gpl, .pal, and image files.
    /// </summary>
    public static class RetroPaletteImporter
    {
        /// <summary>
        /// Extracts up to MaxColors distinct colors from a Texture2D, blitting through a temporary
        /// sRGB RenderTexture when the asset does not have Read/Write Enabled checked.
        /// </summary>
        public static Color[] ExtractColorsFromTexture(Texture2D source)
        {
            if (source == null)
                return Array.Empty<Color>();

            if (source.isReadable)
                return RetroPalettePresets.ExtractReadableTextureColors(source);

            int w = Mathf.Clamp(source.width, 1, 256);
            int h = Mathf.Clamp(source.height, 1, 256);
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture prev = RenderTexture.active;
            Texture2D tmp = null;

            try
            {
                Graphics.Blit(source, rt);
                RenderTexture.active = rt;
                tmp = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
                tmp.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tmp.Apply(false, false);
                return RetroPalettePresets.ExtractUniqueColors(tmp.GetPixels32(), RetroPalettePresets.MaxColors);
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                if (tmp != null)
                    UnityEngine.Object.DestroyImmediate(tmp);
            }
        }

        /// <summary>
        /// Opens an OS file dialog to import .hex, .gpl, .pal, or .png/.jpg swatch palettes.
        /// </summary>
        public static Color[] ImportFromFileDialog(out string importedFileName)
        {
            importedFileName = null;
            string title = RetroStylizedPostFXLocalization.T(
                "Import Retro Palette (.hex / .gpl / .pal / .png)",
                "导入复古调色板 (.hex / .gpl / .pal / .png)");

            string[] filters =
            {
                RetroStylizedPostFXLocalization.T("All Supported Palettes", "所有支持的色板文件"), "hex,gpl,pal,png,jpg,jpeg",
                "Hex Palette (Lospec)", "hex",
                "GIMP / Aseprite Palette", "gpl",
                "JASC Palette", "pal",
                "Palette Image", "png,jpg,jpeg"
            };

            string path = EditorUtility.OpenFilePanelWithFilters(title, "", filters);
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return Array.Empty<Color>();

            importedFileName = Path.GetFileName(path);
            return ImportFromFile(path);
        }

        /// <summary>
        /// Imports up to MaxColors colors directly from a .hex, .gpl, .pal, or image file path.
        /// </summary>
        public static Color[] ImportFromFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return Array.Empty<Color>();

            string ext = Path.GetExtension(path).ToLowerInvariant();
            switch (ext)
            {
                case ".hex":
                    return RetroPalettePresets.ParseHexText(File.ReadAllText(path));
                case ".gpl":
                    return RetroPalettePresets.ParseGplText(File.ReadAllText(path));
                case ".pal":
                    return RetroPalettePresets.ParseJascPalText(File.ReadAllText(path));
                case ".png":
                case ".jpg":
                case ".jpeg":
                {
                    byte[] bytes = File.ReadAllBytes(path);
                    Texture2D tmp = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
                    try
                    {
                        if (!ImageConversion.LoadImage(tmp, bytes))
                            return Array.Empty<Color>();
                        return RetroPalettePresets.ExtractUniqueColors(tmp.GetPixels32(), RetroPalettePresets.MaxColors);
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(tmp);
                    }
                }
                default:
                    return Array.Empty<Color>();
            }
        }
    }
}
