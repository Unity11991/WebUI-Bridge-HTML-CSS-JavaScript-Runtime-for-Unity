using UnityEditor;
using UnityEngine;
using WebUIBridge.Runtime.Core;

namespace WebUIBridge.Editor
{
    public class WebUIFileWatcher : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
        {
            bool webUIAssetChanged = false;
            foreach (string path in importedAssets)
            {
                if (path.EndsWith(".html", System.StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".htm", System.StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".css", System.StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".js", System.StringComparison.OrdinalIgnoreCase))
                {
                    webUIAssetChanged = true;
                    break;
                }
            }

            if (webUIAssetChanged)
            {
                var pages = Object.FindObjectsByType<WebUIPage>(FindObjectsSortMode.None);
                foreach (var page in pages)
                {
                    page.Render();
                }

                var allMono = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
                foreach (var mb in allMono)
                {
                    if (mb != null && mb.GetType().Name == "WebUIBridgeShowcaseRunner")
                    {
                        var method = mb.GetType().GetMethod("RenderShowcasePage");
                        method?.Invoke(mb, null);
                    }
                }
            }
        }
    }
}
