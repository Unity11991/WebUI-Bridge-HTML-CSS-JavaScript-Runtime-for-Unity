using System;
using System.Collections.Generic;
using System.Linq;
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

        public void BindUIElements(VisualElement rootVe, IReadOnlyDictionary<Node, VisualElement> map, Style.IWebUIStyleEngine? styleEngine = null, Assets.IWebUIAssetLoader? assetLoader = null)
        {
            if (map == null) return;

            foreach (var kvp in map)
            {
                Node node = kvp.Key;
                VisualElement ve = kvp.Value;
                Element? elem = node as Element;

                if (elem != null)
                {
                    ve.RegisterCallback<PointerEnterEvent>(e =>
                    {
                        elem.IsHovered = true;
                        elem.MarkStyleDirty();
                        if (styleEngine != null)
                        {
                            var comp = styleEngine.ResolveComputedStyle(elem) as Style.CSSStyleDeclaration;
                            if (comp != null)
                            {
                                Layout.WebUILayoutEngine.ApplyStyleToVisualElement(comp, ve, assetLoader);
                            }
                        }
                        string cursor = GetElementCursor(elem, ve);
                        if (!string.IsNullOrEmpty(cursor))
                        {
                            WebUIBridge.Runtime.Rendering.WebUICursorEngine.SetCursor(cursor);
                        }
                    });
                    ve.RegisterCallback<PointerLeaveEvent>(e =>
                    {
                        elem.IsHovered = false;
                        elem.IsActive = false;
                        elem.MarkStyleDirty();
                        if (styleEngine != null)
                        {
                            var comp = styleEngine.ResolveComputedStyle(elem) as Style.CSSStyleDeclaration;
                            if (comp != null)
                            {
                                Layout.WebUILayoutEngine.ApplyStyleToVisualElement(comp, ve, assetLoader);
                            }
                        }
                        WebUIBridge.Runtime.Rendering.WebUICursorEngine.ResetCursor();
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
                    ve.RegisterCallback<PointerDownEvent>(e =>
                    {
                        elem.IsActive = true;
                        elem.MarkStyleDirty();
                        if (styleEngine != null)
                        {
                            var comp = styleEngine.ResolveComputedStyle(elem) as Style.CSSStyleDeclaration;
                            if (comp != null)
                            {
                                Layout.WebUILayoutEngine.ApplyStyleToVisualElement(comp, ve, assetLoader);
                            }
                        }
                    });
                    ve.RegisterCallback<PointerUpEvent>(e =>
                    {
                        elem.IsActive = false;
                        elem.MarkStyleDirty();
                        if (styleEngine != null)
                        {
                            var comp = styleEngine.ResolveComputedStyle(elem) as Style.CSSStyleDeclaration;
                            if (comp != null)
                            {
                                Layout.WebUILayoutEngine.ApplyStyleToVisualElement(comp, ve, assetLoader);
                            }
                        }
                    });
                    ve.RegisterCallback<ClickEvent>(e =>
                    {
                        var evt = new DOMEvent("click", bubbles: true, cancelable: true) { Target = node };
                        DispatchEvent(evt);

                        Element? curElem = elem;
                        while (curElem != null)
                        {
                            if (curElem.TagName.Equals("a", StringComparison.OrdinalIgnoreCase) || curElem.HasAttribute("href"))
                            {
                                curElem.IsVisited = true;
                                curElem.MarkStyleDirty();
                                if (styleEngine != null)
                                {
                                    var comp = styleEngine.ResolveComputedStyle(curElem) as Style.CSSStyleDeclaration;
                                    if (comp != null)
                                    {
                                        Layout.WebUILayoutEngine.ApplyStyleToVisualElement(comp, ve, assetLoader);
                                    }
                                }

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
                        if (!evt.DefaultPrevented && elem != null) HandleButtonFormAction(elem);
                    };
                }
                else
                {
                    ve.RegisterCallback<ClickEvent>(e =>
                    {
                        var evt = new DOMEvent("click", bubbles: true, cancelable: true) { Target = node };
                        DispatchEvent(evt);
                        if (!evt.DefaultPrevented && elem != null) HandleButtonFormAction(elem);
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

        public void HandleButtonClick(Element elem)
        {
            if (elem == null) return;
            var evt = new DOMEvent("click", bubbles: true, cancelable: true) { Target = elem };
            DispatchEvent(evt);
            if (!evt.DefaultPrevented)
            {
                HandleButtonFormAction(elem);
            }
        }

        public void HandleButtonFormAction(Element elem)
        {
            if (elem == null) return;
            string tag = elem.TagName.ToLowerInvariant();
            if (tag != "button" && tag != "input") return;

            string rawType = elem.GetAttribute("type")?.ToLowerInvariant() ?? string.Empty;
            string btnType;
            if (tag == "button")
            {
                if (rawType == "button" || rawType == "submit" || rawType == "reset")
                {
                    btnType = rawType;
                }
                else
                {
                    btnType = "submit"; // HTML standard default for <button>
                }
            }
            else
            {
                btnType = rawType;
            }

            if (btnType == "button")
            {
                // type="button": Normal clickable button (does nothing by default)
                return;
            }

            if (btnType == "submit")
            {
                Element? parentForm = FindParentForm(elem);
                if (parentForm != null)
                {
                    var submitEvt = new DOMEvent("submit", bubbles: true, cancelable: true) { Target = parentForm };
                    DispatchEvent(submitEvt);
                    if (!submitEvt.DefaultPrevented)
                    {
                        SubmitFormAction(parentForm, elem);
                    }
                }
            }
            else if (btnType == "reset")
            {
                Element? parentForm = FindParentForm(elem);
                if (parentForm != null)
                {
                    var resetEvt = new DOMEvent("reset", bubbles: true, cancelable: true) { Target = parentForm };
                    DispatchEvent(resetEvt);
                    if (!resetEvt.DefaultPrevented)
                    {
                        ResetFormInputs(parentForm);
                    }
                }
            }
        }

        public static event Action<Element, string, string, string, Dictionary<string, string>>? OnFormSubmittedAction;

        private void SubmitFormAction(Element formElem, Element submitBtn)
        {
            bool noValidate = formElem.HasAttribute("novalidate") || submitBtn.HasAttribute("formnovalidate");
            string action = submitBtn.GetAttribute("formaction") ?? formElem.GetAttribute("action") ?? string.Empty;
            string method = (submitBtn.GetAttribute("formmethod") ?? formElem.GetAttribute("method") ?? "GET").ToUpperInvariant();
            string target = submitBtn.GetAttribute("formtarget") ?? formElem.GetAttribute("target") ?? "_self";

            var formData = new Dictionary<string, string>();
            var controls = formElem.QuerySelectorAll("input, select, textarea, unity-dropdown, unity-slider");

            // Form Validation Pass
            if (!noValidate)
            {
                foreach (var control in controls)
                {
                    if (control.HasAttribute("disabled")) continue;
                    if (control.HasAttribute("required"))
                    {
                        string tag = control.TagName.ToLowerInvariant();
                        string inputType = control.GetAttribute("type")?.ToLowerInvariant() ?? "";
                        bool isEmpty = false;

                        if (tag == "input" && (inputType == "checkbox" || inputType == "radio"))
                        {
                            isEmpty = !control.HasAttribute("checked");
                        }
                        else
                        {
                            string val = control.GetAttribute("value") ?? control.TextContent ?? string.Empty;
                            isEmpty = string.IsNullOrWhiteSpace(val);
                        }

                        if (isEmpty)
                        {
                            var invalidEvt = new DOMEvent("invalid", bubbles: false, cancelable: true) { Target = control };
                            DispatchEvent(invalidEvt);
                            UnityEngine.Debug.LogWarning($"[WebUI Form Validation] Submission blocked. Required field '{control.GetAttribute("name") ?? control.Id}' is empty.");
                            return;
                        }
                    }
                }
            }

            foreach (var control in controls)
            {
                if (control.HasAttribute("disabled")) continue;

                string name = control.GetAttribute("name");
                if (string.IsNullOrEmpty(name)) continue;

                string tag = control.TagName.ToLowerInvariant();
                string inputType = control.GetAttribute("type")?.ToLowerInvariant() ?? "";

                if (tag == "input" && (inputType == "checkbox" || inputType == "radio"))
                {
                    if (!control.HasAttribute("checked")) continue;
                    string val = control.GetAttribute("value") ?? "on";
                    formData[name] = val;
                }
                else
                {
                    string val = control.GetAttribute("value") ?? control.TextContent ?? string.Empty;
                    formData[name] = val;
                }
            }

            string queryString = string.Join("&", formData.Select(kvp => $"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value)}"));
            string fullUrl = action;

            if (method == "GET" && !string.IsNullOrEmpty(queryString))
            {
                fullUrl = string.IsNullOrEmpty(action)
                    ? "?" + queryString
                    : (action.Contains("?") ? $"{action}&{queryString}" : $"{action}?{queryString}");
            }

            formElem.SetAttribute("data-last-submitted-url", fullUrl);
            UnityEngine.Debug.Log($"[WebUI Form Action] Submitting form to ({method}) {fullUrl} [target={target}] with {formData.Count} fields.");

            if (target.Equals("_blank", StringComparison.OrdinalIgnoreCase) || fullUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || fullUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                if (fullUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || fullUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    UnityEngine.Application.OpenURL(fullUrl);
                }
            }

            OnFormSubmittedAction?.Invoke(formElem, fullUrl, method, target, formData);
        }

        private static Element? FindParentForm(Element elem)
        {
            Element? cur = elem.ParentElement;
            while (cur != null)
            {
                if (cur.TagName.Equals("form", StringComparison.OrdinalIgnoreCase))
                {
                    return cur;
                }
                cur = cur.ParentElement;
            }
            return null;
        }

        private void ResetFormInputs(Element formElem)
        {
            var inputs = formElem.QuerySelectorAll("input, textarea, select, unity-dropdown, unity-slider");
            foreach (var input in inputs)
            {
                string tag = input.TagName.ToLowerInvariant();
                string inputType = input.GetAttribute("type")?.ToLowerInvariant() ?? "";

                if (tag == "input" && inputType == "checkbox")
                {
                    string defCheckedStr = input.GetAttribute("data-default-checked") ?? (input.HasAttribute("checked") ? "true" : "false");
                    bool defChecked = defCheckedStr.Equals("true", StringComparison.OrdinalIgnoreCase) || defCheckedStr.Equals("checked", StringComparison.OrdinalIgnoreCase);

                    if (defChecked) input.SetAttribute("checked", "true");
                    else input.RemoveAttribute("checked");

                    if (input.BoundVisualElement is Toggle toggle)
                    {
                        toggle.value = defChecked;
                    }
                }
                else if (tag == "input" && inputType == "range")
                {
                    string defaultValue = input.GetAttribute("data-default-value") ?? input.GetAttribute("value") ?? "0";
                    input.SetAttribute("value", defaultValue);
                    if (input.BoundVisualElement is Slider slider && float.TryParse(defaultValue, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float val))
                    {
                        slider.value = val;
                    }
                }
                else
                {
                    string defaultValue = input.GetAttribute("data-default-value") ?? input.GetAttribute("value") ?? "";
                    input.SetAttribute("value", defaultValue);
                    input.TextContent = defaultValue;
                    input.UpdateBoundVisualElementText(defaultValue);
                }
            }
        }

        public static string GetElementCursor(Element elem, VisualElement ve)
        {
            if (ve.userData is string udCursor && !string.IsNullOrEmpty(udCursor))
            {
                return udCursor;
            }

            if (!string.IsNullOrEmpty(elem.Cursor))
            {
                return elem.Cursor;
            }

            if (elem.ComputedStyle != null && elem.ComputedStyle.ContainsKey("cursor"))
            {
                return elem.ComputedStyle.GetPropertyValue("cursor");
            }

            if (elem.InlineStyles != null && elem.InlineStyles.ContainsKey("cursor"))
            {
                return elem.InlineStyles.GetPropertyValue("cursor");
            }

            string tag = elem.TagName.ToLowerInvariant();
            if (tag == "a" || tag == "button" || tag == "select" || tag == "summary")
            {
                return "pointer";
            }

            if (tag == "input")
            {
                string inputType = elem.GetAttribute("type")?.ToLowerInvariant() ?? "text";
                if (inputType == "button" || inputType == "submit" || inputType == "reset" || inputType == "checkbox" || inputType == "radio")
                {
                    return "pointer";
                }
                if (inputType == "text" || inputType == "password" || inputType == "email" || inputType == "number" || inputType == "search" || inputType == "tel" || inputType == "url")
                {
                    return "text";
                }
            }

            if (tag == "textarea")
            {
                return "text";
            }

            if (elem.HasAttribute("onclick"))
            {
                return "pointer";
            }

            var cur = elem.ParentElement;
            while (cur != null)
            {
                if (cur.ComputedStyle != null && cur.ComputedStyle.ContainsKey("cursor"))
                {
                    return cur.ComputedStyle.GetPropertyValue("cursor");
                }
                if (cur.InlineStyles != null && cur.InlineStyles.ContainsKey("cursor"))
                {
                    return cur.InlineStyles.GetPropertyValue("cursor");
                }
                if (cur.TagName.Equals("a", StringComparison.OrdinalIgnoreCase) || cur.TagName.Equals("button", StringComparison.OrdinalIgnoreCase))
                {
                    return "pointer";
                }
                cur = cur.ParentElement;
            }

            return "default";
        }
    }
}
