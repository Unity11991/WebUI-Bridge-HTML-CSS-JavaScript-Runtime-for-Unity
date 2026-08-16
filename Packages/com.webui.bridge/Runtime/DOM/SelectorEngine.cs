using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WebUIBridge.Runtime.DOM
{
    public static class SelectorEngine
    {
        public static Element? QuerySelector(Node rootNode, string selector)
        {
            var results = QuerySelectorAll(rootNode, selector);
            return results.Count > 0 ? results[0] : null;
        }

        public static List<Element> QuerySelectorAll(Node rootNode, string selector)
        {
            var results = new List<Element>();
            if (rootNode == null || string.IsNullOrWhiteSpace(selector))
                return results;

            string trimmed = selector.Trim();
            CollectMatchingElements(rootNode, trimmed, results);
            return results;
        }

        private static void CollectMatchingElements(Node currentNode, string selector, List<Element> results)
        {
            if (currentNode is Element elem)
            {
                if (MatchesSelector(elem, selector))
                {
                    results.Add(elem);
                }
            }

            foreach (var child in currentNode.ChildNodes)
            {
                CollectMatchingElements(child, selector, results);
            }
        }

        public static bool MatchesSelector(Element elem, string selector)
        {
            if (elem == null || string.IsNullOrWhiteSpace(selector)) return false;
            string sel = selector.Trim();

            // Handle comma separated selector lists
            if (sel.Contains(","))
            {
                string[] parts = sel.Split(',');
                foreach (var p in parts)
                {
                    if (MatchesSelector(elem, p.Trim())) return true;
                }
                return false;
            }

            // Handle Combinators: > (direct child), + (adjacent sibling), ~ (general sibling), space (descendant)
            if (sel.Contains(">"))
            {
                int idx = sel.LastIndexOf('>');
                string parentSel = sel.Substring(0, idx).Trim();
                string childSel = sel.Substring(idx + 1).Trim();

                if (!MatchesSimpleSelector(elem, childSel)) return false;
                return elem.ParentElement != null && MatchesSelector(elem.ParentElement, parentSel);
            }

            if (sel.Contains("+"))
            {
                int idx = sel.LastIndexOf('+');
                string prevSel = sel.Substring(0, idx).Trim();
                string curSel = sel.Substring(idx + 1).Trim();

                if (!MatchesSimpleSelector(elem, curSel)) return false;
                var prevSibling = GetPreviousElementSibling(elem);
                return prevSibling != null && MatchesSelector(prevSibling, prevSel);
            }

            if (sel.Contains("~"))
            {
                int idx = sel.LastIndexOf('~');
                string prevSel = sel.Substring(0, idx).Trim();
                string curSel = sel.Substring(idx + 1).Trim();

                if (!MatchesSimpleSelector(elem, curSel)) return false;
                var sibling = GetPreviousElementSibling(elem);
                while (sibling != null)
                {
                    if (MatchesSelector(sibling, prevSel)) return true;
                    sibling = GetPreviousElementSibling(sibling);
                }
                return false;
            }

            if (sel.Contains(" "))
            {
                int idx = sel.LastIndexOf(' ');
                string ancestorSel = sel.Substring(0, idx).Trim();
                string childSel = sel.Substring(idx + 1).Trim();

                if (!MatchesSimpleSelector(elem, childSel)) return false;
                var ancestor = elem.ParentElement;
                while (ancestor != null)
                {
                    if (MatchesSelector(ancestor, ancestorSel)) return true;
                    ancestor = ancestor.ParentElement;
                }
                return false;
            }

            return MatchesSimpleSelector(elem, sel);
        }

        public static bool MatchesSimpleSelector(Element elem, string selector)
        {
            if (elem == null || string.IsNullOrWhiteSpace(selector)) return false;
            string sel = selector.Trim();

            if (sel == "*") return true;

            // Handle Attribute Selectors: [attr], [attr="val"], [attr*="val"], [attr^="val"], [attr$="val"]
            if (sel.Contains("[") && sel.Contains("]"))
            {
                int openBracket = sel.IndexOf('[');
                int closeBracket = sel.IndexOf(']');
                string baseSel = sel.Substring(0, openBracket).Trim();
                string attrExpr = sel.Substring(openBracket + 1, closeBracket - openBracket - 1).Trim();

                if (!string.IsNullOrEmpty(baseSel) && !MatchesSimpleSelector(elem, baseSel)) return false;

                return MatchesAttributeExpression(elem, attrExpr);
            }

            // Structural Pseudo-classes: :first-child, :last-child, :nth-child
            if (sel.Contains(":"))
            {
                int colonIdx = sel.IndexOf(':');
                string baseSel = sel.Substring(0, colonIdx).Trim();
                string pseudo = sel.Substring(colonIdx).Trim().ToLowerInvariant();

                if (!string.IsNullOrEmpty(baseSel) && !MatchesSimpleSelector(elem, baseSel)) return false;

                if (pseudo == ":first-child") return IsFirstElementChild(elem);
                if (pseudo == ":last-child") return IsLastElementChild(elem);
                if (pseudo == ":first-of-type") return IsFirstOfElementType(elem);
                if (pseudo == ":last-of-type") return IsLastOfElementType(elem);
                if (pseudo == ":only-child") return IsFirstElementChild(elem) && IsLastElementChild(elem);
                if (pseudo == ":only-of-type") return IsFirstOfElementType(elem) && IsLastOfElementType(elem);
                if (pseudo == ":disabled") return elem.HasAttribute("disabled");
                if (pseudo == ":enabled") return !elem.HasAttribute("disabled");
                if (pseudo.StartsWith(":nth-child("))
                {
                    string inner = pseudo.Substring(11, pseudo.Length - 12).Trim();
                    return MatchesNthChild(elem, inner);
                }
                if (pseudo.StartsWith(":nth-of-type("))
                {
                    string inner = pseudo.Substring(13, pseudo.Length - 14).Trim();
                    return MatchesNthOfType(elem, inner);
                }

                // Link state pseudo-classes
                if (pseudo == ":link")
                {
                    bool isAnchor = string.Equals(elem.TagName, "a", StringComparison.OrdinalIgnoreCase) || string.Equals(elem.TagName, "area", StringComparison.OrdinalIgnoreCase);
                    return isAnchor && elem.HasAttribute("href") && !elem.IsVisited;
                }
                if (pseudo == ":visited")
                {
                    bool isAnchor = string.Equals(elem.TagName, "a", StringComparison.OrdinalIgnoreCase) || string.Equals(elem.TagName, "area", StringComparison.OrdinalIgnoreCase);
                    return isAnchor && elem.HasAttribute("href") && elem.IsVisited;
                }

                // Standard state pseudo classes like :hover, :active, :focus
                if (pseudo == ":hover") return elem.IsHovered;
                if (pseudo == ":active") return elem.IsActive;
                if (pseudo == ":focus") return elem.IsFocused;

                return true;
            }

            // ID selector: #play
            if (sel.StartsWith("#"))
            {
                return string.Equals(elem.Id, sel.Substring(1), StringComparison.OrdinalIgnoreCase);
            }

            // Class selector: .primary
            if (sel.StartsWith("."))
            {
                return elem.ClassList.Contains(sel.Substring(1));
            }

            // Compound selector: element#id or element.class
            if (sel.Contains("#"))
            {
                string[] parts = sel.Split('#');
                string tagPart = parts[0];
                string idPart = parts[1];
                bool tagMatch = string.IsNullOrEmpty(tagPart) || string.Equals(elem.TagName, tagPart, StringComparison.OrdinalIgnoreCase);
                bool idMatch = string.Equals(elem.Id, idPart, StringComparison.OrdinalIgnoreCase);
                return tagMatch && idMatch;
            }

            if (sel.Contains("."))
            {
                string[] parts = sel.Split('.');
                string tagPart = parts[0];
                string classPart = parts[1];
                bool tagMatch = string.IsNullOrEmpty(tagPart) || string.Equals(elem.TagName, tagPart, StringComparison.OrdinalIgnoreCase);
                bool classMatch = elem.ClassList.Contains(classPart);
                return tagMatch && classMatch;
            }

            // Tag name selector: div, button, h1
            return string.Equals(elem.TagName, sel, StringComparison.OrdinalIgnoreCase);
        }

        private static bool MatchesAttributeExpression(Element elem, string expr)
        {
            if (!expr.Contains("=") && !expr.Contains("*=") && !expr.Contains("^=") && !expr.Contains("$="))
            {
                return elem.HasAttribute(expr);
            }

            if (expr.Contains("*="))
            {
                string[] parts = expr.Split(new[] { "*=" }, StringSplitOptions.None);
                string attr = parts[0].Trim();
                string val = parts[1].Trim().Trim('"', '\'');
                return elem.GetAttribute(attr).Contains(val, StringComparison.OrdinalIgnoreCase);
            }
            if (expr.Contains("^="))
            {
                string[] parts = expr.Split(new[] { "^=" }, StringSplitOptions.None);
                string attr = parts[0].Trim();
                string val = parts[1].Trim().Trim('"', '\'');
                return elem.GetAttribute(attr).StartsWith(val, StringComparison.OrdinalIgnoreCase);
            }
            if (expr.Contains("$="))
            {
                string[] parts = expr.Split(new[] { "$=" }, StringSplitOptions.None);
                string attr = parts[0].Trim();
                string val = parts[1].Trim().Trim('"', '\'');
                return elem.GetAttribute(attr).EndsWith(val, StringComparison.OrdinalIgnoreCase);
            }
            if (expr.Contains("="))
            {
                string[] parts = expr.Split('=');
                string attr = parts[0].Trim();
                string val = parts[1].Trim().Trim('"', '\'');
                return string.Equals(elem.GetAttribute(attr), val, StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        private static Element? GetPreviousElementSibling(Element elem)
        {
            if (elem.ParentElement == null) return null;
            Element? prev = null;
            foreach (var child in elem.ParentElement.ChildNodes)
            {
                if (child == elem) return prev;
                if (child is Element eChild) prev = eChild;
            }
            return null;
        }

        private static bool IsFirstElementChild(Element elem)
        {
            if (elem.ParentElement == null) return true;
            foreach (var child in elem.ParentElement.ChildNodes)
            {
                if (child is Element eChild) return eChild == elem;
            }
            return false;
        }

        private static bool IsLastElementChild(Element elem)
        {
            if (elem.ParentElement == null) return true;
            Element? last = null;
            foreach (var child in elem.ParentElement.ChildNodes)
            {
                if (child is Element eChild) last = eChild;
            }
            return last == elem;
        }

        private static bool IsFirstOfElementType(Element elem)
        {
            if (elem.ParentElement == null) return true;
            foreach (var child in elem.ParentElement.ChildNodes)
            {
                if (child is Element eChild && string.Equals(eChild.TagName, elem.TagName, StringComparison.OrdinalIgnoreCase))
                {
                    return eChild == elem;
                }
            }
            return false;
        }

        private static bool IsLastOfElementType(Element elem)
        {
            if (elem.ParentElement == null) return true;
            Element? last = null;
            foreach (var child in elem.ParentElement.ChildNodes)
            {
                if (child is Element eChild && string.Equals(eChild.TagName, elem.TagName, StringComparison.OrdinalIgnoreCase))
                {
                    last = eChild;
                }
            }
            return last == elem;
        }

        private static bool MatchesNthChild(Element elem, string expr)
        {
            if (elem.ParentElement == null) return true;
            int idx = 0;
            int matchIdx = 0;
            foreach (var child in elem.ParentElement.ChildNodes)
            {
                if (child is Element eChild)
                {
                    idx++;
                    if (eChild == elem) { matchIdx = idx; break; }
                }
            }

            return EvaluateNthExpression(matchIdx, expr);
        }

        private static bool MatchesNthOfType(Element elem, string expr)
        {
            if (elem.ParentElement == null) return true;
            int idx = 0;
            int matchIdx = 0;
            foreach (var child in elem.ParentElement.ChildNodes)
            {
                if (child is Element eChild && string.Equals(eChild.TagName, elem.TagName, StringComparison.OrdinalIgnoreCase))
                {
                    idx++;
                    if (eChild == elem) { matchIdx = idx; break; }
                }
            }

            return EvaluateNthExpression(matchIdx, expr);
        }

        private static bool EvaluateNthExpression(int matchIdx, string expr)
        {
            if (string.IsNullOrWhiteSpace(expr)) return false;
            string clean = expr.Trim().ToLowerInvariant();

            if (clean == "odd") return matchIdx % 2 != 0;
            if (clean == "even") return matchIdx % 2 == 0;
            if (int.TryParse(clean, out int n)) return matchIdx == n;

            var match = Regex.Match(clean.Replace(" ", ""), @"^([+-]?\d*)n([+-]\d+)?$");
            if (match.Success)
            {
                string aStr = match.Groups[1].Value;
                string bStr = match.Groups[2].Value;

                int a = 1;
                if (aStr == "-") a = -1;
                else if (aStr == "+" || string.IsNullOrEmpty(aStr)) a = 1;
                else int.TryParse(aStr, out a);

                int b = 0;
                if (!string.IsNullOrEmpty(bStr))
                {
                    int.TryParse(bStr, out b);
                }

                int diff = matchIdx - b;
                if (a == 0) return diff == 0;
                if (a > 0) return diff >= 0 && diff % a == 0;
                if (a < 0) return diff <= 0 && diff % a == 0;
            }

            return false;
        }
    }
}
