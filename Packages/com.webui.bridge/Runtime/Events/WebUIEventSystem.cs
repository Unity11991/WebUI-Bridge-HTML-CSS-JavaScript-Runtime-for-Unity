using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using WebUIBridge.Runtime.DOM;

namespace WebUIBridge.Runtime.Events
{
    public class WebUIEventSystem : IWebUIEventSystem
    {
        private class RegisteredListener
        {
            public Delegate Callback;
            public bool UseCapture;
        }

        private readonly Dictionary<Node, Dictionary<string, List<RegisteredListener>>> _listeners =
            new Dictionary<Node, Dictionary<string, List<RegisteredListener>>>();

        public void AddEventListener(object targetElement, string eventName, Delegate callback)
        {
            AddEventListener(targetElement, eventName, callback, false);
        }

        public void AddEventListener(object targetElement, string eventName, Delegate callback, bool useCapture)
        {
            if (!(targetElement is Node node) || string.IsNullOrEmpty(eventName) || callback == null) return;
            string key = eventName.ToLowerInvariant();

            if (!_listeners.TryGetValue(node, out var eventMap))
            {
                eventMap = new Dictionary<string, List<RegisteredListener>>();
                _listeners[node] = eventMap;
            }

            if (!eventMap.TryGetValue(key, out var list))
            {
                list = new List<RegisteredListener>();
                eventMap[key] = list;
            }

            list.Add(new RegisteredListener { Callback = callback, UseCapture = useCapture });
        }

        public void RemoveEventListener(object targetElement, string eventName, Delegate callback)
        {
            RemoveEventListener(targetElement, eventName, callback, false);
        }

        public void RemoveEventListener(object targetElement, string eventName, Delegate callback, bool useCapture)
        {
            if (!(targetElement is Node node) || string.IsNullOrEmpty(eventName) || callback == null) return;
            string key = eventName.ToLowerInvariant();

            if (_listeners.TryGetValue(node, out var eventMap) && eventMap.TryGetValue(key, out var list))
            {
                list.RemoveAll(l => l.Callback == callback && l.UseCapture == useCapture);
            }
        }

        public bool DispatchEvent(object eventObject)
        {
            if (!(eventObject is DOMEvent evt) || evt.Target == null) return false;

            string key = evt.Type.ToLowerInvariant();
            Node targetNode = evt.Target;

            // Build ancestor chain for capture and bubble phases
            var ancestors = new List<Node>();
            Node? current = targetNode.ParentNode;
            while (current != null)
            {
                ancestors.Add(current);
                current = current.ParentNode;
            }

            // Phase 1: Capturing Phase (Root down to target's parent)
            evt.EventPhase = EventPhase.CapturingPhase;
            for (int i = ancestors.Count - 1; i >= 0; i--)
            {
                if (evt.PropagationStopped) break;
                Node ancestor = ancestors[i];
                InvokeNodeListeners(ancestor, key, evt, useCaptureOnly: true);
            }

            // Phase 2: At Target Phase
            if (!evt.PropagationStopped)
            {
                evt.EventPhase = EventPhase.AtTarget;
                InvokeNodeListeners(targetNode, key, evt, useCaptureOnly: false);
            }

            // Phase 3: Bubbling Phase (Target's parent up to Root)
            if (evt.Bubbles && !evt.PropagationStopped)
            {
                evt.EventPhase = EventPhase.BubblingPhase;
                foreach (var ancestor in ancestors)
                {
                    if (evt.PropagationStopped) break;
                    InvokeNodeListeners(ancestor, key, evt, useCaptureOnly: false);
                }
            }

            evt.EventPhase = EventPhase.None;
            return !evt.DefaultPrevented;
        }

        private void InvokeNodeListeners(Node node, string eventKey, DOMEvent evt, bool useCaptureOnly)
        {
            if (!_listeners.TryGetValue(node, out var eventMap) || !eventMap.TryGetValue(eventKey, out var list))
                return;

            evt.CurrentTarget = node;
            var listenersCopy = new List<RegisteredListener>(list);

            foreach (var listener in listenersCopy)
            {
                if (evt.ImmediatePropagationStopped) break;
                if (evt.EventPhase == EventPhase.CapturingPhase && !listener.UseCapture) continue;
                if (evt.EventPhase == EventPhase.BubblingPhase && listener.UseCapture) continue;

                try
                {
                    if (listener.Callback is Action<DOMEvent> domAction)
                    {
                        domAction(evt);
                    }
                    else
                    {
                        listener.Callback.DynamicInvoke(evt);
                    }
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogError($"[WebUI Event Error] Exception invoking listener for '{eventKey}': {ex.Message}");
                }
            }
        }

        public void BindUIElements(VisualElement rootVe, IReadOnlyDictionary<Node, VisualElement> map)
        {
            if (map == null) return;

            foreach (var kvp in map)
            {
                Node node = kvp.Key;
                VisualElement ve = kvp.Value;
                Element? elem = node as Element;

                if (elem != null)
                {
                    ve.RegisterCallback<PointerEnterEvent>(e => { elem.IsHovered = true; elem.MarkStyleDirty(); });
                    ve.RegisterCallback<PointerLeaveEvent>(e =>
                    {
                        elem.IsHovered = false;
                        elem.IsActive = false;
                        elem.MarkStyleDirty();
                        var evt = new DOMEvent("mouseleave", bubbles: false, cancelable: false) { Target = node };
                        DispatchEvent(evt);
                    });
                    ve.RegisterCallback<PointerMoveEvent>(e =>
                    {
                        var evt = new DOMEvent("mousemove", bubbles: true, cancelable: true)
                        {
                            Target = node,
                            clientX = e.position.x,
                            clientY = e.position.y
                        };
                        DispatchEvent(evt);
                    });
                    ve.RegisterCallback<PointerDownEvent>(e => { elem.IsActive = true; elem.MarkStyleDirty(); });
                    ve.RegisterCallback<PointerUpEvent>(e => { elem.IsActive = false; elem.MarkStyleDirty(); });
                    ve.RegisterCallback<ClickEvent>(e =>
                    {
                        var evt = new DOMEvent("click", bubbles: true, cancelable: true) { Target = node };
                        DispatchEvent(evt);

                        Element? curElem = elem;
                        while (curElem != null)
                        {
                            if (curElem.TagName.Equals("a", StringComparison.OrdinalIgnoreCase))
                            {
                                string href = curElem.GetAttribute("href");
                                if (!string.IsNullOrEmpty(href))
                                {
                                    if (href.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                                        href.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                                        href.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
                                    {
                                        UnityEngine.Debug.Log($"[WebUI Link Clicked] Opening external URL: {href}");
                                        UnityEngine.Application.OpenURL(href);
                                    }
                                    break;
                                }
                            }
                            curElem = curElem.ParentElement;
                        }
                    });
                    ve.RegisterCallback<FocusEvent>(e => { elem.IsFocused = true; elem.MarkStyleDirty(); });
                    ve.RegisterCallback<BlurEvent>(e => { elem.IsFocused = false; elem.MarkStyleDirty(); });
                }

                if (ve is Button btn)
                {
                    btn.clicked += () =>
                    {
                        var evt = new DOMEvent("click", bubbles: true, cancelable: true) { Target = node };
                        DispatchEvent(evt);
                    };
                }
                else
                {
                    ve.RegisterCallback<ClickEvent>(e =>
                    {
                        var evt = new DOMEvent("click", bubbles: true, cancelable: true) { Target = node };
                        DispatchEvent(evt);
                    });
                }

                if (ve is Slider slider && elem != null)
                {
                    slider.RegisterValueChangedCallback(e =>
                    {
                        string valStr = e.newValue.ToString(System.Globalization.CultureInfo.InvariantCulture);
                        elem.SetAttribute("value", valStr);
                        var inputEvt = new DOMEvent("input", bubbles: true, cancelable: false) { Target = node };
                        DispatchEvent(inputEvt);
                        var changeEvt = new DOMEvent("change", bubbles: true, cancelable: false) { Target = node };
                        DispatchEvent(changeEvt);
                    });
                }
                else if (ve is TextField textField && elem != null)
                {
                    textField.RegisterValueChangedCallback(e =>
                    {
                        elem.SetAttribute("value", e.newValue);
                        var inputEvt = new DOMEvent("input", bubbles: true, cancelable: false) { Target = node };
                        DispatchEvent(inputEvt);
                        var changeEvt = new DOMEvent("change", bubbles: true, cancelable: false) { Target = node };
                        DispatchEvent(changeEvt);
                    });
                }
            }
        }

        public void Dispose()
        {
            _listeners.Clear();
        }
    }
}
