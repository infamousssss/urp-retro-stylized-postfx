using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RetroStylizedPostFX.Editor
{
    public static class RetroStylizedPostFXSetup
    {
        [MenuItem("Tools/Retro Stylized PostFX/Setup Active URP Renderer & Main Camera")]
        public static void SetupActiveURPRendererAndCamera()
        {
            var renderers = CollectActiveURPRenderers();
            if (renderers.Count == 0)
            {
                Debug.LogWarning("[RetroStylizedPostFX] No UniversalRendererData found. Make sure URP is configured in Graphics/Quality Settings.");
            }

            foreach (UniversalRendererData rendererData in renderers)
            {
                if (rendererData == null) continue;

                RetroStylizedPostFXFeature feature = null;
                foreach (ScriptableRendererFeature existing in rendererData.rendererFeatures)
                {
                    if (existing is RetroStylizedPostFXFeature f)
                    {
                        feature = f;
                        break;
                    }
                }

                if (feature == null)
                {
                    feature = ScriptableObject.CreateInstance<RetroStylizedPostFXFeature>();
                    feature.name = "RetroStylizedPostFXFeature";
                    AssetDatabase.AddObjectToAsset(feature, rendererData);

                    SerializedObject so = new SerializedObject(rendererData);
                    SerializedProperty listProp = so.FindProperty("m_RendererFeatures");
                    if (listProp != null)
                    {
                        int idx = listProp.arraySize;
                        listProp.InsertArrayElementAtIndex(idx);
                        listProp.GetArrayElementAtIndex(idx).objectReferenceValue = feature;
                        so.ApplyModifiedProperties();
                    }
                }

                feature.AssignDefaultShaders();
                EditorUtility.SetDirty(feature);
                rendererData.SetDirty();
                EditorUtility.SetDirty(rendererData);
            }

            Camera mainCam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
            if (mainCam != null)
            {
                RetroStylizedPostFXController ctrl = mainCam.GetComponent<RetroStylizedPostFXController>();
                if (ctrl == null)
                {
                    ctrl = mainCam.gameObject.AddComponent<RetroStylizedPostFXController>();
                    ctrl.ResetToDefaults();
                    EditorUtility.SetDirty(ctrl);
                    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                }
                Selection.activeGameObject = mainCam.gameObject;
            }
            else
            {
                Debug.LogWarning("[RetroStylizedPostFX] No active camera found in the scene (Camera.main and FindAnyObjectByType<Camera>() both returned null). No RetroStylizedPostFXController was mounted.");
            }

            AssetDatabase.SaveAssets();
            if (mainCam != null)
                Debug.Log($"[RetroStylizedPostFX] Configured {renderers.Count} URP Renderer(s) and camera controller on '{mainCam.name}'.");
        }

        private static List<UniversalRendererData> CollectActiveURPRenderers()
        {
            var result = new List<UniversalRendererData>();
            var seen = new HashSet<UniversalRendererData>();

            void AddFromPipelineAsset(RenderPipelineAsset rpAsset)
            {
                if (rpAsset is not UniversalRenderPipelineAsset urpAsset)
                    return;

                SerializedObject so = new SerializedObject(urpAsset);
                SerializedProperty listProp = so.FindProperty("m_RendererDataList");
                if (listProp == null) return;

                for (int i = 0; i < listProp.arraySize; i++)
                {
                    if (listProp.GetArrayElementAtIndex(i).objectReferenceValue is UniversalRendererData rd && seen.Add(rd))
                        result.Add(rd);
                }
            }

            AddFromPipelineAsset(QualitySettings.renderPipeline);
            AddFromPipelineAsset(GraphicsSettings.defaultRenderPipeline);

            if (result.Count == 0)
            {
                string[] guids = AssetDatabase.FindAssets("t:UniversalRendererData");
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    UniversalRendererData rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
                    if (rd != null && seen.Add(rd))
                        result.Add(rd);
                }
            }

            return result;
        }
    }
}
