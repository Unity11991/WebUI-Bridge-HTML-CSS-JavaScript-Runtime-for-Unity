using System;
using WebUIBridge.Runtime.Assets;
using WebUIBridge.Runtime.Bridge;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.Events;
using WebUIBridge.Runtime.HTML;
using WebUIBridge.Runtime.JavaScript;
using WebUIBridge.Runtime.Layout;
using WebUIBridge.Runtime.Rendering;
using WebUIBridge.Runtime.Style;

namespace WebUIBridge.Runtime.Core
{
    /// <summary>
    /// Central runtime container holding instances of:
    /// Document, JavaScriptRuntime, StyleEngine, LayoutEngine, Renderer, EventSystem, AssetLoader, and UnityBridge.
    /// </summary>
    public class WebUIContext : IDisposable
    {
        public Document Document { get; set; } = new Document();
        public IJavaScriptRuntime JavaScriptRuntime { get; set; }
        public IWebUIStyleEngine StyleEngine { get; set; }
        public IWebUILayoutEngine LayoutEngine { get; set; }
        public IWebUIRenderer Renderer { get; set; }
        public IWebUIEventSystem EventSystem { get; set; }
        public IWebUIAssetLoader AssetLoader { get; set; }
        public IWebUIBridge UnityBridge { get; set; }

        public bool IsInitialized { get; private set; }

        public void LoadHTML(string html)
        {
            Document = HTMLParser.ParseDocument(html);
        }

        public void Initialize(string baseAssetDirectory)
        {
            AssetLoader = new WebUIAssetLoader(baseAssetDirectory);
            IsInitialized = true;
        }

        public void Dispose()
        {
            JavaScriptRuntime?.Dispose();
            StyleEngine?.Dispose();
            LayoutEngine?.Dispose();
            Renderer?.Dispose();
            EventSystem?.Dispose();
            UnityBridge?.Dispose();
            IsInitialized = false;
        }
    }
}
