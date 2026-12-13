using UnityEditor;
using UnityEngine;

namespace RetroStylizedPostFX.Editor
{
    [CustomEditor(typeof(RetroStylizedPostFXController))]
    public class RetroStylizedPostFXControllerEditor : UnityEditor.Editor
    {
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

        public static void DrawUnifiedControlPanel(
            SerializedObject so,
            RetroStylizedPostFXController ctrl,
            ref bool showAdvanced)
        {
            if (so == null || ctrl == null)
                return;

            so.Update();
            EditorGUI.BeginChangeCheck();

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
                        EditorUtility.SetDirty(ctrl);
                        SceneView.RepaintAll();
                        EditorApplication.QueuePlayerLoopUpdate();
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
                using (new EditorGUI.DisabledScope(!enablePaletteProp.boolValue))
                {
                    SerializedProperty presetProp = so.FindProperty("palettePreset");
                    string[] labels = RetroStylizedPostFXLocalization.GetPresetLabels();
                    int currentPresetIdx = Mathf.Clamp(presetProp.enumValueIndex, 0, labels.Length - 1);
                    int nextPresetIdx = GUILayout.Toolbar(currentPresetIdx, labels, GUILayout.Height(22f));
                    if (nextPresetIdx != currentPresetIdx)
                        presetProp.enumValueIndex = nextPresetIdx;

                    RetroPalettePreset activePreset = (RetroPalettePreset)nextPresetIdx;
                    Color[] swatchColors = activePreset == RetroPalettePreset.Custom
                        ? ctrl.customPalette
                        : RetroPalettePresets.GetPresetColors(activePreset);
                    DrawPaletteSwatchStrip(swatchColors);

                    EditorGUILayout.Slider(
                        so.FindProperty("ditherStrength"), 0f, 1f,
                        RetroStylizedPostFXLocalization.GC("Ordered Dither", "有序抖动强度", "Pixel-aligned Bayer 4x4 ordered dithering (0 = flat bands).", "像素对齐 Bayer 4x4 有序抖动（0 为纯平涂）"));
                    EditorGUILayout.Slider(
                        so.FindProperty("paletteStrength"), 0f, 1f,
                        RetroStylizedPostFXLocalization.GC("Palette Blend", "色板融合强度", "Blend factor toward quantized palette colors.", "向复古色板对齐的混合强度"));

                    if (activePreset == RetroPalettePreset.Custom)
                    {
                        EditorGUILayout.PropertyField(
                            so.FindProperty("customPalette"),
                            RetroStylizedPostFXLocalization.GC("Custom Palette", "自定义调色板", "Up to 32 user colors.", "自定义色板（最多 32 色）"),
                            true);
                    }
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

            if (EditorGUI.EndChangeCheck())
            {
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(ctrl);
                SceneView.RepaintAll();
                EditorApplication.QueuePlayerLoopUpdate();
            }
        }

        private static void DrawPaletteSwatchStrip(Color[] colors)
        {
            Rect stripRect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.Height(14f), GUILayout.ExpandWidth(true));
            stripRect = EditorGUI.IndentedRect(stripRect);
            EditorGUI.DrawRect(stripRect, new Color(0.12f, 0.12f, 0.12f, 1f));

            if (colors == null || colors.Length == 0)
                return;

            int count = Mathf.Min(colors.Length, RetroPalettePresets.MaxColors);
            float innerPad = 1f;
            float availW = Mathf.Max(1f, stripRect.width - innerPad * 2f);
            float cellW = availW / count;
            float y = stripRect.y + innerPad;
            float h = Mathf.Max(1f, stripRect.height - innerPad * 2f);

            for (int i = 0; i < count; i++)
            {
                float x = stripRect.x + innerPad + i * cellW;
                Rect r = new Rect(x, y, Mathf.Ceil(cellW), h);
                Color c = colors[i];
                c.a = 1f;
                EditorGUI.DrawRect(r, c);
            }
        }
    }
}
