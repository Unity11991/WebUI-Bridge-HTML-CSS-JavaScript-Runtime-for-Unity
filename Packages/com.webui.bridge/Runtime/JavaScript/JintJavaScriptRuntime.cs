using System;
using System.Collections.Generic;
using Jint;
using Jint.Native;
using Jint.Runtime;
using UnityEngine;
using WebUIBridge.Runtime.DOM;

namespace WebUIBridge.Runtime.JavaScript
{
    public class JintJavaScriptRuntime : IJavaScriptRuntime
    {
        private readonly Engine _engine;
        private readonly Dictionary<int, TimerInfo> _timers = new Dictionary<int, TimerInfo>();
        private int _nextTimerId = 1;

        private class TimerInfo
        {
            public int Id;
            public JsValue Callback;
            public float IntervalSeconds;
            public float ElapsedSeconds;
            public bool IsRecurring;
        }

        public Document? BoundDocument { get; set; }
        public Engine Engine => _engine;

        public JintJavaScriptRuntime(Document? boundDocument = null)
        {
            BoundDocument = boundDocument;
            _engine = new Engine(cfg =>
            {
                cfg.AllowClr();
            });

            SetupGlobalEnvironment();
            if (boundDocument != null)
            {
                Initialize(boundDocument);
            }
        }

        public void Initialize(Document doc, Runtime.Events.WebUIEventSystem? eventSystem = null)
        {
            BoundDocument = doc;
            if (doc != null)
            {
                JintDOMBridge.ExposeDOMToEngine(_engine, doc, eventSystem);
            }
        }

        private void SetupGlobalEnvironment()
        {
            // Bind console.log, warn, error
            var consoleObj = new Dictionary<string, object>
            {
                ["log"] = new Action<object[]>(Log),
                ["warn"] = new Action<object[]>(Warn),
                ["error"] = new Action<object[]>(Error),
                ["info"] = new Action<object[]>(Log)
            };
            _engine.SetValue("console", consoleObj);

            // Bind dialog APIs
            _engine.SetValue("alert", new Action<object>(Alert));
            _engine.SetValue("confirm", new Func<object, bool>(Confirm));
            _engine.SetValue("prompt", new Func<object, object, string>(Prompt));

            // Bind window
            _engine.SetValue("window", _engine.Evaluate("this"));

            // Bind timers
            _engine.SetValue("setTimeout", new Func<JsValue, float, int>(SetTimeout));
            _engine.SetValue("clearTimeout", new Action<int>(ClearTimer));
            _engine.SetValue("setInterval", new Func<JsValue, float, int>(SetInterval));
            _engine.SetValue("clearInterval", new Action<int>(ClearTimer));

            // Bind document if provided
            if (BoundDocument != null)
            {
                _engine.SetValue("document", BoundDocument);
            }
        }

        private void Alert(object message)
        {
            string msg = message?.ToString() ?? string.Empty;
            Debug.Log($"[WebUI Alert] {msg}");
#if UNITY_EDITOR
            UnityEditor.EditorUtility.DisplayDialog("WebUI Alert", msg, "OK");
#endif
        }

        private bool Confirm(object message)
        {
            string msg = message?.ToString() ?? string.Empty;
            Debug.Log($"[WebUI Confirm] {msg}");
#if UNITY_EDITOR
            return UnityEditor.EditorUtility.DisplayDialog("WebUI Confirm", msg, "OK", "Cancel");
#else
            return true;
#endif
        }

        private string Prompt(object message, object defaultValue = null)
        {
            string msg = message?.ToString() ?? string.Empty;
            string def = defaultValue?.ToString() ?? string.Empty;
            Debug.Log($"[WebUI Prompt] {msg}");
            return def;
        }

        public void ExecuteScript(string scriptSource, string? sourceName = null)
        {
            if (string.IsNullOrEmpty(scriptSource)) return;
            try
            {
                _engine.Execute(scriptSource);
            }
            catch (JavaScriptException jsEx)
            {
                Debug.LogError($"[WebUI JS Error] {jsEx.Message}\nStack: {jsEx.JavaScriptStackTrace}");
                throw;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[WebUI Engine Error] {ex.Message}");
                throw;
            }
        }

        public object Evaluate(string expression)
        {
            if (string.IsNullOrEmpty(expression)) return null!;
            try
            {
                var result = _engine.Evaluate(expression);
                return result.ToObject()!;
            }
            catch (JavaScriptException jsEx)
            {
                Debug.LogError($"[WebUI JS Eval Error] {jsEx.Message}\nStack: {jsEx.JavaScriptStackTrace}");
                throw;
            }
        }

        public object Invoke(string functionName, params object[] args)
        {
            if (string.IsNullOrEmpty(functionName)) return null!;
            try
            {
                var result = _engine.Invoke(functionName, args);
                return result.ToObject()!;
            }
            catch (JavaScriptException jsEx)
            {
                Debug.LogError($"[WebUI JS Invoke Error] Function '{functionName}': {jsEx.Message}\nStack: {jsEx.JavaScriptStackTrace}");
                throw;
            }
        }

        public void BindHostObject(string globalName, object hostObject)
        {
            if (string.IsNullOrEmpty(globalName) || hostObject == null) return;
            _engine.SetValue(globalName, hostObject);
        }

        public void Update(float deltaTime) => UpdateTimers(deltaTime);

        public void UpdateTimers(float deltaTime)
        {
            if (_timers.Count == 0) return;

            var expiredIds = new List<int>();
            var activeTimers = new List<TimerInfo>(_timers.Values);

            foreach (var timer in activeTimers)
            {
                timer.ElapsedSeconds += deltaTime;
                if (timer.ElapsedSeconds >= timer.IntervalSeconds)
                {
                    try
                    {
                        if (timer.Callback != null && !timer.Callback.IsUndefined())
                        {
                            _engine.Call(timer.Callback);
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[WebUI Timer Error] Timer #{timer.Id}: {ex.Message}");
                    }

                    if (timer.IsRecurring)
                    {
                        timer.ElapsedSeconds = 0;
                    }
                    else
                    {
                        expiredIds.Add(timer.Id);
                    }
                }
            }

            foreach (var id in expiredIds)
            {
                _timers.Remove(id);
            }
        }

        private int SetTimeout(JsValue callback, float ms)
        {
            int id = _nextTimerId++;
            _timers[id] = new TimerInfo
            {
                Id = id,
                Callback = callback,
                IntervalSeconds = Math.Max(0.001f, ms / 1000f),
                ElapsedSeconds = 0,
                IsRecurring = false
            };
            return id;
        }

        private int SetInterval(JsValue callback, float ms)
        {
            int id = _nextTimerId++;
            _timers[id] = new TimerInfo
            {
                Id = id,
                Callback = callback,
                IntervalSeconds = Math.Max(0.001f, ms / 1000f),
                ElapsedSeconds = 0,
                IsRecurring = true
            };
            return id;
        }

        private void ClearTimer(int id)
        {
            _timers.Remove(id);
        }

        private void Log(params object[] args)
        {
            Debug.Log($"[WebUI JS Log] {JoinArgs(args)}");
        }

        private void Warn(params object[] args)
        {
            Debug.LogWarning($"[WebUI JS Warn] {JoinArgs(args)}");
        }

        private void Error(params object[] args)
        {
            Debug.LogError($"[WebUI JS Error] {JoinArgs(args)}");
        }

        private string JoinArgs(object[] args)
        {
            if (args == null || args.Length == 0) return string.Empty;
            return string.Join(" ", Array.ConvertAll(args, a => a?.ToString() ?? "null"));
        }

        public void Dispose()
        {
            _timers.Clear();
        }
    }
}
