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
            "Custom"
        };

        public static readonly string[] PresetLabelsZh =
        {
            "奇幻",
            "复古科幻",
            "怀旧暖阳",
            "经典掌机",
            "自定义"
        };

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
