using UnityEditor;
using UnityEngine;

namespace RetroStylizedPostFX.Editor
{
    public class RetroStylizedPostFXWindow : EditorWindow
    {
        private RetroStylizedPostFXController m_Controller;
        private SerializedObject m_SerializedController;
        private Vector2 m_ScrollPos;
        private bool m_ShowAdvanced;
        private bool m_PlayModeCallbackSubscribed;

        [MenuItem("Tools/Retro Stylized PostFX/Control Panel")]
        public static void ShowWindow()
        {
            RetroStylizedPostFXWindow window = GetWindow<RetroStylizedPostFXWindow>(false, "Retro PostFX", true);
            window.minSize = new Vector2(320f, 360f);
            window.Show();
        }

        private void OnEnable()
        {
            if (!m_PlayModeCallbackSubscribed)
            {
                EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
                m_PlayModeCallbackSubscribed = true;
            }
            RefreshTarget();
        }

        private void OnDisable()
        {
            if (m_PlayModeCallbackSubscribed)
            {
                EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
                m_PlayModeCallbackSubscribed = false;
            }
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode || state == PlayModeStateChange.EnteredEditMode)
            {
                m_Controller = null;
                m_SerializedController = null;
                RefreshTarget();
                Repaint();
            }
        }

        private void OnHierarchyChange()
        {
            RefreshTarget();
            Repaint();
        }

        private void RefreshTarget()
        {
            RetroStylizedPostFXController found = Object.FindAnyObjectByType<RetroStylizedPostFXController>();
            if (found == null)
            {
                bool hadTarget = !ReferenceEquals(m_Controller, null) || m_SerializedController != null;
                m_Controller = null;
                m_SerializedController = null;
                if (hadTarget)
                    Repaint();
                return;
            }

            bool targetChanged = !ReferenceEquals(m_Controller, found);
            if (targetChanged || m_SerializedController == null || m_SerializedController.targetObject == null)
            {
                m_Controller = found;
                m_SerializedController = new SerializedObject(found);
                Repaint();
            }
        }

        private void OnGUI()
        {
            if (m_Controller == null)
                RefreshTarget();

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label(
                    RetroStylizedPostFXLocalization.T("Outline · Pixelation · Retro Palette", "描边 · 像素化 · 复古色板"),
                    EditorStyles.miniBoldLabel);
                GUILayout.FlexibleSpace();
                if (m_Controller != null && GUILayout.Button(
                        RetroStylizedPostFXLocalization.T("Select Controller", "选中控制器"),
                        EditorStyles.toolbarButton))
                {
                    Selection.activeGameObject = m_Controller.gameObject;
                    EditorGUIUtility.PingObject(m_Controller.gameObject);
                }
            }

            if (m_Controller == null)
            {
                EditorGUILayout.HelpBox(
                    RetroStylizedPostFXLocalization.T(
                        "No RetroStylizedPostFXController found in the active scene.",
                        "当前场景未检测到 RetroStylizedPostFXController 组件。"),
                    MessageType.Info);
                if (GUILayout.Button(
                        RetroStylizedPostFXLocalization.T(
                            "Setup Active URP Renderer & Main Camera",
                            "一键挂载并配置当前 URP Renderer 与主相机"),
                        GUILayout.Height(28f)))
                {
                    RetroStylizedPostFXSetup.SetupActiveURPRendererAndCamera();
                    RefreshTarget();
                    Repaint();
                }
                return;
            }

            if (m_SerializedController == null || m_SerializedController.targetObject != m_Controller)
                m_SerializedController = new SerializedObject(m_Controller);

            using (var scroll = new EditorGUILayout.ScrollViewScope(m_ScrollPos))
            {
                m_ScrollPos = scroll.scrollPosition;
                RetroStylizedPostFXControllerEditor.DrawUnifiedControlPanel(m_SerializedController, m_Controller, ref m_ShowAdvanced);
            }
        }
    }
}
