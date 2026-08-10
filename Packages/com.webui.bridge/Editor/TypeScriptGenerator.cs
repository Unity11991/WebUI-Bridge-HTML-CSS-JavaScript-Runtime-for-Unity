using System.IO;
using UnityEditor;
using UnityEngine;

namespace WebUIBridge.Editor
{
    public static class TypeScriptGenerator
    {
        [MenuItem("Window/WebUI Bridge/Generate Unity.d.ts Declarations")]
        public static void GenerateDeclarations()
        {
            string declarationContent = @"/**
 * WebUI Bridge — Unity API TypeScript Declarations
 * Auto-generated for VS Code & Rider autocomplete
 */

declare namespace Unity {
    namespace Game {
        function start(): void;
        function pause(): void;
    }

    namespace Scene {
        function load(sceneName: string): void;
    }

    namespace Audio {
        function play(soundName: string): void;
    }

    namespace Player {
        function getProfile(): Promise<object>;
    }

    function on(eventName: string, callback: (data?: any) => void): void;
}
";
            string outputPath = Path.Combine(Application.dataPath, "Unity.d.ts");
            File.WriteAllText(outputPath, declarationContent);
            AssetDatabase.Refresh();
            Debug.Log($"[WebUI Bridge] Successfully generated TypeScript declaration file at: '{outputPath}'");
        }
    }
}
