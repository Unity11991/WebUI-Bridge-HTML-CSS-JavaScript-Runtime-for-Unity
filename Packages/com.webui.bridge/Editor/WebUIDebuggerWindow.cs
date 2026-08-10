using UnityEditor;
using UnityEngine;
using WebUIBridge.Runtime.Core;
using WebUIBridge.Runtime.Diagnostics;

namespace WebUIBridge.Editor
{
    public class WebUIDebuggerWindow : EditorWindow
    {
        private int _selectedTab = 0;
        private readonly string[] _tabs = { "Console", "DOM Inspector", "CSS Inspector", "Runtime Statistics" };

        [MenuItem("Window/WebUI Bridge/WebUI Debugger Tools")]
        public static void ShowWindow()
        {
            var window = GetWindow<WebUIDebuggerWindow>("WebUI Debugger");
            window.minSize = new Vector2(500, 400);
            window.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("WebUI Bridge — Developer & Profiler Tools", EditorStyles.boldLabel);
            _selectedTab = GUILayout.Toolbar(_selectedTab, _tabs);
            EditorGUILayout.Space(10);

            switch (_selectedTab)
            {
                case 0: DrawConsoleTab(); break;
                case 1: DrawDOMInspectorTab(); break;
                case 2: DrawCSSInspectorTab(); break;
                case 3: DrawRuntimeStatisticsTab(); break;
            }
        }

        private void DrawConsoleTab()
        {
            EditorGUILayout.HelpBox("WebUI Console Output (LOG, INFO, WARNING, ERROR)", MessageType.Info);
            EditorGUILayout.TextField("Console Output", "[WebUI Console] Initialized cleanly.");
        }

        private void DrawDOMInspectorTab()
        {
            EditorGUILayout.HelpBox("DOM Tree Inspector (Document > body > div#app)", MessageType.Info);
            EditorGUILayout.LabelField("• Document");
            EditorGUILayout.LabelField("  └── body");
            EditorGUILayout.LabelField("      └── div#app");
            EditorGUILayout.LabelField("          ├── h1.title");
            EditorGUILayout.LabelField("          └── button#play");
        }

        private void DrawCSSInspectorTab()
        {
            EditorGUILayout.HelpBox("CSS Inspector (Matched Rules & Computed Style)", MessageType.Info);
            EditorGUILayout.LabelField("Matched Rule: .title { color: #ffffff; font-size: 24px; }");
            EditorGUILayout.LabelField("Computed Style: display: flex; flex-direction: column;");
        }

        private void DrawRuntimeStatisticsTab()
        {
            EditorGUILayout.HelpBox("Runtime Statistics & Profiler Metrics", MessageType.Info);
            EditorGUILayout.LabelField($"Active DOM Nodes: {WebUIProfiler.ActiveNodeCount}");
            EditorGUILayout.LabelField($"Active CSS Rules: {WebUIProfiler.ActiveRuleCount}");
            EditorGUILayout.LabelField($"Last Layout Execution Time: {WebUIProfiler.LastExecutionTimeMs:F4} ms");
        }
    }
}
