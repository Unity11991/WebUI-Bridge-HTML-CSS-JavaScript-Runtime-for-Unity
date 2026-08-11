using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Jint;
using Jint.Native;
using UnityEngine;

namespace WebUIBridge.Runtime.WebAPIs
{
    public static class MainThreadDispatcher
    {
        private static readonly Queue<Action> _queue = new Queue<Action>();
        private static bool _initialized = false;

        public static void InitIfNeeded()
        {
            if (_initialized) return;
            _initialized = true;

#if UNITY_EDITOR
            UnityEditor.EditorApplication.update += Update;
#endif
        }

        public static void Enqueue(Action action)
        {
            InitIfNeeded();
            if (action == null) return;
            lock (_queue)
            {
                _queue.Enqueue(action);
            }
        }

        public static void Update()
        {
            lock (_queue)
            {
                while (_queue.Count > 0)
                {
                    try
                    {
                        _queue.Dequeue()?.Invoke();
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[MainThreadDispatcher Error] {ex.Message}");
                    }
                }
            }
        }
    }

    public class WorkerJSProxy
    {
        private JsValue _onmessage = JsValue.Undefined;
        public JsValue onmessage
        {
            get => _onmessage;
            set
            {
                _onmessage = value;
                FlushPendingMessages();
            }
        }

        public JsValue onerror { get; set; } = JsValue.Undefined;

        private readonly Engine _mainEngine;
        private Engine? _workerEngine;
        private CancellationTokenSource? _cts;
        private readonly string _scriptUrl;
        private int _nextTimerId = 1;
        private readonly List<string> _pendingMessages = new List<string>();

        public WorkerJSProxy(Engine mainEngine, string scriptUrl)
        {
            _mainEngine = mainEngine ?? throw new ArgumentNullException(nameof(mainEngine));
            _scriptUrl = scriptUrl ?? throw new ArgumentNullException(nameof(scriptUrl));
            StartWorkerThread();
        }

        public void postMessage(JsValue message)
        {
            if (_workerEngine == null || _cts == null || _cts.IsCancellationRequested) return;

            string jsonMsg = MessageToJson(message);
            Task.Run(() =>
            {
                try
                {
                    if (_workerEngine != null)
                    {
                        var selfOnMsg = _workerEngine.GetValue("onmessage");
                        if (selfOnMsg != null && !selfOnMsg.IsUndefined() && !selfOnMsg.IsNull())
                        {
                            var dict = new Dictionary<string, object> { ["data"] = jsonMsg };
                            var evtObj = JsValue.FromObject(_workerEngine, dict);
                            _workerEngine.Call(selfOnMsg, evtObj);
                        }
                    }
                }
                catch (Exception ex)
                {
                    DispatchError(ex.Message);
                }
            });
        }

        public void terminate()
        {
            _cts?.Cancel();
            _workerEngine = null;
        }

        private void StartWorkerThread()
        {
            _cts = new CancellationTokenSource();
            Task.Run(() =>
            {
                try
                {
                    _workerEngine = new Engine(cfg => cfg.Strict(false));

                    _workerEngine.SetValue("postMessage", new Action<object>(data =>
                    {
                        string dataStr = data?.ToString() ?? "";
                        DispatchMessageToMain(dataStr);
                    }));

                    _workerEngine.SetValue("console", new
                    {
                        log = new Action<object>(msg => Debug.Log($"[Worker Log] {msg}")),
                        warn = new Action<object>(msg => Debug.LogWarning($"[Worker Warn] {msg}")),
                        error = new Action<object>(msg => Debug.LogError($"[Worker Error] {msg}"))
                    });

                    _workerEngine.SetValue("setTimeout", new Func<JsValue, int, int>((fn, delayMs) =>
                    {
                        int id = _nextTimerId++;
                        Task.Delay(Math.Max(10, delayMs), _cts.Token).ContinueWith(t =>
                        {
                            if (!t.IsCanceled && _workerEngine != null)
                            {
                                try
                                {
                                    if (fn.IsString())
                                    {
                                        _workerEngine.Execute(fn.AsString());
                                    }
                                    else if (!fn.IsUndefined() && !fn.IsNull())
                                    {
                                        _workerEngine.Call(fn);
                                    }
                                }
                                catch (Exception ex)
                                {
                                    DispatchError(ex.Message);
                                }
                            }
                        });
                        return id;
                    }));

                    _workerEngine.SetValue("setInterval", new Func<JsValue, int, int>((fn, delayMs) =>
                    {
                        int id = _nextTimerId++;
                        Task.Run(async () =>
                        {
                            while (_cts != null && !_cts.IsCancellationRequested && _workerEngine != null)
                            {
                                await Task.Delay(Math.Max(10, delayMs), _cts.Token);
                                if (_cts.IsCancellationRequested) break;
                                try
                                {
                                    if (fn.IsString())
                                    {
                                        _workerEngine.Execute(fn.AsString());
                                    }
                                    else if (!fn.IsUndefined() && !fn.IsNull())
                                    {
                                        _workerEngine.Call(fn);
                                    }
                                }
                                catch (Exception ex)
                                {
                                    DispatchError(ex.Message);
                                }
                            }
                        });
                        return id;
                    }));

                    _workerEngine.SetValue("clearTimeout", new Action<int>(id => { }));
                    _workerEngine.SetValue("clearInterval", new Action<int>(id => { }));

                    _workerEngine.Execute("var self = this; var onmessage = null;");

                    string jsCode = LoadScriptContent(_scriptUrl);
                    if (!string.IsNullOrEmpty(jsCode))
                    {
                        _workerEngine.Execute(jsCode);
                    }
                }
                catch (Exception ex)
                {
                    DispatchError(ex.Message);
                }
            });
        }

        private void DispatchMessageToMain(string dataJson)
        {
            MainThreadDispatcher.Enqueue(() =>
            {
                if (_onmessage != null && !_onmessage.IsUndefined() && !_onmessage.IsNull())
                {
                    InvokeOnMessage(dataJson);
                }
                else
                {
                    lock (_pendingMessages)
                    {
                        _pendingMessages.Add(dataJson);
                    }
                }
            });
        }

        private void FlushPendingMessages()
        {
            MainThreadDispatcher.Enqueue(() =>
            {
                if (_onmessage == null || _onmessage.IsUndefined() || _onmessage.IsNull()) return;
                lock (_pendingMessages)
                {
                    foreach (var msg in _pendingMessages)
                    {
                        InvokeOnMessage(msg);
                    }
                    _pendingMessages.Clear();
                }
            });
        }

        private void InvokeOnMessage(string dataJson)
        {
            try
            {
                var dict = new Dictionary<string, object> { ["data"] = dataJson };
                var evtObj = JsValue.FromObject(_mainEngine, dict);
                _mainEngine.Call(_onmessage, evtObj);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Worker Message Dispatch Error] {ex.Message}");
            }
        }

        private void DispatchError(string errorMsg)
        {
            MainThreadDispatcher.Enqueue(() =>
            {
                if (onerror != null && !onerror.IsUndefined() && !onerror.IsNull())
                {
                    try
                    {
                        var dict = new Dictionary<string, object> { ["message"] = errorMsg ?? "Worker error" };
                        var errObj = JsValue.FromObject(_mainEngine, dict);
                        _mainEngine.Call(onerror, errObj);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[Worker Error Dispatch Error] {ex.Message}");
                    }
                }
            });
        }

        private string LoadScriptContent(string url)
        {
            if (string.IsNullOrEmpty(url)) return string.Empty;

            if (url.StartsWith("http://") || url.StartsWith("https://"))
            {
                using var client = new System.Net.Http.HttpClient();
                return client.GetStringAsync(url).Result;
            }

            if (File.Exists(url)) return File.ReadAllText(url);

            string fullPath = Path.GetFullPath(url);
            if (File.Exists(fullPath)) return File.ReadAllText(fullPath);

            string showcasePath = Path.Combine("Assets/WebUIBridge/Samples/Showcase", url);
            if (File.Exists(showcasePath)) return File.ReadAllText(showcasePath);

            string fullShowcasePath = Path.GetFullPath(showcasePath);
            if (File.Exists(fullShowcasePath)) return File.ReadAllText(fullShowcasePath);

            return url; // Treat as inline code if file not found
        }

        private string MessageToJson(JsValue val)
        {
            if (val.IsString()) return val.AsString();
            if (val.IsNumber()) return val.AsNumber().ToString();
            if (val.IsBoolean()) return val.AsBoolean() ? "true" : "false";
            return val.ToString();
        }
    }
}
