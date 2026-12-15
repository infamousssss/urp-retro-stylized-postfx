using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static RetroStylizedPostFX.Editor.RetroStylizedPostFXLocalization;

namespace RetroStylizedPostFX.Editor
{
    [CustomEditor(typeof(RetroStylizedPostFXController))]
    public class RetroStylizedPostFXControllerEditor : UnityEditor.Editor
    {
        private static readonly int[] ExtractionCounts = { 8, 16, 32, 48, RetroPalettePresets.MaxColors };
        private static readonly string[] ExtractionLabels = { "8", "16", "32", "48", "64" };
        private static int s_ExtractionCount = 48;
        private bool m_ShowAdvanced;

        public override void OnInspectorGUI()
        {
            RetroStylizedPostFXController ctrl = (RetroStylizedPostFXController)target;
            DrawUnifiedControlPanel(serializedObject, ctrl, ref m_ShowAdvanced);

            EditorGUILayout.Space(4f);
            if (GUILayout.Button(RetroStylizedPostFXLocalization.T("Open Control Panel Window", "弹出独立可停靠总控窗口"), GUILayout.Height(26f)))
            {
                RetroStylizedPostFXWindow.ShowWindow();
            }
        }

        private static void DrawPresetGroup(
            SerializedProperty presetProp, string heading, IReadOnlyList<RetroPalettePreset> presets)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(heading, EditorStyles.boldLabel);
                using (GUI.Scope buttons = EditorGUIUtility.currentViewWidth < 390f
                    ? (GUI.Scope)new EditorGUILayout.VerticalScope()
                    : new EditorGUILayout.HorizontalScope())
                {
                    foreach (RetroPalettePreset preset in presets)
                    {
                        if (GUILayout.Toggle(presetProp.intValue == (int)preset, PresetWithCount(preset),
                            "Button", GUILayout.Height(22f)))
                        {
                            presetProp.intValue = (int)preset;
                        }
                    }
                }

                foreach (RetroPalettePreset preset in presets)
                {
                    if (presetProp.intValue != (int)preset)
                        continue;

                    Color[] swatches = RetroPalettePresets.GetPresetColors(preset);
                    DrawPaletteSwatchStrip(swatches.Length, index => swatches[index]);
                    break;
                }
            }
        }

        private static void DrawCustomPaletteSection(
            SerializedObject so, RetroStylizedPostFXController ctrl, SerializedProperty presetProp)
        {
            SerializedProperty colors = so.FindProperty("customPalette");
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(CustomTitle, EditorStyles.boldLabel);
                s_ExtractionCount = EditorGUILayout.IntPopup(ExtractionCount, s_ExtractionCount,
                    ExtractionLabels, ExtractionCounts);
                if (GUILayout.Button(ExtractCurrentView, GUILayout.Height(24f)))
                    RetroPaletteSceneExtractor.QueueExtraction(ctrl, s_ExtractionCount);

                bool customActive = presetProp.intValue == (int)RetroPalettePreset.Custom;
                if (GUILayout.Toggle(customActive, GetPresetLabels()[(int)RetroPalettePreset.Custom], "Button"))
                    presetProp.intValue = (int)RetroPalettePreset.Custom;

                if (GUILayout.Button(ImportPalette))
                {
                    Color[] imported = RetroPaletteImporter.ImportFromFileDialog(out string fileName);
                    if (imported.Length > 0)
                    {
                        WriteColorArrayProperty(colors, imported);
                        presetProp.intValue = (int)RetroPalettePreset.Custom;
                        Debug.Log($"[RetroStylizedPostFX] Imported {imported.Length} colors from {fileName}.");
                    }
                }

                if (presetProp.intValue != (int)RetroPalettePreset.Custom)
                {
                    if (GUILayout.Button(CopyCurrentPreset))
                    {
                        WriteColorArrayProperty(colors, RetroPalettePresets.GetPresetColors((RetroPalettePreset)presetProp.intValue));
                        presetProp.intValue = (int)RetroPalettePreset.Custom;
                    }
                    return;
                }

                if (GUILayout.Button(CopyPreset))
                    ShowCopyPresetMenu(ctrl);

                DrawTexturePalette(so.FindProperty("customPaletteTexture"), colors);
                DrawPaletteSwatchStrip(Mathf.Min(colors.arraySize, RetroPalettePresets.MaxColors),
                    index => colors.GetArrayElementAtIndex(index).colorValue);
                DrawCustomColors(colors);
            }
        }

        private static void DrawTexturePalette(SerializedProperty texture, SerializedProperty colors)
        {
            bool extract;
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.PropertyField(texture, PaletteTexture);
                extract = EditorGUI.EndChangeCheck();
                using (new EditorGUI.DisabledScope(texture.objectReferenceValue == null))
                {
                    if (GUILayout.Button(ExtractTexture, GUILayout.Width(64f)))
                        extract = true;
                }
            }

            if (!extract || !(texture.objectReferenceValue is Texture2D source))
                return;

            Color[] extracted = RetroPaletteImporter.ExtractColorsFromTexture(source);
            if (extracted.Length > 0)
                WriteColorArrayProperty(colors, extracted);
            else
                Debug.LogWarning("[RetroStylizedPostFX] " + NoTextureColors);
        }

        private static void ShowCopyPresetMenu(RetroStylizedPostFXController ctrl)
        {
            var menu = new GenericMenu();
            AddPresets(RetroPalettePresets.MultiColorPresets);
            AddPresets(RetroPalettePresets.HardcorePresets);
            menu.ShowAsContext();

            void AddPresets(IReadOnlyList<RetroPalettePreset> presets)
            {
                foreach (RetroPalettePreset preset in presets)
                {
                    menu.AddItem(new GUIContent(PresetWithCount(preset)), false, () =>
                    {
                        if (ctrl == null)
                            return;

                        using (var serialized = new SerializedObject(ctrl))
                        {
                            WriteColorArrayProperty(serialized.FindProperty("customPalette"), RetroPalettePresets.GetPresetColors(preset));
                            serialized.FindProperty("palettePreset").intValue = (int)RetroPalettePreset.Custom;
                            if (serialized.ApplyModifiedProperties())
                                RetroPaletteSceneExtractor.RepaintPreviews();
                        }
                    });
                }
            }
        }

        private static void DrawCustomColors(SerializedProperty colors)
        {
            const int columns = 8;
            int count = Mathf.Min(colors.arraySize, RetroPalettePresets.MaxColors);
            int removeIndex = -1;
            for (int first = 0; first < count; first += columns)
            {
                Rect row = EditorGUILayout.GetControlRect(false, 37f);
                float step = row.width / columns;
                for (int column = 0; column < columns && first + column < count; column++)
                {
                    int index = first + column;
                    SerializedProperty color = colors.GetArrayElementAtIndex(index);
                    var field = new Rect(row.x + column * step, row.y, Mathf.Max(1f, step - 3f), 18f);
                    using (new EditorGUI.PropertyScope(field, GUIContent.none, color))
                    {
                        EditorGUI.BeginChangeCheck();
                        Color next = EditorGUI.ColorField(field, GUIContent.none, color.colorValue, false, false, false);
                        if (EditorGUI.EndChangeCheck())
                            color.colorValue = next;
                    }

                    var remove = new Rect(field.x, row.y + 19f, field.width, 16f);
                    if (GUI.Button(remove, RemoveSwatch(index), EditorStyles.miniButton))
                        removeIndex = index;
                }
            }

            if (removeIndex >= 0)
                colors.DeleteArrayElementAtIndex(removeIndex);

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(colors.arraySize >= RetroPalettePresets.MaxColors))
                {
                    if (GUILayout.Button(AddSwatch))
                    {
                        int index = colors.arraySize++;
                        colors.GetArrayElementAtIndex(index).colorValue = Color.white;
                    }
                }

                if (GUILayout.Button(ResetSwatches))
                    WriteColorArrayProperty(colors, RetroPalettePresets.CreateStarterPalette());

                GUILayout.Label($"{Mathf.Min(colors.arraySize, RetroPalettePresets.MaxColors)} / {RetroPalettePresets.MaxColors}",
                    EditorStyles.miniLabel);
            }
        }

        private static void WriteColorArrayProperty(SerializedProperty arrayProp, Color[] colors)
        {
            if (arrayProp == null || colors == null)
                return;

            int count = Mathf.Min(colors.Length, RetroPalettePresets.MaxColors);
            arrayProp.arraySize = count;
            for (int i = 0; i < count; i++)
                arrayProp.GetArrayElementAtIndex(i).colorValue = colors[i];
        }

        public static void DrawUnifiedControlPanel(
            SerializedObject so,
            RetroStylizedPostFXController ctrl,
            ref bool showAdvanced)
        {
            if (so == null || ctrl == null)
                return;

            so.Update();

            using (new EditorGUILayout.VerticalScope("HelpBox"))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(
                        RetroStylizedPostFXLocalization.T("URP Retro Stylized PostFX", "URP Retro Stylized PostFX 总控面板"),
                        EditorStyles.boldLabel);
                    GUILayout.FlexibleSpace();
                    RetroStylizedPostFXLocalization.DrawLanguageToggle();
                }

                SerializedProperty enableOutlineProp = so.FindProperty("enableOutline");
                SerializedProperty enablePixelProp = so.FindProperty("enablePixelation");
                SerializedProperty enablePaletteProp = so.FindProperty("enableRetroPalette");
                SerializedProperty scenePreviewProp = so.FindProperty("applyInSceneView");

                using (new EditorGUILayout.HorizontalScope())
                {
                    enableOutlineProp.boolValue = GUILayout.Toggle(
                        enableOutlineProp.boolValue,
                        RetroStylizedPostFXLocalization.T("Outline", "描边"),
                        "Button",
                        GUILayout.Height(22f));
                    enablePixelProp.boolValue = GUILayout.Toggle(
                        enablePixelProp.boolValue,
                        RetroStylizedPostFXLocalization.T("Pixelation", "像素化"),
                        "Button",
                        GUILayout.Height(22f));
                    enablePaletteProp.boolValue = GUILayout.Toggle(
                        enablePaletteProp.boolValue,
                        RetroStylizedPostFXLocalization.T("Palette", "复古色板"),
                        "Button",
                        GUILayout.Height(22f));
                    scenePreviewProp.boolValue = GUILayout.Toggle(
                        scenePreviewProp.boolValue,
                        RetroStylizedPostFXLocalization.T("Scene View", "Scene预览"),
                        "Button",
                        GUILayout.Height(22f));

                    if (GUILayout.Button(RetroStylizedPostFXLocalization.T("Reset", "重置默认"), GUILayout.Width(64f), GUILayout.Height(22f)))
                    {
                        Undo.RecordObject(ctrl, "Reset Retro Stylized PostFX Defaults");
                        ctrl.ResetToDefaults();
                        so.Update();
                        PrefabUtility.RecordPrefabInstancePropertyModifications(ctrl);
                        EditorUtility.SetDirty(ctrl);
                        RetroPaletteSceneExtractor.RepaintPreviews();
                        return;
                    }
                }

                EditorGUILayout.Space(6f);

                // 1. Outline
                EditorGUILayout.LabelField(
                    RetroStylizedPostFXLocalization.T("1. Outline (Pre-Pixelation)", "1. 描边 (像素化前)"),
                    EditorStyles.miniBoldLabel);
                using (new EditorGUI.DisabledScope(!enableOutlineProp.boolValue))
                {
                    EditorGUILayout.Slider(
                        so.FindProperty("outlineThickness"), 0f, 8f,
                        RetroStylizedPostFXLocalization.GC("Thickness", "描边粗细", "Outline width in pixels before pixelation.", "像素化前的描边粗细（像素尺度）"));
                    EditorGUILayout.Slider(
                        so.FindProperty("outlineOpacity"), 0f, 1f,
                        RetroStylizedPostFXLocalization.GC("Opacity", "描边不透明度", "Opacity of the outline ink.", "描边墨线不透明度"));
                    EditorGUILayout.PropertyField(
                        so.FindProperty("outlineColor"),
                        RetroStylizedPostFXLocalization.GC("Ink Color", "描边颜色", "Base outline ink color.", "描边基础墨色"));
                }

                EditorGUILayout.Space(5f);

                // 2. Pixelation
                EditorGUILayout.LabelField(
                    RetroStylizedPostFXLocalization.T("2. Pixelation", "2. 像素化"),
                    EditorStyles.miniBoldLabel);
                using (new EditorGUI.DisabledScope(!enablePixelProp.boolValue))
                {
                    EditorGUILayout.IntSlider(
                        so.FindProperty("pixelSize"), 1, 16,
                        RetroStylizedPostFXLocalization.GC("Grain Size", "像素颗粒大小", "Screen-space pixel block size (1 = off).", "像素网格颗粒大小（1 为关闭）"));
                    EditorGUILayout.Slider(
                        so.FindProperty("preserveOutlineInPixelation"), 0f, 1f,
                        RetroStylizedPostFXLocalization.GC("Preserve Outline", "描边保留强度", "Keeps dark pre-pixelation outlines solid at coarse grain sizes.", "粗颗粒下保持描边连贯清晰"));
                }

                EditorGUILayout.Space(5f);

                // 3. Retro Palette
                EditorGUILayout.LabelField(
                    RetroStylizedPostFXLocalization.T("3. Retro Palette (Post-Pixelation)", "3. 复古色板 (像素化后)"),
                    EditorStyles.miniBoldLabel);
                SerializedProperty presetProp = so.FindProperty("palettePreset");
                DrawPresetGroup(presetProp, MultiColorTitle, RetroPalettePresets.MultiColorPresets);
                DrawPresetGroup(presetProp, HardcoreTitle, RetroPalettePresets.HardcorePresets);
                DrawCustomPaletteSection(so, ctrl, presetProp);

                using (new EditorGUI.DisabledScope(!enablePaletteProp.boolValue))
                {
                    EditorGUILayout.Slider(
                        so.FindProperty("ditherStrength"), 0f, 1f,
                        RetroStylizedPostFXLocalization.GC("Ordered Dither", "有序抖动强度", "Pixel-aligned Bayer 4x4 ordered dithering (0 = flat bands).", "像素对齐 Bayer 4x4 有序抖动（0 为纯平涂）"));
                    EditorGUILayout.Slider(
                        so.FindProperty("paletteStrength"), 0f, 1f,
                        RetroStylizedPostFXLocalization.GC("Palette Blend", "色板融合强度", "Blend factor toward quantized palette colors.", "向复古色板对齐的混合强度"));
                }

                EditorGUILayout.Space(4f);

                showAdvanced = EditorGUILayout.Foldout(
                    showAdvanced,
                    RetroStylizedPostFXLocalization.T("Advanced (Ink Mix / Edge Sensitivity)", "高级微调 (描边混色 / 敏感度)"),
                    true);
                if (showAdvanced)
                {
                    using (new EditorGUI.IndentLevelScope())
                    {
                        EditorGUILayout.Slider(
                            so.FindProperty("outlineColorTintMix"), 0f, 1f,
                            RetroStylizedPostFXLocalization.GC("Surface Tint Mix", "描边混原色比例", "Harmonizes outline ink with underlying surface color.", "描边混入原色调比例"));
                        EditorGUILayout.Slider(
                            so.FindProperty("depthSensitivity"), 0f, 5f,
                            RetroStylizedPostFXLocalization.GC("Depth Sensitivity", "深度轮廓敏感度", "Sensitivity for depth silhouette edges.", "深度轮廓边敏感度"));
                        EditorGUILayout.Slider(
                            so.FindProperty("normalSensitivity"), 0f, 3f,
                            RetroStylizedPostFXLocalization.GC("Normal Sensitivity", "法线折角敏感度", "Sensitivity for surface normal creases.", "法线折角边缘敏感度"));
                    }
                }
            }

            if (so.ApplyModifiedProperties())
                RetroPaletteSceneExtractor.RepaintPreviews();
        }

        private static void DrawPaletteSwatchStrip(int count, Func<int, Color> getColor)
        {
            const int columns = 16;
            for (int first = 0; first < count; first += columns)
            {
                Rect row = EditorGUILayout.GetControlRect(false, 14f);
                float step = row.width / columns;
                for (int column = 0; column < columns && first + column < count; column++)
                {
                    Color color = getColor(first + column);
                    color.a = 1f;
                    EditorGUI.DrawRect(new Rect(row.x + column * step, row.y, Mathf.Max(1f, step - 1f), row.height), color);
                }
            }
        }
    }
}
