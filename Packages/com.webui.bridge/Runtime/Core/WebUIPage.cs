using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace WebUIBridge.Runtime.Core
{
    /// <summary>
    /// Unity MonoBehaviour component exposing WebUI Page Inspector configuration
    /// and page lifecycle hooks (Start, Update, OnDestroy).
    /// </summary>
    public class WebUIPage : MonoBehaviour, IWebUIPage
    {
        [SerializeField]
        private string pagePath = "MainMenu/index.html";

        [SerializeField]
        private bool autoLoad = true;

        [SerializeField]
        private bool developmentHotReload = true;

        [SerializeField]
        private bool debugConsole = true;

        public string PagePath => pagePath;
        public bool AutoLoad => autoLoad;
        public bool DevelopmentHotReload => developmentHotReload;
        public bool DebugConsole => debugConsole;
        public bool IsLoaded { get; private set; }

        public WebUIContext Context { get; private set; }

        private void OnEnable()
        {
            Context = new WebUIContext();
            Context.Initialize(Application.dataPath);

            if (autoLoad && !string.IsNullOrEmpty(pagePath))
            {
                Load(pagePath);
            }
        }

        public void Load(string relativeHtmlPath)
        {
            pagePath = relativeHtmlPath;
            IsLoaded = true;
            Debug.Log($"[WebUIPage] Loaded page: '{pagePath}'");
        }

        public async Task LoadAsync(string relativeHtmlPath)
        {
            pagePath = relativeHtmlPath;
            await Task.Yield();
            IsLoaded = true;
            Debug.Log($"[WebUIPage] Loaded page async: '{pagePath}'");
        }

        public void Reload()
        {
            if (IsLoaded)
            {
                Load(pagePath);
            }
        }

        public void Render()
        {
            Reload();
        }

        public void CallJavaScript(string functionName, params object[] args)
        {
            Context?.JavaScriptRuntime?.Invoke(functionName, args);
        }

        public void Emit(string eventName, object eventData)
        {
            Debug.Log($"[WebUIPage] Event emitted: '{eventName}'");
        }

        private void Update()
        {
            WebUIBridge.Runtime.WebAPIs.MainThreadDispatcher.Update();
        }

        private void OnDisable()
        {
            Dispose();
        }

        public void Dispose()
        {
            Context?.Dispose();
            IsLoaded = false;
        }
    }
}
