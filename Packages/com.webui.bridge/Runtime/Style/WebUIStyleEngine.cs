using System;
using System.Collections.Generic;
using WebUIBridge.Runtime.DOM;

namespace WebUIBridge.Runtime.Style
{
    public class WebUIStyleEngine : IWebUIStyleEngine
    {
        private readonly List<CSSRule> _rules = new List<CSSRule>();
        private readonly Dictionary<string, KeyframeAnimation> _keyframes = new Dictionary<string, KeyframeAnimation>(StringComparer.OrdinalIgnoreCase);

        public bool IsDirty { get; private set; }
        public IReadOnlyList<CSSRule> Rules => _rules;
        public IReadOnlyDictionary<string, KeyframeAnimation> Keyframes => _keyframes;

        public void MarkDirty()
        {
            IsDirty = true;
        }

        public void ParseStyleSheet(string cssSource)
        {
            if (string.IsNullOrWhiteSpace(cssSource)) return;
            var parsed = CSSParser.ParseFullStylesheet(cssSource);
            int baseOrder = _rules.Count;
            foreach (var rule in parsed.Rules)
            {
                rule.SourceOrder = baseOrder + rule.SourceOrder;
                _rules.Add(rule);
            }
            foreach (var kvp in parsed.Keyframes)
            {
                _keyframes[kvp.Key] = kvp.Value;
            }

            if (cssSource.Contains("@import"))
            {
                string[] lines = cssSource.Split(new[] { ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var line in lines)
                {
                    string trimmed = line.Trim();
                    if (trimmed.StartsWith("@import", StringComparison.OrdinalIgnoreCase))
                    {
                        int openUrl = trimmed.IndexOf("url(", StringComparison.OrdinalIgnoreCase);
                        string url = "";
                        if (openUrl >= 0)
                        {
                            int closeUrl = trimmed.IndexOf(')', openUrl);
                            if (closeUrl > openUrl)
                            {
                                url = trimmed.Substring(openUrl + 4, closeUrl - openUrl - 4).Trim('\'', '"', ' ');
                            }
                        }
                        else
                        {
                            int spaceIdx = trimmed.IndexOf(' ');
                            if (spaceIdx > 0)
                            {
                                url = trimmed.Substring(spaceIdx).Trim('\'', '"', ' ');
                            }
                        }

                        if (!string.IsNullOrEmpty(url) && (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
                        {
                            WebUIBridge.Runtime.Fonts.WebUIFontEngine.LoadGoogleFontCss(url, loadedFonts =>
                            {
                                IsDirty = true;
                            });
                        }
                    }
                }
            }

            IsDirty = true;
        }

        public void ApplyStyles(Document doc, List<CSSRule> rules)
        {
            if (doc == null || rules == null) return;
            _rules.Clear();
            _rules.AddRange(rules);
            IsDirty = true;
        }

        public object ResolveComputedStyle(object domElement)
        {
            if (!(domElement is Element element)) return new CSSStyleDeclaration();

            var computed = new CSSStyleDeclaration();

            // Inherit inheritable CSS properties from parent element
            if (element.ParentElement != null)
            {
                var parentStyle = ResolveComputedStyle(element.ParentElement) as CSSStyleDeclaration;
                if (parentStyle != null)
                {
                    string[] inheritableProperties = new[] { "color", "font-family", "font-size", "font-weight", "text-align", "line-height", "list-style-type", "visibility", "border-collapse", "border-spacing", "caption-side", "empty-cells" };
                    foreach (var prop in inheritableProperties)
                    {
                        string parentVal = parentStyle.GetPropertyValue(prop);
                        if (!string.IsNullOrEmpty(parentVal))
                        {
                            computed.SetProperty(prop, parentVal);
                        }
                    }
                }
            }

            // Default body text color to black if not specified
            if (element.TagName.Equals("body", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(computed.GetPropertyValue("color")))
            {
                computed.SetProperty("color", "black");
            }

            // User-agent default heading & formatting styles before author rules
            string elemTag = element.TagName.ToLowerInvariant();
            switch (elemTag)
            {
                case "h1":
                    computed.SetProperty("font-size", "24px");
                    computed.SetProperty("font-weight", "bold");
                    break;
                case "h2":
                    computed.SetProperty("font-size", "20px");
                    computed.SetProperty("font-weight", "bold");
                    break;
                case "h3":
                    computed.SetProperty("font-size", "18px");
                    computed.SetProperty("font-weight", "bold");
                    break;
                case "h4":
                    computed.SetProperty("font-size", "16px");
                    computed.SetProperty("font-weight", "bold");
                    break;
                case "h5":
                    computed.SetProperty("font-size", "14px");
                    computed.SetProperty("font-weight", "bold");
                    break;
                case "h6":
                    computed.SetProperty("font-size", "12px");
                    computed.SetProperty("font-weight", "bold");
                    break;
                case "b":
                case "strong":
                    computed.SetProperty("font-weight", "bold");
                    break;
                case "th":
                    computed.SetProperty("font-weight", "bold");
                    computed.SetProperty("text-align", "center");
                    break;
            }

            var matchingRules = new List<CSSRule>();

            foreach (var rule in _rules)
            {
                if (rule.Matches(element))
                {
                    matchingRules.Add(rule);
                }
            }

            // Stable sort: Specificity first (ascending), then SourceOrder (ascending)
            matchingRules.Sort((a, b) =>
            {
                int specComp = a.Specificity.CompareTo(b.Specificity);
                if (specComp != 0) return specComp;
                return a.SourceOrder.CompareTo(b.SourceOrder);
            });

            foreach (var rule in matchingRules)
            {
                computed.Merge(rule.Style);
            }

            // Apply element inline style with highest specificity
            foreach (var inline in element.InlineStyles)
            {
                computed.SetProperty(inline.Key, inline.Value);
            }

            IsDirty = false;
            return computed;
        }

        public void Dispose()
        {
            _rules.Clear();
            _keyframes.Clear();
            IsDirty = false;
        }
    }
}
