using System;
using System.Threading.Tasks;

namespace WebUIBridge.Runtime.Core
{
    /// <summary>
    /// Lifecycle interface for WebUI Page containers.
    /// </summary>
    public interface IWebUIPage : IDisposable
    {
        string PagePath { get; }
        bool IsLoaded { get; }
        Task LoadAsync(string relativeHtmlPath);
        void Load(string relativeHtmlPath);
        void Reload();
        void CallJavaScript(string functionName, params object[] args);
        void Emit(string eventName, object eventData);
    }
}
