using System;
using System.Collections.Generic;
using System.Text;

namespace WebUIBridge.Runtime.DOM
{
    public class Element : Node
    {
        public string TagName { get; }
        public Element? ParentElement => ParentNode as Element;
        public Dictionary<string, string> Attributes { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> InlineStyles { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public ClassList ClassList { get; }

        // Pseudo-Class State Flags
        public bool IsHovered { get; internal set; }
        public bool IsActive { get; internal set; }
        public bool IsFocused { get; internal set; }
        public bool IsDisabled { get; internal set; }

        // Incremental Dirty Tracking Flags
        public bool DomDirty { get; internal set; } = true;
        public bool StyleDirty { get; internal set; } = true;
        public bool LayoutDirty { get; internal set; } = true;
        public bool RenderDirty { get; internal set; } = true;

        public object? BoundVisualElement { get; internal set; }

        public void UpdateBoundVisualElementText(string newText)
        {
            if (BoundVisualElement is UnityEngine.UIElements.Label label) label.text = newText;
            else if (BoundVisualElement is UnityEngine.UIElements.Button btn) btn.text = newText;
            else if (BoundVisualElement is UnityEngine.UIElements.TextField textField) textField.value = newText;
            else if (BoundVisualElement is UnityEngine.UIElements.DropdownField dropdown) dropdown.value = newText;
            else if (BoundVisualElement is UnityEngine.UIElements.Slider slider && float.TryParse(newText, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float sVal)) slider.value = sVal;
            else if (BoundVisualElement is UnityEngine.UIElements.TextElement te) te.text = newText;
            else if (BoundVisualElement is UnityEngine.UIElements.VisualElement ve)
            {
                foreach (var child in ve.Children())
                {
                    if (child is UnityEngine.UIElements.Label childLabel) childLabel.text = newText;
                }
            }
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
            LayoutDirty = true;
            RenderDirty = true;
        }

        public void ClearDirtyFlags()
        {
            DomDirty = false;
            StyleDirty = false;
            LayoutDirty = false;
            RenderDirty = false;
        }

        public string Id
        {
            get => GetAttribute("id") ?? string.Empty;
            set => SetAttribute("id", value ?? string.Empty);
        }

        public string ClassName
        {
            get => GetAttribute("class") ?? string.Empty;
            set
            {
                SetAttribute("class", value ?? string.Empty);
                ClassList.SetFromClassName(value ?? string.Empty);
            }
        }

        public string? GetAttribute(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            return Attributes.TryGetValue(name, out string? val) ? val : null;
        }

        public void SetAttribute(string name, string value)
        {
            if (string.IsNullOrEmpty(name)) return;
            string key = name.ToLowerInvariant();
            string val = value ?? string.Empty;
            Attributes[key] = val;

            if (key == "class")
            {
                ClassList.SetFromClassName(val);
                UpdateBoundVisualElementClassList();
            }
            else if (key == "style")
            {
                ParseInlineStyle(val);
            }
            else if (key == "disabled" && BoundVisualElement is UnityEngine.UIElements.VisualElement ve)
            {
                bool isDisabled = !val.Equals("false", StringComparison.OrdinalIgnoreCase);
                ve.SetEnabled(!isDisabled);
                ve.style.opacity = isDisabled ? 0.5f : 1.0f;
            }
        }

        public void UpdateBoundVisualElementClassList()
        {
            if (BoundVisualElement is UnityEngine.UIElements.VisualElement ve)
            {
                ve.ClearClassList();
                string classStr = ClassList.ToString();
                if (!string.IsNullOrWhiteSpace(classStr))
                {
                    foreach (var cls in classStr.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        ve.AddToClassList(cls);
                    }
                }
                if (ClassList.Contains("closed"))
                {
                    ve.style.display = UnityEngine.UIElements.DisplayStyle.None;
                }
                else
                {
                    ve.style.display = UnityEngine.UIElements.DisplayStyle.Flex;
                }
            }
        }

        internal void SetAttributeInternal(string name, string value)
        {
            if (string.IsNullOrEmpty(name)) return;
            Attributes[name.ToLowerInvariant()] = value ?? string.Empty;
        }

        public bool HasAttribute(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return Attributes.ContainsKey(name);
        }

        public void RemoveAttribute(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            string key = name.ToLowerInvariant();
            Attributes.Remove(key);
            if (key == "class")
            {
                ClassList.SetFromClassName(string.Empty);
            }
            else if (key == "disabled" && BoundVisualElement is UnityEngine.UIElements.VisualElement ve)
            {
                ve.SetEnabled(true);
                ve.style.opacity = 1.0f;
            }
        }

        private void ParseInlineStyle(string styleAttr)
        {
            InlineStyles.Clear();
            if (string.IsNullOrWhiteSpace(styleAttr)) return;

            string[] declarations = styleAttr.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var decl in declarations)
            {
                int colonIndex = decl.IndexOf(':');
                if (colonIndex > 0)
                {
                    string prop = decl.Substring(0, colonIndex).Trim().ToLowerInvariant();
                    string val = decl.Substring(colonIndex + 1).Trim();
                    InlineStyles[prop] = val;
                }
            }
        }

        public void SetStyle(string name, string value)
        {
            if (string.IsNullOrEmpty(name)) return;
            string key = name.ToLowerInvariant();
            string val = value ?? string.Empty;
            InlineStyles[key] = val;
            MarkStyleDirty();

            if (BoundVisualElement is UnityEngine.UIElements.VisualElement ve)
            {
                if (key == "display")
                {
                    if (val == "none") ve.style.display = UnityEngine.UIElements.DisplayStyle.None;
                    else ve.style.display = UnityEngine.UIElements.DisplayStyle.Flex;
                }
                else if (key == "background-color" && WebUIBridge.Runtime.Layout.WebUILayoutEngine.ParseColor(val, out UnityEngine.Color bg))
                {
                    ve.style.backgroundColor = bg;
                }
                else if (key == "opacity" && float.TryParse(val, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float op))
                {
                    ve.style.opacity = op;
                }
                else if (key == "color" && WebUIBridge.Runtime.Layout.WebUILayoutEngine.ParseColor(val, out UnityEngine.Color fg))
                {
                    ve.style.color = fg;
                }
            }
        }

        public List<Element> GetElementsByClassName(string className)
        {
            var list = new List<Element>();
            if (string.IsNullOrWhiteSpace(className)) return list;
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
