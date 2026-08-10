using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace WebUIBridge.Runtime.Bridge
{
    public class WebUIBridge : IWebUIBridge
    {
        private readonly Dictionary<string, Delegate> _handlers = new Dictionary<string, Delegate>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<Delegate>> _eventListeners = new Dictionary<string, List<Delegate>>(StringComparer.OrdinalIgnoreCase);

        public void RegisterAPI(string apiName, Delegate handler)
        {
            Register(apiName, handler);
        }

        public void RegisterAsyncAPI(string apiName, Delegate handler)
        {
            Register(apiName, handler);
        }

        public object InvokeAPI(string apiName, params object[] args)
        {
            return Invoke(apiName, args) ?? new object();
        }

        public void EmitToJavaScript(string eventName, object data)
        {
            Emit(eventName, data);
        }

        public void Register(string apiName, Delegate handler)
        {
            if (string.IsNullOrWhiteSpace(apiName)) throw new ArgumentException("API name cannot be empty.", nameof(apiName));
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            _handlers[apiName] = handler;
        }

        public object? Invoke(string apiName, params object[] args)
        {
            if (string.IsNullOrWhiteSpace(apiName)) return null;

            if (!_handlers.TryGetValue(apiName, out var handler))
            {
                throw new UnauthorizedAccessException($"Security Exception: Unauthorized Unity API invocation attempt for '{apiName}'. Method is not registered in the security whitelist!");
            }

            return handler.DynamicInvoke(args);
        }

        public async Task<object?> InvokeAsync(string apiName, params object[] args)
        {
            var result = Invoke(apiName, args);
            if (result is Task taskResult)
            {
                await taskResult;
                var property = taskResult.GetType().GetProperty("Result");
                return property != null ? property.GetValue(taskResult) : null;
            }
            return result;
        }

        public void On(string eventName, Delegate callback)
        {
            if (string.IsNullOrWhiteSpace(eventName) || callback == null) return;
            if (!_eventListeners.TryGetValue(eventName, out var list))
            {
                list = new List<Delegate>();
                _eventListeners[eventName] = list;
            }
            list.Add(callback);
        }

        public void Emit(string eventName, object? data)
        {
            if (string.IsNullOrWhiteSpace(eventName)) return;
            if (_eventListeners.TryGetValue(eventName, out var list))
            {
                foreach (var callback in list)
                {
                    try
                    {
                        callback.DynamicInvoke(data);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[WebUI Bridge Error] Exception executing bridge event '{eventName}': {ex.Message}");
                    }
                }
            }
        }

        public void Dispose()
        {
            _handlers.Clear();
            _eventListeners.Clear();
        }
    }
}
