using System;
using System.Collections.Generic;
using System.Linq;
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
        private ScrollView? _currentScrollView;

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

            if (styleEngine != null)
            {
                var styleAndLinkNodes = document.QuerySelectorAll("style, link");
                foreach (var elem in styleAndLinkNodes)
                {
                    if (elem.TagName.Equals("STYLE", StringComparison.OrdinalIgnoreCase))
                    {
                        if (!string.IsNullOrWhiteSpace(elem.TextContent))
                        {
                            styleEngine.ParseStyleSheet(elem.TextContent);
                        }
                    }
                    else if (elem.TagName.Equals("LINK", StringComparison.OrdinalIgnoreCase))
                    {
                        string rel = elem.GetAttribute("rel") ?? "";
                        string href = elem.GetAttribute("href") ?? "";

                        if (rel.Equals("stylesheet", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(href))
                        {
                            LoadAndParseExternalStyleSheet(href, styleEngine, assetLoader);
                        }
                    }
                }
            }

            var rootVe = RenderNode(document.Body, styleEngine, assetLoader);
            if (rootVe != null)
            {
                rootVe.style.width = Length.Percent(100);
                rootVe.style.minHeight = Length.Percent(100);
                rootVe.style.flexGrow = 1;

                WebUIBridge.Runtime.Fonts.WebUIFontEngine.OnFontLoaded += (family, loadedFont) =>
                {
                    if (rootVe != null && loadedFont != null)
                    {
                        WebUIBridge.Runtime.Layout.WebUILayoutEngine.ApplyFontToElementAndChildren(rootVe, loadedFont);
                    }
                };
            }

            var scrollView = new ScrollView(ScrollViewMode.Vertical);
            scrollView.style.width = Length.Percent(100);
            scrollView.style.height = Length.Percent(100);
            scrollView.style.flexGrow = 1;
            scrollView.style.position = Position.Absolute;
            scrollView.style.left = 0;
            scrollView.style.right = 0;
            scrollView.style.borderTopWidth = 0;
            scrollView.style.borderRightWidth = 0;
            scrollView.style.borderBottomWidth = 0;
            scrollView.style.borderLeftWidth = 0;

            scrollView.contentContainer.style.flexGrow = 1;
            scrollView.contentContainer.style.minHeight = Length.Percent(100);
            scrollView.contentContainer.style.width = Length.Percent(100);

            string bgAttachment = "scroll";
            if (styleEngine != null && document.Body != null)
            {
                var bodyStyle = styleEngine.ResolveComputedStyle(document.Body) as CSSStyleDeclaration;
                if (bodyStyle != null)
                {
                    string att = bodyStyle.GetPropertyValue("background-attachment");
                    if (!string.IsNullOrEmpty(att)) bgAttachment = att.ToLowerInvariant().Trim();
                }
            }
            if (document.Body != null)
            {
                string inlineAtt = document.Body.InlineStyles.GetPropertyValue("background-attachment");
                if (!string.IsNullOrEmpty(inlineAtt)) bgAttachment = inlineAtt.ToLowerInvariant().Trim();
            }

            if (rootVe != null)
            {
                UpdateBodyCanvasBackground(document, rootVe, scrollView, styleEngine);
                WebUIBridge.Runtime.Layout.WebUILayoutEngine.ApplyMarginCollapse(rootVe);
                scrollView.Add(rootVe);
            }

            scrollView.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                float newW = evt.newRect.width;
                float newH = evt.newRect.height;
                if (newW > 0 && newH > 0)
                {
                    bool wChanged = Math.Abs(newW - CSSParser.TargetViewportWidth) > 1f;
                    bool hChanged = Math.Abs(newH - CSSParser.TargetViewportHeight) > 1f;

                    if (wChanged || hChanged)
                    {
                        CSSParser.TargetViewportWidth = newW;
                        CSSParser.TargetViewportHeight = newH;
                        ReapplyResponsiveStyles(document, styleEngine);
                    }
                }
            });

            _currentScrollView = scrollView;
            return scrollView;
        }

        private void ReapplyResponsiveStyles(Document document, IWebUIStyleEngine? styleEngine)
        {
            if (document == null) return;
            foreach (var kvp in _nodeToVeMap)
            {
                if (kvp.Key is Element elem && kvp.Value is VisualElement ve)
                {
                    ApplyComputedStylesToVisualElement(elem, ve, styleEngine);
                    if (ve is Label labelElem)
                    {
                        labelElem.text = GetFormattedTextContent(elem, styleEngine);
                    }
                }
            }

            if (document.Body != null && _nodeToVeMap.TryGetValue(document.Body, out VisualElement rootVe) && _currentScrollView != null)
            {
                UpdateBodyCanvasBackground(document, rootVe, _currentScrollView, styleEngine);
            }
        }

        private void UpdateBodyCanvasBackground(Document document, VisualElement rootVe, ScrollView scrollView, IWebUIStyleEngine? styleEngine)
        {
            if (document == null || document.Body == null || rootVe == null || scrollView == null) return;

            string bgAttachment = "scroll";
            if (styleEngine != null)
            {
                var bodyStyle = styleEngine.ResolveComputedStyle(document.Body) as CSSStyleDeclaration;
                if (bodyStyle != null)
                {
                    string att = bodyStyle.GetPropertyValue("background-attachment");
                    if (!string.IsNullOrEmpty(att)) bgAttachment = att.ToLowerInvariant().Trim();
                }
            }
            string inlineAtt = document.Body.InlineStyles.GetPropertyValue("background-attachment");
            if (!string.IsNullOrEmpty(inlineAtt)) bgAttachment = inlineAtt.ToLowerInvariant().Trim();

            if (rootVe.style.backgroundColor.keyword != StyleKeyword.Null && rootVe.style.backgroundColor.value != Color.clear)
            {
                scrollView.style.backgroundColor = rootVe.style.backgroundColor;
            }

            if (rootVe.style.backgroundImage.keyword != StyleKeyword.Null && rootVe.style.backgroundImage.value != null)
            {
                if (bgAttachment == "fixed")
                {
                    scrollView.contentContainer.style.backgroundImage = null;

                    scrollView.style.backgroundImage = rootVe.style.backgroundImage;
                    scrollView.style.backgroundRepeat = rootVe.style.backgroundRepeat;
                    scrollView.style.backgroundPositionX = rootVe.style.backgroundPositionX;
                    scrollView.style.backgroundPositionY = rootVe.style.backgroundPositionY;
                    scrollView.style.unityBackgroundScaleMode = rootVe.style.unityBackgroundScaleMode;
                }
                else
                {
                    scrollView.style.backgroundImage = null;

                    scrollView.contentContainer.style.backgroundImage = rootVe.style.backgroundImage;
                    scrollView.contentContainer.style.backgroundRepeat = rootVe.style.backgroundRepeat;
                    scrollView.contentContainer.style.backgroundPositionX = rootVe.style.backgroundPositionX;
                    scrollView.contentContainer.style.backgroundPositionY = rootVe.style.backgroundPositionY;
                    scrollView.contentContainer.style.unityBackgroundScaleMode = rootVe.style.unityBackgroundScaleMode;
                }

                rootVe.style.backgroundImage = null;
            }
        }

        private void LoadAndParseExternalStyleSheet(string href, IWebUIStyleEngine styleEngine, IWebUIAssetLoader? assetLoader)
        {
            if (string.IsNullOrWhiteSpace(href) || styleEngine == null) return;

            try
            {
                if (href.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || href.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    string cssText = "";
                    try
                    {
                        using (var www = UnityEngine.Networking.UnityWebRequest.Get(href))
                        {
                            www.SetRequestHeader("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
                            var op = www.SendWebRequest();
                            while (!op.isDone)
                            {
                                System.Threading.Thread.Sleep(5);
                            }
                            if (www.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                            {
                                cssText = www.downloadHandler.text;
                            }
                        }
                    }
                    catch { }

                    if (string.IsNullOrWhiteSpace(cssText))
                    {
                        try
                        {
                            using (var handler = new System.Net.Http.HttpClientHandler { AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate })
                            using (var client = new System.Net.Http.HttpClient(handler))
                            {
                                client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
                                client.Timeout = TimeSpan.FromSeconds(5);
                                cssText = client.GetStringAsync(href).GetAwaiter().GetResult();
                            }
                        }
                        catch { }
                    }

                    if (!string.IsNullOrWhiteSpace(cssText))
                    {
                        styleEngine.ParseStyleSheet(cssText);
                    }
                }
                else
                {
                    string? cssText = null;
                    if (assetLoader != null && assetLoader.AssetExists(href))
                    {
                        cssText = assetLoader.LoadTextAsset(href);
                    }
                    else if (System.IO.File.Exists(href))
                    {
                        cssText = System.IO.File.ReadAllText(href);
                    }

                    if (!string.IsNullOrWhiteSpace(cssText))
                    {
                        styleEngine.ParseStyleSheet(cssText);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WebUIRenderer] Failed to load external stylesheet '{href}': {ex.Message}");
            }
        }

        public VisualElement RenderNode(Node node, IWebUIStyleEngine? styleEngine = null, IWebUIAssetLoader? assetLoader = null)
        {
            if (node == null) return new VisualElement();

            if (node is CommentNode)
            {
                return null;
            }

            if (node.ParentNode is Element parentElem && IsHiddenElement(parentElem.TagName))
            {
                return null;
            }

            VisualElement ve;

            if (node is Element elem)
            {
                ve = CreateVisualElementForElement(elem, styleEngine, assetLoader);
                if (IsHiddenElement(elem.TagName))
                {
                    ve.style.display = DisplayStyle.None;
                    return ve;
                }
            }
            else if (node is TextNode textNode)
            {
                if (string.IsNullOrWhiteSpace(textNode.Data))
                {
                    ve = new VisualElement();
                }
                else
                {
                    string cleanText = System.Text.RegularExpressions.Regex.Replace(textNode.Data, @"[\r\n\t]+", " ");
                    cleanText = System.Text.RegularExpressions.Regex.Replace(cleanText, @" {2,}", " ").Trim();
                    var label = new Label(cleanText);
                    label.style.whiteSpace = WhiteSpace.Normal;
                    label.style.flexShrink = 1;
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
                if (child is CommentNode)
                {
                    continue; // HTML comments are documentation only and never rendered in UI Toolkit
                }

                if (isTextLeafControl && (child is TextNode || (child is Element childElem && IsTextFormattingTag(childElem.TagName))))
                {
                    continue; // Text & formatting elements are already formatted in the parent text container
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
                    if (elem.ChildNodes.Count > 0 && !elem.ChildNodes.TrueForAll(c => c is TextNode || (c is Element childEl && childEl.TagName.Equals("br", StringComparison.OrdinalIgnoreCase))))
                    {
                        ve = new VisualElement();
                    }
                    else
                    {
                        var btn = new Button();
                        btn.text = GetFormattedTextContent(elem);
                        ve = btn;
                    }
                    break;

                case "h1":
                case "h2":
                case "h3":
                case "h4":
                case "h5":
                case "h6":
                    var heading = new Label(GetFormattedTextContent(elem, styleEngine));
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

                case "a":
                    var aLabel = new Label(GetFormattedTextContent(elem, styleEngine));
                    aLabel.style.fontSize = 14;
                    string aHref = elem.GetAttribute("href") ?? "";
                    if (!string.IsNullOrEmpty(aHref))
                    {
                        aLabel.RegisterCallback<ClickEvent>(evt =>
                        {
                            HandleLinkClick(aHref, elem.GetAttribute("target"));
                        });
                    }
                    ve = aLabel;
                    break;

                case "form":
                    var formBox = new VisualElement();
                    formBox.style.flexDirection = FlexDirection.Column;
                    formBox.style.marginTop = 6;
                    formBox.style.marginBottom = 6;
                    elem.SetAttribute("data-form", "true");
                    ve = formBox;
                    break;

                case "fieldset":
                    var fieldsetBox = new VisualElement();
                    fieldsetBox.style.borderLeftWidth = 1;
                    fieldsetBox.style.borderTopWidth = 1;
                    fieldsetBox.style.borderRightWidth = 1;
                    fieldsetBox.style.borderBottomWidth = 1;
                    fieldsetBox.style.borderLeftColor = new Color(0.20f, 0.25f, 0.35f);
                    fieldsetBox.style.borderTopColor = new Color(0.20f, 0.25f, 0.35f);
                    fieldsetBox.style.borderRightColor = new Color(0.20f, 0.25f, 0.35f);
                    fieldsetBox.style.borderBottomColor = new Color(0.20f, 0.25f, 0.35f);
                    fieldsetBox.style.borderTopLeftRadius = 8;
                    fieldsetBox.style.borderTopRightRadius = 8;
                    fieldsetBox.style.borderBottomLeftRadius = 8;
                    fieldsetBox.style.borderBottomRightRadius = 8;
                    fieldsetBox.style.paddingLeft = 16;
                    fieldsetBox.style.paddingRight = 16;
                    fieldsetBox.style.paddingTop = 16;
                    fieldsetBox.style.paddingBottom = 16;
                    fieldsetBox.style.marginTop = 10;
                    fieldsetBox.style.marginBottom = 10;
                    fieldsetBox.style.flexDirection = FlexDirection.Column;
                    ve = fieldsetBox;
                    break;

                case "legend":
                    var legendLabel = new Label(GetFormattedTextContent(elem, styleEngine));
                    legendLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
                    legendLabel.style.fontSize = 14;
                    legendLabel.style.color = new Color(0.22f, 0.74f, 0.97f);
                    legendLabel.style.marginBottom = 8;
                    ve = legendLabel;
                    break;

                case "p":
                    if (elem.ChildNodes.Count > 0 && elem.ChildNodes.TrueForAll(c => c is TextNode || (c is Element childEl && IsTextFormattingTag(childEl.TagName))))
                    {
                        var textContainerLabel = new Label(GetFormattedTextContent(elem, styleEngine));
                        textContainerLabel.style.whiteSpace = WhiteSpace.Normal;
                        textContainerLabel.style.flexShrink = 1;
                        textContainerLabel.style.fontSize = 14;
                        var childA = elem.QuerySelector("a") ?? elem.ChildNodes.OfType<Element>().FirstOrDefault(c => c.TagName.Equals("a", StringComparison.OrdinalIgnoreCase));
                        if (childA != null)
                        {
                            string childHref = childA.GetAttribute("href") ?? "";
                            string childTarget = childA.GetAttribute("target");
                            if (!string.IsNullOrEmpty(childHref))
                            {
                                textContainerLabel.RegisterCallback<ClickEvent>(evt =>
                                {
                                    HandleLinkClick(childHref, childTarget);
                                });
                            }
                        }
                        ve = textContainerLabel;
                    }
                    else
                    {
                        var pBox = new VisualElement();
                        pBox.style.flexDirection = FlexDirection.Row;
                        pBox.style.flexWrap = Wrap.Wrap;
                        pBox.style.alignItems = Align.Center;
                        ve = pBox;
                    }
                    break;

                case "label":
                    var labelVe = new Label(GetFormattedTextContent(elem, styleEngine));
                    labelVe.style.fontSize = 14;
                    string forId = elem.GetAttribute("for");
                    if (!string.IsNullOrEmpty(forId))
                    {
                        labelVe.RegisterCallback<ClickEvent>(evt =>
                        {
                            if (elem.OwnerDocument != null)
                            {
                                var targetElem = elem.OwnerDocument.GetElementById(forId);
                                if (targetElem?.BoundVisualElement != null)
                                {
                                    (targetElem.BoundVisualElement as VisualElement)?.Focus();
                                    if (targetElem.BoundVisualElement is Toggle t)
                                    {
                                        t.value = !t.value;
                                    }
                                }
                            }
                        });
                    }
                    ve = labelVe;
                    break;

                case "output":
                    var outputLabel = new Label(GetFormattedTextContent(elem, styleEngine));
                    outputLabel.style.color = new Color(0.22f, 0.74f, 0.97f);
                    outputLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
                    ve = outputLabel;
                    break;

                case "datalist":
                    var datalistVe = new VisualElement();
                    datalistVe.style.display = DisplayStyle.None;
                    ve = datalistVe;
                    break;

                case "input":
                    string inputType = elem.GetAttribute("type")?.ToLowerInvariant() ?? "text";
                    if (inputType == "hidden")
                    {
                        var hiddenVe = new VisualElement();
                        hiddenVe.style.display = DisplayStyle.None;
                        ve = hiddenVe;
                    }
                    else if (inputType == "checkbox")
                    {
                        if (!elem.HasAttribute("data-default-checked")) elem.SetAttribute("data-default-checked", elem.HasAttribute("checked") ? "true" : "false");
                        var toggle = new Toggle();
                        toggle.value = elem.HasAttribute("checked");
                        toggle.style.marginBottom = 6;
                        toggle.RegisterValueChangedCallback(evt =>
                        {
                            if (evt.newValue) elem.SetAttribute("checked", "true");
                            else elem.RemoveAttribute("checked");
                        });
                        ve = toggle;
                    }
                    else if (inputType == "radio")
                    {
                        if (!elem.HasAttribute("data-default-checked")) elem.SetAttribute("data-default-checked", elem.HasAttribute("checked") ? "true" : "false");
                        var radioToggle = new Toggle();
                        radioToggle.value = elem.HasAttribute("checked");
                        radioToggle.style.marginBottom = 6;

                        string groupName = elem.GetAttribute("name") ?? "";
                        radioToggle.RegisterValueChangedCallback(evt =>
                        {
                            if (evt.newValue)
                            {
                                elem.SetAttribute("checked", "true");
                                if (!string.IsNullOrEmpty(groupName) && elem.OwnerDocument != null)
                                {
                                    var allRadios = elem.OwnerDocument.QuerySelectorAll($"input[type='radio'][name='{groupName}']");
                                    foreach (var r in allRadios)
                                    {
                                        if (r != elem)
                                        {
                                            r.RemoveAttribute("checked");
                                            if (r.BoundVisualElement is Toggle otherToggle)
                                            {
                                                otherToggle.SetValueWithoutNotify(false);
                                            }
                                        }
                                    }
                                }
                            }
                            else
                            {
                                elem.RemoveAttribute("checked");
                            }
                        });
                        ve = radioToggle;
                    }
                    else if (inputType == "range")
                    {
                        if (!elem.HasAttribute("data-default-value")) elem.SetAttribute("data-default-value", elem.GetAttribute("value") ?? "0");
                        var slider = new Slider();
                        if (float.TryParse(elem.GetAttribute("min") ?? "0", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float rMin)) slider.lowValue = rMin;
                        if (float.TryParse(elem.GetAttribute("max") ?? "100", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float rMax)) slider.highValue = rMax;
                        if (float.TryParse(elem.GetAttribute("value") ?? "0", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float rVal)) slider.value = rVal;
                        if (float.TryParse(elem.GetAttribute("step") ?? "1", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float rStep)) slider.pageSize = rStep;
                        slider.RegisterValueChangedCallback(evt =>
                        {
                            elem.SetAttribute("value", evt.newValue.ToString(System.Globalization.CultureInfo.InvariantCulture));
                        });
                        ve = slider;
                    }
                    else if (inputType == "color")
                    {
                        var colBtn = new Button();
                        colBtn.text = elem.GetAttribute("value") ?? "#38bdf8";
                        colBtn.style.height = 32;
                        colBtn.style.marginBottom = 6;
                        ve = colBtn;
                    }
                    else if (inputType == "file")
                    {
                        var fileBtn = new Button();
                        fileBtn.text = "Choose File";
                        fileBtn.style.height = 32;
                        fileBtn.style.marginBottom = 6;
                        ve = fileBtn;
                    }
                    else if (inputType == "button" || inputType == "submit" || inputType == "reset" || inputType == "image")
                    {
                        var btn = new Button();
                        btn.text = elem.GetAttribute("value") ?? (inputType == "submit" ? "Submit" : (inputType == "reset" ? "Reset" : "Button"));
                        btn.style.height = 32;
                        btn.style.marginBottom = 6;
                        ve = btn;
                    }
                    else
                    {
                        if (!elem.HasAttribute("data-default-value")) elem.SetAttribute("data-default-value", elem.GetAttribute("value") ?? string.Empty);
                        var textField = new TextField();
                        if (inputType == "password")
                        {
                            textField.isPasswordField = true;
                            textField.maskChar = '*';
                        }
                        textField.value = elem.GetAttribute("value") ?? string.Empty;
                        if (elem.HasAttribute("placeholder")) textField.tooltip = elem.GetAttribute("placeholder");
                        if (elem.HasAttribute("readonly")) textField.isReadOnly = true;
                        if (int.TryParse(elem.GetAttribute("maxlength"), out int maxLen)) textField.maxLength = maxLen;
                        textField.style.height = 32;
                        textField.style.marginBottom = 6;
                        textField.RegisterValueChangedCallback(evt =>
                        {
                            elem.SetAttribute("value", evt.newValue);
                        });
                        ve = textField;
                    }
                    if (elem.HasAttribute("disabled")) ve.SetEnabled(false);
                    break;

                case "textarea":
                    if (!elem.HasAttribute("data-default-value")) elem.SetAttribute("data-default-value", elem.TextContent ?? string.Empty);
                    var multilineText = new TextField();
                    multilineText.multiline = true;
                    multilineText.value = elem.TextContent;
                    if (elem.HasAttribute("placeholder")) multilineText.tooltip = elem.GetAttribute("placeholder");
                    if (elem.HasAttribute("readonly")) multilineText.isReadOnly = true;
                    if (int.TryParse(elem.GetAttribute("maxlength"), out int taMaxLen)) multilineText.maxLength = taMaxLen;
                    multilineText.style.height = 60;
                    multilineText.style.marginBottom = 6;
                    multilineText.RegisterValueChangedCallback(evt =>
                    {
                        elem.SetAttribute("value", evt.newValue);
                        elem.TextContent = evt.newValue;
                    });
                    if (elem.HasAttribute("disabled")) multilineText.SetEnabled(false);
                    ve = multilineText;
                    break;

                case "select":
                case "unity-dropdown":
                    var dropdown = new DropdownField();
                    var options = new List<string>();
                    string selectedOpt = null;
                    string choicesAttr = elem.GetAttribute("choices");
                    if (!string.IsNullOrEmpty(choicesAttr))
                    {
                        options.AddRange(choicesAttr.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                    }
                    foreach (var child in elem.ChildNodes)
                    {
                        if (child is Element optElem)
                        {
                            if (optElem.TagName.Equals("option", StringComparison.OrdinalIgnoreCase))
                            {
                                string optVal = optElem.TextContent;
                                options.Add(optVal);
                                if (optElem.HasAttribute("selected"))
                                {
                                    selectedOpt = optVal;
                                }
                            }
                            else if (optElem.TagName.Equals("optgroup", StringComparison.OrdinalIgnoreCase))
                            {
                                string grpLabel = optElem.GetAttribute("label") ?? "Group";
                                foreach (var grpChild in optElem.ChildNodes)
                                {
                                    if (grpChild is Element grpOpt && grpOpt.TagName.Equals("option", StringComparison.OrdinalIgnoreCase))
                                    {
                                        string optVal = $"{grpLabel}: {grpOpt.TextContent}";
                                        options.Add(optVal);
                                        if (grpOpt.HasAttribute("selected")) selectedOpt = optVal;
                                    }
                                }
                            }
                        }
                    }
                    if (options.Count > 0)
                    {
                        dropdown.choices = options;
                        dropdown.value = selectedOpt ?? elem.GetAttribute("value") ?? options[0];
                    }
                    if (!elem.HasAttribute("data-default-value")) elem.SetAttribute("data-default-value", dropdown.value ?? string.Empty);
                    dropdown.style.height = 32;
                    dropdown.style.marginBottom = 6;
                    dropdown.RegisterValueChangedCallback(evt =>
                    {
                        elem.SetAttribute("value", evt.newValue);
                    });
                    if (elem.HasAttribute("disabled")) dropdown.SetEnabled(false);
                    ve = dropdown;
                    break;

                case "canvas":
                    int cWidth = 300;
                    int cHeight = 150;
                    if (int.TryParse(elem.GetAttribute("width"), out int parsedW)) cWidth = parsedW;
                    if (int.TryParse(elem.GetAttribute("height"), out int parsedH)) cHeight = parsedH;

                    if (elem.CanvasContext == null)
                    {
                        elem.CanvasContext = new WebUIBridge.Runtime.Canvas.Canvas2DContext(cWidth, cHeight);
                    }
                    else
                    {
                        elem.CanvasContext.Resize(cWidth, cHeight);
                    }

                    var canvasVe = new VisualElement();
                    canvasVe.style.width = cWidth;
                    canvasVe.style.height = cHeight;
                    canvasVe.style.backgroundImage = new StyleBackground(elem.CanvasContext.Texture);

                    elem.CanvasContext.OnCanvasUpdated = () =>
                    {
                        canvasVe.style.backgroundImage = new StyleBackground(elem.CanvasContext.Texture);
                        canvasVe.MarkDirtyRepaint();
                    };

                    ve = canvasVe;
                    break;

                case "svg":
                    int svgW = 300, svgH = 150;
                    if (int.TryParse(elem.GetAttribute("width"), out int sW)) svgW = sW;
                    if (int.TryParse(elem.GetAttribute("height"), out int sH)) svgH = sH;

                    Texture2D svgTex = WebUIBridge.Runtime.SVG.SVGRenderer.RenderSVGToTexture(elem, svgW, svgH);

                    var svgVe = new VisualElement();
                    svgVe.style.width = svgW;
                    svgVe.style.height = svgH;
                    svgVe.style.backgroundImage = new StyleBackground(svgTex);
                    ve = svgVe;
                    break;

                case "video":
                    ve = WebUIBridge.Runtime.Media.WebUIMediaEngine.CreateVideoPlayer(elem);
                    break;

                case "audio":
                    ve = WebUIBridge.Runtime.Media.WebUIMediaEngine.CreateAudioPlayer(elem);
                    break;

                case "iframe":
                case "embed":
                    string iframeSrc = elem.GetAttribute("src") ?? "";
                    if (iframeSrc.Contains("youtube") || iframeSrc.Contains("youtu.be"))
                    {
                        ve = WebUIBridge.Runtime.Media.WebUIMediaEngine.CreateYouTubeEmbed(elem);
                    }
                    else
                    {
                        var iframeContainer = new VisualElement();
                        iframeContainer.style.width = 400;
                        iframeContainer.style.height = 200;
                        iframeContainer.style.backgroundColor = new Color(0.12f, 0.16f, 0.23f);
                        ve = iframeContainer;
                    }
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

                case "head":
                case "title":
                case "meta":
                case "script":
                    var hVe = new VisualElement();
                    hVe.style.display = DisplayStyle.None;
                    ve = hVe;
                    break;

                case "style":
                    if (styleEngine != null && !string.IsNullOrWhiteSpace(elem.TextContent))
                    {
                        styleEngine.ParseStyleSheet(elem.TextContent);
                    }
                    var sVe = new VisualElement();
                    sVe.style.display = DisplayStyle.None;
                    ve = sVe;
                    break;

                case "link":
                    string rel = elem.GetAttribute("rel");
                    string href = elem.GetAttribute("href");
                    if (rel != null && rel.Equals("stylesheet", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(href))
                    {
                        if (href.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || href.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                        {
                            WebUIBridge.Runtime.Fonts.WebUIFontEngine.LoadGoogleFontCss(href, loadedFonts =>
                            {
                                if (styleEngine != null) styleEngine.MarkDirty();
                            });
                        }
                    }
                    var linkVe = new VisualElement();
                    linkVe.style.display = DisplayStyle.None;
                    ve = linkVe;
                    break;

                case "unity-scrollview":
                    var uScroll = new ScrollView(ScrollViewMode.Vertical);
                    string mode = elem.GetAttribute("mode")?.ToLowerInvariant();
                    if (mode == "horizontal") uScroll.mode = ScrollViewMode.Horizontal;
                    else if (mode == "both") uScroll.mode = ScrollViewMode.VerticalAndHorizontal;
                    ve = uScroll;
                    break;

                case "img":
                    var imgContainer = new VisualElement();
                    var img = new Image();
                    imgContainer.Add(img);

                    string src = elem.GetAttribute("src");
                    string altText = elem.GetAttribute("alt") ?? "";

                    string wAttr = elem.GetAttribute("width");
                    if (!string.IsNullOrEmpty(wAttr) && float.TryParse(wAttr.Replace("px", "").Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float wPx))
                    {
                        imgContainer.style.width = wPx;
                        img.style.width = wPx;
                    }

                    string hAttr = elem.GetAttribute("height");
                    if (!string.IsNullOrEmpty(hAttr) && float.TryParse(hAttr.Replace("px", "").Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float hPx))
                    {
                        imgContainer.style.height = hPx;
                        img.style.height = hPx;
                    }

                    if (!string.IsNullOrEmpty(src))
                    {
                        if (src.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || src.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                        {
                            DownloadExternalTexture(src, tex =>
                            {
                                if (tex != null && img != null)
                                {
                                    img.image = tex;
                                    img.MarkDirtyRepaint();
                                }
                                else
                                {
                                    var fallbackTex = new Texture2D(1, 1);
                                    fallbackTex.SetPixel(0, 0, new Color(0.95f, 0.6f, 0.1f));
                                    fallbackTex.Apply();
                                    img.image = fallbackTex;
                                }
                            });
                        }
                        else
                        {
                            try
                            {
                                Texture2D? tex = assetLoader?.LoadTexture(src);
                                if (tex == null && System.IO.File.Exists(src))
                                {
                                    byte[] fileData = System.IO.File.ReadAllBytes(src);
                                    var loadedTex = new Texture2D(2, 2);
                                    if (ImageConversion.LoadImage(loadedTex, fileData))
                                    {
                                        tex = loadedTex;
                                    }
                                }
                                if (tex != null)
                                {
                                    img.image = tex;
                                }
                                else
                                {
                                    var fallbackTex = new Texture2D(1, 1);
                                    fallbackTex.SetPixel(0, 0, new Color(0.95f, 0.6f, 0.1f));
                                    fallbackTex.Apply();
                                    img.image = fallbackTex;
                                }
                            }
                            catch
                            {
                                var fallbackTex = new Texture2D(1, 1);
                                fallbackTex.SetPixel(0, 0, new Color(0.95f, 0.6f, 0.1f));
                                fallbackTex.Apply();
                                img.image = fallbackTex;
                            }
                        }
                    }
                    else
                    {
                        var fallbackTex = new Texture2D(1, 1);
                        fallbackTex.SetPixel(0, 0, new Color(0.95f, 0.6f, 0.1f));
                        fallbackTex.Apply();
                        img.image = fallbackTex;
                    }

                    if (elem.ParentNode is Element parentImgLink && parentImgLink.TagName.Equals("a", StringComparison.OrdinalIgnoreCase))
                    {
                        string linkHref = parentImgLink.GetAttribute("href") ?? "";
                        if (!string.IsNullOrEmpty(linkHref))
                        {
                            imgContainer.RegisterCallback<ClickEvent>(evt =>
                            {
                                HandleLinkClick(linkHref, parentImgLink.GetAttribute("target"));
                            });
                        }
                    }

                    ve = imgContainer;
                    break;

                case "picture":
                    var picContainer = new VisualElement();
                    string selectedSrc = "";
                    foreach (var child in elem.ChildNodes)
                    {
                        if (child is Element srcElem && srcElem.TagName.Equals("source", StringComparison.OrdinalIgnoreCase))
                        {
                            selectedSrc = srcElem.GetAttribute("srcset") ?? srcElem.GetAttribute("src") ?? "";
                            if (!string.IsNullOrEmpty(selectedSrc)) break;
                        }
                        else if (child is Element imgChild && imgChild.TagName.Equals("img", StringComparison.OrdinalIgnoreCase))
                        {
                            if (string.IsNullOrEmpty(selectedSrc)) selectedSrc = imgChild.GetAttribute("src") ?? "";
                        }
                    }

                    var picImg = new Image();
                    if (!string.IsNullOrEmpty(selectedSrc) && assetLoader != null)
                    {
                        try { picImg.image = assetLoader.LoadTexture(selectedSrc); } catch { }
                    }
                    picContainer.Add(picImg);
                    ve = picContainer;
                    break;

                case "map":
                    var mapBox = new VisualElement();
                    ve = mapBox;
                    break;

                case "area":
                    var areaBox = new VisualElement();
                    string areaHref = elem.GetAttribute("href") ?? "";
                    if (!string.IsNullOrEmpty(areaHref))
                    {
                        areaBox.RegisterCallback<ClickEvent>(evt =>
                        {
                            HandleLinkClick(areaHref, elem.GetAttribute("target"));
                        });
                    }
                    ve = areaBox;
                    break;

                case "table":
                    ve = RenderTableElement(elem, styleEngine, assetLoader);
                    break;

                case "thead":
                case "tbody":
                case "tfoot":
                case "tr":
                case "th":
                case "td":
                case "colgroup":
                case "col":
                    ve = new VisualElement();
                    break;

                case "icon":
                    var iconImg = new Image();
                    string pathData = elem.GetAttribute("d") ?? "";

                    if (string.IsNullOrEmpty(pathData) && elem.ChildNodes != null)
                    {
                        foreach (var child in elem.ChildNodes)
                        {
                            if (child is Element childElem && childElem.TagName.Equals("path", StringComparison.OrdinalIgnoreCase))
                            {
                                string d = childElem.GetAttribute("d");
                                if (!string.IsNullOrEmpty(d))
                                {
                                    pathData += " " + d;
                                }
                            }
                        }
                    }

                    Color iconColor = Color.white;
                    if (elem.HasAttribute("data-color"))
                    {
                        WebUILayoutEngine.ParseColor(elem.GetAttribute("data-color"), out iconColor);
                    }
                    else if (elem.HasAttribute("fill") && !elem.GetAttribute("fill").Equals("none", StringComparison.OrdinalIgnoreCase))
                    {
                        WebUILayoutEngine.ParseColor(elem.GetAttribute("fill"), out iconColor);
                    }
                    else if (elem.HasAttribute("stroke") && !elem.GetAttribute("stroke").Equals("none", StringComparison.OrdinalIgnoreCase))
                    {
                        WebUILayoutEngine.ParseColor(elem.GetAttribute("stroke"), out iconColor);
                    }

                    string iconName = elem.GetAttribute("name") ?? elem.GetAttribute("data-icon") ?? elem.GetAttribute("class") ?? "";
                    if (!string.IsNullOrWhiteSpace(pathData))
                    {
                        iconImg.image = RasterizeSvgPath(pathData, iconColor);
                    }
                    else
                    {
                        iconImg.image = GenerateOpenSourceIconTexture(iconName, iconColor);
                    }
                    ve = iconImg;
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
                    br.style.width = Length.Percent(100);
                    br.style.height = 16;
                    ve = br;
                    break;

                case "ul":
                case "ol":
                    var listBox = new VisualElement();
                    listBox.style.flexDirection = FlexDirection.Column;
                    string lstType = "";
                    if (styleEngine != null)
                    {
                        var listStyle = styleEngine.ResolveComputedStyle(elem) as CSSStyleDeclaration;
                        lstType = listStyle?.GetPropertyValue("list-style-type") ?? "";
                    }
                    if (string.IsNullOrEmpty(lstType)) lstType = elem.GetAttribute("list-style-type") ?? "";

                    if (lstType.Equals("none", StringComparison.OrdinalIgnoreCase))
                    {
                        listBox.style.paddingLeft = 0;
                    }
                    else
                    {
                        listBox.style.paddingLeft = 16;
                    }
                    listBox.style.marginTop = 4;
                    listBox.style.marginBottom = 4;
                    ve = listBox;
                    break;

                case "dl":
                    ve = RenderDescriptionList(elem);
                    break;

                case "dt":
                    var dtLabel = new Label(GetFormattedTextContent(elem));
                    dtLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
                    dtLabel.style.color = new Color(0.22f, 0.74f, 0.97f);
                    dtLabel.style.marginTop = 6;
                    dtLabel.style.marginBottom = 2;
                    ve = dtLabel;
                    break;

                case "dd":
                    var ddBox = new VisualElement();
                    ddBox.style.paddingLeft = 16;
                    ddBox.style.marginBottom = 6;
                    var ddLabel = new Label(GetFormattedTextContent(elem));
                    ddBox.Add(ddLabel);
                    ve = ddBox;
                    break;

                case "li":
                    var liBox = new VisualElement();
                    liBox.style.flexDirection = FlexDirection.Row;
                    liBox.style.alignItems = Align.Center;
                    liBox.style.marginBottom = 4;

                    Element? parentList = elem.ParentElement;
                    string liLstType = "";
                    if (styleEngine != null)
                    {
                        var liStyle = styleEngine.ResolveComputedStyle(elem) as CSSStyleDeclaration;
                        liLstType = liStyle?.GetPropertyValue("list-style-type") ?? "";
                        if (string.IsNullOrEmpty(liLstType) && parentList != null)
                        {
                            var pStyle = styleEngine.ResolveComputedStyle(parentList) as CSSStyleDeclaration;
                            liLstType = pStyle?.GetPropertyValue("list-style-type") ?? "";
                        }
                    }
                    if (string.IsNullOrEmpty(liLstType) && parentList != null)
                    {
                        liLstType = parentList.GetAttribute("list-style-type") ?? "";
                    }

                    if (!liLstType.Equals("none", StringComparison.OrdinalIgnoreCase))
                    {
                        bool isOrdered = parentList != null && parentList.TagName.Equals("ol", StringComparison.OrdinalIgnoreCase);
                        int idx = 1;
                        if (isOrdered && parentList != null)
                        {
                            foreach (var childNode in parentList.ChildNodes)
                            {
                                if (childNode == elem) break;
                                if (childNode is Element eChild && eChild.TagName.Equals("li", StringComparison.OrdinalIgnoreCase)) idx++;
                            }
                        }
                        string marker = isOrdered ? $"{idx}." : "•";
                        var bullet = new Label(marker);
                        bullet.style.marginRight = 6;
                        bullet.style.color = new Color(0.2f, 0.2f, 0.2f);
                        bullet.style.unityFontStyleAndWeight = FontStyle.Bold;
                        liBox.Add(bullet);
                    }

                    if (elem.ChildNodes.Count > 0 && elem.ChildNodes.TrueForAll(c => c is TextNode))
                    {
                        var liTextLabel = new Label(GetFormattedTextContent(elem, styleEngine));
                        liBox.Add(liTextLabel);
                    }
                    ve = liBox;
                    break;

                case "html":
                case "body":
                case "article":
                case "aside":
                case "header":
                case "footer":
                case "main":
                case "nav":
                case "section":
                case "figure":
                case "figcaption":
                case "div":
                    if (elem.ChildNodes.Count > 0 && elem.ChildNodes.TrueForAll(c => c is TextNode || (c is Element childEl && IsTextFormattingTag(childEl.TagName))))
                    {
                        var blockTextLabel = new Label(GetFormattedTextContent(elem, styleEngine));
                        blockTextLabel.style.whiteSpace = WhiteSpace.Normal;
                        blockTextLabel.style.flexShrink = 1;
                        ve = blockTextLabel;
                    }
                    else
                    {
                        ve = new VisualElement();
                        ve.style.flexDirection = FlexDirection.Column;
                        ve.style.width = Length.Percent(100);
                    }
                    break;

                case "span":
                    ve = new VisualElement();
                    ve.style.flexDirection = FlexDirection.Row;
                    break;

                default:
                    ve = new VisualElement();
                    ve.style.flexDirection = IsBlockElement(elem.TagName) ? FlexDirection.Column : FlexDirection.Row;
                    if (IsBlockElement(elem.TagName))
                    {
                        ve.style.width = Length.Percent(100);
                    }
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

            if (elem.HasAttribute("width") && ParseLength(elem.GetAttribute("width"), out float attrW))
            {
                ve.style.width = attrW;
            }

            if (elem.HasAttribute("height") && ParseLength(elem.GetAttribute("height"), out float attrH))
            {
                ve.style.height = attrH;
            }

            if (elem.HasAttribute("disabled"))
            {
                ve.SetEnabled(false);
                ve.style.opacity = 0.5f;
            }

            ApplyComputedStylesToVisualElement(elem, ve, styleEngine, assetLoader);
            return ve;
        }

        private static bool IsBlockElement(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return false;
            string t = tag.ToLowerInvariant();
            return t == "html" || t == "body" || t == "address" || t == "article" || t == "aside" || t == "blockquote" || t == "canvas" ||
                   t == "dd" || t == "div" || t == "dl" || t == "dt" || t == "fieldset" || t == "figcaption" ||
                   t == "figure" || t == "footer" || t == "form" || t == "h1" || t == "h2" || t == "h3" ||
                   t == "h4" || t == "h5" || t == "h6" || t == "header" || t == "hr" || t == "li" ||
                   t == "main" || t == "nav" || t == "noscript" || t == "ol" || t == "p" || t == "pre" ||
                   t == "section" || t == "table" || t == "tfoot" || t == "thead" || t == "tbody" || t == "tr" ||
                   t == "ul" || t == "video";
        }

        private static bool IsInlineElement(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return false;
            string t = tag.ToLowerInvariant();
            return t == "a" || t == "abbr" || t == "acronym" || t == "b" || t == "bdo" || t == "big" ||
                   t == "br" || t == "button" || t == "cite" || t == "code" || t == "dfn" || t == "em" ||
                   t == "i" || t == "img" || t == "input" || t == "kbd" || t == "label" || t == "map" ||
                   t == "object" || t == "output" || t == "q" || t == "samp" || t == "script" || t == "select" ||
                   t == "small" || t == "span" || t == "strong" || t == "sub" || t == "sup" || t == "textarea" ||
                   t == "time" || t == "tt" || t == "var";
        }

        private static bool IsHiddenElement(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return false;
            string t = tag.ToLowerInvariant();
            return t == "head" || t == "title" || t == "meta" || t == "link" || t == "script" || t == "style" || t == "map";
        }

        private static bool IsTextLeafContainer(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return false;
            string t = tag.ToLowerInvariant();
            return t == "blockquote" || t == "address" || t == "cite" || t == "q" || t == "p" || t == "div" || t == "span" ||
                   t == "h1" || t == "h2" || t == "h3" || t == "h4" || t == "h5" || t == "h6" || t == "a" ||
                   t == "b" || t == "strong" || t == "i" || t == "em" || t == "small" || t == "mark" ||
                   t == "del" || t == "s" || t == "ins" || t == "u" || t == "sub" || t == "sup" || t == "label" ||
                   t == "code" || t == "kbd" || t == "samp" || t == "var" || t == "pre" ||
                   t == "article" || t == "aside" || t == "header" || t == "footer" || t == "main" || t == "nav" || t == "section" ||
                   t == "ul" || t == "ol" || t == "dl" || t == "dt" || t == "dd" || t == "li" ||
                   t == "table" || t == "thead" || t == "tbody" || t == "tfoot" || t == "tr" || t == "th" || t == "td" || t == "colgroup" || t == "col";
        }

        private static bool IsTextFormattingTag(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return false;
            string t = tag.ToLowerInvariant();
            return t == "a" || t == "br" || t == "b" || t == "strong" || t == "i" || t == "em" ||
                   t == "mark" || t == "small" || t == "del" || t == "s" ||
                   t == "ins" || t == "u" || t == "sub" || t == "sup" ||
                   t == "abbr" || t == "address" || t == "bdo" || t == "blockquote" ||
                   t == "cite" || t == "q" || t == "code" || t == "kbd" ||
                   t == "samp" || t == "var" || t == "pre" || t == "span" ||
                   t == "acronym" || t == "big" || t == "dfn" || t == "time" || t == "tt";
        }

        private string GetFormattedTextContent(Element elem, IWebUIStyleEngine? styleEngine = null)
        {
            if (elem == null) return string.Empty;
            var engine = styleEngine;
            string elemTag = elem.TagName.ToLowerInvariant();

            if (elem.ChildNodes.Count == 0)
            {
                string text = elem.TextContent;
                if (elemTag != "pre" && elemTag != "code")
                {
                    text = System.Text.RegularExpressions.Regex.Replace(text, @"[\r\n\t]+", " ");
                    text = System.Text.RegularExpressions.Regex.Replace(text, @" {2,}", " ");
                }
                return WrapElementRichText(elem, text, engine);
            }

            var sb = new System.Text.StringBuilder();
            foreach (var node in elem.ChildNodes)
            {
                if (node is TextNode textNode)
                {
                    string text = textNode.Data;
                    if (elemTag != "pre" && elemTag != "code")
                    {
                        text = System.Text.RegularExpressions.Regex.Replace(text, @"[\r\n\t]+", " ");
                        text = System.Text.RegularExpressions.Regex.Replace(text, @" {2,}", " ");
                    }
                    sb.Append(text);
                }
                else if (node is Element childElem)
                {
                    string childTag = childElem.TagName.ToLowerInvariant();
                    if (IsBlockElement(childTag))
                    {
                        continue; // Block elements render as separate VisualElements and should not be concatenated inline
                    }

                    if (childTag == "br")
                    {
                        sb.Append("\n");
                    }
                    else
                    {
                        string inner = GetFormattedTextContent(childElem, engine);
                        sb.Append(inner);
                    }
                }
            }
            return WrapElementRichText(elem, sb.ToString(), engine);
        }

        private string WrapElementRichText(Element elem, string content, IWebUIStyleEngine? styleEngine)
        {
            if (string.IsNullOrEmpty(content)) return string.Empty;

            string tag = elem.TagName.ToLowerInvariant();
            string formatted = WrapRichText(tag, content);

            Color? textColor = null;
            bool isBold = false;
            bool isItalic = false;

            CSSStyleDeclaration? decl = null;

            if (styleEngine != null)
            {
                decl = styleEngine.ResolveComputedStyle(elem) as CSSStyleDeclaration;
            }

            if (decl == null || decl.Properties.Count == 0)
            {
                if (elem.HasAttribute("style"))
                {
                    string styleAttr = elem.GetAttribute("style");
                    decl = WebUIBridge.Runtime.Style.CSSParser.ParseInlineStyle(styleAttr);
                }
            }

            if (decl != null)
            {
                string colorStr = decl.GetPropertyValue("color");
                if (!string.IsNullOrEmpty(colorStr) && WebUILayoutEngine.ParseColor(colorStr, out Color parsedColor))
                {
                    textColor = parsedColor;
                }

                string fw = decl.GetPropertyValue("font-weight");
                if (fw == "bold" || fw == "700" || fw == "800" || fw == "900")
                {
                    isBold = true;
                }

                string fs = decl.GetPropertyValue("font-style");
                if (fs == "italic")
                {
                    isItalic = true;
                }

                string textTransform = decl.GetPropertyValue("text-transform");
                if (!string.IsNullOrEmpty(textTransform))
                {
                    formatted = ApplyTextTransform(formatted, textTransform);
                }

                string textDec = decl.GetPropertyValue("text-decoration");
                if (string.IsNullOrEmpty(textDec)) textDec = decl.GetPropertyValue("text-decoration-line");
                string decColor = decl.GetPropertyValue("text-decoration-color");
                string decStyle = decl.GetPropertyValue("text-decoration-style");
                string decThickness = decl.GetPropertyValue("text-decoration-thickness");
                
                if (tag == "a")
                {
                    if (textDec != "none")
                    {
                        formatted = ApplyTextDecoration(formatted, string.IsNullOrEmpty(textDec) ? "underline" : textDec, decColor, decStyle, decThickness);
                    }
                }
                else if (!string.IsNullOrEmpty(textDec) && textDec != "none")
                {
                    formatted = ApplyTextDecoration(formatted, textDec, decColor, decStyle, decThickness);
                }

                string fontSz = decl.GetPropertyValue("font-size");
                if (!string.IsNullOrEmpty(fontSz))
                {
                    if (fontSz.EndsWith("%"))
                    {
                        if (float.TryParse(fontSz.Replace("%", "").Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float pct))
                        {
                            int sizePx = Mathf.RoundToInt(14f * (pct / 100f));
                            formatted = $"<size={sizePx}>{formatted}</size>";
                        }
                    }
                    else if (WebUILayoutEngine.TryParseLength(fontSz, out Length parsedFontSz))
                    {
                        formatted = $"<size={Mathf.RoundToInt(parsedFontSz.value)}>{formatted}</size>";
                    }
                }

                string textIndent = decl.GetPropertyValue("text-indent");
                if (!string.IsNullOrEmpty(textIndent) && WebUILayoutEngine.TryParseLength(textIndent, out Length indentLen))
                {
                    int px = Mathf.RoundToInt(indentLen.value);
                    if (px > 0)
                    {
                        formatted = $"<space={px}px>{formatted}";
                    }
                }

                string vertAlign = decl.GetPropertyValue("vertical-align");
                if (!string.IsNullOrEmpty(vertAlign))
                {
                    if (vertAlign == "sub")
                    {
                        if (!formatted.Contains("<sub>")) formatted = $"<sub>{formatted}</sub>";
                    }
                    else if (vertAlign == "super")
                    {
                        if (!formatted.Contains("<sup>")) formatted = $"<sup>{formatted}</sup>";
                    }
                    else if (WebUILayoutEngine.TryParseLength(vertAlign, out Length vLen))
                    {
                        int vOffsetPx = Mathf.RoundToInt(vLen.value);
                        formatted = $"<voffset={vOffsetPx}px>{formatted}</voffset>";
                    }
                }

                string dirStr = decl.GetPropertyValue("direction");
                string bidiStr = decl.GetPropertyValue("unicode-bidi");
                if (dirStr == "rtl")
                {
                    if (bidiStr == "bidi-override" || bidiStr == "isolate-override")
                    {
                        char[] charArray = formatted.ToCharArray();
                        System.Array.Reverse(charArray);
                        formatted = new string(charArray);
                    }
                }
            }
            else if (tag == "a")
            {
                if (!formatted.Contains("<u>"))
                {
                    formatted = $"<u>{formatted}</u>";
                }
            }

            if (!textColor.HasValue && tag == "a")
            {
                textColor = new Color(0.23f, 0.51f, 0.96f);
            }

            if (isBold && !formatted.StartsWith("<b>") && !formatted.Contains("<b>"))
            {
                formatted = $"<b>{formatted}</b>";
            }

            if (isItalic && !formatted.StartsWith("<i>") && !formatted.Contains("<i>"))
            {
                formatted = $"<i>{formatted}</i>";
            }

            if (textColor.HasValue)
            {
                Color c = textColor.Value;
                string hexColor = $"#{(byte)(c.r * 255):X2}{(byte)(c.g * 255):X2}{(byte)(c.b * 255):X2}";
                formatted = $"<color={hexColor}>{formatted}</color>";
            }

            return formatted;
        }

        private static string ApplyTextTransform(string content, string textTransform)
        {
            if (string.IsNullOrEmpty(content) || string.IsNullOrEmpty(textTransform)) return content;
            textTransform = textTransform.ToLowerInvariant().Trim();
            if (textTransform == "uppercase") return content.ToUpperInvariant();
            if (textTransform == "lowercase") return content.ToLowerInvariant();
            if (textTransform == "capitalize")
            {
                var ti = System.Globalization.CultureInfo.InvariantCulture.TextInfo;
                return ti.ToTitleCase(content);
            }
            return content;
        }

        private static string ApplyTextDecoration(string content, string decoration, string? decColor = null, string? decStyle = null, string? decThickness = null)
        {
            if (string.IsNullOrEmpty(content) || string.IsNullOrEmpty(decoration)) return content;
            string dec = decoration.ToLowerInvariant().Trim();
            if (dec == "none") return content;

            bool hasUnderline = dec.Contains("underline");
            bool hasLineThrough = dec.Contains("line-through") || dec.Contains("strikethrough");

            string colorHex = "";
            if (!string.IsNullOrEmpty(decColor) && WebUILayoutEngine.ParseColor(decColor, out Color parsedDecCol))
            {
                colorHex = $"#{(byte)(parsedDecCol.r * 255):X2}{(byte)(parsedDecCol.g * 255):X2}{(byte)(parsedDecCol.b * 255):X2}";
            }

            if (hasUnderline && !content.Contains("<u>"))
            {
                if (!string.IsNullOrEmpty(colorHex))
                    content = $"<color={colorHex}><u></color>{content}<color={colorHex}></u></color>";
                else
                    content = $"<u>{content}</u>";
            }

            if (hasLineThrough && !content.Contains("<s>"))
            {
                if (!string.IsNullOrEmpty(colorHex))
                    content = $"<color={colorHex}><s></color>{content}<color={colorHex}></s></color>";
                else
                    content = $"<s>{content}</s>";
            }

            return content;
        }

        private string WrapRichText(string tag, string content)
        {
            if (string.IsNullOrEmpty(content)) return string.Empty;
            string t = tag.ToLowerInvariant();
            switch (t)
            {
                case "b":
                case "strong":
                    return $"<b>{content}</b>";
                case "i":
                case "em":
                case "cite":
                case "address":
                case "dfn":
                    return $"<i>{content}</i>";
                case "big":
                    return $"<size=120%>{content}</size>";
                case "small":
                    return $"<size=80%>{content}</size>";
                case "mark":
                    return $"<color=#fde047>{content}</color>";
                case "del":
                case "s":
                    return $"<s>{content}</s>";
                case "ins":
                case "u":
                    return $"<u>{content}</u>";
                case "sub":
                    return $"<sub>{content}</sub>";
                case "sup":
                    return $"<sup>{content}</sup>";
                case "code":
                case "kbd":
                case "samp":
                case "var":
                case "tt":
                    return $"<color=#38bdf8>{content}</color>";
                case "blockquote":
                    return $"\n\"{content}\"\n";
                case "q":
                    return $"“{content}”";
                default:
                    return content;
            }
        }

        private void ApplyComputedStylesToVisualElement(Element elem, VisualElement ve, IWebUIStyleEngine? styleEngine, IWebUIAssetLoader? assetLoader = null)
        {
            if (styleEngine != null)
            {
                var computedStyle = styleEngine.ResolveComputedStyle(elem) as CSSStyleDeclaration;
                if (computedStyle != null)
                {
                    WebUILayoutEngine.ApplyStyleToVisualElement(computedStyle, ve, assetLoader);
                }
            }

            var inlineDecl = new CSSStyleDeclaration();
            foreach (var style in elem.InlineStyles)
            {
                inlineDecl.SetProperty(style.Key, style.Value);
            }
            WebUILayoutEngine.ApplyStyleToVisualElement(inlineDecl, ve, assetLoader);

            bool hasFloatedChild = false;
            foreach (var childNode in elem.ChildNodes)
            {
                if (childNode is Element childEl)
                {
                    string flt = "";
                    if (styleEngine != null)
                    {
                        var childStyle = styleEngine.ResolveComputedStyle(childEl) as CSSStyleDeclaration;
                        flt = childStyle?.GetPropertyValue("float") ?? "";
                    }
                    if (string.IsNullOrEmpty(flt)) flt = childEl.GetAttribute("float") ?? "";

                    if (flt.Equals("left", StringComparison.OrdinalIgnoreCase) || flt.Equals("right", StringComparison.OrdinalIgnoreCase))
                    {
                        hasFloatedChild = true;
                        break;
                    }
                }
            }
            if (hasFloatedChild)
            {
                ve.style.flexDirection = FlexDirection.Row;
                ve.style.flexWrap = Wrap.Wrap;
            }
        }

        private bool ParseLength(string input, out float value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(input)) return false;
            string clean = input.Trim().ToLowerInvariant().Replace("px", "");
            return float.TryParse(clean, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out value);
        }

        public static Texture2D RasterizeSvgPath(string pathData, Color color, int size = 64)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color transparent = Color.clear;

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, transparent);

            if (string.IsNullOrWhiteSpace(pathData))
            {
                tex.Apply();
                return tex;
            }

            var points = ParseSvgPathToPoints(pathData, size);
            if (points.Count >= 2)
            {
                for (int i = 0; i < points.Count - 1; i++)
                {
                    DrawLineOnTexture(tex, points[i], points[i + 1], color, size);
                }
            }

            tex.Apply();
            return tex;
        }

        private static List<Vector2> ParseSvgPathToPoints(string pathData, int size)
        {
            var list = new List<Vector2>();
            if (string.IsNullOrWhiteSpace(pathData)) return list;

            Vector2 currentPos = Vector2.zero;
            Vector2 startPos = Vector2.zero;
            string[] tokens = System.Text.RegularExpressions.Regex.Split(pathData, @"(?=[MmLlHhVvZzCcSsQqTtAa])");

            foreach (var token in tokens)
            {
                string t = token.Trim();
                if (string.IsNullOrEmpty(t)) continue;

                char cmd = t[0];
                string coordsStr = t.Substring(1).Trim();
                string[] parts = coordsStr.Split(new[] { ' ', ',', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

                if (cmd == 'M' || cmd == 'm')
                {
                    if (parts.Length >= 2 && float.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x) &&
                        float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y))
                    {
                        float px = (x / 24f) * (size - 1);
                        float py = (1f - (y / 24f)) * (size - 1);
                        currentPos = new Vector2(px, py);
                        startPos = currentPos;
                        list.Add(currentPos);
                    }
                }
                else if (cmd == 'L' || cmd == 'l')
                {
                    for (int i = 0; i + 1 < parts.Length; i += 2)
                    {
                        if (float.TryParse(parts[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x) &&
                            float.TryParse(parts[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y))
                        {
                            float px = (x / 24f) * (size - 1);
                            float py = (1f - (y / 24f)) * (size - 1);
                            currentPos = new Vector2(px, py);
                            list.Add(currentPos);
                        }
                    }
                }
                else if (cmd == 'H' || cmd == 'h')
                {
                    foreach (var p in parts)
                    {
                        if (float.TryParse(p, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x))
                        {
                            float px = (x / 24f) * (size - 1);
                            currentPos = new Vector2(px, currentPos.y);
                            list.Add(currentPos);
                        }
                    }
                }
                else if (cmd == 'V' || cmd == 'v')
                {
                    foreach (var p in parts)
                    {
                        if (float.TryParse(p, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y))
                        {
                            float py = (1f - (y / 24f)) * (size - 1);
                            currentPos = new Vector2(currentPos.x, py);
                            list.Add(currentPos);
                        }
                    }
                }
                else if (cmd == 'Z' || cmd == 'z')
                {
                    list.Add(startPos);
                }
            }

            return list;
        }

        private static void DrawLineOnTexture(Texture2D tex, Vector2 p1, Vector2 p2, Color col, int size)
        {
            int x0 = Mathf.RoundToInt(p1.x), y0 = Mathf.RoundToInt(p1.y);
            int x1 = Mathf.RoundToInt(p2.x), y1 = Mathf.RoundToInt(p2.y);

            int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy, e2;

            while (true)
            {
                for (int wx = -1; wx <= 1; wx++)
                {
                    for (int wy = -1; wy <= 1; wy++)
                    {
                        int px = x0 + wx, py = y0 + wy;
                        if (px >= 0 && px < size && py >= 0 && py < size)
                        {
                            tex.SetPixel(px, py, col);
                        }
                    }
                }

                if (x0 == x1 && y0 == y1) break;
                e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        public static Texture2D GenerateOpenSourceIconTexture(string iconName, Color color, int size = 64)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color transparent = Color.clear;

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, transparent);

            string name = (iconName ?? "").ToLowerInvariant();

            if (name.Contains("play"))
            {
                for (int y = 14; y <= 50; y++)
                {
                    float progress = (float)(y - 14) / 36f;
                    int rightX = (int)(18 + (progress <= 0.5f ? progress * 52f : (1f - progress) * 52f));
                    for (int x = 18; x <= rightX; x++)
                    {
                        if (x >= 0 && x < size && y >= 0 && y < size)
                            tex.SetPixel(x, y, color);
                    }
                }
            }
            else if (name.Contains("setting") || name.Contains("gear"))
            {
                int cx = size / 2, cy = size / 2;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x - cx, dy = y - cy;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float angle = Mathf.Atan2(dy, dx);
                        float teeth = Mathf.Sin(angle * 8f);
                        float outerR = 20f + teeth * 4f;
                        if (dist >= 9f && dist <= outerR)
                        {
                            tex.SetPixel(x, y, color);
                        }
                    }
                }
            }
            else if (name.Contains("quit") || name.Contains("exit") || name.Contains("logout"))
            {
                int cx = size / 2, cy = size / 2;
                for (int y = 14; y <= 50; y++)
                {
                    for (int x = 14; x <= 50; x++)
                    {
                        if ((x >= 14 && x <= 18) || (y >= 14 && y <= 18) || (y >= 46 && y <= 50))
                        {
                            if (x <= 36) tex.SetPixel(x, y, color);
                        }
                        float dy = y - cy;
                        if (y >= 28 && y <= 36 && x >= 24 && x <= 44) tex.SetPixel(x, y, color);
                        if (x >= 38 && Mathf.Abs(dy) <= (50 - x)) tex.SetPixel(x, y, color);
                    }
                }
            }
            else if (name.Contains("twitter") || name.Contains("x"))
            {
                for (int i = 16; i <= 48; i++)
                {
                    int x1 = i, y1 = i;
                    int x2 = i, y2 = 64 - i;
                    for (int w = -2; w <= 2; w++)
                    {
                        if (x1 + w >= 0 && x1 + w < size && y1 >= 0 && y1 < size) tex.SetPixel(x1 + w, y1, color);
                        if (x2 + w >= 0 && x2 + w < size && y2 >= 0 && y2 < size) tex.SetPixel(x2 + w, y2, color);
                    }
                }
            }
            else if (name.Contains("insta") || name.Contains("camera"))
            {
                int cx = size / 2, cy = size / 2;
                for (int y = 12; y <= 52; y++)
                {
                    for (int x = 12; x <= 52; x++)
                    {
                        float dx = x - cx, dy = y - cy;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        if ((x >= 12 && x <= 16) || (x >= 48 && x <= 52) || (y >= 12 && y <= 16) || (y >= 48 && y <= 52))
                            tex.SetPixel(x, y, color);
                        if (dist >= 7f && dist <= 11f)
                            tex.SetPixel(x, y, color);
                        if (x >= 42 && x <= 46 && y >= 42 && y <= 46)
                            tex.SetPixel(x, y, color);
                    }
                }
            }
            else if (name.Contains("discord") || name.Contains("chat"))
            {
                int cx = size / 2, cy = size / 2;
                for (int y = 16; y <= 48; y++)
                {
                    for (int x = 12; x <= 52; x++)
                    {
                        float dx = x - cx, dy = y - cy;
                        float dist = Mathf.Sqrt(dx * dx * 0.7f + dy * dy * 1.2f);
                        if (dist <= 18f)
                        {
                            float eye1 = Mathf.Sqrt((x - 24) * (x - 24) + (y - 32) * (y - 32));
                            float eye2 = Mathf.Sqrt((x - 40) * (x - 40) + (y - 32) * (y - 32));
                            if (eye1 > 4f && eye2 > 4f)
                                tex.SetPixel(x, y, color);
                        }
                    }
                }
            }
            else
            {
                int cx = size / 2, cy = size / 2;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        if (Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) <= 14f)
                        {
                            tex.SetPixel(x, y, color);
                        }
                    }
                }
            }

            tex.Apply();
            return tex;
        }

        private static readonly Dictionary<string, Texture2D> _webTextureCache = new Dictionary<string, Texture2D>();

        public static async void DownloadExternalTexture(string url, Action<Texture2D?> callback)
        {
            if (string.IsNullOrEmpty(url) || callback == null) return;

            if (_webTextureCache.TryGetValue(url, out var cachedTex) && cachedTex != null)
            {
                callback(cachedTex);
                return;
            }

            try
            {
                using (var www = UnityEngine.Networking.UnityWebRequest.Get(url))
                {
                    www.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
                    www.SetRequestHeader("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");

                    var op = www.SendWebRequest();
                    while (!op.isDone)
                    {
                        await System.Threading.Tasks.Task.Yield();
                    }

                    if (www.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                    {
                        byte[] rawBytes = www.downloadHandler.data;
                        if (rawBytes != null && rawBytes.Length > 0)
                        {
                            var tex = new Texture2D(2, 2);
                            if (tex.LoadImage(rawBytes))
                            {
                                _webTextureCache[url] = tex;
                                callback(tex);
                                return;
                            }
                        }
                    }
                    UnityEngine.Debug.LogWarning($"[WebUI Image Download Failed] {www.error} for URL: {url}");
                    callback(null);
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[WebUI Image Download Error] {ex.Message} for URL: {url}");
                callback(null);
            }
        }

        private VisualElement RenderTableElement(Element tableElem, IWebUIStyleEngine? styleEngine, IWebUIAssetLoader? assetLoader)
        {
            var tableBox = new VisualElement();
            tableBox.style.flexDirection = FlexDirection.Column;
            tableBox.style.backgroundColor = new Color(0.12f, 0.16f, 0.23f);
            tableBox.style.borderTopWidth = 1;
            tableBox.style.borderBottomWidth = 1;
            tableBox.style.borderLeftWidth = 1;
            tableBox.style.borderRightWidth = 1;
            tableBox.style.borderTopColor = new Color(0.28f, 0.33f, 0.41f);
            tableBox.style.borderBottomColor = new Color(0.28f, 0.33f, 0.41f);
            tableBox.style.borderLeftColor = new Color(0.28f, 0.33f, 0.41f);
            tableBox.style.borderRightColor = new Color(0.28f, 0.33f, 0.41f);
            tableBox.style.borderTopLeftRadius = 8;
            tableBox.style.borderTopRightRadius = 8;
            tableBox.style.borderBottomLeftRadius = 8;
            tableBox.style.borderBottomRightRadius = 8;
            tableBox.style.marginTop = 10;
            tableBox.style.marginBottom = 10;

            var colWidths = new List<float>();

            foreach (var child in tableElem.ChildNodes)
            {
                if (child is Element colGroupElem && colGroupElem.TagName.Equals("colgroup", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var colChild in colGroupElem.ChildNodes)
                    {
                        if (colChild is Element colElem && colElem.TagName.Equals("col", StringComparison.OrdinalIgnoreCase))
                        {
                            if (colElem.HasAttribute("width") && float.TryParse(colElem.GetAttribute("width").Replace("px", "").Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float cWidth))
                            {
                                colWidths.Add(cWidth);
                            }
                        }
                    }
                }
            }

            var rowElements = new List<Element>();
            CollectTableRows(tableElem, rowElements);

            int rowIndex = 0;
            foreach (var rowElem in rowElements)
            {
                var rowBox = new VisualElement();
                rowBox.style.flexDirection = FlexDirection.Row;
                rowBox.style.backgroundColor = rowIndex % 2 == 0 ? new Color(0.12f, 0.16f, 0.23f) : new Color(0.06f, 0.09f, 0.16f);

                int colIndex = 0;
                foreach (var cellNode in rowElem.ChildNodes)
                {
                    if (cellNode is Element cellElem && (cellElem.TagName.Equals("td", StringComparison.OrdinalIgnoreCase) || cellElem.TagName.Equals("th", StringComparison.OrdinalIgnoreCase)))
                    {
                        bool isHeader = cellElem.TagName.Equals("th", StringComparison.OrdinalIgnoreCase);

                        int colspan = 1;
                        if (cellElem.HasAttribute("colspan") && int.TryParse(cellElem.GetAttribute("colspan"), out int cSpan))
                        {
                            colspan = Mathf.Max(1, cSpan);
                        }

                        var cellVe = new VisualElement();
                        cellVe.style.paddingLeft = 10;
                        cellVe.style.paddingRight = 10;
                        cellVe.style.paddingTop = 8;
                        cellVe.style.paddingBottom = 8;
                        cellVe.style.flexGrow = colspan;

                        if (colIndex < colWidths.Count)
                        {
                            cellVe.style.width = colWidths[colIndex] * colspan;
                        }

                        if (isHeader)
                        {
                            cellVe.style.backgroundColor = new Color(0.2f, 0.25f, 0.33f);
                            cellVe.style.borderBottomWidth = 2;
                            cellVe.style.borderBottomColor = new Color(0.28f, 0.33f, 0.41f);
                            var headerLabel = new Label(GetFormattedTextContent(cellElem));
                            headerLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
                            headerLabel.style.color = new Color(0.22f, 0.74f, 0.97f);
                            cellVe.Add(headerLabel);
                        }
                        else
                        {
                            cellVe.style.borderBottomWidth = 1;
                            cellVe.style.borderBottomColor = new Color(0.2f, 0.25f, 0.33f);
                            var cellLabel = new Label(GetFormattedTextContent(cellElem));
                            cellVe.Add(cellLabel);
                        }

                        rowBox.Add(cellVe);
                        colIndex += colspan;
                    }
                }

                tableBox.Add(rowBox);
                rowIndex++;
            }

            return tableBox;
        }

        private static void CollectTableRows(Element parent, List<Element> rows)
        {
            foreach (var child in parent.ChildNodes)
            {
                if (child is Element elem)
                {
                    string tag = elem.TagName.ToLowerInvariant();
                    if (tag == "tr")
                    {
                        rows.Add(elem);
                    }
                    else if (tag == "thead" || tag == "tbody" || tag == "tfoot")
                    {
                        CollectTableRows(elem, rows);
                    }
                }
            }
        }

        private VisualElement RenderListElement(Element listElem, bool isOrdered)
        {
            var listBox = new VisualElement();
            listBox.style.flexDirection = FlexDirection.Column;
            listBox.style.paddingLeft = 12;
            listBox.style.marginTop = 6;
            listBox.style.marginBottom = 6;

            int itemNumber = 1;
            foreach (var child in listElem.ChildNodes)
            {
                if (child is Element liElem && liElem.TagName.Equals("li", StringComparison.OrdinalIgnoreCase))
                {
                    var itemRow = new VisualElement();
                    itemRow.style.flexDirection = FlexDirection.Row;
                    itemRow.style.marginBottom = 4;

                    string marker = isOrdered ? $"{itemNumber++}." : "•";
                    var prefixLabel = new Label(marker);
                    prefixLabel.style.color = new Color(0.22f, 0.74f, 0.97f);
                    prefixLabel.style.marginRight = 8;
                    prefixLabel.style.unityFontStyleAndWeight = FontStyle.Bold;

                    var contentLabel = new Label(GetFormattedTextContent(liElem));
                    itemRow.Add(prefixLabel);
                    itemRow.Add(contentLabel);

                    listBox.Add(itemRow);
                }
            }

            return listBox;
        }

        private VisualElement RenderDescriptionList(Element dlElem)
        {
            var dlBox = new VisualElement();
            dlBox.style.flexDirection = FlexDirection.Column;
            dlBox.style.marginTop = 6;
            dlBox.style.marginBottom = 6;

            foreach (var child in dlElem.ChildNodes)
            {
                if (child is Element itemElem)
                {
                    string tag = itemElem.TagName.ToLowerInvariant();
                    if (tag == "dt")
                    {
                        var dtLabel = new Label(GetFormattedTextContent(itemElem));
                        dtLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
                        dtLabel.style.color = new Color(0.22f, 0.74f, 0.97f);
                        dtLabel.style.marginTop = 6;
                        dtLabel.style.marginBottom = 2;
                        dlBox.Add(dtLabel);
                    }
                    else if (tag == "dd")
                    {
                        var ddBox = new VisualElement();
                        ddBox.style.paddingLeft = 16;
                        ddBox.style.marginBottom = 6;
                        var ddLabel = new Label(GetFormattedTextContent(itemElem));
                        ddBox.Add(ddLabel);
                        dlBox.Add(ddBox);
                    }
                }
            }

            return dlBox;
        }

        private void HandleLinkClick(string href, string? target)
        {
            if (string.IsNullOrWhiteSpace(href)) return;

            if (href.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
            {
                UnityEngine.Application.OpenURL(href);
            }
            else if (href.StartsWith("#"))
            {
                string bookmarkId = href.Substring(1);
                if (_nodeToVeMap != null)
                {
                    foreach (var kvp in _nodeToVeMap)
                    {
                        if (kvp.Key is Element targetElem && targetElem.Id.Equals(bookmarkId, StringComparison.OrdinalIgnoreCase))
                        {
                            if (_currentScrollView != null && kvp.Value != null)
                            {
                                try
                                {
                                    _currentScrollView.ScrollTo(kvp.Value);
                                }
                                catch { }

                                float targetY = kvp.Value.layout.y;
                                if (float.IsNaN(targetY) || targetY <= 0)
                                {
                                    targetY = kvp.Value.worldBound.y - _currentScrollView.worldBound.y + _currentScrollView.scrollOffset.y;
                                }
                                if (!float.IsNaN(targetY) && targetY >= 0)
                                {
                                    _currentScrollView.scrollOffset = new Vector2(_currentScrollView.scrollOffset.x, targetY);
                                }
                            }
                            kvp.Value.Focus();
                            break;
                        }
                    }
                }
            }
            else if (href.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || href.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                UnityEngine.Application.OpenURL(href);
            }
        }

        public void Dispose()
        {
            _nodeToVeMap.Clear();
            _veToNodeMap.Clear();
        }
    }
}
