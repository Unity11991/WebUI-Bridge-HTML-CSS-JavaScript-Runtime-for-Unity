using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.Style;

namespace WebUIBridge.Runtime.Layout
{
    public class WebUILayoutEngine : IWebUILayoutEngine
    {
        public bool IsDirty { get; private set; }

        public void MarkDirty()
        {
            IsDirty = true;
        }

        public void CalculateLayout(object renderTreeRoot)
        {
            if (renderTreeRoot is VisualElement ve)
            {
                // UI Toolkit handles Yoga flexbox layout calculation natively once styles are set
                IsDirty = false;
            }
        }

        public static void ApplyStyleToVisualElement(CSSStyleDeclaration cssStyle, VisualElement ve)
        {
            if (cssStyle == null || ve == null) return;

            foreach (var kvp in cssStyle.Properties)
            {
                string prop = kvp.Key;
                string val = kvp.Value;

                ApplySingleProperty(prop, val, ve);
            }
        }

        private static void ApplySingleProperty(string prop, string val, VisualElement ve)
        {
            IStyle s = ve.style;

            switch (prop)
            {
                // Display & Layout
                case "display":
                    if (val == "none") s.display = DisplayStyle.None;
                    else if (val == "flex" || val == "block" || val == "inline-block") s.display = DisplayStyle.Flex;
                    else if (val == "grid" || val == "inline-grid")
                    {
                        s.display = DisplayStyle.Flex;
                        s.flexDirection = FlexDirection.Row;
                        s.flexWrap = Wrap.Wrap;
                    }
                    break;

                // Flex Direction
                case "flex-direction":
                    if (val == "row") s.flexDirection = FlexDirection.Row;
                    else if (val == "column") s.flexDirection = FlexDirection.Column;
                    else if (val == "row-reverse") s.flexDirection = FlexDirection.RowReverse;
                    else if (val == "column-reverse") s.flexDirection = FlexDirection.ColumnReverse;
                    break;

                // Flex Wrap
                case "flex-wrap":
                    if (val == "wrap") s.flexWrap = Wrap.Wrap;
                    else if (val == "nowrap") s.flexWrap = Wrap.NoWrap;
                    break;

                // Justify Content
                case "justify-content":
                    if (val == "flex-start" || val == "start") s.justifyContent = Justify.FlexStart;
                    else if (val == "center") s.justifyContent = Justify.Center;
                    else if (val == "flex-end" || val == "end") s.justifyContent = Justify.FlexEnd;
                    else if (val == "space-between") s.justifyContent = Justify.SpaceBetween;
                    else if (val == "space-around") s.justifyContent = Justify.SpaceAround;
                    break;

                // Align Items
                case "align-items":
                    if (val == "flex-start" || val == "start") s.alignItems = Align.FlexStart;
                    else if (val == "center") s.alignItems = Align.Center;
                    else if (val == "flex-end" || val == "end") s.alignItems = Align.FlexEnd;
                    else if (val == "stretch") s.alignItems = Align.Stretch;
                    break;

                // Align Self
                case "align-self":
                    if (val == "auto") s.alignSelf = Align.Auto;
                    else if (val == "flex-start" || val == "start") s.alignSelf = Align.FlexStart;
                    else if (val == "center") s.alignSelf = Align.Center;
                    else if (val == "flex-end" || val == "end") s.alignSelf = Align.FlexEnd;
                    else if (val == "stretch") s.alignSelf = Align.Stretch;
                    break;

                // Flex Grow / Shrink
                case "flex-grow":
                    if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float grow))
                        s.flexGrow = grow;
                    break;

                case "flex-shrink":
                    if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float shrink))
                        s.flexShrink = shrink;
                    break;

                // Dimensions
                case "width":
                    if (TryParseLength(val, out Length w)) s.width = w;
                    break;

                case "height":
                    if (TryParseLength(val, out Length h)) s.height = h;
                    break;

                case "min-width":
                    if (TryParseLength(val, out Length minW)) s.minWidth = minW;
                    break;

                case "min-height":
                    if (TryParseLength(val, out Length minH)) s.minHeight = minH;
                    break;

                case "max-width":
                    if (TryParseLength(val, out Length maxW)) s.maxWidth = maxW;
                    break;

                case "max-height":
                    if (TryParseLength(val, out Length maxH)) s.maxHeight = maxH;
                    break;

                // Margins & Padding
                case "margin":
                    if (TryParseLength(val, out Length m))
                    {
                        s.marginTop = m; s.marginRight = m; s.marginBottom = m; s.marginLeft = m;
                    }
                    break;
                case "margin-top": if (TryParseLength(val, out Length mt)) s.marginTop = mt; break;
                case "margin-bottom": if (TryParseLength(val, out Length mb)) s.marginBottom = mb; break;
                case "margin-left": if (TryParseLength(val, out Length ml)) s.marginLeft = ml; break;
                case "margin-right": if (TryParseLength(val, out Length mr)) s.marginRight = mr; break;

                case "padding":
                    if (TryParseLength(val, out Length p))
                    {
                        s.paddingTop = p; s.paddingRight = p; s.paddingBottom = p; s.paddingLeft = p;
                    }
                    break;
                case "padding-top": if (TryParseLength(val, out Length pt)) s.paddingTop = pt; break;
                case "padding-bottom": if (TryParseLength(val, out Length pb)) s.paddingBottom = pb; break;
                case "padding-left": if (TryParseLength(val, out Length pl)) s.paddingLeft = pl; break;
                case "padding-right": if (TryParseLength(val, out Length pr)) s.paddingRight = pr; break;

                // Position
                case "position":
                    if (val == "absolute") s.position = Position.Absolute;
                    else if (val == "relative") s.position = Position.Relative;
                    break;

                case "top": if (TryParseLength(val, out Length top)) s.top = top; break;
                case "bottom": if (TryParseLength(val, out Length bot)) s.bottom = bot; break;
                case "left": if (TryParseLength(val, out Length left)) s.left = left; break;
                case "right": if (TryParseLength(val, out Length right)) s.right = right; break;

                // Colors & Aesthetics
                case "background":
                case "background-image":
                    if (val.Contains("linear-gradient"))
                    {
                        var gradTex = GenerateLinearGradientTexture(val);
                        if (gradTex != null)
                        {
                            s.backgroundImage = gradTex;
                            if (ve != null)
                            {
                                ve.style.backgroundImage = gradTex;
                                ve.style.unityBackgroundScaleMode = ScaleMode.StretchToFill;
                            }
                        }
                    }
                    else if (ParseColor(val, out Color bgVal))
                    {
                        s.backgroundColor = bgVal;
                    }
                    break;

                case "background-color":
                    if (ParseColor(val, out Color bg)) s.backgroundColor = bg;
                    break;

                case "color":
                    if (ParseColor(val, out Color textCol))
                    {
                        s.color = textCol;
                        if (ve is Label lCol) lCol.style.color = textCol;
                        foreach (var c in ve.Children()) if (c is Label childL) childL.style.color = textCol;
                    }
                    break;

                case "opacity":
                    if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float op)) s.opacity = op;
                    break;

                case "font-size":
                    if (TryParseLength(val, out Length fs))
                    {
                        s.fontSize = fs;
                        if (ve is Label lFs) lFs.style.fontSize = fs;
                        foreach (var c in ve.Children()) if (c is Label childL) childL.style.fontSize = fs;
                    }
                    break;

                case "font-family":
                    string fontName = val.Trim('\'', '"', ' ');
                    if (fontName.Contains(",")) fontName = fontName.Split(',')[0].Trim('\'', '"', ' ');

                    Font? font = GetFontFromFamilyName(fontName);
                    if (font != null)
                    {
                        s.unityFont = font;
                        if (ve != null)
                        {
                            ve.style.unityFont = font;
                            ve.style.unityFontDefinition = FontDefinition.FromFont(font);
                            foreach (var c in ve.Children())
                            {
                                c.style.unityFont = font;
                                c.style.unityFontDefinition = FontDefinition.FromFont(font);
                            }
                        }
                    }
                    else if (ve != null)
                    {
                        DownloadGoogleFontAsync(fontName, downloadedFont =>
                        {
                            if (downloadedFont != null && ve != null)
                            {
                                ve.style.unityFont = downloadedFont;
                                ve.style.unityFontDefinition = FontDefinition.FromFont(downloadedFont);
                                foreach (var c in ve.Children())
                                {
                                    c.style.unityFont = downloadedFont;
                                    c.style.unityFontDefinition = FontDefinition.FromFont(downloadedFont);
                                }
                                ve.MarkDirtyRepaint();
                            }
                        });
                    }
                    break;

                case "text-shadow":
                    {
                        var ts = new TextShadow();
                        string firstShadow = val.Split(',')[0].Trim();
                        string[] parts = firstShadow.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length >= 2)
                        {
                            if (TryParseFloat(parts[0], out float tsX)) ts.offset = new Vector2(tsX, ts.offset.y);
                            if (TryParseFloat(parts[1], out float tsY)) ts.offset = new Vector2(ts.offset.x, tsY);
                            for (int i = 2; i < parts.Length; i++)
                            {
                                if (ColorUtility.TryParseHtmlString(parts[i], out Color tsCol))
                                {
                                    ts.color = tsCol;
                                    break;
                                }
                            }
                        }
                        s.textShadow = ts;
                        if (ve is Label lTs) lTs.style.textShadow = ts;
                        foreach (var c in ve.Children()) if (c is Label childL) childL.style.textShadow = ts;
                    }
                    break;

                case "border-radius":
                    if (TryParseLength(val, out Length br))
                    {
                        s.borderTopLeftRadius = br; s.borderTopRightRadius = br;
                        s.borderBottomLeftRadius = br; s.borderBottomRightRadius = br;
                    }
                    break;

                case "border-top-left-radius":
                    if (TryParseLength(val, out Length btlr)) s.borderTopLeftRadius = btlr;
                    break;

                case "border-top-right-radius":
                    if (TryParseLength(val, out Length btrr)) s.borderTopRightRadius = btrr;
                    break;

                case "border-bottom-left-radius":
                    if (TryParseLength(val, out Length bblr)) s.borderBottomLeftRadius = bblr;
                    break;

                case "border-bottom-right-radius":
                    if (TryParseLength(val, out Length bbrr)) s.borderBottomRightRadius = bbrr;
                    break;

                case "border-color":
                    if (ParseColor(val, out Color bCol))
                    {
                        s.borderTopColor = bCol; s.borderRightColor = bCol;
                        s.borderBottomColor = bCol; s.borderLeftColor = bCol;
                    }
                    break;

                case "border-width":
                    if (TryParseFloat(val, out float bw))
                    {
                        s.borderTopWidth = bw; s.borderRightWidth = bw;
                        s.borderBottomWidth = bw; s.borderLeftWidth = bw;
                    }
                    break;

                case "transition-duration":
                    if (val.EndsWith("s"))
                    {
                        string secondsStr = val.Replace("s", "").Trim();
                        if (float.TryParse(secondsStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float sec))
                        {
                            s.transitionDuration = new StyleList<TimeValue>(new List<TimeValue> { new TimeValue(sec, TimeUnit.Second) });
                        }
                    }
                    break;

                case "rotate":
                    if (val.EndsWith("deg"))
                    {
                        string degStr = val.Replace("deg", "").Trim();
                        if (float.TryParse(degStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float deg))
                        {
                            s.rotate = new Rotate(Angle.Degrees(deg));
                        }
                    }
                    break;

                case "scale":
                    if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float sc))
                    {
                        s.scale = new Scale(new Vector3(sc, sc, 1f));
                    }
                    break;
            }
        }

        public static bool TryParseLength(string input, out Length length)
        {
            length = default;
            if (string.IsNullOrWhiteSpace(input)) return false;

            string clean = input.Trim().ToLowerInvariant();

            if (clean.StartsWith("calc(") || clean.StartsWith("min(") || clean.StartsWith("max(") || clean.StartsWith("clamp("))
            {
                if (EvaluateMathExpression(clean, out float evaluatedPx))
                {
                    length = evaluatedPx;
                    return true;
                }
            }

            if (clean.EndsWith("%"))
            {
                if (float.TryParse(clean.Replace("%", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out float pct))
                {
                    length = Length.Percent(pct);
                    return true;
                }
            }
            else if (clean.EndsWith("px") || clean.EndsWith("pt") || clean.EndsWith("em") || clean.EndsWith("rem"))
            {
                string numStr = clean.Replace("px", "").Replace("pt", "").Replace("em", "").Replace("rem", "").Trim();
                if (float.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float px))
                {
                    length = px;
                    return true;
                }
            }
            else if (float.TryParse(clean, NumberStyles.Float, CultureInfo.InvariantCulture, out float num))
            {
                length = num;
                return true;
            }

            return false;
        }

        private static bool EvaluateMathExpression(string expr, out float result)
        {
            result = 0f;
            try
            {
                if (expr.StartsWith("calc(") && expr.EndsWith(")"))
                {
                    string inner = expr.Substring(5, expr.Length - 6).Trim();
                    string cleanInner = inner.Replace("px", "").Replace("rem", "").Replace("em", "");
                    if (cleanInner.Contains("-"))
                    {
                        string[] parts = cleanInner.Split('-');
                        if (float.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float p1) &&
                            float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float p2))
                        {
                            result = Mathf.Max(0, p1 - p2);
                            return true;
                        }
                    }
                    else if (cleanInner.Contains("+"))
                    {
                        string[] parts = cleanInner.Split('+');
                        if (float.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float p1) &&
                            float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float p2))
                        {
                            result = p1 + p2;
                            return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        private static bool TryParseFloat(string input, out float val)
        {
            val = 0f;
            if (string.IsNullOrWhiteSpace(input)) return false;
            string clean = input.Trim().ToLowerInvariant().Replace("px", "").Replace("pt", "").Replace("rem", "");
            return float.TryParse(clean, NumberStyles.Float, CultureInfo.InvariantCulture, out val);
        }

        private static readonly Dictionary<string, string> NamedCssColors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "powderblue", "#b0e0e6" }, { "aliceblue", "#f0f8ff" }, { "antiquewhite", "#faebd7" }, { "aqua", "#00ffff" },
            { "aquamarine", "#7fffd4" }, { "azure", "#f0ffff" }, { "beige", "#f5f5dc" }, { "bisque", "#ffe4c4" },
            { "black", "#000000" }, { "blanchedalmond", "#ffebcd" }, { "blue", "#0000ff" }, { "blueviolet", "#8a2be2" },
            { "brown", "#a52a2a" }, { "burlywood", "#deb887" }, { "cadetblue", "#5f9ea0" }, { "chartreuse", "#7fff00" },
            { "chocolate", "#d2691e" }, { "coral", "#ff7f50" }, { "cornflowerblue", "#6495ed" }, { "cornsilk", "#fff8dc" },
            { "crimson", "#dc143c" }, { "cyan", "#00ffff" }, { "darkblue", "#00008b" }, { "darkcyan", "#008b8b" },
            { "darkgoldenrod", "#b8860b" }, { "darkgray", "#a9a9a9" }, { "darkgrey", "#a9a9a9" }, { "darkgreen", "#006400" },
            { "darkkhaki", "#bdb76b" }, { "darkmagenta", "#8b008b" }, { "darkolivegreen", "#556b2f" }, { "darkorange", "#ff8c00" },
            { "darkorchid", "#9932cc" }, { "darkred", "#8b0000" }, { "darksalmon", "#e9967a" }, { "darkseagreen", "#8fbc8f" },
            { "darkslateblue", "#483d8b" }, { "darkslategray", "#2f4f4f" }, { "darkturquoise", "#00ced1" }, { "darkviolet", "#9400d3" },
            { "deeppink", "#ff1493" }, { "deepskyblue", "#00bfff" }, { "dimgray", "#696969" }, { "dodgerblue", "#1e90ff" },
            { "firebrick", "#b22222" }, { "floralwhite", "#fffaf0" }, { "forestgreen", "#228b22" }, { "fuchsia", "#ff00ff" },
            { "gainsboro", "#dcdcdc" }, { "ghostwhite", "#f8f8ff" }, { "gold", "#ffd700" }, { "goldenrod", "#daa520" },
            { "gray", "#808080" }, { "green", "#008000" }, { "greenyellow", "#adff2f" }, { "honeydew", "#f0fff0" },
            { "hotpink", "#ff69b4" }, { "indianred", "#cd5c5c" }, { "indigo", "#4b0082" }, { "ivory", "#fffff0" },
            { "khaki", "#f0e68c" }, { "lavender", "#e6e6fa" }, { "lavenderblush", "#fff0f5" }, { "lawngreen", "#7cfc00" },
            { "lemonchiffon", "#fffacd" }, { "lightblue", "#add8e6" }, { "lightcoral", "#f08080" }, { "lightcyan", "#e0ffff" },
            { "lightgoldenrodyellow", "#fafad2" }, { "lightgray", "#d3d3d3" }, { "lightgreen", "#90ee90" }, { "lightpink", "#ffb6c1" },
            { "lightsalmon", "#ffa07a" }, { "lightseagreen", "#20b2aa" }, { "lightskyblue", "#87cefa" }, { "lightslategray", "#778899" },
            { "lightsteelblue", "#b0c4de" }, { "lightyellow", "#ffffe0" }, { "lime", "#00ff00" }, { "limegreen", "#32cd32" },
            { "linen", "#faf0e6" }, { "magenta", "#ff00ff" }, { "maroon", "#800000" }, { "mediumaquamarine", "#66cdaa" },
            { "mediumblue", "#0000cd" }, { "mediumorchid", "#ba55d3" }, { "mediumpurple", "#9370db" }, { "mediumseagreen", "#3cb371" },
            { "mediumslateblue", "#7b68ee" }, { "mediumspringgreen", "#00fa9a" }, { "mediumturquoise", "#48d1cc" },
            { "mediumvioletred", "#c71585" }, { "midnightblue", "#191970" }, { "mintcream", "#f5fffa" }, { "mistyrose", "#ffe4e1" },
            { "moccasin", "#ffe4b5" }, { "navajowhite", "#ffdead" }, { "navy", "#000080" }, { "oldlace", "#fdf5e6" },
            { "olive", "#808000" }, { "olivedrab", "#6b8e23" }, { "orange", "#ffa500" }, { "orangered", "#ff4500" },
            { "orchid", "#da70d6" }, { "palegoldenrod", "#eee8aa" }, { "palegreen", "#98fb98" }, { "paleturquoise", "#afeeee" },
            { "palevioletred", "#db7093" }, { "papayawhip", "#ffefd5" }, { "peachpuff", "#ffdab9" }, { "peru", "#cd853f" },
            { "pink", "#ffc0cb" }, { "plum", "#dda0dd" }, { "purple", "#800080" }, { "rebeccapurple", "#663399" },
            { "red", "#ff0000" }, { "rosybrown", "#bc8f8f" }, { "royalblue", "#4169e1" }, { "saddlebrown", "#8b4513" },
            { "salmon", "#fa8072" }, { "sandybrown", "#f4a460" }, { "seagreen", "#2e8b57" }, { "seashell", "#fff5ee" },
            { "sienna", "#a0522d" }, { "silver", "#c0c0c0" }, { "skyblue", "#87ceeb" }, { "slateblue", "#6a5acd" },
            { "slategray", "#708090" }, { "snow", "#fffafa" }, { "springgreen", "#00ff7f" }, { "steelblue", "#4682b4" },
            { "tan", "#d2b48c" }, { "teal", "#008080" }, { "thistle", "#d8bfd8" }, { "tomato", "#ff6347" },
            { "turquoise", "#40e0d0" }, { "violet", "#ee82ee" }, { "wheat", "#f5deb3" }, { "white", "#ffffff" },
            { "whitesmoke", "#f5f5f5" }, { "yellow", "#ffff00" }, { "yellowgreen", "#9acd32" }
        };

        public static bool ParseColor(string input, out Color color)
        {
            color = Color.clear;
            if (string.IsNullOrWhiteSpace(input)) return false;
            string clean = input.Trim();

            if (clean.StartsWith("rgba(", StringComparison.OrdinalIgnoreCase) && clean.EndsWith(")"))
            {
                string body = clean.Substring(5, clean.Length - 6);
                string[] parts = body.Split(',');
                if (parts.Length == 4)
                {
                    if (float.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float r) &&
                        float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float g) &&
                        float.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float b) &&
                        float.TryParse(parts[3].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float a))
                    {
                        color = new Color(r > 1f ? r / 255f : r, g > 1f ? g / 255f : g, b > 1f ? b / 255f : b, a);
                        return true;
                    }
                }
            }
            else if (clean.StartsWith("rgb(", StringComparison.OrdinalIgnoreCase) && clean.EndsWith(")"))
            {
                string body = clean.Substring(4, clean.Length - 5);
                string[] parts = body.Split(',');
                if (parts.Length == 3)
                {
                    if (float.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float r) &&
                        float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float g) &&
                        float.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float b))
                    {
                        color = new Color(r > 1f ? r / 255f : r, g > 1f ? g / 255f : g, b > 1f ? b / 255f : b, 1f);
                        return true;
                    }
                }
            }

            if (NamedCssColors.TryGetValue(clean, out string hex))
            {
                clean = hex;
            }

            return ColorUtility.TryParseHtmlString(clean.StartsWith("#") ? clean : "#" + clean, out color);
        }

        private static readonly Dictionary<string, Font> _fontCache = new Dictionary<string, Font>(StringComparer.OrdinalIgnoreCase);

        public static Font? GetFontFromFamilyName(string fontName)
        {
            if (string.IsNullOrWhiteSpace(fontName)) return null;

            string cleanName = fontName.Trim('\'', '"', ' ').Replace("+", " ");

            if (_fontCache.TryGetValue(cleanName, out var cachedFont) && cachedFont != null) return cachedFont;
            if (_fontCache.TryGetValue(cleanName.Replace(" ", ""), out cachedFont) && cachedFont != null) return cachedFont;
            if (_fontCache.TryGetValue(cleanName.Replace(" ", "+"), out cachedFont) && cachedFont != null) return cachedFont;

            try
            {
                string osFontName = cleanName;
                if (cleanName.Equals("courier", StringComparison.OrdinalIgnoreCase)) osFontName = "Courier New";
                else if (cleanName.Equals("monospace", StringComparison.OrdinalIgnoreCase)) osFontName = "Consolas";
                else if (cleanName.Equals("serif", StringComparison.OrdinalIgnoreCase)) osFontName = "Times New Roman";
                else if (cleanName.Equals("sans-serif", StringComparison.OrdinalIgnoreCase)) osFontName = "Arial";

                Font font = Font.CreateDynamicFontFromOSFont(osFontName, 14);
                if (font != null)
                {
                    _fontCache[cleanName] = font;
                    return font;
                }
            }
            catch { }

            return null;
        }

        private static readonly Dictionary<string, List<VisualElement>> _elementsAwaitingFont = new Dictionary<string, List<VisualElement>>(StringComparer.OrdinalIgnoreCase);

        public static void RegisterElementAwaitingFont(string fontName, VisualElement ve)
        {
            if (string.IsNullOrWhiteSpace(fontName) || ve == null) return;
            string clean = fontName.Trim('\'', '"', ' ').Replace("+", " ");
            if (!_elementsAwaitingFont.TryGetValue(clean, out var list))
            {
                list = new List<VisualElement>();
                _elementsAwaitingFont[clean] = list;
            }
            if (!list.Contains(ve)) list.Add(ve);
        }

        public static void NotifyElementsAwaitingFont(string fontName, Font font)
        {
            if (string.IsNullOrWhiteSpace(fontName) || font == null) return;
            string clean = fontName.Trim('\'', '"', ' ').Replace("+", " ");

            if (_elementsAwaitingFont.TryGetValue(clean, out var list) && list != null)
            {
                foreach (var ve in list)
                {
                    if (ve != null)
                    {
                        ve.style.unityFont = font;
                        ve.style.unityFontDefinition = FontDefinition.FromFont(font);
                        foreach (var c in ve.Children())
                        {
                            c.style.unityFont = font;
                            c.style.unityFontDefinition = FontDefinition.FromFont(font);
                        }
                        ve.MarkDirtyRepaint();
                    }
                }
                _elementsAwaitingFont.Remove(clean);
            }
        }

        public static async System.Threading.Tasks.Task DownloadAndRegisterFontTtf(string fontFamily, string ttfUrl)
        {
            if (string.IsNullOrWhiteSpace(fontFamily) || string.IsNullOrWhiteSpace(ttfUrl)) return;
            string clean = fontFamily.Trim('\'', '"', ' ').Replace("+", " ");

            if (_fontCache.ContainsKey(clean)) return;

            try
            {
                string cacheDir = System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath, "WebUIFonts");
                if (!System.IO.Directory.Exists(cacheDir)) System.IO.Directory.CreateDirectory(cacheDir);
                string fontFilePath = System.IO.Path.Combine(cacheDir, clean.Replace(" ", "_") + ".ttf");

                if (!System.IO.File.Exists(fontFilePath))
                {
                    using (var www = UnityEngine.Networking.UnityWebRequest.Get(ttfUrl))
                    {
                        var op = www.SendWebRequest();
                        while (!op.isDone) await System.Threading.Tasks.Task.Yield();

                        if (www.result == UnityEngine.Networking.UnityWebRequest.Result.Success && www.downloadHandler.data != null)
                        {
                            System.IO.File.WriteAllBytes(fontFilePath, www.downloadHandler.data);
                        }
                    }
                }

                if (System.IO.File.Exists(fontFilePath))
                {
                    var font = new Font(fontFilePath);
                    if (font != null)
                    {
                        _fontCache[clean] = font;
                        _fontCache[clean.Replace(" ", "")] = font;
                        _fontCache[clean.Replace(" ", "+")] = font;
                        NotifyElementsAwaitingFont(clean, font);
                    }
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[WebUI Font Register Error] {ex.Message} for font: {fontFamily}");
            }
        }

        public static async void DownloadGoogleFontAsync(string fontName, Action<Font?> callback)
        {
            if (string.IsNullOrWhiteSpace(fontName) || callback == null) return;
            string clean = fontName.Trim('\'', '"', ' ');

            if (_fontCache.TryGetValue(clean, out var cachedFont) && cachedFont != null)
            {
                callback(cachedFont);
                return;
            }

            try
            {
                string cacheDir = System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath, "WebUIFonts");
                if (!System.IO.Directory.Exists(cacheDir)) System.IO.Directory.CreateDirectory(cacheDir);
                string fontFilePath = System.IO.Path.Combine(cacheDir, clean + ".ttf");

                if (System.IO.File.Exists(fontFilePath))
                {
                    var loadedFont = new Font(fontFilePath);
                    if (loadedFont != null)
                    {
                        _fontCache[clean] = loadedFont;
                        callback(loadedFont);
                        return;
                    }
                }

                string cssUrl = $"https://fonts.googleapis.com/css2?family={Uri.EscapeDataString(clean)}";
                using (var www = UnityEngine.Networking.UnityWebRequest.Get(cssUrl))
                {
                    www.SetRequestHeader("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
                    var op = www.SendWebRequest();
                    while (!op.isDone) await System.Threading.Tasks.Task.Yield();

                    if (www.result == UnityEngine.Networking.UnityWebRequest.Result.Success && !string.IsNullOrEmpty(www.downloadHandler.text))
                    {
                        string cssText = www.downloadHandler.text;
                        int urlIdx = cssText.IndexOf("url(");
                        if (urlIdx != -1)
                        {
                            int start = urlIdx + 4;
                            int end = cssText.IndexOf(')', start);
                            if (end > start)
                            {
                                string ttfUrl = cssText.Substring(start, end - start).Trim('\'', '"');
                                using (var ttfWww = UnityEngine.Networking.UnityWebRequest.Get(ttfUrl))
                                {
                                    var ttfOp = ttfWww.SendWebRequest();
                                    while (!ttfOp.isDone) await System.Threading.Tasks.Task.Yield();

                                    if (ttfWww.result == UnityEngine.Networking.UnityWebRequest.Result.Success && ttfWww.downloadHandler.data != null)
                                    {
                                        System.IO.File.WriteAllBytes(fontFilePath, ttfWww.downloadHandler.data);
                                        var font = new Font(fontFilePath);
                                        if (font != null)
                                        {
                                            _fontCache[clean] = font;
                                            callback(font);
                                            return;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[WebUI Google Font Warning] Could not fetch Google Font '{fontName}': {ex.Message}");
            }

            callback(null);
        }

        public static Texture2D? GenerateLinearGradientTexture(string gradientStr, int width = 256, int height = 256)
        {
            if (string.IsNullOrWhiteSpace(gradientStr)) return null;

            int openParen = gradientStr.IndexOf('(');
            int closeParen = gradientStr.LastIndexOf(')');
            if (openParen == -1 || closeParen == -1) return null;

            string body = gradientStr.Substring(openParen + 1, closeParen - openParen - 1);
            string[] parts = body.Split(',');
            var colors = new List<Color>();
            float angleDeg = 180f;

            foreach (var part in parts)
            {
                string p = part.Trim();
                if (p.EndsWith("deg"))
                {
                    if (float.TryParse(p.Replace("deg", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float parsedAngle))
                    {
                        angleDeg = parsedAngle;
                    }
                    continue;
                }
                if (p.StartsWith("to "))
                {
                    string dir = p.Substring(3).Trim().ToLowerInvariant();
                    if (dir == "bottom") angleDeg = 180f;
                    else if (dir == "top") angleDeg = 0f;
                    else if (dir == "right") angleDeg = 90f;
                    else if (dir == "left") angleDeg = 270f;
                    continue;
                }

                int spaceIdx = p.IndexOf(' ');
                if (spaceIdx > 0) p = p.Substring(0, spaceIdx).Trim();

                if (ParseColor(p, out Color col))
                {
                    colors.Add(col);
                }
            }

            if (colors.Count == 0) return null;
            if (colors.Count == 1) colors.Add(colors[0]);

            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float rad = (angleDeg - 90f) * Mathf.Deg2Rad;
            float dirX = Mathf.Cos(rad);
            float dirY = -Mathf.Sin(rad);

            for (int y = 0; y < height; y++)
            {
                float normY = (float)y / (height - 1);
                for (int x = 0; x < width; x++)
                {
                    float normX = (float)x / (width - 1);

                    float t;
                    if (Mathf.Abs(angleDeg - 180f) < 1f)
                    {
                        t = 1f - normY;
                    }
                    else if (Mathf.Abs(angleDeg - 0f) < 1f || Mathf.Abs(angleDeg - 360f) < 1f)
                    {
                        t = normY;
                    }
                    else if (Mathf.Abs(angleDeg - 90f) < 1f)
                    {
                        t = normX;
                    }
                    else if (Mathf.Abs(angleDeg - 270f) < 1f)
                    {
                        t = 1f - normX;
                    }
                    else
                    {
                        t = (normX - 0.5f) * dirX + (normY - 0.5f) * dirY + 0.5f;
                    }

                    t = Mathf.Clamp01(t);

                    Color finalColor;
                    if (colors.Count == 2)
                    {
                        finalColor = Color.Lerp(colors[0], colors[1], t);
                    }
                    else
                    {
                        float scaledT = t * (colors.Count - 1);
                        int idx = Mathf.Clamp(Mathf.FloorToInt(scaledT), 0, colors.Count - 2);
                        float localT = scaledT - idx;
                        finalColor = Color.Lerp(colors[idx], colors[idx + 1], localT);
                    }

                    tex.SetPixel(x, y, finalColor);
                }
            }

            tex.Apply();
            return tex;
        }

        public void Dispose()
        {
            IsDirty = false;
        }
    }
}
