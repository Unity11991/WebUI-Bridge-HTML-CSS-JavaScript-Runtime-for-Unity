using System;
using System.Text.RegularExpressions;
using WebUIBridge.Runtime.DOM;

namespace WebUIBridge.Runtime.Style
{
    public class CSSRule
    {
        public string SelectorText { get; }
        public CSSSpecificity Specificity { get; }
        public CSSStyleDeclaration Style { get; } = new CSSStyleDeclaration();
        public string? MediaQueryCondition { get; set; }
        public int SourceOrder { get; set; }

        public CSSRule(string selectorText)
        {
            SelectorText = selectorText?.Trim() ?? string.Empty;
            Specificity = CalculateSpecificity(SelectorText);
        }

        public bool Matches(Element element)
        {
            if (element == null || string.IsNullOrWhiteSpace(SelectorText)) return false;

            if (!string.IsNullOrEmpty(MediaQueryCondition) && !CSSParser.EvaluateMediaQuery(MediaQueryCondition))
            {
                return false;
            }

            // Pseudo-class handling (e.g. :hover, :disabled, :active)
            string selector = SelectorText;
            if (selector.Contains(":disabled") && !element.HasAttribute("disabled")) return false;
            if (selector.Contains(":"))
            {
                int colonIndex = selector.IndexOf(':');
                selector = selector.Substring(0, colonIndex);
            }

            return SelectorEngine.MatchesSelector(element, selector);
        }

        private static CSSSpecificity CalculateSpecificity(string selector)
        {
            if (string.IsNullOrWhiteSpace(selector)) return new CSSSpecificity(0, 0, 0, 0);

            int idCount = Regex.Matches(selector, @"#[a-zA-Z0-9_\-]+").Count;
            int classCount = Regex.Matches(selector, @"\.[a-zA-Z0-9_\-]+").Count;
            int pseudoCount = Regex.Matches(selector, @":[a-zA-Z0-9_\-]+").Count;
            int tagCount = Regex.Matches(selector, @"(?<=^|\s|>)[a-zA-Z0-9]+").Count;

            return new CSSSpecificity(0, idCount, classCount + pseudoCount, tagCount);
        }
    }
}
