using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using WebUIBridge.Runtime.Animation;
using WebUIBridge.Runtime.Assets;
using WebUIBridge.Runtime.Core;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.Events;
using WebUIBridge.Runtime.HTML;
using WebUIBridge.Runtime.JavaScript;
using WebUIBridge.Runtime.Layout;
using WebUIBridge.Runtime.Rendering;
using WebUIBridge.Runtime.Style;

namespace WebUIBridge.POC
{
    [ExecuteAlways]
    [RequireComponent(typeof(UIDocument))]
    public class WebUIBridgeShowcaseRunner : MonoBehaviour
    {
        private UIDocument _uiDocument;
        private WebUIContext _context;
        private WebUIRenderer _renderer;
        private WebUIStyleEngine _styleEngine;
        private WebUIAnimationEngine _animationEngine;
        private JintJavaScriptRuntime _jsRuntime;
        private WebUIEventSystem _eventSystem;
        private FileSystemWatcher? _fileWatcher;
        private volatile bool _needRebuild;

        private void OnValidate()
        {
            _needRebuild = true;
        }

        private void OnEnable()
        {
            _uiDocument = GetComponent<UIDocument>();
            _context = new WebUIContext();
            _context.Initialize(Application.dataPath);

            _styleEngine = new WebUIStyleEngine();
            _renderer = new WebUIRenderer();
            _jsRuntime = new JintJavaScriptRuntime();
            _eventSystem = new WebUIEventSystem();

            StartFileWatcher();
            RenderShowcasePage();
        }

        private void StartFileWatcher()
        {
            try
            {
                string sampleDir = Path.Combine(Application.dataPath, "WebUIBridge", "Samples", "Showcase");
                if (!Directory.Exists(sampleDir)) return;

                _fileWatcher = new FileSystemWatcher(sampleDir);
                _fileWatcher.Filter = "*.*";
                _fileWatcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size;
                _fileWatcher.Changed += (s, e) => { _needRebuild = true; };
                _fileWatcher.Created += (s, e) => { _needRebuild = true; };
                _fileWatcher.Renamed += (s, e) => { _needRebuild = true; };
                _fileWatcher.EnableRaisingEvents = true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WebUI Hot Reload] Exception starting FileSystemWatcher: {ex.Message}");
            }
        }

        public void RenderShowcasePage()
        {
            if (_uiDocument == null || _uiDocument.rootVisualElement == null) return;
            VisualElement root = _uiDocument.rootVisualElement;
            root.Clear();

            string sampleDir = Path.Combine(Application.dataPath, "WebUIBridge", "Samples", "Showcase");
            string htmlPath = Path.Combine(sampleDir, "index.html");
            string cssPath = Path.Combine(sampleDir, "style.css");
            string jsPath = Path.Combine(sampleDir, "app.js");

            string htmlContent = File.Exists(htmlPath) ? File.ReadAllText(htmlPath) : "<div><h1>WebUI Bridge Basic Showcase</h1></div>";
            string cssContent = File.Exists(cssPath) ? File.ReadAllText(cssPath) : "";
            string jsContent = File.Exists(jsPath) ? File.ReadAllText(jsPath) : "";

            // Reset JS engine & style engine state for clean reload
            _styleEngine = new WebUIStyleEngine();
            _renderer = new WebUIRenderer();
            _jsRuntime?.Dispose();
            _jsRuntime = new JintJavaScriptRuntime();
            _eventSystem = new WebUIEventSystem();

            // 1. Parse HTML
            Document doc = HTMLParser.ParseDocument(htmlContent);
            _context.Document = doc;

            // 2. Parse & Cascade CSS
            _styleEngine.ParseStyleSheet(cssContent);

            var styleElems = doc.QuerySelectorAll("style");
            foreach (var sElem in styleElems)
            {
                if (!string.IsNullOrWhiteSpace(sElem.TextContent))
                {
                    _styleEngine.ParseStyleSheet(sElem.TextContent);
                }
            }

            _styleEngine.ApplyStyles(doc, _styleEngine.Rules.ToList());
            WebUIStyleEngine.ProcessImportsAndFontLinks(cssContent, doc);

            // 3. Render VisualElement Tree
            var assetLoader = new ShowcaseAssetLoader(sampleDir);
            VisualElement pageVe = _renderer.Render(doc, _styleEngine, assetLoader);
            root.Add(pageVe);

            // 4. Initialize Animation Engine
            _animationEngine = new WebUIAnimationEngine();
            _animationEngine.BindAnimations(pageVe, _renderer.NodeElementMap, _styleEngine);

            // 5. Initialize JS DOM Proxy & Execute Script
            _jsRuntime.Initialize(doc, _eventSystem);
            _jsRuntime.Evaluate(jsContent);

            // 6. Bind Event System
            _eventSystem.BindUIElements(pageVe, _renderer.NodeElementMap);
            Debug.Log("[WebUI Hot Reload] Showcase re-rendered cleanly!");
        }

        private void Update()
        {
            if (_needRebuild)
            {
                _needRebuild = false;
                RenderShowcasePage();
            }

            if (Application.isPlaying)
            {
                _jsRuntime?.Update(Time.deltaTime);
                _animationEngine?.Update(Time.deltaTime);
            }
            else
            {
                _animationEngine?.Update(0.016f);
            }
        }

        private void OnDisable()
        {
            if (_fileWatcher != null)
            {
                _fileWatcher.EnableRaisingEvents = false;
                _fileWatcher.Dispose();
                _fileWatcher = null;
            }
            _jsRuntime?.Dispose();
            _context?.Dispose();
        }
    }

    public class ShowcaseAssetLoader : IWebUIAssetLoader
    {
        public string BaseDirectory { get; }

        public ShowcaseAssetLoader(string baseDir)
        {
            BaseDirectory = baseDir ?? string.Empty;
        }

        public string ResolvePath(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return BaseDirectory;
            return Path.Combine(BaseDirectory, relativePath);
        }

        public bool AssetExists(string relativePath)
        {
            string fullPath = ResolvePath(relativePath);
            return File.Exists(fullPath);
        }

        public string LoadTextAsset(string relativePath)
        {
            string fullPath = ResolvePath(relativePath);
            return File.Exists(fullPath) ? File.ReadAllText(fullPath) : string.Empty;
        }

        public System.Threading.Tasks.Task<string> LoadTextAssetAsync(string relativePath)
        {
            return System.Threading.Tasks.Task.FromResult(LoadTextAsset(relativePath));
        }

        public Texture2D? LoadTexture(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return null;

            string[] candidatePaths = new[]
            {
                ResolvePath(relativePath),
                Path.Combine(BaseDirectory, "Images", Path.GetFileName(relativePath)),
                Path.Combine(Application.dataPath, relativePath),
                Path.Combine(Application.dataPath, "WebUIBridge/Samples/Showcase/Images", Path.GetFileName(relativePath))
            };

            foreach (var fullPath in candidatePaths)
            {
                if (File.Exists(fullPath))
                {
                    byte[] bytes = File.ReadAllBytes(fullPath);
                    var tex = new Texture2D(2, 2);
                    if (tex.LoadImage(bytes)) return tex;
                }
            }
            return null;
        }
    }
}
