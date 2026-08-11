using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WebUIBridge.Runtime.Assets;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.Layout;
using WebUIBridge.Runtime.Style;

namespace WebUIBridge.Runtime.Rendering
{
    /// <summary>
    /// Converts DOM Node trees into native Unity UI Toolkit VisualElement hierarchies.
    /// </summary>
    public class WebUIRenderer : IWebUIRenderer
    {
        private readonly Dictionary<Node, VisualElement> _nodeToVeMap = new Dictionary<Node, VisualElement>();
        private readonly Dictionary<VisualElement, Node> _veToNodeMap = new Dictionary<VisualElement, Node>();

        public IReadOnlyDictionary<Node, VisualElement> NodeToVeMap => _nodeToVeMap;
        public IReadOnlyDictionary<Node, VisualElement> NodeElementMap => _nodeToVeMap;
        public IReadOnlyDictionary<VisualElement, Node> VeToNodeMap => _veToNodeMap;

        public VisualElement Render(Document document, IWebUIStyleEngine? styleEngine = null, IWebUIAssetLoader? assetLoader = null)
        {
            _nodeToVeMap.Clear();
            _veToNodeMap.Clear();

            if (document == null)
            {
                var emptyContainer = new VisualElement();
                return emptyContainer;
            }

            var rootVe = RenderNode(document.Body, styleEngine, assetLoader);
            rootVe.style.width = Length.Percent(100);
            rootVe.style.height = Length.Percent(100);
            rootVe.style.flexGrow = 1;
            rootVe.style.position = Position.Absolute;
            rootVe.style.left = 0;
            rootVe.style.right = 0;
            rootVe.style.top = 0;
            rootVe.style.bottom = 0;
            return rootVe;
        }

        public VisualElement RenderNode(Node node, IWebUIStyleEngine? styleEngine = null, IWebUIAssetLoader? assetLoader = null)
        {
            if (node == null) return new VisualElement();

            VisualElement ve;

            if (node is Element elem)
            {
                ve = CreateVisualElementForElement(elem, styleEngine, assetLoader);
            }
            else if (node is TextNode textNode)
            {
                if (string.IsNullOrWhiteSpace(textNode.Data))
                {
                    ve = new VisualElement();
                }
                else
                {
                    var label = new Label(textNode.Data.Trim());
                    label.style.unityFontStyleAndWeight = FontStyle.Bold;
                    ve = label;
                }
            }
            else
            {
                ve = new VisualElement();
            }

            _nodeToVeMap[node] = ve;
            _veToNodeMap[ve] = node;
            if (node is Element targetElem)
            {
                targetElem.BoundVisualElement = ve;
            }

            // Render children
            bool isTextLeafControl = ve is Label || ve is Button;
            foreach (var child in node.ChildNodes)
            {
                if (isTextLeafControl && child is TextNode)
                {
                    continue; // Text is already set on the parent Label/Button
                }

                var childVe = RenderNode(child, styleEngine, assetLoader);
                if (childVe != null)
                {
                    ve.Add(childVe);
                }
            }

            return ve;
        }

        private VisualElement CreateVisualElementForElement(Element elem, IWebUIStyleEngine? styleEngine, IWebUIAssetLoader? assetLoader)
        {
            VisualElement ve;
            string tag = elem.TagName.ToLowerInvariant();

            switch (tag)
            {
                case "button":
                    if (elem.ChildNodes.Count > 0 && !elem.ChildNodes.TrueForAll(c => c is TextNode))
                    {
                        ve = new VisualElement();
                    }
                    else
                    {
                        var btn = new Button();
                        btn.text = elem.TextContent;
                        ve = btn;
                    }
                    break;

                case "h1":
                case "h2":
                case "h3":
                case "h4":
                case "h5":
                case "h6":
                    var heading = new Label(elem.TextContent);
                    heading.style.unityFontStyleAndWeight = FontStyle.Bold;
                    heading.style.marginBottom = 6;
                    if (tag == "h1") heading.style.fontSize = 24;
                    else if (tag == "h2") heading.style.fontSize = 20;
                    else if (tag == "h3") heading.style.fontSize = 18;
                    else if (tag == "h4") heading.style.fontSize = 16;
                    else if (tag == "h5") heading.style.fontSize = 14;
                    else heading.style.fontSize = 12;
                    ve = heading;
                    break;

                case "p":
                case "span":
                case "label":
                    var label = new Label(elem.TextContent);
                    label.style.fontSize = 14;
                    ve = label;
                    break;

                case "input":
                    string inputType = elem.GetAttribute("type")?.ToLowerInvariant() ?? "text";
                    if (inputType == "checkbox")
                    {
                        var toggle = new Toggle();
                        toggle.value = elem.HasAttribute("checked");
                        toggle.style.marginBottom = 6;
                        ve = toggle;
                    }
                    else if (inputType == "range")
                    {
                        var slider = new Slider();
                        if (float.TryParse(elem.GetAttribute("min") ?? "0", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float rMin)) slider.lowValue = rMin;
                        if (float.TryParse(elem.GetAttribute("max") ?? "100", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float rMax)) slider.highValue = rMax;
                        if (float.TryParse(elem.GetAttribute("value") ?? "0", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float rVal)) slider.value = rVal;
                        if (float.TryParse(elem.GetAttribute("step") ?? "1", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float rStep)) slider.pageSize = rStep;
                        ve = slider;
                    }
                    else
                    {
                        var textField = new TextField();
                        textField.value = elem.GetAttribute("value") ?? string.Empty;
                        textField.style.height = 32;
                        textField.style.marginBottom = 6;
                        ve = textField;
                    }
                    break;

                case "textarea":
                    var multilineText = new TextField();
                    multilineText.multiline = true;
                    multilineText.value = elem.TextContent;
                    multilineText.style.height = 60;
                    multilineText.style.marginBottom = 6;
                    ve = multilineText;
                    break;

                case "select":
                case "unity-dropdown":
                    var dropdown = new DropdownField();
                    var options = new List<string>();
                    string choicesAttr = elem.GetAttribute("choices");
                    if (!string.IsNullOrEmpty(choicesAttr))
                    {
                        options.AddRange(choicesAttr.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                    }
                    foreach (var child in elem.ChildNodes)
                    {
                        if (child is Element optElem && optElem.TagName.Equals("option", StringComparison.OrdinalIgnoreCase))
                        {
                            options.Add(optElem.TextContent);
                        }
                    }
                    if (options.Count > 0)
                    {
                        dropdown.choices = options;
                        dropdown.value = elem.GetAttribute("value") ?? options[0];
                    }
                    dropdown.style.height = 32;
                    dropdown.style.marginBottom = 6;
                    ve = dropdown;
                    break;

                case "unity-slider":
                    var uSlider = new Slider();
                    if (float.TryParse(elem.GetAttribute("min") ?? "0", out float minVal)) uSlider.lowValue = minVal;
                    if (float.TryParse(elem.GetAttribute("max") ?? "100", out float maxVal)) uSlider.highValue = maxVal;
                    if (float.TryParse(elem.GetAttribute("value") ?? "0", out float curVal)) uSlider.value = curVal;
                    uSlider.style.marginBottom = 6;
                    ve = uSlider;
                    break;

                case "unity-toggle":
                    var uToggle = new Toggle();
                    uToggle.label = elem.GetAttribute("text") ?? elem.TextContent;
                    uToggle.value = elem.HasAttribute("checked") || elem.GetAttribute("value")?.ToLowerInvariant() == "true";
                    uToggle.style.marginBottom = 6;
                    ve = uToggle;
                    break;

                case "unity-scrollview":
                    var uScroll = new ScrollView(ScrollViewMode.Vertical);
                    string mode = elem.GetAttribute("mode")?.ToLowerInvariant();
                    if (mode == "horizontal") uScroll.mode = ScrollViewMode.Horizontal;
                    else if (mode == "both") uScroll.mode = ScrollViewMode.VerticalAndHorizontal;
                    ve = uScroll;
                    break;

                case "img":
                    var img = new Image();
                    string src = elem.GetAttribute("src");
                    if (!string.IsNullOrEmpty(src) && assetLoader != null)
                    {
                        try
                        {
                            Texture2D? tex = assetLoader.LoadTexture(src);
                            if (tex != null) img.image = tex;
                        }
                        catch { }
                    }
                    ve = img;
                    break;

                case "hr":
                    var hr = new VisualElement();
                    hr.style.height = 1;
                    hr.style.backgroundColor = new Color(0.4f, 0.4f, 0.5f, 0.5f);
                    hr.style.marginTop = 8;
                    hr.style.marginBottom = 8;
                    ve = hr;
                    break;

                case "br":
                    var br = new VisualElement();
                    br.style.height = 8;
                    ve = br;
                    break;

                case "div":
                case "form":
                case "ul":
                case "ol":
                case "li":
                default:
                    ve = new VisualElement();
                    ve.style.flexDirection = FlexDirection.Column;
                    break;
            }

            if (!string.IsNullOrEmpty(elem.Id))
            {
                ve.name = elem.Id;
            }

            foreach (var cls in elem.ClassList.ToString().Split(' '))
            {
                if (!string.IsNullOrWhiteSpace(cls))
                {
                    ve.AddToClassList(cls);
                }
            }

            ApplyComputedStylesToVisualElement(elem, ve, styleEngine);
            return ve;
        }

        private void ApplyComputedStylesToVisualElement(Element elem, VisualElement ve, IWebUIStyleEngine? styleEngine)
        {
            if (styleEngine != null)
            {
                var computedStyle = styleEngine.ResolveComputedStyle(elem) as CSSStyleDeclaration;
                if (computedStyle != null)
                {
                    WebUILayoutEngine.ApplyStyleToVisualElement(computedStyle, ve);
                }
            }

            var inlineDecl = new CSSStyleDeclaration();
            foreach (var style in elem.InlineStyles)
            {
                inlineDecl.SetProperty(style.Key, style.Value);
            }
            WebUILayoutEngine.ApplyStyleToVisualElement(inlineDecl, ve);
        }

        private bool ParseLength(string input, out float value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(input)) return false;
            string clean = input.Replace("px", "").Trim();
            return float.TryParse(clean, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out value);
        }

        public void Dispose()
        {
            _nodeToVeMap.Clear();
            _veToNodeMap.Clear();
        }
    }
}
