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
        public Dictionary<string, FontPaletteDefinition> FontPalettes { get; } = new Dictionary<string, FontPaletteDefinition>(StringComparer.OrdinalIgnoreCase);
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

        public static string StripCssComments(string css)
        {
            if (string.IsNullOrEmpty(css)) return string.Empty;

            // 1. Strip standard /* ... */ comments (handles multiline and unclosed comments at EOF)
            string clean = Regex.Replace(css, @"/\*[\s\S]*?(\*/|$)", "");

            // 2. Strip HTML comment syntax <!-- and -->
            clean = Regex.Replace(clean, @"<!--|-->", "");

            return clean;
        }

        public static CSSParseResult ParseFullStylesheet(string cssSource)
        {
            var result = new CSSParseResult();
            if (string.IsNullOrWhiteSpace(cssSource)) return result;

            string cleanCss = StripCssComments(cssSource);

            int pos = 0;
            int len = cleanCss.Length;
            int ruleCounter = 0;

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

                if (selectorsText.StartsWith("@font-palette-values", StringComparison.OrdinalIgnoreCase))
                {
                    string paletteName = selectorsText.Length > 20 ? selectorsText.Substring(20).Trim() : "";
                    int paletteEnd = FindMatchingCloseBrace(cleanCss, openBrace);
                    if (paletteEnd == -1) paletteEnd = len;

                    string paletteBody = cleanCss.Substring(openBrace + 1, Math.Max(0, paletteEnd - openBrace - 1)).Trim();
                    pos = paletteEnd + 1;

                    var paletteDef = new FontPaletteDefinition { Name = paletteName };
                    ParseFontPaletteValuesBody(paletteBody, paletteDef);
                    result.FontPalettes[paletteName] = paletteDef;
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
                        rule.SourceOrder = ruleCounter++;
                        result.Rules.Add(rule);
                    }
                    foreach (var kvp in innerResult.Keyframes)
                    {
                        result.Keyframes[kvp.Key] = kvp.Value;
                    }
                    foreach (var kvp in innerResult.FontPalettes)
                    {
                        result.FontPalettes[kvp.Key] = kvp.Value;
                    }
                    continue;
                }

                int closeBrace = cleanCss.IndexOf('}', openBrace);
                if (closeBrace == -1) closeBrace = len;

                string declarationsText = cleanCss.Substring(openBrace + 1, Math.Max(0, closeBrace - openBrace - 1)).Trim();
                pos = closeBrace + 1;

                selectorsText = CleanSelectorText(selectorsText);
                if (string.IsNullOrWhiteSpace(selectorsText)) continue;

                string[] selectors = selectorsText.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var sel in selectors)
                {
                    string cleanSel = sel.Trim();
                    if (string.IsNullOrWhiteSpace(cleanSel)) continue;

                    var rule = new CSSRule(cleanSel)
                    {
                        SourceOrder = ruleCounter++
                    };
                    ParseDeclarations(declarationsText, rule.Style);
                    result.Rules.Add(rule);
                }
            }

            return result;
        }

        private static string CleanSelectorText(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            int lastCloseBrace = text.LastIndexOf('}');
            if (lastCloseBrace >= 0 && lastCloseBrace < text.Length - 1)
            {
                text = text.Substring(lastCloseBrace + 1);
            }
            return text.Trim();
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
                var stopStyle = new CSSStyleDeclaration();
                ParseDeclarations(declText, stopStyle);
                foreach (var kvp in stopStyle)
                {
                    stop.Declarations[kvp.Key] = kvp.Value;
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

            string cleanDecl = StripCssComments(declarationsText);
            string[] declarations = cleanDecl.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var decl in declarations)
            {
                string trimmed = decl.Trim();
                if (string.IsNullOrWhiteSpace(trimmed)) continue;

                int colonIndex = trimmed.IndexOf(':');
                if (colonIndex > 0)
                {
                    string prop = trimmed.Substring(0, colonIndex).Trim();
                    string val = trimmed.Substring(colonIndex + 1).Trim();

                    if (!string.IsNullOrEmpty(prop) && !string.IsNullOrEmpty(val))
                    {
                        int secondaryColon = val.IndexOf(':');
                        if (secondaryColon > 0)
                        {
                            int spaceBeforeKey = val.LastIndexOf(' ', secondaryColon);
                            if (spaceBeforeKey > 0)
                            {
                                string val1 = val.Substring(0, spaceBeforeKey).Trim();
                                string subDecl = val.Substring(spaceBeforeKey).Trim();
                                style.SetProperty(prop, val1);
                                ParseDeclarations(subDecl, style);
                                continue;
                            }
                        }

                        style.SetProperty(prop, val);
                    }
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

        private static void ParseFontPaletteValuesBody(string body, FontPaletteDefinition palette)
        {
            if (string.IsNullOrWhiteSpace(body) || palette == null) return;
            string[] declarations = body.Split(';');
            foreach (var decl in declarations)
            {
                int colonIndex = decl.IndexOf(':');
                if (colonIndex <= 0) continue;

                string prop = decl.Substring(0, colonIndex).Trim().ToLowerInvariant();
                string val = decl.Substring(colonIndex + 1).Trim();

                if (prop == "font-family")
                {
                    palette.FontFamily = val.Trim('\'', '"');
                }
                else if (prop == "base-palette")
                {
                    if (int.TryParse(val, out int bp))
                    {
                        palette.BasePalette = bp;
                    }
                }
            }
        }
    }
}
