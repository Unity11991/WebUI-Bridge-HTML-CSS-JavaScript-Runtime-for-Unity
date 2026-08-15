using System;
using System.Collections.Generic;
using Jint;
using Jint.Native;
using UnityEngine;
using UnityEngine.UIElements;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.Events;
using WebUIBridge.Runtime.Layout;
using WebUIBridge.Runtime.WebAPIs;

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
            get => _element.InlineStyles.GetPropertyValue("font-size");
            set => SetStyle("font-size", value);
        }

        public string font
        {
            get => _element.InlineStyles.GetPropertyValue("font");
            set => SetStyle("font", value);
        }

        public string fontFamily
        {
            get => _element.InlineStyles.GetPropertyValue("font-family");
            set => SetStyle("font-family", value);
        }

        public string fontFeatureSettings
        {
            get => _element.InlineStyles.GetPropertyValue("font-feature-settings");
            set => SetStyle("font-feature-settings", value);
        }

        public string fontKerning
        {
            get => _element.InlineStyles.GetPropertyValue("font-kerning");
            set => SetStyle("font-kerning", value);
        }

        public string fontLanguageOverride
        {
            get => _element.InlineStyles.GetPropertyValue("font-language-override");
            set => SetStyle("font-language-override", value);
        }

        public string fontOpticalSizing
        {
            get => _element.InlineStyles.GetPropertyValue("font-optical-sizing");
            set => SetStyle("font-optical-sizing", value);
        }

        public string fontPalette
        {
            get => _element.InlineStyles.GetPropertyValue("font-palette");
            set => SetStyle("font-palette", value);
        }

        public string fontSizeAdjust
        {
            get => _element.InlineStyles.GetPropertyValue("font-size-adjust");
            set => SetStyle("font-size-adjust", value);
        }

        public string fontStretch
        {
            get => _element.InlineStyles.GetPropertyValue("font-stretch");
            set => SetStyle("font-stretch", value);
        }

        public string fontWidth
        {
            get => _element.InlineStyles.GetPropertyValue("font-width");
            set => SetStyle("font-width", value);
        }

        public string fontStyle
        {
            get => _element.InlineStyles.GetPropertyValue("font-style");
            set => SetStyle("font-style", value);
        }

        public string fontWeight
        {
            get => _element.InlineStyles.GetPropertyValue("font-weight");
            set => SetStyle("font-weight", value);
        }

        public string fontSynthesis
        {
            get => _element.InlineStyles.GetPropertyValue("font-synthesis");
            set => SetStyle("font-synthesis", value);
        }

        public string fontSynthesisPosition
        {
            get => _element.InlineStyles.GetPropertyValue("font-synthesis-position");
            set => SetStyle("font-synthesis-position", value);
        }

        public string fontSynthesisSmallCaps
        {
            get => _element.InlineStyles.GetPropertyValue("font-synthesis-small-caps");
            set => SetStyle("font-synthesis-small-caps", value);
        }

        public string fontSynthesisStyle
        {
            get => _element.InlineStyles.GetPropertyValue("font-synthesis-style");
            set => SetStyle("font-synthesis-style", value);
        }

        public string fontSynthesisWeight
        {
            get => _element.InlineStyles.GetPropertyValue("font-synthesis-weight");
            set => SetStyle("font-synthesis-weight", value);
        }

        public string fontVariant
        {
            get => _element.InlineStyles.GetPropertyValue("font-variant");
            set => SetStyle("font-variant", value);
        }

        public string fontVariantAlternates
        {
            get => _element.InlineStyles.GetPropertyValue("font-variant-alternates");
            set => SetStyle("font-variant-alternates", value);
        }

        public string fontVariantCaps
        {
            get => _element.InlineStyles.GetPropertyValue("font-variant-caps");
            set => SetStyle("font-variant-caps", value);
        }

        public string fontVariantEastAsian
        {
            get => _element.InlineStyles.GetPropertyValue("font-variant-east-asian");
            set => SetStyle("font-variant-east-asian", value);
        }

        public string fontVariantEmoji
        {
            get => _element.InlineStyles.GetPropertyValue("font-variant-emoji");
            set => SetStyle("font-variant-emoji", value);
        }

        public string fontVariantLigatures
        {
            get => _element.InlineStyles.GetPropertyValue("font-variant-ligatures");
            set => SetStyle("font-variant-ligatures", value);
        }

        public string fontVariantNumeric
        {
            get => _element.InlineStyles.GetPropertyValue("font-variant-numeric");
            set => SetStyle("font-variant-numeric", value);
        }

        public string fontVariantPosition
        {
            get => _element.InlineStyles.GetPropertyValue("font-variant-position");
            set => SetStyle("font-variant-position", value);
        }

        public string fontVariationSettings
        {
            get => _element.InlineStyles.GetPropertyValue("font-variation-settings");
            set => SetStyle("font-variation-settings", value);
        }

        public string filter
        {
            get => _element.InlineStyles.GetPropertyValue("filter");
            set => SetStyle("filter", value);
        }

        public string transform
        {
            get => _element.InlineStyles.GetPropertyValue("transform");
            set => SetStyle("transform", value);
        }

        public string textShadow
        {
            get => _element.InlineStyles.GetPropertyValue("text-shadow");
            set => SetStyle("text-shadow", value);
        }

        public string position
        {
            get => _element.InlineStyles.GetPropertyValue("position");
            set => SetStyle("position", value);
        }

        public string left
        {
            get => _element.InlineStyles.GetPropertyValue("left");
            set => SetStyle("left", value);
        }

        public string top
        {
            get => _element.InlineStyles.GetPropertyValue("top");
            set => SetStyle("top", value);
        }

        public string width
        {
            get => _element.InlineStyles.GetPropertyValue("width");
            set => SetStyle("width", value);
        }

        public string height
        {
            get => _element.InlineStyles.GetPropertyValue("height");
            set => SetStyle("height", value);
        }

        public string borderRadius
        {
            get => _element.InlineStyles.GetPropertyValue("border-radius");
            set => SetStyle("border-radius", value);
        }

        public string backgroundColor
        {
            get => _element.InlineStyles.GetPropertyValue("background-color");
            set => SetStyle("background-color", value);
        }

        public string opacity
        {
            get => _element.InlineStyles.GetPropertyValue("opacity");
            set => SetStyle("opacity", value);
        }

        public string display
        {
            get => _element.InlineStyles.GetPropertyValue("display");
            set => SetStyle("display", value);
        }

        public string color
        {
            get => _element.InlineStyles.GetPropertyValue("color");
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
            var rect = Element.GetBoundingClientRect();
            return new Dictionary<string, double>
            {
                ["x"] = rect.x,
                ["y"] = rect.y,
                ["left"] = rect.x,
                ["top"] = rect.y,
                ["right"] = rect.xMax,
                ["bottom"] = rect.yMax,
                ["width"] = rect.width,
                ["height"] = rect.height
            };
        }

        public float offsetWidth => Element.OffsetWidth;
        public float offsetHeight => Element.OffsetHeight;
        public float clientWidth => Element.ClientWidth;
        public float clientHeight => Element.ClientHeight;
        public float clientTop => Element.ClientTop;
        public float clientLeft => Element.ClientLeft;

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
                if (Element.BoundVisualElement is UnityEngine.UIElements.VisualElement parentVE &&
                    childProxy.Element.BoundVisualElement is UnityEngine.UIElements.VisualElement childVE)
                {
                    childVE.RemoveFromHierarchy();
                    parentVE.Add(childVE);
                }
            }
        }

        public void removeChild(ElementJSProxy childProxy)
        {
            if (childProxy != null && childProxy.Element != null)
            {
                Element.RemoveChild(childProxy.Element);
                if (childProxy.Element.BoundVisualElement is UnityEngine.UIElements.VisualElement childVE)
                {
                    childVE.RemoveFromHierarchy();
                }
            }
        }

        public void insertBefore(ElementJSProxy newProxy, ElementJSProxy refProxy)
        {
            if (newProxy != null && newProxy.Element != null)
            {
                Element.InsertBefore(newProxy.Element, refProxy?.Element);
                if (Element.BoundVisualElement is UnityEngine.UIElements.VisualElement parentVE &&
                    newProxy.Element.BoundVisualElement is UnityEngine.UIElements.VisualElement newVE)
                {
                    newVE.RemoveFromHierarchy();
                    if (refProxy?.Element?.BoundVisualElement is UnityEngine.UIElements.VisualElement refVE)
                    {
                        int index = parentVE.IndexOf(refVE);
                        if (index >= 0) parentVE.Insert(index, newVE);
                        else parentVE.Add(newVE);
                    }
                    else
                    {
                        parentVE.Add(newVE);
                    }
                }
            }
        }

        public void replaceChild(ElementJSProxy newProxy, ElementJSProxy oldProxy)
        {
            if (newProxy != null && oldProxy != null && newProxy.Element != null && oldProxy.Element != null)
            {
                Element.ReplaceChild(newProxy.Element, oldProxy.Element);
                if (Element.BoundVisualElement is UnityEngine.UIElements.VisualElement parentVE &&
                    newProxy.Element.BoundVisualElement is UnityEngine.UIElements.VisualElement newVE &&
                    oldProxy.Element.BoundVisualElement is UnityEngine.UIElements.VisualElement oldVE)
                {
                    int index = parentVE.IndexOf(oldVE);
                    oldVE.RemoveFromHierarchy();
                    if (index >= 0) parentVE.Insert(index, newVE);
                    else parentVE.Add(newVE);
                }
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
                            ["dataTransfer"] = (object?)evt.DataTransfer ?? new WebAPIs.DataTransferJSProxy(),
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

        public Canvas2DContextJSProxy? getContext(string contextType)
        {
            if (string.Equals(contextType, "2d", StringComparison.OrdinalIgnoreCase))
            {
                if (Element.CanvasContext == null)
                {
                    int cW = 300, cH = 150;
                    if (int.TryParse(Element.GetAttribute("width"), out int parsedW)) cW = parsedW;
                    if (int.TryParse(Element.GetAttribute("height"), out int parsedH)) cH = parsedH;
                    Element.CanvasContext = new WebUIBridge.Runtime.Canvas.Canvas2DContext(cW, cH);
                }
                return new Canvas2DContextJSProxy(Element.CanvasContext);
            }
            return null;
        }
    }

    public class CanvasGradientJSProxy
    {
        public WebUIBridge.Runtime.Canvas.CanvasGradient Gradient { get; }

        public CanvasGradientJSProxy(WebUIBridge.Runtime.Canvas.CanvasGradient grad)
        {
            Gradient = grad;
        }

        public void addColorStop(float offset, string color)
        {
            Gradient.AddColorStop(offset, color);
        }
    }

    public class TextMetricsJSProxy
    {
        public float width { get; set; }
    }

    public class Canvas2DContextJSProxy
    {
        private readonly WebUIBridge.Runtime.Canvas.Canvas2DContext _ctx;

        public Canvas2DContextJSProxy(WebUIBridge.Runtime.Canvas.Canvas2DContext ctx)
        {
            _ctx = ctx;
        }

        public object fillStyle
        {
            get
            {
                if (_ctx.FillStyle is WebUIBridge.Runtime.Canvas.CanvasGradient g)
                    return new CanvasGradientJSProxy(g);
                return "#" + UnityEngine.ColorUtility.ToHtmlStringRGBA(_ctx.FillColor);
            }
            set
            {
                if (value is CanvasGradientJSProxy gp)
                    _ctx.FillStyle = gp.Gradient;
                else if (value is WebUIBridge.Runtime.Canvas.CanvasGradient g)
                    _ctx.FillStyle = g;
                else if (value != null)
                    _ctx.SetFillStyle(value.ToString());
            }
        }

        public object strokeStyle
        {
            get
            {
                if (_ctx.StrokeStyle is WebUIBridge.Runtime.Canvas.CanvasGradient g)
                    return new CanvasGradientJSProxy(g);
                return "#" + UnityEngine.ColorUtility.ToHtmlStringRGBA(_ctx.StrokeColor);
            }
            set
            {
                if (value is CanvasGradientJSProxy gp)
                    _ctx.StrokeStyle = gp.Gradient;
                else if (value is WebUIBridge.Runtime.Canvas.CanvasGradient g)
                    _ctx.StrokeStyle = g;
                else if (value != null)
                    _ctx.SetStrokeStyle(value.ToString());
            }
        }

        public float lineWidth
        {
            get => _ctx.LineWidth;
            set => _ctx.LineWidth = value;
        }

        public string font
        {
            get => _ctx.Font;
            set => _ctx.Font = value;
        }

        public string textAlign
        {
            get => _ctx.TextAlign;
            set => _ctx.TextAlign = value;
        }

        public string textBaseline
        {
            get => _ctx.TextBaseline;
            set => _ctx.TextBaseline = value;
        }

        public void fillRect(float x, float y, float w, float h) => _ctx.FillRect(x, y, w, h);
        public void strokeRect(float x, float y, float w, float h) => _ctx.StrokeRect(x, y, w, h);
        public void clearRect(float x, float y, float w, float h) => _ctx.ClearRect(x, y, w, h);

        public void beginPath() => _ctx.BeginPath();
        public void closePath() => _ctx.ClosePath();
        public void moveTo(float x, float y) => _ctx.MoveTo(x, y);
        public void lineTo(float x, float y) => _ctx.LineTo(x, y);
        public void rect(float x, float y, float w, float h) => _ctx.Rect(x, y, w, h);
        public void arc(float x, float y, float r, float sAngle, float eAngle, bool counterclockwise = false) => _ctx.Arc(x, y, r, sAngle, eAngle, counterclockwise);
        public void fill() => _ctx.Fill();
        public void stroke() => _ctx.Stroke();

        public CanvasGradientJSProxy createLinearGradient(float x0, float y0, float x1, float y1)
        {
            return new CanvasGradientJSProxy(_ctx.CreateLinearGradient(x0, y0, x1, y1));
        }

        public CanvasGradientJSProxy createRadialGradient(float x0, float y0, float r0, float x1, float y1, float r1)
        {
            return new CanvasGradientJSProxy(_ctx.CreateRadialGradient(x0, y0, r0, x1, y1, r1));
        }

        public void fillText(string text, float x, float y, float maxWidth = -1)
        {
            _ctx.FillText(text, x, y, maxWidth);
        }

        public void strokeText(string text, float x, float y, float maxWidth = -1)
        {
            _ctx.StrokeText(text, x, y, maxWidth);
        }

        public TextMetricsJSProxy measureText(string text)
        {
            var tm = _ctx.MeasureText(text);
            return new TextMetricsJSProxy { width = tm.width };
        }

        public void drawImage(object image, float dx, float dy)
        {
            var tex = ResolveTexture(image);
            if (tex != null)
            {
                float dw = tex.width;
                float dh = tex.height;
                if (image is ElementJSProxy ep)
                {
                    if (float.TryParse(ep.Element.GetAttribute("width")?.Replace("px", "").Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float pw))
                        dw = pw;
                    if (float.TryParse(ep.Element.GetAttribute("height")?.Replace("px", "").Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ph))
                        dh = ph;
                }
                _ctx.DrawImage(tex, dx, dy, dw, dh);
            }
        }

        public void drawImage(object image, float dx, float dy, float dw, float dh)
        {
            var tex = ResolveTexture(image);
            if (tex != null) _ctx.DrawImage(tex, dx, dy, dw, dh);
        }

        public void drawImage(object image, float sx, float sy, float sw, float sh, float dx, float dy, float dw, float dh)
        {
            var tex = ResolveTexture(image);
            if (tex != null) _ctx.DrawImage(tex, sx, sy, sw, sh, dx, dy, dw, dh);
        }

        private Texture2D? ResolveTexture(object image)
        {
            if (image == null) return null;
            if (image is Texture2D t) return t;
            if (image is ElementJSProxy ep)
            {
                if (ep.Element.ImageTexture != null) return ep.Element.ImageTexture;
                if (ep.Element.CanvasContext?.Texture != null) return ep.Element.CanvasContext.Texture;
                if (ep.Element.BoundVisualElement is UnityEngine.UIElements.Image uImg && uImg.image is Texture2D uTex) return uTex;
                if (ep.Element.BoundVisualElement is UnityEngine.UIElements.VisualElement bve)
                {
                    var childImg = bve.Q<UnityEngine.UIElements.Image>();
                    if (childImg?.image is Texture2D cTex) return cTex;
                }
                string src = ep.Element.GetAttribute("src");
                if (!string.IsNullOrEmpty(src))
                {
                    if (System.IO.File.Exists(src))
                    {
                        byte[] fileData = System.IO.File.ReadAllBytes(src);
                        var loadedTex = new Texture2D(2, 2);
                        if (ImageConversion.LoadImage(loadedTex, fileData))
                        {
                            ep.Element.ImageTexture = loadedTex;
                            return loadedTex;
                        }
                    }
                }
            }
            return null;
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

            // Bind Web Storage (localStorage & sessionStorage)
            var localStorageProxy = new WebStorageJSProxy(isLocal: true);
            var sessionStorageProxy = new WebStorageJSProxy(isLocal: false);
            _engine.SetValue("localStorage", localStorageProxy);
            _engine.SetValue("sessionStorage", sessionStorageProxy);

            // Bind Geolocation (navigator.geolocation)
            var geoProxy = new GeolocationJSProxy(_engine);
            _engine.Execute("if (typeof navigator === 'undefined') { navigator = {}; }");
            _engine.SetValue("__geoProxy", geoProxy);
            _engine.Execute("navigator.geolocation = __geoProxy;");

            // Bind Server-Sent Events (EventSource)
            _engine.SetValue("__createEventSource", new Func<string, EventSourceJSProxy>(url => new EventSourceJSProxy(_engine, url)));
            _engine.Execute("window.EventSource = function(url) { return __createEventSource(url); };");

            // Bind Web Workers (Worker)
            _engine.SetValue("__createWorker", new Func<string, WorkerJSProxy>(scriptUrl => new WorkerJSProxy(_engine, scriptUrl)));
            _engine.Execute("window.Worker = function(url) { return __createWorker(url); };");

            // Bind CSS Font Loading API (FontFace, FontFaceSet, document.fonts, FontFaceSetLoadEvent)
            var fontFaceSet = WebUIBridge.Runtime.Fonts.WebUIFontEngine.DocumentFonts;
            _engine.SetValue("__nativeFontFaceSet", fontFaceSet);
            _engine.SetValue("__createNativeFontFace", new Func<string, string, object, WebUIBridge.Runtime.Fonts.WebUIFontFace>((fam, src, desc) => new WebUIBridge.Runtime.Fonts.WebUIFontFace(fam, src, desc)));

            _engine.SetValue("__applyFontToDocument", new Action<string>(family =>
            {
                if (string.IsNullOrWhiteSpace(family)) return;
                UnityEngine.Font? loadedFont = WebUIBridge.Runtime.Fonts.WebUIFontEngine.GetFont(family);
                if (loadedFont == null) return;

                var allElements = _document.QuerySelectorAll("*");
                foreach (var elem in allElements)
                {
                    if (elem.BoundVisualElement is UnityEngine.UIElements.VisualElement boundVE)
                    {
                        WebUIBridge.Runtime.Layout.WebUILayoutEngine.ApplyFontToElementAndChildren(boundVE, loadedFont);
                    }
                }
            }));

            _engine.Execute(@"
                (function() {
                    function FontFace(family, source, descriptors) {
                        this._native = __createNativeFontFace(family, source, descriptors || {});
                        this.family = this._native.family;
                        this.style = this._native.style;
                        this.weight = this._native.weight;
                        this.stretch = this._native.stretch;
                        this.unicodeRange = this._native.unicodeRange;
                        this.variant = this._native.variant;
                        this.featureSettings = this._native.featureSettings;
                        this.variationSettings = this._native.variationSettings;
                        this.display = this._native.display;
                        this.ascentOverride = this._native.ascentOverride;
                        this.descentOverride = this._native.descentOverride;
                        this.lineGapOverride = this._native.lineGapOverride;
                    }

                    Object.defineProperty(FontFace.prototype, 'status', {
                        get: function() { return this._native.status; }
                    });

                    FontFace.prototype.load = function() {
                        var self = this;
                        return new Promise(function(resolve, reject) {
                            try {
                                self._native.LoadAsync();
                                var checkInterval = setInterval(function() {
                                    if (self._native.status === 'loaded') {
                                        clearInterval(checkInterval);
                                        if (typeof __applyFontToDocument === 'function') {
                                            __applyFontToDocument(self.family);
                                        }
                                        resolve(self);
                                    } else if (self._native.status === 'error') {
                                        clearInterval(checkInterval);
                                        reject(new Error('Failed to load font ' + self.family));
                                    }
                                }, 50);
                            } catch(e) {
                                reject(e);
                            }
                        });
                    };

                    window.FontFace = FontFace;

                    function FontFaceSetLoadEvent(type, eventInitDict) {
                        this.type = type;
                        this.fontfaces = (eventInitDict && eventInitDict.fontfaces) ? eventInitDict.fontfaces : [];
                    }
                    window.FontFaceSetLoadEvent = FontFaceSetLoadEvent;

                    function FontFaceSetProxy(nativeSet) {
                        this._native = nativeSet;
                    }

                    Object.defineProperty(FontFaceSetProxy.prototype, 'status', {
                        get: function() { return this._native.status; }
                    });

                    Object.defineProperty(FontFaceSetProxy.prototype, 'size', {
                        get: function() { return this._native.size; }
                    });

                    Object.defineProperty(FontFaceSetProxy.prototype, 'ready', {
                        get: function() {
                            var self = this;
                            return new Promise(function(resolve) {
                                var checkInterval = setInterval(function() {
                                    if (self._native.status === 'loaded') {
                                        clearInterval(checkInterval);
                                        resolve(self);
                                    }
                                }, 50);
                            });
                        }
                    });

                    FontFaceSetProxy.prototype.add = function(fontFace) {
                        if (fontFace && fontFace._native) {
                            this._native.add(fontFace._native);
                        }
                        return this;
                    };

                    FontFaceSetProxy.prototype.delete = function(fontFace) {
                        if (fontFace && fontFace._native) {
                            return this._native.delete(fontFace._native);
                        }
                        return false;
                    };

                    FontFaceSetProxy.prototype.clear = function() {
                        this._native.clear();
                    };

                    FontFaceSetProxy.prototype.has = function(fontFace) {
                        if (fontFace && fontFace._native) {
                            return this._native.has(fontFace._native);
                        }
                        return false;
                    };

                    FontFaceSetProxy.prototype.check = function(fontSpec, text) {
                        return this._native.check(fontSpec, text || '');
                    };

                    FontFaceSetProxy.prototype.load = function(fontSpec, text) {
                        var self = this;
                        return new Promise(function(resolve, reject) {
                            try {
                                self._native.load(fontSpec, text || '');
                                var checkInterval = setInterval(function() {
                                    if (self._native.status === 'loaded') {
                                        clearInterval(checkInterval);
                                        resolve([]);
                                    }
                                }, 50);
                            } catch(e) {
                                reject(e);
                            }
                        });
                    };

                    FontFaceSetProxy.prototype.addEventListener = function(type, listener) {
                        if (this._native && listener) {
                            this._native.addEventListener(type, listener);
                        }
                    };

                    window.FontFaceSet = FontFaceSetProxy;
                    var docFonts = new FontFaceSetProxy(__nativeFontFaceSet);
                    document.fonts = docFonts;
                })();
            ");

            var allElements = _document.QuerySelectorAll("*");
            foreach (var el in allElements)
            {
                WrapElement(el);
            }

            if (_document.Body != null && _document.Body.BoundVisualElement is UnityEngine.UIElements.VisualElement bodyVE && bodyVE.panel != null)
            {
                WebUIDragAndDropEngine.AttachDragAndDrop(bodyVE.panel.visualTree, _document.Body, _eventSystem);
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

            string[] events = new[] {
                "click", "change", "input", "submit", "mouseenter", "mouseleave",
                "dragstart", "drag", "dragenter", "dragover", "dragleave", "drop", "dragend"
            };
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
                                var proxy = WrapElement(elem);
                                var eventObj = new Dictionary<string, object>
                                {
                                    ["type"] = evt.Type ?? "",
                                    ["target"] = proxy,
                                    ["clientX"] = evt.clientX,
                                    ["clientY"] = evt.clientY,
                                    ["pageX"] = evt.clientX,
                                    ["pageY"] = evt.clientY,
                                    ["bubbles"] = evt.Bubbles,
                                    ["cancelable"] = evt.Cancelable,
                                    ["dataTransfer"] = (object?)evt.DataTransfer ?? new WebAPIs.DataTransferJSProxy(),
                                    ["preventDefault"] = new Action(evt.PreventDefault),
                                    ["stopPropagation"] = new Action(evt.StopPropagation)
                                };

                                JsValue jsEvt = JsValue.FromObject(_engine, eventObj);
                                _engine.SetValue("window.event", jsEvt);
                                _engine.SetValue("event", jsEvt);

                                var fn = _engine.Evaluate($"(function(event) {{ {script} }})");
                                _engine.Call(fn, JsValue.FromObject(_engine, proxy), new[] { jsEvt });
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
