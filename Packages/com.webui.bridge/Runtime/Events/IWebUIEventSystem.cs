using System;

namespace WebUIBridge.Runtime.Events
{
    /// <summary>
    /// Contract for WebUI DOM event propagation, dispatching, and listener registration.
    /// </summary>
    public interface IWebUIEventSystem : IDisposable
    {
        void AddEventListener(object targetElement, string eventName, Delegate callback);
        void RemoveEventListener(object targetElement, string eventName, Delegate callback);
        bool DispatchEvent(object eventObject);
    }
}
