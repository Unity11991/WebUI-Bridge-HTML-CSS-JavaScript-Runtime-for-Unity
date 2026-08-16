using System;
using System.Collections.Generic;
using System.Text;
using WebUIBridge.Runtime.Style;

namespace WebUIBridge.Runtime.DOM
{
    public class Element : Node
    {
        private readonly Dictionary<string, string> _attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public string TagName { get; }
        public string Id { get; set; } = string.Empty;
        public ClassList ClassList { get; }

        public CSSStyleDeclaration InlineStyles { get; } = new CSSStyleDeclaration();
        public CSSStyleDeclaration ComputedStyle { get; set; } = new CSSStyleDeclaration();

        public bool IsHovered { get; set; }
        public bool IsActive { get; set; }
        public bool IsFocused { get; set; }
        public bool IsVisited { get; set; }
        public string Href => GetAttribute("href");
        public string? Cursor { get; set; }
        public bool StyleDirty { get; internal set; } = true;
        public bool LayoutDirty { get; internal set; } = true;
        public bool RenderDirty { get; internal set; } = true;

        public object? BoundVisualElement { get; internal set; }
        public WebUIBridge.Runtime.Canvas.Canvas2DContext? CanvasContext { get; set; }
        public UnityEngine.Texture2D? ImageTexture { get; set; }

        public Element? ParentElement => ParentNode as Element;

        public Element? PreviousElementSibling
        {
            get
            {
                if (ParentElement == null) return null;
                Element? prev = null;
                foreach (var child in ParentElement.ChildNodes)
                {
                    if (child == this) return prev;
                    if (child is Element eChild) prev = eChild;
                }
                return null;
            }
        }

        public Element? NextElementSibling
        {
            get
            {
                if (ParentElement == null) return null;
                bool foundSelf = false;
                foreach (var child in ParentElement.ChildNodes)
                {
                    if (foundSelf && child is Element eChild) return eChild;
                    if (child == this) foundSelf = true;
                }
                return null;
            }
        }

        public float OffsetWidth
        {
            get
            {
                if (BoundVisualElement is UnityEngine.UIElements.VisualElement ve)
                {
                    if (ve.layout.width > 0) return ve.layout.width;
                    float w = ve.style.width.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.width.value.value : 0f;
                    float pl = ve.style.paddingLeft.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.paddingLeft.value.value : 0f;
                    float pr = ve.style.paddingRight.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.paddingRight.value.value : 0f;
                    float bl = ve.style.borderLeftWidth.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.borderLeftWidth.value : 0f;
                    float br = ve.style.borderRightWidth.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.borderRightWidth.value : 0f;
                    return w + pl + pr + bl + br;
                }
                return 0f;
            }
        }

        public float OffsetHeight
        {
            get
            {
                if (BoundVisualElement is UnityEngine.UIElements.VisualElement ve)
                {
                    if (ve.layout.height > 0) return ve.layout.height;
                    float h = ve.style.height.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.height.value.value : 0f;
                    float pt = ve.style.paddingTop.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.paddingTop.value.value : 0f;
                    float pb = ve.style.paddingBottom.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.paddingBottom.value.value : 0f;
                    float bt = ve.style.borderTopWidth.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.borderTopWidth.value : 0f;
                    float bb = ve.style.borderBottomWidth.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.borderBottomWidth.value : 0f;
                    return h + pt + pb + bt + bb;
                }
                return 0f;
            }
        }

        public float ClientWidth
        {
            get
            {
                if (BoundVisualElement is UnityEngine.UIElements.VisualElement ve)
                {
                    float w = ve.layout.width > 0 ? ve.layout.width : (ve.style.width.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.width.value.value : 0f);
                    float bl = ve.style.borderLeftWidth.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.borderLeftWidth.value : 0f;
                    float br = ve.style.borderRightWidth.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.borderRightWidth.value : 0f;
                    return Math.Max(0f, w - (bl + br));
                }
                return 0f;
            }
        }

        public float ClientHeight
        {
            get
            {
                if (BoundVisualElement is UnityEngine.UIElements.VisualElement ve)
                {
                    float h = ve.layout.height > 0 ? ve.layout.height : (ve.style.height.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.height.value.value : 0f);
                    float bt = ve.style.borderTopWidth.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.borderTopWidth.value : 0f;
                    float bb = ve.style.borderBottomWidth.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.borderBottomWidth.value : 0f;
                    return Math.Max(0f, h - (bt + bb));
                }
                return 0f;
            }
        }

        public float ClientTop
        {
            get
            {
                if (BoundVisualElement is UnityEngine.UIElements.VisualElement ve)
                    return ve.style.borderTopWidth.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.borderTopWidth.value : 0f;
                return 0f;
            }
        }

        public float ClientLeft
        {
            get
            {
                if (BoundVisualElement is UnityEngine.UIElements.VisualElement ve)
                    return ve.style.borderLeftWidth.keyword == UnityEngine.UIElements.StyleKeyword.Undefined ? ve.style.borderLeftWidth.value : 0f;
                return 0f;
            }
        }

        public UnityEngine.Rect GetBoundingClientRect()
        {
            if (BoundVisualElement is UnityEngine.UIElements.VisualElement ve)
            {
                return ve.worldBound;
            }
            return new UnityEngine.Rect(0, 0, OffsetWidth, OffsetHeight);
        }

        public void UpdateBoundVisualElementText(string newText)
        {
            string txt = newText ?? "";
            if (BoundVisualElement is UnityEngine.UIElements.Label label) label.text = txt;
            else if (BoundVisualElement is UnityEngine.UIElements.Button btn) btn.text = txt;
            else if (BoundVisualElement is UnityEngine.UIElements.TextField textField) textField.value = txt;
            else if (BoundVisualElement is UnityEngine.UIElements.DropdownField dropdown) dropdown.value = txt;
            else if (BoundVisualElement is UnityEngine.UIElements.Slider slider && float.TryParse(txt, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float sVal)) slider.value = sVal;
            else if (BoundVisualElement is UnityEngine.UIElements.TextElement te) te.text = txt;
            else if (BoundVisualElement is UnityEngine.UIElements.VisualElement ve)
            {
                bool found = false;
                foreach (var child in ve.Children())
                {
                    if (child is UnityEngine.UIElements.Label childLabel)
                    {
                        childLabel.text = txt;
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    var newLbl = new UnityEngine.UIElements.Label(txt);
                    ve.Add(newLbl);
                }
            }
        }

        public void UpdateBoundVisualElementClassList()
        {
            if (BoundVisualElement is UnityEngine.UIElements.VisualElement ve)
            {
                ve.ClearClassList();
                foreach (var cls in ClassList)
                {
                    ve.AddToClassList(cls);
                }
            }
        }

        internal void SetAttributeInternal(string name, string value)
        {
            if (string.IsNullOrEmpty(name)) return;
            _attributes[name.Trim()] = value ?? string.Empty;
        }

        public Element(string tagName)
        {
            NodeType = NodeType.Element;
            TagName = tagName?.ToUpperInvariant() ?? "DIV";
            NodeName = TagName;
            ClassList = new ClassList(this);
        }

        public void MarkStyleDirty()
        {
            StyleDirty = true;
            RenderDirty = true;
        }

        public void MarkLayoutDirty()
        {
            LayoutDirty = true;
            StyleDirty = true;
            RenderDirty = true;
        }

        public string GetAttribute(string name)
        {
            if (string.IsNullOrEmpty(name)) return string.Empty;
            if (_attributes.TryGetValue(name, out var val)) return val;
            if (_attributes.TryGetValue(name.ToLowerInvariant(), out val)) return val;
            return string.Empty;
        }

        public void SetAttribute(string name, string value)
        {
            if (string.IsNullOrEmpty(name)) return;
            string key = name.Trim();
            string val = value ?? string.Empty;
            _attributes[key] = val;

            if (key.Equals("id", StringComparison.OrdinalIgnoreCase))
            {
                Id = val;
            }
            else if (key.Equals("class", StringComparison.OrdinalIgnoreCase))
            {
                ClassList.SetFromClassName(val);
            }
            else if (key.Equals("style", StringComparison.OrdinalIgnoreCase))
            {
                InlineStyles.CssText = val;
                MarkStyleDirty();
            }

            MarkLayoutDirty();
        }

        public bool HasAttribute(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return _attributes.ContainsKey(name) || _attributes.ContainsKey(name.ToLowerInvariant());
        }

        public void RemoveAttribute(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            _attributes.Remove(name);
            _attributes.Remove(name.ToLowerInvariant());

            if (name.Equals("id", StringComparison.OrdinalIgnoreCase)) Id = string.Empty;
            else if (name.Equals("class", StringComparison.OrdinalIgnoreCase)) ClassList.Clear();
            else if (name.Equals("style", StringComparison.OrdinalIgnoreCase)) InlineStyles.Clear();

            MarkLayoutDirty();
        }

        public IReadOnlyDictionary<string, string> Attributes => _attributes;

        public void SetStyle(string name, string value)
        {
            InlineStyles.SetProperty(name, value);
            MarkStyleDirty();
        }

        public Element? GetElementById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return FindElementById(this, id.Trim());
        }

        private static Element? FindElementById(Node node, string targetId)
        {
            foreach (var child in node.ChildNodes)
            {
                if (child is Element elem)
                {
                    if (string.Equals(elem.Id, targetId, StringComparison.OrdinalIgnoreCase)) return elem;
                    var found = FindElementById(elem, targetId);
                    if (found != null) return found;
                }
            }
            return null;
        }

        public List<Element> GetElementsByTagName(string tagName)
        {
            var list = new List<Element>();
            if (string.IsNullOrEmpty(tagName)) return list;
            CollectElementsByTagName(this, tagName.Trim(), list);
            return list;
        }

        private static void CollectElementsByTagName(Node parentNode, string tagName, List<Element> result)
        {
            string targetTag = tagName.ToUpperInvariant();
            bool matchAll = targetTag == "*";

            foreach (var child in parentNode.ChildNodes)
            {
                if (child is Element elem)
                {
                    if (matchAll || string.Equals(elem.TagName, targetTag, StringComparison.OrdinalIgnoreCase))
                    {
                        result.Add(elem);
                    }
                    CollectElementsByTagName(elem, tagName, result);
                }
            }
        }

        public List<Element> GetElementsByClassName(string className)
        {
            var list = new List<Element>();
            if (string.IsNullOrEmpty(className)) return list;
            CollectElementsByClassName(this, className.Trim(), list);
            return list;
        }

        private static void CollectElementsByClassName(Node parentNode, string className, List<Element> result)
        {
            foreach (var child in parentNode.ChildNodes)
            {
                if (child is Element elem)
                {
                    if (elem.ClassList.Contains(className))
                    {
                        result.Add(elem);
                    }
                    CollectElementsByClassName(elem, className, result);
                }
            }
        }

        public Element? QuerySelector(string selector)
        {
            return SelectorEngine.QuerySelector(this, selector);
        }

        public List<Element> QuerySelectorAll(string selector)
        {
            return SelectorEngine.QuerySelectorAll(this, selector);
        }

        public string InnerHTML
        {
            get
            {
                var sb = new StringBuilder();
                foreach (var child in ChildNodes)
                {
                    SerializeNode(child, sb);
                }
                return sb.ToString();
            }
            set
            {
                ChildNodes.Clear();
                if (!string.IsNullOrEmpty(value))
                {
                    var textNode = new TextNode(value) { OwnerDocument = this.OwnerDocument };
                    AppendChild(textNode);
                }
                UpdateBoundVisualElementText(value);
            }
        }

        private void SerializeNode(Node node, StringBuilder sb)
        {
            if (node is TextNode t)
            {
                sb.Append(t.Data);
            }
            else if (node is Element elem)
            {
                sb.Append("<").Append(elem.TagName.ToLower());
                foreach (var kvp in elem.Attributes)
                {
                    sb.Append(" ").Append(kvp.Key).Append("=\"").Append(kvp.Value).Append("\"");
                }
                sb.Append(">");
                sb.Append(elem.InnerHTML);
                sb.Append("</").Append(elem.TagName.ToLower()).Append(">");
            }
        }
    }
}
