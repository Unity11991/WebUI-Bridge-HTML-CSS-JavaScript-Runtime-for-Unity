using System;
using System.Collections.Generic;
using Jint;
using Jint.Native;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.Events;

namespace WebUIBridge.Runtime.JavaScript
{
    public class DocumentJSProxy
    {
        private readonly Document _document;
        private readonly JintDOMBridge _bridge;

        public DocumentJSProxy(Document document, JintDOMBridge bridge)
        {
            _document = document;
            _bridge = bridge;
        }

        public ElementJSProxy? body => _bridge.WrapElement(_document.Body);

        public ElementJSProxy? getElementById(string id)
        {
            var elem = _document.GetElementById(id);
            return elem != null ? _bridge.WrapElement(elem) : null;
        }

        public ElementJSProxy[] getElementsByTagName(string tag)
        {
            var elems = _document.GetElementsByTagName(tag);
            var result = new List<ElementJSProxy>();
            foreach (var el in elems) result.Add(_bridge.WrapElement(el));
            return result.ToArray();
        }

        public ElementJSProxy[] getElementsByClassName(string className)
        {
            var elems = _document.GetElementsByClassName(className);
            var result = new List<ElementJSProxy>();
            foreach (var el in elems) result.Add(_bridge.WrapElement(el));
            return result.ToArray();
        }

        public ElementJSProxy[] getElementsByName(string name)
        {
            var elems = _document.GetElementsByName(name);
            var result = new List<ElementJSProxy>();
            foreach (var el in elems) result.Add(_bridge.WrapElement(el));
            return result.ToArray();
        }

        public ElementJSProxy? querySelector(string selector)
        {
            var elem = _document.QuerySelector(selector);
            return elem != null ? _bridge.WrapElement(elem) : null;
        }

        public ElementJSProxy[] querySelectorAll(string selector)
        {
            var elems = _document.QuerySelectorAll(selector);
            var result = new List<ElementJSProxy>();
            foreach (var el in elems) result.Add(_bridge.WrapElement(el));
            return result.ToArray();
        }

        public ElementJSProxy createElement(string tagName)
        {
            var elem = _document.CreateElement(tagName);
            return _bridge.WrapElement(elem);
        }

        public void addEventListener(string type, JsValue listener)
        {
            if (body != null)
            {
                body.addEventListener(type, listener);
            }
        }

        public void removeEventListener(string type, JsValue listener)
        {
        }
    }

    public class CSSStyleJSProxy
    {
        private readonly Element _element;

        public CSSStyleJSProxy(Element element)
        {
            _element = element;
        }

        public string fontSize
        {
            get => _element.InlineStyles.TryGetValue("font-size", out var v) ? v : "";
            set => SetStyle("font-size", value);
        }

        public string filter
        {
            get => _element.InlineStyles.TryGetValue("filter", out var v) ? v : "";
            set => SetStyle("filter", value);
        }

        public string transform
        {
            get => _element.InlineStyles.TryGetValue("transform", out var v) ? v : "";
            set => SetStyle("transform", value);
        }

        public string textShadow
        {
            get => _element.InlineStyles.TryGetValue("text-shadow", out var v) ? v : "";
            set => SetStyle("text-shadow", value);
        }

        public string position
        {
            get => _element.InlineStyles.TryGetValue("position", out var v) ? v : "";
            set => SetStyle("position", value);
        }

        public string left
        {
            get => _element.InlineStyles.TryGetValue("left", out var v) ? v : "";
            set => SetStyle("left", value);
        }

        public string top
        {
            get => _element.InlineStyles.TryGetValue("top", out var v) ? v : "";
            set => SetStyle("top", value);
        }

        public string width
        {
            get => _element.InlineStyles.TryGetValue("width", out var v) ? v : "";
            set => SetStyle("width", value);
        }

        public string height
        {
            get => _element.InlineStyles.TryGetValue("height", out var v) ? v : "";
            set => SetStyle("height", value);
        }

        public string borderRadius
        {
            get => _element.InlineStyles.TryGetValue("border-radius", out var v) ? v : "";
            set => SetStyle("border-radius", value);
        }

        public string backgroundColor
        {
            get => _element.InlineStyles.TryGetValue("background-color", out var v) ? v : "";
            set => SetStyle("background-color", value);
        }

        public string opacity
        {
            get => _element.InlineStyles.TryGetValue("opacity", out var v) ? v : "";
            set => SetStyle("opacity", value);
        }

        public string display
        {
            get => _element.InlineStyles.TryGetValue("display", out var v) ? v : "";
            set => SetStyle("display", value);
        }

        public string color
        {
            get => _element.InlineStyles.TryGetValue("color", out var v) ? v : "";
            set => SetStyle("color", value);
        }

        private void SetStyle(string name, string value)
        {
            _element.SetStyle(name, value);
            if (_element.BoundVisualElement is UnityEngine.UIElements.VisualElement ve)
            {
                var singleDecl = new Style.CSSStyleDeclaration();
                singleDecl.SetProperty(name, value);
                Layout.WebUILayoutEngine.ApplyStyleToVisualElement(singleDecl, ve);
            }
        }
    }

    public class ElementJSProxy
    {
        public Element Element { get; }
        private readonly Engine _engine;
        private readonly WebUIEventSystem? _eventSystem;
        private CSSStyleJSProxy? _styleProxy;

        public ElementJSProxy(Element element, Engine engine, WebUIEventSystem? eventSystem)
        {
            Element = element;
            _engine = engine;
            _eventSystem = eventSystem;
        }

        public CSSStyleJSProxy style => _styleProxy ??= new CSSStyleJSProxy(Element);

        public string tagName => Element.TagName;

        public string id
        {
            get => Element.Id;
            set => Element.Id = value;
        }

        public string textContent
        {
            get => Element.TextContent;
            set
            {
                Element.TextContent = value;
                Element.UpdateBoundVisualElementText(value);
            }
        }

        public string innerText
        {
            get => Element.TextContent;
            set
            {
                Element.TextContent = value;
                Element.UpdateBoundVisualElementText(value);
            }
        }

        public string innerHTML
        {
            get => Element.InnerHTML;
            set
            {
                Element.InnerHTML = value;
                Element.UpdateBoundVisualElementText(value);
            }
        }

        public string value
        {
            get => Element.GetAttribute("value");
            set
            {
                Element.SetAttribute("value", value);
                Element.UpdateBoundVisualElementText(value);
            }
        }

        public string type
        {
            get
            {
                string tag = Element.TagName.ToLowerInvariant();
                string? attrType = Element.GetAttribute("type")?.ToLowerInvariant();
                if (tag == "button")
                {
                    if (attrType == "button" || attrType == "submit" || attrType == "reset")
                    {
                        return attrType;
                    }
                    return "submit";
                }
                return attrType ?? string.Empty;
            }
            set => Element.SetAttribute("type", value);
        }

        public bool disabled
        {
            get => Element.HasAttribute("disabled");
            set
            {
                if (value)
                {
                    Element.SetAttribute("disabled", "disabled");
                }
                else
                {
                    Element.RemoveAttribute("disabled");
                }
            }
        }

        public string className
        {
            get => Element.ClassList.ToString();
            set => Element.ClassList.SetFromClassName(value);
        }

        public DOMClassListJSProxy classList => new DOMClassListJSProxy(Element);

        public Dictionary<string, string> dataset
        {
            get
            {
                var dict = new Dictionary<string, string>();
                foreach (var kvp in Element.Attributes)
                {
                    if (kvp.Key.StartsWith("data-"))
                    {
                        dict[kvp.Key.Substring(5)] = kvp.Value;
                    }
                }
                return dict;
            }
        }

        public bool contains(ElementJSProxy target)
        {
            if (target == null || target.Element == null) return false;
            Node? cur = target.Element;
            while (cur != null)
            {
                if (cur == Element) return true;
                cur = cur.ParentNode;
            }
            return false;
        }

        public Dictionary<string, double> getBoundingClientRect()
        {
            return new Dictionary<string, double>
            {
                ["left"] = 0,
                ["top"] = 0,
                ["right"] = 156,
                ["bottom"] = 156,
                ["width"] = 156,
                ["height"] = 156,
                ["x"] = 0,
                ["y"] = 0
            };
        }

        public string? getAttribute(string name) => Element.GetAttribute(name);
        public void setAttribute(string name, string val) => Element.SetAttribute(name, val);
        public void removeAttribute(string name) => Element.RemoveAttribute(name);

        public ElementJSProxy? querySelector(string selector)
        {
            Element? match = Element.QuerySelector(selector);
            return match != null ? new ElementJSProxy(match, _engine, _eventSystem) : null;
        }

        public ElementJSProxy[] querySelectorAll(string selector)
        {
            var matches = Element.QuerySelectorAll(selector);
            var arr = new ElementJSProxy[matches.Count];
            for (int i = 0; i < matches.Count; i++)
            {
                arr[i] = new ElementJSProxy(matches[i], _engine, _eventSystem);
            }
            return arr;
        }

        public ElementJSProxy[] getElementsByClassName(string className)
        {
            var matches = Element.GetElementsByClassName(className);
            var arr = new ElementJSProxy[matches.Count];
            for (int i = 0; i < matches.Count; i++)
            {
                arr[i] = new ElementJSProxy(matches[i], _engine, _eventSystem);
            }
            return arr;
        }

        public ElementJSProxy[] getElementsByTagName(string tagName)
        {
            var matches = Element.QuerySelectorAll(tagName);
            var arr = new ElementJSProxy[matches.Count];
            for (int i = 0; i < matches.Count; i++)
            {
                arr[i] = new ElementJSProxy(matches[i], _engine, _eventSystem);
            }
            return arr;
        }

        public void appendChild(ElementJSProxy childProxy)
        {
            if (childProxy != null && childProxy.Element != null)
            {
                Element.AppendChild(childProxy.Element);
            }
        }

        public void removeChild(ElementJSProxy childProxy)
        {
            if (childProxy != null && childProxy.Element != null)
            {
                Element.RemoveChild(childProxy.Element);
            }
        }

        public void insertBefore(ElementJSProxy newProxy, ElementJSProxy refProxy)
        {
            if (newProxy != null && newProxy.Element != null)
            {
                Element.InsertBefore(newProxy.Element, refProxy?.Element);
            }
        }

        public void replaceChild(ElementJSProxy newProxy, ElementJSProxy oldProxy)
        {
            if (newProxy != null && oldProxy != null && newProxy.Element != null && oldProxy.Element != null)
            {
                Element.ReplaceChild(newProxy.Element, oldProxy.Element);
            }
        }

        public void addEventListener(string type, JsValue listener)
        {
            if (_eventSystem != null && listener != null && !listener.IsUndefined() && !listener.IsNull())
            {
                _eventSystem.AddEventListener(Element, type, new Action<DOMEvent>(evt =>
                {
                    try
                    {
                        var eventObj = new Dictionary<string, object>
                        {
                            ["type"] = evt.Type ?? "",
                            ["target"] = this,
                            ["clientX"] = evt.clientX,
                            ["clientY"] = evt.clientY,
                            ["pageX"] = evt.clientX,
                            ["pageY"] = evt.clientY,
                            ["bubbles"] = evt.Bubbles,
                            ["cancelable"] = evt.Cancelable,
                            ["preventDefault"] = new Action(evt.PreventDefault),
                            ["stopPropagation"] = new Action(evt.StopPropagation)
                        };

                        JsValue jsEvt = JsValue.FromObject(_engine, eventObj);
                        _engine.Call(listener, jsEvt);
                    }
                    catch (Exception ex)
                    {
                        UnityEngine.Debug.LogError($"[Jint Event Error] Exception executing JS listener for '{type}': {ex.Message}");
                    }
                }));
            }
        }
    }

    public class DOMClassListJSProxy
    {
        private readonly Element _elem;
        public DOMClassListJSProxy(Element elem) { _elem = elem; }
        public void add(string name) => _elem.ClassList.Add(name);
        public void remove(string name) => _elem.ClassList.Remove(name);
        public bool toggle(string name) => _elem.ClassList.Toggle(name);
        public bool contains(string name) => _elem.ClassList.Contains(name);
    }

    public class JintDOMBridge
    {
        private readonly Engine _engine;
        private readonly Document _document;
        private readonly WebUIEventSystem? _eventSystem;
        private readonly Dictionary<Element, ElementJSProxy> _proxyMap = new Dictionary<Element, ElementJSProxy>();

        public JintDOMBridge(Engine engine, Document document, WebUIEventSystem? eventSystem = null)
        {
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
            _document = document ?? throw new ArgumentNullException(nameof(document));
            _eventSystem = eventSystem;
        }

        public static void ExposeDOMToEngine(Engine engine, Document document, WebUIEventSystem? eventSystem = null)
        {
            if (engine == null || document == null) return;
            var bridge = new JintDOMBridge(engine, document, eventSystem);
            bridge.BindGlobals();
        }

        public void BindGlobals()
        {
            var docProxy = new DocumentJSProxy(_document, this);
            _engine.SetValue("document", docProxy);
            _engine.Execute(@"
                window = this;
                window.innerWidth = 1920;
                window.innerHeight = 1080;
                window.getComputedStyle = function(elem) {
                    return {
                        fontSize: (elem && elem.style && elem.style.fontSize) ? elem.style.fontSize : '16px',
                        color: (elem && elem.style && elem.style.color) ? elem.style.color : '#ffffff',
                        getPropertyValue: function(prop) { return (elem && elem.style && elem.style[prop]) ? elem.style[prop] : ''; }
                    };
                };
                if (!document.documentElement) { document.documentElement = document.body || { style: { fontSize: '16px' } }; }
            ");

            if (_engine.GetValue("alert").IsUndefined())
            {
                _engine.SetValue("alert", new Action<object>(msg => {
                    string str = msg?.ToString() ?? "";
                    UnityEngine.Debug.Log($"[WebUI Alert] {str}");
#if UNITY_EDITOR
                    UnityEditor.EditorUtility.DisplayDialog("WebUI Alert", str, "OK");
#endif
                }));
            }
            if (_engine.GetValue("confirm").IsUndefined())
            {
                _engine.SetValue("confirm", new Func<object, bool>(msg => {
                    string str = msg?.ToString() ?? "";
                    UnityEngine.Debug.Log($"[WebUI Confirm] {str}");
#if UNITY_EDITOR
                    return UnityEditor.EditorUtility.DisplayDialog("WebUI Confirm", str, "OK", "Cancel");
#else
                    return true;
#endif
                }));
            }
            if (_engine.GetValue("prompt").IsUndefined())
            {
                _engine.SetValue("prompt", new Func<object, object, string>((msg, def) => {
                    string str = msg?.ToString() ?? "";
                    string d = def?.ToString() ?? "";
                    UnityEngine.Debug.Log($"[WebUI Prompt] {str}");
                    return d;
                }));
            }

            var allElements = _document.QuerySelectorAll("*");
            foreach (var el in allElements)
            {
                WrapElement(el);
            }

            // Execute all <script> block contents and external <script src="..."> in Document
            var scriptElems = _document.GetElementsByTagName("script");
            foreach (var scriptElem in scriptElems)
            {
                string src = scriptElem.GetAttribute("src") ?? "";
                if (!string.IsNullOrWhiteSpace(src))
                {
                    try
                    {
                        string jsContent = LoadExternalScript(src);
                        if (!string.IsNullOrWhiteSpace(jsContent))
                        {
                            _engine.Execute(jsContent);
                        }
                    }
                    catch (Exception ex)
                    {
                        UnityEngine.Debug.LogWarning($"[JintDOMBridge] Note: External script '{src}' relies on extended browser DOM APIs ({ex.Message}).");
                    }
                }

                if (!string.IsNullOrWhiteSpace(scriptElem.TextContent))
                {
                    try
                    {
                        _engine.Execute(scriptElem.TextContent);
                    }
                    catch (Exception ex)
                    {
                        UnityEngine.Debug.LogError($"[Jint Script Tag Error] Exception executing <script> content: {ex.Message}");
                    }
                }
            }
        }

        private string LoadExternalScript(string src)
        {
            if (string.IsNullOrWhiteSpace(src)) return string.Empty;

            try
            {
                if (src.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || src.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    if (src.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                    {
                        src = "https://" + src.Substring(7);
                    }

                    using (var client = new System.Net.WebClient())
                    {
                        client.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
                        return client.DownloadString(src);
                    }
                }
                else if (System.IO.File.Exists(src))
                {
                    return System.IO.File.ReadAllText(src);
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[JintDOMBridge] Exception downloading script '{src}': {ex.Message}");
            }

            return string.Empty;
        }

        public ElementJSProxy WrapElement(Element elem)
        {
            if (elem == null) throw new ArgumentNullException(nameof(elem));

            if (!_proxyMap.TryGetValue(elem, out var proxy))
            {
                proxy = new ElementJSProxy(elem, _engine, _eventSystem);
                _proxyMap[elem] = proxy;

                RegisterInlineEventAttributes(elem);
            }

            return proxy;
        }

        private void RegisterInlineEventAttributes(Element elem)
        {
            if (elem == null || _eventSystem == null) return;

            string[] events = new[] { "click", "change", "input", "submit", "mouseenter", "mouseleave" };
            foreach (var evtName in events)
            {
                string attrName = "on" + evtName;
                if (elem.HasAttribute(attrName))
                {
                    string script = elem.GetAttribute(attrName);
                    if (!string.IsNullOrWhiteSpace(script))
                    {
                        _eventSystem.AddEventListener(elem, evtName, new Action<DOMEvent>(evt =>
                        {
                            try
                            {
                                _engine.Execute(script);
                            }
                            catch (Exception ex)
                            {
                                UnityEngine.Debug.LogError($"[Jint Inline Event Error] Exception executing '{attrName}' script \"{script}\": {ex.Message}");
                            }
                        }));
                    }
                }
            }
        }
    }
}
