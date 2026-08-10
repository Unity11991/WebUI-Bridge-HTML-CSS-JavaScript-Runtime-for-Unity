using UnityEditor;
using UnityEngine;
using WebUIBridge.Runtime.Core;

namespace WebUIBridge.Editor
{
    [CustomEditor(typeof(WebUIPage))]
    public class WebUIPageEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.Space(5);
            EditorGUILayout.HelpBox("WebUI Bridge — HTML/CSS/JS Authoring for Unity UI Toolkit", MessageType.Info);
            EditorGUILayout.Space(5);

            DrawDefaultInspector();

            EditorGUILayout.Space(10);
            if (GUILayout.Button("Rebuild WebUI Hierarchy", GUILayout.Height(32)))
            {
                WebUIPage page = (WebUIPage)target;
                page.Render();
                EditorUtility.SetDirty(page);
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
