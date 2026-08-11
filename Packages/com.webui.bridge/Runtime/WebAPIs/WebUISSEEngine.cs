using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Jint;
using Jint.Native;
using UnityEngine;

namespace WebUIBridge.Runtime.WebAPIs
{
    public class EventSourceJSProxy
    {
        public const ushort CONNECTING = 0;
        public const ushort OPEN = 1;
        public const ushort CLOSED = 2;

        public ushort readyState { get; private set; } = CONNECTING;
        public string url { get; }

        public JsValue onopen { get; set; } = JsValue.Undefined;
        public JsValue onmessage { get; set; } = JsValue.Undefined;
        public JsValue onerror { get; set; } = JsValue.Undefined;

        private readonly Engine _engine;
        private readonly Dictionary<string, List<JsValue>> _listeners = new Dictionary<string, List<JsValue>>(StringComparer.OrdinalIgnoreCase);
        private CancellationTokenSource? _cts;

        public EventSourceJSProxy(Engine engine, string url)
        {
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
            this.url = url ?? throw new ArgumentNullException(nameof(url));
            StartStreaming();
        }

        public void addEventListener(string type, JsValue listener)
        {
            if (string.IsNullOrEmpty(type) || listener == null || listener.IsUndefined() || listener.IsNull()) return;

            if (!_listeners.TryGetValue(type, out var list))
            {
                list = new List<JsValue>();
                _listeners[type] = list;
            }
            if (!list.Contains(listener)) list.Add(listener);
        }

        public void removeEventListener(string type, JsValue listener)
        {
            if (string.IsNullOrEmpty(type) || listener == null) return;
            if (_listeners.TryGetValue(type, out var list))
            {
                list.Remove(listener);
            }
        }

        public void close()
        {
            readyState = CLOSED;
            _cts?.Cancel();
        }

        private void StartStreaming()
        {
            _cts = new CancellationTokenSource();
            Task.Run(async () =>
            {
                using var client = new HttpClient();
                client.Timeout = TimeSpan.FromMilliseconds(-1);

                try
                {
                    using var request = new HttpRequestMessage(HttpMethod.Get, url);
                    request.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("text/event-stream"));

                    using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, _cts.Token);
                    if (!response.IsSuccessStatusCode)
                    {
                        DispatchError("HTTP status " + (int)response.StatusCode);
                        return;
                    }

                    readyState = OPEN;
                    DispatchOpen();

                    using var stream = await response.Content.ReadAsStreamAsync();
                    using var reader = new StreamReader(stream, Encoding.UTF8);

                    string currentEvent = "message";
                    string currentData = "";
                    string currentId = "";

                    while (!_cts.IsCancellationRequested && !reader.EndOfStream)
                    {
                        string line = await reader.ReadLineAsync();
                        if (line == null) break;

                        if (string.IsNullOrWhiteSpace(line))
                        {
                            if (!string.IsNullOrEmpty(currentData))
                            {
                                DispatchEvent(currentEvent, currentData, currentId);
                                currentData = "";
                                currentEvent = "message";
                            }
                            continue;
                        }

                        if (line.StartsWith("data:"))
                        {
                            string dataSegment = line.Substring(5).TrimStart();
                            currentData = string.IsNullOrEmpty(currentData) ? dataSegment : currentData + "\n" + dataSegment;
                        }
                        else if (line.StartsWith("event:"))
                        {
                            currentEvent = line.Substring(6).Trim();
                        }
                        else if (line.StartsWith("id:"))
                        {
                            currentId = line.Substring(3).Trim();
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (!_cts.IsCancellationRequested)
                    {
                        DispatchError(ex.Message);
                    }
                }
                finally
                {
                    readyState = CLOSED;
                }
            });
        }

        private void DispatchOpen()
        {
            if (onopen != null && !onopen.IsUndefined() && !onopen.IsNull())
            {
                var evtObj = CreateEventObject("open", "");
                _engine.Call(onopen, evtObj);
            }
        }

        private void DispatchError(string errorMsg)
        {
            if (onerror != null && !onerror.IsUndefined() && !onerror.IsNull())
            {
                var evtObj = CreateEventObject("error", errorMsg);
                _engine.Call(onerror, evtObj);
            }
        }

        private void DispatchEvent(string type, string data, string lastEventId)
        {
            var evtObj = CreateEventObject(type, data, lastEventId);

            if (type.Equals("message", StringComparison.OrdinalIgnoreCase) && onmessage != null && !onmessage.IsUndefined() && !onmessage.IsNull())
            {
                _engine.Call(onmessage, evtObj);
            }

            if (_listeners.TryGetValue(type, out var list))
            {
                foreach (var cb in list)
                {
                    _engine.Call(cb, evtObj);
                }
            }
        }

        private JsValue CreateEventObject(string type, string data, string lastEventId = "")
        {
            var dict = new Dictionary<string, object>
            {
                ["type"] = type ?? "",
                ["data"] = data ?? "",
                ["lastEventId"] = lastEventId ?? "",
                ["origin"] = url ?? ""
            };
            return JsValue.FromObject(_engine, dict);
        }
    }
}
