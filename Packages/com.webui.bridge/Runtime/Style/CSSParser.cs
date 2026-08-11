using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace WebUIBridge.Runtime.Style
{
    public class CSSParseResult
    {
        public List<CSSRule> Rules { get; } = new List<CSSRule>();
        public Dictionary<string, KeyframeAnimation> Keyframes { get; } = new Dictionary<string, KeyframeAnimation>(StringComparer.OrdinalIgnoreCase);
    }

    public class CSSParser
    {
        public static List<CSSRule> ParseStyleSheet(string cssSource)
        {
            return ParseStylesheet(cssSource);
        }

        public static List<CSSRule> ParseStylesheet(string cssSource)
        {
            return ParseFullStylesheet(cssSource).Rules;
        }

        public static CSSParseResult ParseFullStylesheet(string cssSource)
        {
            var result = new CSSParseResult();
            if (string.IsNullOrWhiteSpace(cssSource)) return result;

            // Strip comments
            string cleanCss = Regex.Replace(cssSource, @"/\*[\s\S]*?\*/", "");

            int pos = 0;
            int len = cleanCss.Length;

            while (pos < len)
            {
                int openBrace = cleanCss.IndexOf('{', pos);
                if (openBrace == -1) break;

                string selectorsText = cleanCss.Substring(pos, openBrace - pos).Trim();
                
                if (selectorsText.StartsWith("@keyframes", StringComparison.OrdinalIgnoreCase))
                {
                    string animName = selectorsText.Substring(10).Trim();
                    int keyframeEnd = FindMatchingCloseBrace(cleanCss, openBrace);
                    if (keyframeEnd == -1) keyframeEnd = len;

                    string keyframesBody = cleanCss.Substring(openBrace + 1, Math.Max(0, keyframeEnd - openBrace - 1)).Trim();
                    pos = keyframeEnd + 1;

                    var anim = new KeyframeAnimation { Name = animName };
                    ParseKeyframeStops(keyframesBody, anim);
                    anim.SortStops();
                    result.Keyframes[animName] = anim;
                    continue;
                }

                if (selectorsText.StartsWith("@media", StringComparison.OrdinalIgnoreCase))
                {
                    int mediaEnd = FindMatchingCloseBrace(cleanCss, openBrace);
                    if (mediaEnd == -1) mediaEnd = len;

                    string mediaBody = cleanCss.Substring(openBrace + 1, Math.Max(0, mediaEnd - openBrace - 1)).Trim();
                    pos = mediaEnd + 1;

                    string condition = selectorsText.Length > 6 ? selectorsText.Substring(6).Trim() : "";
                    var innerResult = ParseFullStylesheet(mediaBody);
                    foreach (var rule in innerResult.Rules)
                    {
                        rule.MediaQueryCondition = condition;
                        result.Rules.Add(rule);
                    }
                    foreach (var kvp in innerResult.Keyframes)
                    {
                        result.Keyframes[kvp.Key] = kvp.Value;
                    }
                    continue;
                }

                int closeBrace = cleanCss.IndexOf('}', openBrace);
                if (closeBrace == -1) closeBrace = len;

                string declarationsText = cleanCss.Substring(openBrace + 1, Math.Max(0, closeBrace - openBrace - 1)).Trim();
                pos = closeBrace + 1;

                if (string.IsNullOrWhiteSpace(selectorsText)) continue;

                string[] selectors = selectorsText.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var sel in selectors)
                {
                    var rule = new CSSRule(sel.Trim());
                    ParseDeclarations(declarationsText, rule.Style);
                    result.Rules.Add(rule);
                }
            }

            return result;
        }

        private static int FindMatchingCloseBrace(string text, int openBracePos)
        {
            int depth = 0;
            for (int i = openBracePos; i < text.Length; i++)
            {
                if (text[i] == '{') depth++;
                else if (text[i] == '}')
                {
                    depth--;
                    if (depth == 0) return i;
                }
            }
            return -1;
        }

        private static void ParseKeyframeStops(string body, KeyframeAnimation anim)
        {
            int pos = 0;
            int len = body.Length;

            while (pos < len)
            {
                int openBrace = body.IndexOf('{', pos);
                if (openBrace == -1) break;

                string stopLabel = body.Substring(pos, openBrace - pos).Trim();
                int closeBrace = body.IndexOf('}', openBrace);
                if (closeBrace == -1) closeBrace = len;

                string declText = body.Substring(openBrace + 1, Math.Max(0, closeBrace - openBrace - 1)).Trim();
                pos = closeBrace + 1;

                float pct = 0f;
                if (stopLabel.Equals("from", StringComparison.OrdinalIgnoreCase)) pct = 0f;
                else if (stopLabel.Equals("to", StringComparison.OrdinalIgnoreCase)) pct = 1.0f;
                else if (stopLabel.EndsWith("%"))
                {
                    string num = stopLabel.Replace("%", "").Trim();
                    if (float.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out float val))
                    {
                        pct = val / 100f;
                    }
                }

                var stop = new KeyframeStop { Percent = pct };
                string[] decls = declText.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var decl in decls)
                {
                    int colonIndex = decl.IndexOf(':');
                    if (colonIndex > 0)
                    {
                        string prop = decl.Substring(0, colonIndex).Trim().ToLowerInvariant();
                        string val = decl.Substring(colonIndex + 1).Trim();
                        stop.Declarations[prop] = val;
                    }
                }
                anim.Stops.Add(stop);
            }
        }

        public static CSSStyleDeclaration ParseInlineStyle(string inlineStyle)
        {
            var style = new CSSStyleDeclaration();
            ParseDeclarations(inlineStyle, style);
            return style;
        }

        private static void ParseDeclarations(string declarationsText, CSSStyleDeclaration style)
        {
            if (string.IsNullOrWhiteSpace(declarationsText)) return;
            string[] declarations = declarationsText.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var decl in declarations)
            {
                int colonIndex = decl.IndexOf(':');
                if (colonIndex > 0)
                {
                    string prop = decl.Substring(0, colonIndex).Trim();
                    string val = decl.Substring(colonIndex + 1).Trim();
                    style.SetProperty(prop, val);
                }
            }
        }

        public static float TargetViewportWidth { get; set; } = 0f;
        public static float TargetViewportHeight { get; set; } = 0f;

        public static bool EvaluateMediaQuery(string condition)
        {
            if (string.IsNullOrWhiteSpace(condition)) return true;
            condition = condition.ToLowerInvariant();

            float currentWidth = TargetViewportWidth > 0f ? TargetViewportWidth : (UnityEngine.Screen.width > 0 ? UnityEngine.Screen.width : 1024f);

            if (condition.Contains("max-width"))
            {
                var match = Regex.Match(condition, @"max-width\s*:\s*(\d+)px");
                if (match.Success && float.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float maxWidth))
                {
                    return currentWidth <= maxWidth;
                }
            }
            else if (condition.Contains("min-width"))
            {
                var match = Regex.Match(condition, @"min-width\s*:\s*(\d+)px");
                if (match.Success && float.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float minWidth))
                {
                    return currentWidth >= minWidth;
                }
            }
            return true;
        }
    }
}
