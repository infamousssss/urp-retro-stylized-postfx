using UnityEditor;
using UnityEngine;

namespace RetroStylizedPostFX.Editor
{
    public enum UILanguage
    {
        English = 0,
        Chinese = 1
    }

    public static class RetroStylizedPostFXLocalization
    {
        private const string PrefKey = "RetroStylizedPostFX.UILanguage";

        public static readonly string[] PresetLabelsEn =
        {
            "Fantasy",
            "Retro Sci-Fi",
            "Cozy Vintage",
            "Handheld",
            "Custom",
            "Hardcore Fantasy",
            "Hardcore Vintage"
        };

        public static readonly string[] PresetLabelsZh =
        {
            "奇幻",
            "复古科幻",
            "怀旧暖阳",
            "经典掌机",
            "自定义",
            "硬核奇幻",
            "硬核怀旧"
        };

        internal static string MultiColorTitle => T("Multi-Color Retro (48–64 colors)", "多色复古（48–64 色）");
        internal static string HardcoreTitle => T("Hardcore Retro (8–32 colors)", "硬核复古（8–32 色）");
        internal static string CustomTitle => T("1-Click Extract & Custom Palette (up to 64 colors)", "一键提取与自定义色板（最多 64 色）");
        internal static string ExtractionCount => T("Extraction Color Count", "提取色数");
        internal static string ExtractCurrentView => T("Extract from Current View", "从当前视图提取");
        internal static string CopyCurrentPreset => T("Copy Current Preset to Custom", "复制当前预设到自定义");
        internal static string CopyPreset => T("Copy Preset...", "从预设复制...");
        internal static string ImportPalette => T("Import File (.hex/.gpl/.pal/.png)", "导入色板文件 (.hex/.gpl/.pal/.png)");
        internal static GUIContent PaletteTexture => GC("Palette Texture", "色板贴图上传",
            "Drop a PNG/LUT texture to extract up to 64 colors. Read/Write is optional.",
            "拖入 PNG / LUT 贴图可提取最多 64 色，无需开启 Read/Write。");
        internal static string ExtractTexture => T("Extract", "提取");
        internal static string NoTextureColors => T("No opaque colors found in texture.", "未能从贴图中提取到有效不透明颜色。");
        internal static string AddSwatch => T("Add Color", "新增颜色");
        internal static string ResetSwatches => T("Reset Colors", "重置颜色");
        internal static string NoCaptureCamera => T("Open a Scene View or set a Main Camera before extracting.", "请先打开 Scene 视图或设置 Main Camera。");
        internal static string NoCapturePixels => T("The current camera returned no usable pixels.", "当前相机没有可用于提取色板的像素。");
        internal static string ExtractionFailed => T("Palette Extraction Failed", "色板提取失败");
        internal static string ExtractPaletteUndo => T("Extract Retro Palette", "提取复古色板");
        internal static string Confirm => T("OK", "确定");

        internal static string PresetWithCount(RetroPalettePreset preset)
        {
            return $"{GetPresetLabels()[(int)preset]} ({RetroPalettePresets.GetPresetColorCount(preset)})";
        }

        internal static GUIContent RemoveSwatch(int index) =>
            new GUIContent("−", T($"Remove color {index + 1}", $"移除第 {index + 1} 色"));

        public static UILanguage CurrentLanguage
        {
            get
            {
                if (!EditorPrefs.HasKey(PrefKey))
                {
                    SystemLanguage sys = Application.systemLanguage;
                    UILanguage detected = (sys == SystemLanguage.Chinese ||
                                           sys == SystemLanguage.ChineseSimplified ||
                                           sys == SystemLanguage.ChineseTraditional)
                        ? UILanguage.Chinese
                        : UILanguage.English;
                    EditorPrefs.SetInt(PrefKey, (int)detected);
                    return detected;
                }

                int stored = EditorPrefs.GetInt(PrefKey, (int)UILanguage.English);
                return stored == (int)UILanguage.Chinese ? UILanguage.Chinese : UILanguage.English;
            }
            set => EditorPrefs.SetInt(PrefKey, (int)value);
        }

        public static string T(string en, string zh)
        {
            return CurrentLanguage == UILanguage.Chinese ? zh : en;
        }

        public static GUIContent GC(string en, string zh, string tipEn = null, string tipZh = null)
        {
            string label = T(en, zh);
            string tip = CurrentLanguage == UILanguage.Chinese ? (tipZh ?? tipEn) : (tipEn ?? tipZh);
            return new GUIContent(label, tip);
        }

        public static string[] GetPresetLabels()
        {
            return CurrentLanguage == UILanguage.Chinese ? PresetLabelsZh : PresetLabelsEn;
        }

        public static bool DrawLanguageToggle()
        {
            int cur = (int)CurrentLanguage;
            int next = GUILayout.Toolbar(cur, new[] { "EN", "中文" }, EditorStyles.miniButton, GUILayout.Width(76f), GUILayout.Height(18f));
            if (next != cur)
            {
                CurrentLanguage = (UILanguage)next;
                return true;
            }
            return false;
        }
    }
}
