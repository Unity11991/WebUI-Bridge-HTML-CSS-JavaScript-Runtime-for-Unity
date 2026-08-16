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

            // Pseudo-classes: :link, :visited, :hover, :active, :focus, :first-child, etc.
            if (sel.Contains(":"))
            {
                int firstColon = sel.IndexOf(':');
                string baseSel = sel.Substring(0, firstColon).Trim();
                string rest = sel.Substring(firstColon);

                if (!string.IsNullOrEmpty(baseSel) && !MatchesSimpleSelector(elem, baseSel)) return false;

                var pseudoList = ParsePseudoClasses(rest);
                foreach (var pseudo in pseudoList)
                {
                    if (!MatchesSinglePseudoClass(elem, pseudo))
                    {
                        return false;
                    }
                }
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

        private static List<string> ParsePseudoClasses(string rest)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(rest)) return list;

            int i = 0;
            while (i < rest.Length)
            {
                if (rest[i] == ':')
                {
                    int start = i;
                    i++;
                    if (i < rest.Length && rest[i] == ':') i++; // Support pseudo-elements like ::before
                    int parenDepth = 0;
                    while (i < rest.Length)
                    {
                        if (rest[i] == '(') parenDepth++;
                        else if (rest[i] == ')') parenDepth--;
                        else if (rest[i] == ':' && parenDepth == 0) break;
                        i++;
                    }
                    list.Add(rest.Substring(start, i - start).Trim());
                }
                else
                {
                    i++;
                }
            }
            return list;
        }

        private static bool MatchesSinglePseudoClass(Element elem, string pseudo)
        {
            if (string.IsNullOrEmpty(pseudo)) return true;
            string p = pseudo.ToLowerInvariant();

            // Link state pseudo classes
            if (p == ":link")
            {
                return (elem.TagName.Equals("a", StringComparison.OrdinalIgnoreCase) || elem.HasAttribute("href")) && !elem.IsVisited;
            }
            if (p == ":visited")
            {
                return (elem.TagName.Equals("a", StringComparison.OrdinalIgnoreCase) || elem.HasAttribute("href")) && elem.IsVisited;
            }
            if (p == ":hover") return elem.IsHovered;
            if (p == ":active") return elem.IsActive;
            if (p == ":focus") return elem.IsFocused;

            // Structural pseudo-classes
            if (p == ":first-child") return IsFirstElementChild(elem);
            if (p == ":last-child") return IsLastElementChild(elem);
            if (p == ":first-of-type") return IsFirstOfElementType(elem);
            if (p == ":last-of-type") return IsLastOfElementType(elem);
            if (p == ":only-child") return IsFirstElementChild(elem) && IsLastElementChild(elem);
            if (p == ":only-of-type") return IsFirstOfElementType(elem) && IsLastOfElementType(elem);
            if (p == ":disabled") return elem.HasAttribute("disabled");
            if (p == ":enabled") return !elem.HasAttribute("disabled");
            if (p == ":checked") return elem.HasAttribute("checked");
            if (p == ":root") return elem.TagName.Equals("html", StringComparison.OrdinalIgnoreCase);
            if (p == ":empty") return elem.ChildNodes.Count == 0 || string.IsNullOrWhiteSpace(elem.TextContent);

            if (p.StartsWith(":nth-child("))
            {
                string inner = pseudo.Substring(11, pseudo.Length - 12).Trim();
                return MatchesNthChild(elem, inner);
            }
            if (p.StartsWith(":nth-of-type("))
            {
                string inner = pseudo.Substring(13, pseudo.Length - 14).Trim();
                return MatchesNthOfType(elem, inner);
            }
            if (p.StartsWith(":not("))
            {
                string inner = pseudo.Substring(5, pseudo.Length - 6).Trim();
                return !MatchesSelector(elem, inner);
            }

            return true;
        }
    }
}
