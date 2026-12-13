using UnityEditor;
using UnityEngine;

namespace RetroStylizedPostFX.Editor
{
    [CustomEditor(typeof(RetroStylizedPostFXController))]
    public class RetroStylizedPostFXControllerEditor : UnityEditor.Editor
    {
        private static readonly string[] PresetLabels =
        {
            "奇幻",
            "复古科幻",
            "怀旧暖阳",
            "经典掌机",
            "自定义"
        };

        private bool m_ShowAdvanced;

        public override void OnInspectorGUI()
        {
            RetroStylizedPostFXController ctrl = (RetroStylizedPostFXController)target;
            DrawUnifiedControlPanel(serializedObject, ctrl, ref m_ShowAdvanced);

            EditorGUILayout.Space(4f);
            if (GUILayout.Button("弹出独立可停靠总控窗口 (Open Control Panel)", GUILayout.Height(26f)))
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
                EditorGUILayout.LabelField("URP Retro Stylized PostFX 总控面板", EditorStyles.boldLabel);

                SerializedProperty enableOutlineProp = so.FindProperty("enableOutline");
                SerializedProperty enablePixelProp = so.FindProperty("enablePixelation");
                SerializedProperty enablePaletteProp = so.FindProperty("enableRetroPalette");
                SerializedProperty scenePreviewProp = so.FindProperty("applyInSceneView");

                using (new EditorGUILayout.HorizontalScope())
                {
                    enableOutlineProp.boolValue = GUILayout.Toggle(enableOutlineProp.boolValue, "描边", "Button", GUILayout.Height(22f));
                    enablePixelProp.boolValue = GUILayout.Toggle(enablePixelProp.boolValue, "像素化", "Button", GUILayout.Height(22f));
                    enablePaletteProp.boolValue = GUILayout.Toggle(enablePaletteProp.boolValue, "复古色板", "Button", GUILayout.Height(22f));
                    scenePreviewProp.boolValue = GUILayout.Toggle(scenePreviewProp.boolValue, "Scene预览", "Button", GUILayout.Height(22f));

                    if (GUILayout.Button("重置默认", GUILayout.Width(68f), GUILayout.Height(22f)))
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
                EditorGUILayout.LabelField("1. 描边 (像素化前)", EditorStyles.miniBoldLabel);
                using (new EditorGUI.DisabledScope(!enableOutlineProp.boolValue))
                {
                    EditorGUILayout.Slider(so.FindProperty("outlineThickness"), 0f, 8f, new GUIContent("描边粗细"));
                    EditorGUILayout.Slider(so.FindProperty("outlineOpacity"), 0f, 1f, new GUIContent("描边不透明度"));
                    EditorGUILayout.PropertyField(so.FindProperty("outlineColor"), new GUIContent("描边颜色"));
                }

                EditorGUILayout.Space(5f);

                // 2. Pixelation
                EditorGUILayout.LabelField("2. 像素化", EditorStyles.miniBoldLabel);
                using (new EditorGUI.DisabledScope(!enablePixelProp.boolValue))
                {
                    EditorGUILayout.IntSlider(so.FindProperty("pixelSize"), 1, 16, new GUIContent("像素颗粒大小"));
                    EditorGUILayout.Slider(so.FindProperty("preserveOutlineInPixelation"), 0f, 1f, new GUIContent("描边保留强度"));
                }

                EditorGUILayout.Space(5f);

                // 3. Retro Palette
                EditorGUILayout.LabelField("3. 复古色板 (像素化后)", EditorStyles.miniBoldLabel);
                using (new EditorGUI.DisabledScope(!enablePaletteProp.boolValue))
                {
                    SerializedProperty presetProp = so.FindProperty("palettePreset");
                    int currentPresetIdx = Mathf.Clamp(presetProp.enumValueIndex, 0, PresetLabels.Length - 1);
                    int nextPresetIdx = GUILayout.Toolbar(currentPresetIdx, PresetLabels, GUILayout.Height(22f));
                    if (nextPresetIdx != currentPresetIdx)
                        presetProp.enumValueIndex = nextPresetIdx;

                    RetroPalettePreset activePreset = (RetroPalettePreset)nextPresetIdx;
                    Color[] swatchColors = activePreset == RetroPalettePreset.Custom
                        ? ctrl.customPalette
                        : RetroPalettePresets.GetPresetColors(activePreset);
                    DrawPaletteSwatchStrip(swatchColors);

                    EditorGUILayout.Slider(so.FindProperty("ditherStrength"), 0f, 1f, new GUIContent("有序抖动强度"));
                    EditorGUILayout.Slider(so.FindProperty("paletteStrength"), 0f, 1f, new GUIContent("色板融合强度"));

                    if (activePreset == RetroPalettePreset.Custom)
                    {
                        EditorGUILayout.PropertyField(so.FindProperty("customPalette"), new GUIContent("自定义调色板"), true);
                    }
                }

                EditorGUILayout.Space(4f);

                showAdvanced = EditorGUILayout.Foldout(showAdvanced, "高级微调 (描边混色 / 敏感度)", true);
                if (showAdvanced)
                {
                    using (new EditorGUI.IndentLevelScope())
                    {
                        EditorGUILayout.Slider(so.FindProperty("outlineColorTintMix"), 0f, 1f, new GUIContent("描边混原色比例"));
                        EditorGUILayout.Slider(so.FindProperty("depthSensitivity"), 0f, 5f, new GUIContent("深度轮廓敏感度"));
                        EditorGUILayout.Slider(so.FindProperty("normalSensitivity"), 0f, 3f, new GUIContent("法线折角敏感度"));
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
