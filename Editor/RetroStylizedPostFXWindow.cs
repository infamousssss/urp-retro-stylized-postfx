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

        [MenuItem("Tools/Retro Stylized PostFX/Control Panel")]
        public static void ShowWindow()
        {
            RetroStylizedPostFXWindow window = GetWindow<RetroStylizedPostFXWindow>(false, "Retro PostFX", true);
            window.minSize = new Vector2(320f, 360f);
            window.Show();
        }

        private void OnEnable()
        {
            RefreshTarget();
        }

        private void OnHierarchyChange()
        {
            RefreshTarget();
            Repaint();
        }

        private void RefreshTarget()
        {
            RetroStylizedPostFXController found = Object.FindAnyObjectByType<RetroStylizedPostFXController>();
            if (found != m_Controller)
            {
                m_Controller = found;
                m_SerializedController = m_Controller != null ? new SerializedObject(m_Controller) : null;
            }
            else if (m_Controller != null && m_SerializedController == null)
            {
                m_SerializedController = new SerializedObject(m_Controller);
            }
        }

        private void OnGUI()
        {
            if (m_Controller == null)
                RefreshTarget();

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("Outline · Pixelation · Retro Palette", EditorStyles.miniBoldLabel);
                GUILayout.FlexibleSpace();
                if (m_Controller != null && GUILayout.Button("Select Controller", EditorStyles.toolbarButton))
                {
                    Selection.activeGameObject = m_Controller.gameObject;
                    EditorGUIUtility.PingObject(m_Controller.gameObject);
                }
            }

            if (m_Controller == null)
            {
                EditorGUILayout.HelpBox("No RetroStylizedPostFXController found in the active scene.", MessageType.Info);
                if (GUILayout.Button("Setup Active URP Renderer & Main Camera", GUILayout.Height(28f)))
                {
                    RetroStylizedPostFXSetup.SetupActiveURPRendererAndCamera();
                    RefreshTarget();
                }
                return;
            }

            if (m_SerializedController == null || m_SerializedController.targetObject != m_Controller)
                m_SerializedController = new SerializedObject(m_Controller);

            m_ScrollPos = EditorGUILayout.BeginScrollView(m_ScrollPos);
            RetroStylizedPostFXControllerEditor.DrawUnifiedControlPanel(m_SerializedController, m_Controller, ref m_ShowAdvanced);
            EditorGUILayout.EndScrollView();
        }
    }
}
