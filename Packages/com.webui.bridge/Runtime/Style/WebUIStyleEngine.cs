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
            _rules.AddRange(parsed.Rules);
            foreach (var kvp in parsed.Keyframes)
            {
                _keyframes[kvp.Key] = kvp.Value;
            }

            if (cssSource.Contains("@import"))
            {
                var matches = System.Text.RegularExpressions.Regex.Matches(cssSource, @"@import\s+(?:url\(['""]?([^'""]+)['""]?\)|['""]([^'""]+)['""]\);?");
                foreach (System.Text.RegularExpressions.Match match in matches)
                {
                    string importUrl = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
                    if (!string.IsNullOrEmpty(importUrl) && (importUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || importUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
                    {
                        WebUIBridge.Runtime.Fonts.WebUIFontEngine.LoadGoogleFontCss(importUrl, loadedFonts =>
                        {
                            IsDirty = true;
                        });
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
            var matchingRules = new List<CSSRule>();

            foreach (var rule in _rules)
            {
                if (rule.Matches(element))
                {
                    matchingRules.Add(rule);
                }
            }

            // Sort rules by specificity
            matchingRules.Sort((a, b) => a.Specificity.CompareTo(b.Specificity));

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
