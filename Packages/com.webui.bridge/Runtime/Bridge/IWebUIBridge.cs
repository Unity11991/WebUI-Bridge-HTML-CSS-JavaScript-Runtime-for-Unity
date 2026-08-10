using System;

namespace WebUIBridge.Runtime.Bridge
{
    /// <summary>
    /// Contract for bi-directional JS ↔ C# API registration and event dispatching.
    /// </summary>
    public interface IWebUIBridge : IDisposable
    {
        void RegisterAPI(string apiName, Delegate handler);
        void RegisterAsyncAPI(string apiName, Delegate handler);
        object InvokeAPI(string apiName, params object[] args);
        void EmitToJavaScript(string eventName, object data);
    }
}
