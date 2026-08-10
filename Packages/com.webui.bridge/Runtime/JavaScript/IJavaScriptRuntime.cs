using System;

namespace WebUIBridge.Runtime.JavaScript
{
    /// <summary>
    /// Contract for replaceable JavaScript runtime backends in WebUI Bridge.
    /// </summary>
    public interface IJavaScriptRuntime : IDisposable
    {
        void ExecuteScript(string scriptSource, string? sourceName = null);
        object Evaluate(string expression);
        object Invoke(string functionName, params object[] args);
        void BindHostObject(string globalName, object hostObject);
        void UpdateTimers(float deltaTime);
    }
}
