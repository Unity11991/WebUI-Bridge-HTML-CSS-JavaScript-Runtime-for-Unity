using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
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

        public static void ApplyStyleToVisualElement(CSSStyleDeclaration cssStyle, VisualElement ve, WebUIBridge.Runtime.Assets.IWebUIAssetLoader? assetLoader = null)
        {
            if (cssStyle == null || ve == null) return;

            // Reset dynamic transform properties if not present in cssStyle
            if (!cssStyle.ContainsKey("transform") && !cssStyle.ContainsKey("scale"))
            {
                ve.style.scale = StyleKeyword.Null;
            }
            if (!cssStyle.ContainsKey("transform") && !cssStyle.ContainsKey("rotate"))
            {
                ve.style.rotate = StyleKeyword.Null;
            }
            if (!cssStyle.ContainsKey("transform") && !cssStyle.ContainsKey("translate") && !cssStyle.ContainsKey("translatex") && !cssStyle.ContainsKey("translatey"))
            {
                ve.style.translate = StyleKeyword.Null;
            }
            if (!cssStyle.ContainsKey("background") && !cssStyle.ContainsKey("background-color"))
            {
                ve.style.backgroundColor = StyleKeyword.Null;
            }
            if (!cssStyle.ContainsKey("font-size"))
            {
                ResetFontSizeOnVisualElementAndChildren(ve);
            }
            if (!cssStyle.ContainsKey("font-family"))
            {
                ResetFontOnVisualElementAndChildren(ve);
            }
            if (!cssStyle.ContainsKey("font-style") && !cssStyle.ContainsKey("font-weight"))
            {
                ve.style.unityFontStyleAndWeight = StyleKeyword.Null;
            }

            foreach (var kvp in cssStyle.Properties)
            {
                string prop = kvp.Key;
                string val = kvp.Value;

                ApplySingleProperty(prop, val, ve, assetLoader);
            }

            ApplyBoxSizing(cssStyle, ve);
        }

        private static void ApplySingleProperty(string prop, string val, VisualElement ve, WebUIBridge.Runtime.Assets.IWebUIAssetLoader? assetLoader = null)
        {
            IStyle s = ve.style;
            if (string.IsNullOrWhiteSpace(prop)) return;
            prop = prop.ToLowerInvariant().Trim();
            val = val?.Trim() ?? "";

            if (prop.StartsWith("-webkit-")) prop = prop.Substring(8);
            else if (prop.StartsWith("-ms-")) prop = prop.Substring(4);
            else if (prop.StartsWith("-moz-")) prop = prop.Substring(5);

            switch (prop)
            {
                // Display & Layout
                case "display":
                    if (val == "none") s.display = DisplayStyle.None;
                    else if (val == "flex" || val == "inline-flex")
                    {
                        s.display = DisplayStyle.Flex;
                        s.flexDirection = FlexDirection.Row;
                    }
                    else if (val == "block") s.display = DisplayStyle.Flex;
                    else if (val == "inline-block")
                    {
                        s.display = DisplayStyle.Flex;
                        s.alignSelf = Align.FlexStart;
                        s.flexShrink = 0f;
                        s.flexGrow = 0f;
                        if (ve != null && ve.parent != null)
                        {
                            ve.parent.style.flexDirection = FlexDirection.Row;
                            ve.parent.style.flexWrap = Wrap.Wrap;
                            ve.parent.style.alignItems = Align.FlexStart;
                        }
                    }
                    else if (val == "grid" || val == "inline-grid")
                    {
                        s.display = DisplayStyle.Flex;
                        s.flexDirection = FlexDirection.Row;
                        s.flexWrap = Wrap.Wrap;
                        s.width = Length.Percent(100);
                    }
                    break;

                case "grid-template-columns":
                    s.display = DisplayStyle.Flex;
                    s.flexDirection = FlexDirection.Row;
                    s.flexWrap = Wrap.Wrap;
                    s.width = Length.Percent(100);
                    if (ve != null)
                    {
                        ApplyGridColumnsToChildren(ve, val);
                    }
                    break;

                case "grid-template-rows":
                    break;

                case "gap":
                case "grid-gap":
                case "column-gap":
                case "grid-column-gap":
                case "row-gap":
                case "grid-row-gap":
                    if (TryParseLength(val, out Length gapLen) && ve != null)
                    {
                        for (int i = 1; i < ve.childCount; i++)
                        {
                            ve[i].style.marginLeft = gapLen;
                        }
                    }
                    break;

                case "visibility":
                    if (val == "hidden" || val == "collapse")
                    {
                        s.visibility = Visibility.Hidden;
                        s.display = DisplayStyle.None;
                    }
                    else if (val == "visible")
                    {
                        s.visibility = Visibility.Visible;
                        s.display = DisplayStyle.Flex;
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

                // Flex Shorthand & Grow / Shrink / Basis
                case "flex":
                    if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float fVal))
                    {
                        s.flexGrow = fVal;
                        s.flexShrink = 1f;
                    }
                    else
                    {
                        ParseFlexShorthand(val, out float fGrow, out float fShrink, out Length fBasis, out bool hasB);
                        s.flexGrow = fGrow;
                        s.flexShrink = fShrink;
                        if (hasB) s.flexBasis = fBasis;
                    }
                    break;

                case "flex-grow":
                    if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float grow))
                        s.flexGrow = grow;
                    break;

                case "flex-shrink":
                    if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float shrink))
                        s.flexShrink = shrink;
                    break;

                case "flex-basis":
                    if (TryParseLength(val, out Length basis))
                        s.flexBasis = basis;
                    break;

                // Dimensions
                case "width":
                    if (val == "inherit" && ve?.parent != null) s.width = ve.parent.style.width;
                    else if (val == "initial" || val == "auto" || val == "fit-content" || val == "max-content" || val == "min-content") s.width = StyleKeyword.Auto;
                    else if (TryParseLength(val, out Length w)) s.width = w;
                    break;

                case "height":
                    if (val == "inherit" && ve?.parent != null) s.height = ve.parent.style.height;
                    else if (val == "initial" || val == "auto" || val == "fit-content" || val == "max-content" || val == "min-content") s.height = StyleKeyword.Auto;
                    else if (TryParseLength(val, out Length h)) s.height = h;
                    break;

                case "min-width":
                    if (val == "inherit" && ve?.parent != null) s.minWidth = ve.parent.style.minWidth;
                    else if (val == "initial" || val == "auto" || val == "fit-content" || val == "max-content" || val == "min-content") s.minWidth = StyleKeyword.Auto;
                    else if (val == "none") s.minWidth = StyleKeyword.None;
                    else if (TryParseLength(val, out Length minW)) s.minWidth = minW;
                    break;

                case "min-height":
                    if (val == "inherit" && ve?.parent != null) s.minHeight = ve.parent.style.minHeight;
                    else if (val == "initial" || val == "auto" || val == "fit-content" || val == "max-content" || val == "min-content") s.minHeight = StyleKeyword.Auto;
                    else if (val == "none") s.minHeight = StyleKeyword.None;
                    else if (TryParseLength(val, out Length minH)) s.minHeight = minH;
                    break;

                case "max-width":
                    if (val == "inherit" && ve?.parent != null) s.maxWidth = ve.parent.style.maxWidth;
                    else if (val == "initial" || val == "none") s.maxWidth = StyleKeyword.None;
                    else if (val == "auto" || val == "fit-content" || val == "max-content" || val == "min-content") s.maxWidth = StyleKeyword.Auto;
                    else if (TryParseLength(val, out Length maxW)) s.maxWidth = maxW;
                    break;

                case "max-height":
                    if (val == "inherit" && ve?.parent != null) s.maxHeight = ve.parent.style.maxHeight;
                    else if (val == "initial" || val == "none") s.maxHeight = StyleKeyword.None;
                    else if (val == "auto" || val == "fit-content" || val == "max-content" || val == "min-content") s.maxHeight = StyleKeyword.Auto;
                    else if (TryParseLength(val, out Length maxH)) s.maxHeight = maxH;
                    break;

                // Margins & Padding
                case "margin":
                    ApplyFourSidesMargin(s, val, (t, r, b, l) => { s.marginTop = t; s.marginRight = r; s.marginBottom = b; s.marginLeft = l; }, ve);
                    break;
                case "margin-top":
                    if (val == "inherit" && ve?.parent != null) s.marginTop = ve.parent.style.marginTop;
                    else if (val == "auto") s.marginTop = StyleKeyword.Auto;
                    else if (TryParseLength(val, out Length mt)) s.marginTop = mt;
                    break;
                case "margin-bottom":
                    if (val == "inherit" && ve?.parent != null) s.marginBottom = ve.parent.style.marginBottom;
                    else if (val == "auto") s.marginBottom = StyleKeyword.Auto;
                    else if (TryParseLength(val, out Length mb)) s.marginBottom = mb;
                    break;
                case "margin-left":
                    if (val == "inherit" && ve?.parent != null) s.marginLeft = ve.parent.style.marginLeft;
                    else if (val == "auto")
                    {
                        s.marginLeft = StyleKeyword.Auto;
                        if (s.marginRight.keyword == StyleKeyword.Auto) s.alignSelf = Align.Center;
                        else s.alignSelf = Align.FlexEnd;
                    }
                    else if (TryParseLength(val, out Length ml)) s.marginLeft = ml;
                    break;
                case "margin-right":
                    if (val == "inherit" && ve?.parent != null) s.marginRight = ve.parent.style.marginRight;
                    else if (val == "auto")
                    {
                        s.marginRight = StyleKeyword.Auto;
                        if (s.marginLeft.keyword == StyleKeyword.Auto) s.alignSelf = Align.Center;
                        else s.alignSelf = Align.FlexStart;
                    }
                    else if (TryParseLength(val, out Length mr)) s.marginRight = mr;
                    break;

                case "padding":
                    ApplyFourSidesPadding(s, val, (t, r, b, l) => { s.paddingTop = t; s.paddingRight = r; s.paddingBottom = b; s.paddingLeft = l; }, ve);
                    break;
                case "padding-top":
                    if (val == "inherit" && ve?.parent != null) s.paddingTop = ve.parent.style.paddingTop;
                    else if (TryParseLength(val, out Length pt)) s.paddingTop = (pt.value < 0) ? (pt.unit == LengthUnit.Percent ? Length.Percent(0) : 0f) : pt;
                    break;
                case "padding-bottom":
                    if (val == "inherit" && ve?.parent != null) s.paddingBottom = ve.parent.style.paddingBottom;
                    else if (TryParseLength(val, out Length pb)) s.paddingBottom = (pb.value < 0) ? (pb.unit == LengthUnit.Percent ? Length.Percent(0) : 0f) : pb;
                    break;
                case "padding-left":
                    if (val == "inherit" && ve?.parent != null) s.paddingLeft = ve.parent.style.paddingLeft;
                    else if (TryParseLength(val, out Length pl)) s.paddingLeft = (pl.value < 0) ? (pl.unit == LengthUnit.Percent ? Length.Percent(0) : 0f) : pl;
                    break;
                case "padding-right":
                    if (val == "inherit" && ve?.parent != null) s.paddingRight = ve.parent.style.paddingRight;
                    else if (TryParseLength(val, out Length pr)) s.paddingRight = (pr.value < 0) ? (pr.unit == LengthUnit.Percent ? Length.Percent(0) : 0f) : pr;
                    break;

                case "box-sizing":
                    // Stored in CSSStyleDeclaration for box-sizing engine calculation
                    break;

                case "border-collapse":
                    // Handled during table layout and cell border rendering
                    break;

                // Float & Overflow
                case "float":
                    if (val == "left" || val == "inline-start")
                    {
                        s.alignSelf = Align.FlexStart;
                        s.flexShrink = 0f;
                        s.flexGrow = 0f;
                        if (ve != null && ve.parent != null)
                        {
                            ve.parent.style.flexDirection = FlexDirection.Row;
                            ve.parent.style.flexWrap = Wrap.Wrap;
                            ve.parent.style.alignItems = Align.FlexStart;
                        }
                    }
                    else if (val == "right" || val == "inline-end")
                    {
                        s.alignSelf = Align.FlexEnd;
                        s.flexShrink = 0f;
                        s.flexGrow = 0f;
                        if (ve != null && ve.parent != null)
                        {
                            ve.parent.style.flexDirection = FlexDirection.Row;
                            ve.parent.style.flexWrap = Wrap.Wrap;
                            ve.parent.style.alignItems = Align.FlexStart;
                        }
                    }
                    break;

                case "overflow":
                case "overflow-x":
                case "overflow-y":
                    if (val == "hidden" || val == "clip") s.overflow = Overflow.Hidden;
                    else if (val == "visible") s.overflow = Overflow.Visible;
                    break;

                case "cursor":
                    if (ve != null)
                    {
                        ve.userData = val;
                    }
                    break;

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
                    else if (val.Contains("url("))
                    {
                        string imgUrl = ExtractUrlFromCss(val);
                        if (!string.IsNullOrEmpty(imgUrl))
                        {
                            Texture2D? tex = LoadTextureFromUrlOrPath(imgUrl, assetLoader);
                            if (tex != null)
                            {
                                s.backgroundImage = tex;
                                if (ve != null)
                                {
                                    ve.style.backgroundImage = tex;
                                }
                            }
                        }
                    }
                    else if (ParseColor(val, out Color bgVal))
                    {
                        s.backgroundColor = bgVal;
                    }
                    break;

                case "background-size":
                    if (val == "cover") s.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop;
                    else if (val == "contain") s.unityBackgroundScaleMode = ScaleMode.ScaleToFit;
                    else if (val == "stretch" || val == "100% 100%") s.unityBackgroundScaleMode = ScaleMode.StretchToFill;
                    break;

                case "background-repeat":
                    if (ve != null) ApplyBackgroundRepeat(ve, val);
                    break;

                case "background-attachment":
                    // Stored in CSSStyleDeclaration for background positioning engine
                    break;

                case "background-position":
                case "background-position-x":
                case "background-position-y":
                    if (ve != null) ApplyBackgroundPosition(ve, prop, val);
                    break;

                case "background-color":
                    if (val == "inherit" && ve?.parent != null) s.backgroundColor = ve.parent.style.backgroundColor;
                    else if (val == "initial" || val == "transparent") s.backgroundColor = Color.clear;
                    else if (ParseColor(val, out Color bg)) s.backgroundColor = bg;
                    break;

                case "color":
                    if (val == "inherit" && ve?.parent != null)
                    {
                        Color pCol = ve.parent.style.color.keyword == StyleKeyword.Undefined ? ve.parent.style.color.value : new Color(0.12f, 0.12f, 0.12f, 1f);
                        s.color = pCol;
                        if (ve != null) SetColorOnVisualElementAndChildren(ve, pCol);
                    }
                    else if (val == "initial")
                    {
                        Color initCol = new Color(0.12f, 0.12f, 0.12f, 1f);
                        s.color = initCol;
                        if (ve != null) SetColorOnVisualElementAndChildren(ve, initCol);
                    }
                    else if (ParseColor(val, out Color textCol))
                    {
                        s.color = textCol;
                        if (ve != null) SetColorOnVisualElementAndChildren(ve, textCol);
                    }
                    break;

                case "opacity":
                    if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float op)) s.opacity = op;
                    break;

                case "font":
                    ApplyFontShorthand(val, ve, assetLoader);
                    break;

                case "font-family":
                    Font? fontAsset = WebUIBridge.Runtime.Fonts.WebUIFontEngine.GetFontOrDownload(val, loadedFont =>
                    {
                        if (loadedFont != null && ve != null)
                        {
                            ApplyFontToElementAndChildren(ve, loadedFont);
                        }
                    });

                    if (fontAsset != null && ve != null)
                    {
                        ApplyFontToElementAndChildren(ve, fontAsset);
                    }
                    break;

                case "font-size":
                    if (TryParseFontSize(val, out float fontSzPx))
                    {
                        s.fontSize = fontSzPx;
                        if (ve != null) SetFontSizeOnVisualElementAndChildren(ve, fontSzPx);
                    }
                    break;

                case "font-style":
                    if (ve != null) UpdateFontStyleAndWeight(ve, styleVal: val);
                    break;

                case "font-weight":
                    if (ve != null) UpdateFontStyleAndWeight(ve, weightVal: val);
                    break;

                case "font-width":
                case "font-stretch":
                    break;

                case "font-variant":
                case "font-variant-caps":
                    if (val.Contains("small-caps") && ve != null)
                    {
                        if (ve is Label lCaps) lCaps.text = lCaps.text.ToUpperInvariant();
                        SetStyleOnChildren(ve, c => { if (c is Label childL) childL.text = childL.text.ToUpperInvariant(); });
                    }
                    break;

                case "font-palette":
                    if (ve != null && !string.IsNullOrWhiteSpace(val))
                    {
                        if (val.Contains("blue") || val == "2")
                        {
                            SetColorOnVisualElementAndChildren(ve, new Color(0.25f, 0.77f, 1.0f));
                        }
                        else if (val.Contains("grey") || val.Contains("gray") || val == "3")
                        {
                            SetColorOnVisualElementAndChildren(ve, new Color(0.6f, 0.65f, 0.75f));
                        }
                        else if (ParseColor(val, out Color palCol))
                        {
                            SetColorOnVisualElementAndChildren(ve, palCol);
                        }
                    }
                    break;

                case "font-variant-alternates":
                case "font-variant-east-asian":
                case "font-variant-emoji":
                case "font-variant-ligatures":
                case "font-variant-numeric":
                case "font-variant-position":
                case "font-feature-settings":
                case "font-variation-settings":
                case "font-kerning":
                case "font-language-override":
                case "font-optical-sizing":
                case "font-size-adjust":
                case "font-synthesis":
                case "font-synthesis-position":
                case "font-synthesis-small-caps":
                case "font-synthesis-style":
                case "font-synthesis-weight":
                    break;

                case "text-align":
                    if (val == "center")
                    {
                        s.unityTextAlign = TextAnchor.MiddleCenter;
                        s.alignItems = Align.Center;
                        if (ve is Label lTa) lTa.style.unityTextAlign = TextAnchor.MiddleCenter;
                        if (ve != null)
                        {
                            foreach (var c in ve.Children())
                            {
                                if (c is Label childL) childL.style.unityTextAlign = TextAnchor.MiddleCenter;
                                else if (c != null) c.style.alignItems = Align.Center;
                            }
                        }
                    }
                    else if (val == "right" || val == "end")
                    {
                        s.unityTextAlign = TextAnchor.MiddleRight;
                        s.alignItems = Align.FlexEnd;
                        if (ve is Label lTa) lTa.style.unityTextAlign = TextAnchor.MiddleRight;
                        if (ve != null)
                        {
                            foreach (var c in ve.Children())
                            {
                                if (c is Label childL) childL.style.unityTextAlign = TextAnchor.MiddleRight;
                                else if (c != null) c.style.alignItems = Align.FlexEnd;
                            }
                        }
                    }
                    else if (val == "left" || val == "start" || val == "justify")
                    {
                        s.unityTextAlign = TextAnchor.MiddleLeft;
                        s.alignItems = Align.FlexStart;
                        if (ve is Label lTa) lTa.style.unityTextAlign = TextAnchor.MiddleLeft;
                        if (ve != null)
                        {
                            foreach (var c in ve.Children())
                            {
                                if (c is Label childL) childL.style.unityTextAlign = TextAnchor.MiddleLeft;
                                else if (c != null) c.style.alignItems = Align.FlexStart;
                            }
                        }
                    }
                    break;

                case "text-align-last":
                    if (val == "center")
                    {
                        if (ve is Label lTal) lTal.style.unityTextAlign = TextAnchor.MiddleCenter;
                        if (ve != null) SetStyleOnChildren(ve, v => { if (v is Label l) l.style.unityTextAlign = TextAnchor.MiddleCenter; });
                    }
                    else if (val == "right" || val == "end")
                    {
                        if (ve is Label lTal) lTal.style.unityTextAlign = TextAnchor.MiddleRight;
                        if (ve != null) SetStyleOnChildren(ve, v => { if (v is Label l) l.style.unityTextAlign = TextAnchor.MiddleRight; });
                    }
                    else if (val == "left" || val == "start" || val == "justify" || val == "auto")
                    {
                        if (ve is Label lTal) lTal.style.unityTextAlign = TextAnchor.MiddleLeft;
                        if (ve != null) SetStyleOnChildren(ve, v => { if (v is Label l) l.style.unityTextAlign = TextAnchor.MiddleLeft; });
                    }
                    break;

                case "vertical-align":
                    if (val == "baseline" || val == "auto")
                    {
                        s.alignSelf = Align.Auto;
                    }
                    else if (val == "middle" || val == "central")
                    {
                        s.alignSelf = Align.Center;
                    }
                    else if (val == "top" || val == "text-top")
                    {
                        s.alignSelf = Align.FlexStart;
                    }
                    else if (val == "bottom" || val == "text-bottom")
                    {
                        s.alignSelf = Align.FlexEnd;
                    }
                    else if (val == "sub")
                    {
                        s.alignSelf = Align.FlexEnd;
                        if (ve != null) ve.style.marginTop = 4;
                    }
                    else if (val == "super")
                    {
                        s.alignSelf = Align.FlexStart;
                        if (ve != null) ve.style.marginTop = -4;
                    }
                    else if (TryParseLength(val, out Length valLen))
                    {
                        if (ve != null) ve.style.marginTop = -valLen.value;
                    }
                    break;

                case "text-decoration":
                    if (ve != null)
                    {
                        s.alignSelf = Align.FlexStart;
                        ParseTextDecorationShorthand(val, out string decLine, out string decColStr, out string decStyleStr, out string decThickStr);
                        if (string.IsNullOrEmpty(decLine)) decLine = val;

                        if (decLine == "none")
                        {
                            s.borderTopWidth = 0f;
                            s.borderBottomWidth = 0f;
                            if (ve is Label lNoDec) lNoDec.text = lNoDec.text.Replace("<s>", "").Replace("</s>", "").Replace("<u>", "").Replace("</u>", "");
                            SetStyleOnChildren(ve, child => { if (child is Label cL) cL.text = cL.text.Replace("<s>", "").Replace("</s>", "").Replace("<u>", "").Replace("</u>", ""); });
                        }
                        else
                        {
                            Color decColor = ve.style.color.keyword != StyleKeyword.Null ? ve.style.color.value : Color.black;
                            if (!string.IsNullOrEmpty(decColStr) && ParseColor(decColStr, out Color pCol))
                            {
                                decColor = pCol;
                            }

                            float thickPx = 1f;
                            if (!string.IsNullOrEmpty(decThickStr) && TryParseLength(decThickStr, out Length tLen))
                            {
                                thickPx = tLen.unit == LengthUnit.Percent ? (ve.style.fontSize.value.value > 0 ? ve.style.fontSize.value.value * (tLen.value / 100f) : tLen.value) : tLen.value;
                            }

                            string dStyle = string.IsNullOrEmpty(decStyleStr) ? "solid" : decStyleStr;

                            if (decLine.Contains("overline"))
                            {
                                s.borderTopWidth = thickPx;
                                s.borderTopColor = decColor;
                                ApplyBorderStyle(s, "top", dStyle, ve);
                            }
                            if (decLine.Contains("underline"))
                            {
                                s.borderBottomWidth = thickPx;
                                s.borderBottomColor = decColor;
                                ApplyBorderStyle(s, "bottom", dStyle, ve);
                            }
                            if (decLine.Contains("line-through") || decLine.Contains("strikethrough"))
                            {
                                if (ve is Label lStrikethrough && !lStrikethrough.text.Contains("<s>"))
                                {
                                    lStrikethrough.text = $"<s>{lStrikethrough.text}</s>";
                                }
                                SetStyleOnChildren(ve, child =>
                                {
                                    if (child is Label cLabel && !cLabel.text.Contains("<s>"))
                                    {
                                        cLabel.text = $"<s>{cLabel.text}</s>";
                                    }
                                });
                            }
                        }
                    }
                    break;

                case "text-decoration-line":
                    if (ve != null)
                    {
                        s.alignSelf = Align.FlexStart;
                        if (val == "none")
                        {
                            s.borderTopWidth = 0f;
                            s.borderBottomWidth = 0f;
                            if (ve is Label lNoDec) lNoDec.text = lNoDec.text.Replace("<s>", "").Replace("</s>", "").Replace("<u>", "").Replace("</u>", "");
                            SetStyleOnChildren(ve, child => { if (child is Label cL) cL.text = cL.text.Replace("<s>", "").Replace("</s>", "").Replace("<u>", "").Replace("</u>", ""); });
                        }
                        else
                        {
                            Color decCol = ve.style.color.keyword != StyleKeyword.Null ? ve.style.color.value : Color.black;
                            if (val.Contains("overline"))
                            {
                                s.borderTopWidth = s.borderTopWidth.value > 0 ? s.borderTopWidth.value : 1f;
                                s.borderTopColor = decCol;
                            }
                            if (val.Contains("underline"))
                            {
                                s.borderBottomWidth = s.borderBottomWidth.value > 0 ? s.borderBottomWidth.value : 1f;
                                s.borderBottomColor = decCol;
                            }
                            if (val.Contains("line-through") || val.Contains("strikethrough"))
                            {
                                if (ve is Label lStrikethrough && !lStrikethrough.text.Contains("<s>"))
                                {
                                    lStrikethrough.text = $"<s>{lStrikethrough.text}</s>";
                                }
                                SetStyleOnChildren(ve, child =>
                                {
                                    if (child is Label cLabel && !cLabel.text.Contains("<s>"))
                                    {
                                        cLabel.text = $"<s>{cLabel.text}</s>";
                                    }
                                });
                            }
                        }
                    }
                    break;

                case "text-decoration-color":
                    if (ve != null && ParseColor(val, out Color parsedDecColor))
                    {
                        if (s.borderBottomWidth.value <= 0 && s.borderTopWidth.value <= 0)
                        {
                            s.borderBottomWidth = 1f;
                        }
                        s.borderTopColor = parsedDecColor;
                        s.borderBottomColor = parsedDecColor;
                    }
                    break;

                case "text-decoration-style":
                    if (ve != null)
                    {
                        s.alignSelf = Align.FlexStart;
                        if (s.borderTopWidth.value <= 0 && s.borderBottomWidth.value <= 0)
                        {
                            s.borderBottomWidth = 1f;
                        }
                        if (s.borderTopWidth.value > 0) ApplyBorderStyle(s, "top", val, ve);
                        if (s.borderBottomWidth.value > 0) ApplyBorderStyle(s, "bottom", val, ve);
                    }
                    break;

                case "text-decoration-thickness":
                    if (ve != null)
                    {
                        float thickVal = 1f;
                        if (val != "auto" && val != "from-font" && TryParseLength(val, out Length decThickLen))
                        {
                            thickVal = decThickLen.unit == LengthUnit.Percent ? (ve.style.fontSize.value.value > 0 ? ve.style.fontSize.value.value * (decThickLen.value / 100f) : decThickLen.value) : decThickLen.value;
                        }
                        if (s.borderTopWidth.value > 0) s.borderTopWidth = thickVal;
                        if (s.borderBottomWidth.value > 0 || s.borderTopWidth.value <= 0) s.borderBottomWidth = thickVal;
                    }
                    break;

                case "direction":
                    if (val == "rtl")
                    {
                        s.flexDirection = FlexDirection.RowReverse;
                        s.unityTextAlign = TextAnchor.MiddleRight;
                        if (ve is Label lDir) lDir.style.unityTextAlign = TextAnchor.MiddleRight;
                    }
                    else if (val == "ltr")
                    {
                        s.flexDirection = FlexDirection.Row;
                    }
                    break;

                case "unicode-bidi":
                    if (val == "bidi-override" || val == "isolate-override")
                    {
                        if (ve is Label lBidi) lBidi.style.whiteSpace = WhiteSpace.Normal;
                    }
                    break;

                case "text-shadow":
                    if (ve != null && !string.IsNullOrWhiteSpace(val))
                    {
                        ApplyTextShadowToElement(ve, val);
                    }
                    break;

                case "border-radius":
                    ApplyFourSidesBorderRadius(s, val);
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

                case "border":
                    ApplyBorderShorthand(s, "all", val, ve);
                    break;
                case "border-top":
                    ApplyBorderShorthand(s, "top", val, ve);
                    break;
                case "border-right":
                    ApplyBorderShorthand(s, "right", val, ve);
                    break;
                case "border-bottom":
                    ApplyBorderShorthand(s, "bottom", val, ve);
                    break;
                case "border-left":
                    ApplyBorderShorthand(s, "left", val, ve);
                    break;

                case "border-style":
                    ApplyFourSidesBorderStyle(s, val, ve);
                    break;
                case "border-top-style":
                    ApplyBorderStyle(s, "top", val, ve);
                    break;
                case "border-right-style":
                    ApplyBorderStyle(s, "right", val, ve);
                    break;
                case "border-bottom-style":
                    ApplyBorderStyle(s, "bottom", val, ve);
                    break;
                case "border-left-style":
                    ApplyBorderStyle(s, "left", val, ve);
                    break;

                case "border-color":
                    ApplyFourSidesColor(s, val, ve);
                    break;
                case "border-top-color":
                    if (ParseColor(val, out Color btc)) s.borderTopColor = btc;
                    break;
                case "border-right-color":
                    if (ParseColor(val, out Color brc)) s.borderRightColor = brc;
                    break;
                case "border-bottom-color":
                    if (ParseColor(val, out Color bbc)) s.borderBottomColor = bbc;
                    break;
                case "border-left-color":
                    if (ParseColor(val, out Color blc)) s.borderLeftColor = blc;
                    break;

                case "border-width":
                    ApplyFourSidesFloat(s, val, (t, r, b, l) => { s.borderTopWidth = t; s.borderRightWidth = r; s.borderBottomWidth = b; s.borderLeftWidth = l; }, ve);
                    break;
                case "border-top-width":
                    if (TryParseFloat(val, out float btw)) s.borderTopWidth = btw;
                    break;
                case "border-right-width":
                    if (TryParseFloat(val, out float brw)) s.borderRightWidth = brw;
                    break;
                case "border-bottom-width":
                    if (TryParseFloat(val, out float bbw)) s.borderBottomWidth = bbw;
                    break;
                case "border-left-width":
                    if (TryParseFloat(val, out float blw)) s.borderLeftWidth = blw;
                    break;

                // Outline Engine
                case "outline":
                    ApplyOutlineShorthand(s, val, ve);
                    break;
                case "outline-color":
                    if (ve != null && ParseOutlineColor(val, ve, out Color oc)) WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(ve).Color = oc;
                    break;
                case "outline-width":
                    if (ve != null && TryParseOutlineWidth(val, out float ow)) WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(ve).Width = ow;
                    break;
                case "outline-offset":
                    if (ve != null && TryParseOutlineWidth(val, out float oo)) WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(ve).Offset = oo;
                    break;
                case "outline-style":
                    if (ve != null) WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(ve).Style = val;
                    break;

                // Text Spacing & Wrap Engine
                case "letter-spacing":
                    if (TryParseLength(val, out Length ls))
                    {
                        s.letterSpacing = ls;
                        if (ve != null) SetStyleOnChildren(ve, v => v.style.letterSpacing = ls);
                    }
                    break;
                case "word-spacing":
                    if (TryParseLength(val, out Length ws))
                    {
                        s.wordSpacing = ws;
                        if (ve != null) SetStyleOnChildren(ve, v => v.style.wordSpacing = ws);
                    }
                    break;
                case "text-indent":
                    if (TryParseLength(val, out Length ti))
                    {
                        if (ti.value < 0)
                        {
                            if (ve is Label lTiNeg) lTiNeg.style.marginLeft = ti;
                            else if (ve != null) ve.style.marginLeft = ti;
                        }
                        else
                        {
                            if (ve is Label lTi) lTi.style.paddingLeft = ti;
                            else if (ve != null) ve.style.paddingLeft = ti;
                        }
                    }
                    break;

                case "text-transform":
                    if (ve != null)
                    {
                        if (ve is Label lTt) lTt.text = ApplyTextTransform(lTt.text, val);
                        SetStyleOnChildren(ve, child => { if (child is Label cLabel) cLabel.text = ApplyTextTransform(cLabel.text, val); });
                    }
                    break;

                case "text-overflow":
                    if (val == "ellipsis") s.textOverflow = TextOverflow.Ellipsis;
                    else if (val == "clip") s.textOverflow = TextOverflow.Clip;
                    break;

                case "word-break":
                case "overflow-wrap":
                case "word-wrap":
                    if (val == "break-all" || val == "break-word" || val == "anywhere")
                    {
                        s.whiteSpace = WhiteSpace.Normal;
                        if (ve != null) SetStyleOnChildren(ve, v => v.style.whiteSpace = WhiteSpace.Normal);
                    }
                    break;

                case "white-space":
                    if (val == "nowrap")
                    {
                        s.whiteSpace = WhiteSpace.NoWrap;
                        if (ve is Label lWs) lWs.style.whiteSpace = WhiteSpace.NoWrap;
                        if (ve != null) SetStyleOnChildren(ve, v => v.style.whiteSpace = WhiteSpace.NoWrap);
                    }
                    else if (val == "normal" || val == "pre" || val == "pre-wrap" || val == "pre-line" || val == "break-spaces")
                    {
                        s.whiteSpace = WhiteSpace.Normal;
                        if (ve is Label lWs) lWs.style.whiteSpace = WhiteSpace.Normal;
                        if (ve != null) SetStyleOnChildren(ve, v => v.style.whiteSpace = WhiteSpace.Normal);
                    }
                    break;
                case "line-height":
                    if (val == "normal")
                    {
                        s.unityParagraphSpacing = 0f;
                        if (ve != null) SetStyleOnChildren(ve, v => v.style.unityParagraphSpacing = 0f);
                    }
                    else if (TryParseFloat(val, out float lh))
                    {
                        s.unityParagraphSpacing = lh;
                        if (ve != null) SetStyleOnChildren(ve, v => v.style.unityParagraphSpacing = lh);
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

                case "transform":
                    ParseAndApplyTransform(val, s);
                    break;

                case "translate":
                case "translatex":
                case "translatey":
                    ParseAndApplyTransform($"translate({val})", s);
                    break;
            }
        }

        private static void ParseAndApplyTransform(string val, IStyle s)
        {
            if (string.IsNullOrWhiteSpace(val) || val == "none")
            {
                s.scale = StyleKeyword.Null;
                s.rotate = StyleKeyword.Null;
                s.translate = StyleKeyword.Null;
                return;
            }

            // scale(1.05) or scale(1.1, 1.2)
            var scaleMatch = Regex.Match(val, @"scale\(\s*([0-9\.\-]+)(?:\s*,\s*([0-9\.\-]+))?\s*\)", RegexOptions.IgnoreCase);
            if (scaleMatch.Success)
            {
                float sx = 1f;
                float sy = 1f;
                if (float.TryParse(scaleMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out sx))
                {
                    sy = sx;
                    if (scaleMatch.Groups[2].Success && float.TryParse(scaleMatch.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsedSy))
                    {
                        sy = parsedSy;
                    }
                    s.scale = new Scale(new Vector3(sx, sy, 1f));
                }
            }

            // scaleX(1.1)
            var scaleXMatch = Regex.Match(val, @"scaleX\(\s*([0-9\.\-]+)\s*\)", RegexOptions.IgnoreCase);
            if (scaleXMatch.Success)
            {
                if (float.TryParse(scaleXMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float sxOnly))
                {
                    s.scale = new Scale(new Vector3(sxOnly, 1f, 1f));
                }
            }

            // scaleY(1.1)
            var scaleYMatch = Regex.Match(val, @"scaleY\(\s*([0-9\.\-]+)\s*\)", RegexOptions.IgnoreCase);
            if (scaleYMatch.Success)
            {
                if (float.TryParse(scaleYMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float syOnly))
                {
                    s.scale = new Scale(new Vector3(1f, syOnly, 1f));
                }
            }

            // rotate(45deg) or rotate(1.5rad)
            var rotMatch = Regex.Match(val, @"rotate\(\s*([0-9\.\-]+)(deg|rad|turn|grad)?\s*\)", RegexOptions.IgnoreCase);
            if (rotMatch.Success)
            {
                if (float.TryParse(rotMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float rVal))
                {
                    string unit = rotMatch.Groups[2].Value.ToLowerInvariant();
                    float deg = rVal;
                    if (unit == "rad") deg = rVal * (180f / Mathf.PI);
                    else if (unit == "turn") deg = rVal * 360f;
                    else if (unit == "grad") deg = rVal * 0.9f;
                    s.rotate = new Rotate(Angle.Degrees(deg));
                }
            }

            // translate(10px, 20px) or translateX(10px) or translateY(20px)
            var transMatch = Regex.Match(val, @"translate\(\s*([0-9\.\-]+)(?:px)?(?:\s*,\s*([0-9\.\-]+)(?:px)?)?\s*\)", RegexOptions.IgnoreCase);
            if (transMatch.Success)
            {
                if (float.TryParse(transMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float tx))
                {
                    float ty = 0f;
                    if (transMatch.Groups[2].Success && float.TryParse(transMatch.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsedTy))
                    {
                        ty = parsedTy;
                    }
                    s.translate = new Translate(tx, ty, 0f);
                }
            }

            var transXMatch = Regex.Match(val, @"translateX\(\s*([0-9\.\-]+)(?:px)?\s*\)", RegexOptions.IgnoreCase);
            if (transXMatch.Success)
            {
                if (float.TryParse(transXMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float txOnly))
                {
                    s.translate = new Translate(txOnly, 0f, 0f);
                }
            }

            var transYMatch = Regex.Match(val, @"translateY\(\s*([0-9\.\-]+)(?:px)?\s*\)", RegexOptions.IgnoreCase);
            if (transYMatch.Success)
            {
                if (float.TryParse(transYMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float tyOnly))
                {
                    s.translate = new Translate(0f, tyOnly, 0f);
                }
            }
        }

        public static bool TryParseFontSize(string input, out float fontSizePx, float baseFontSize = 14f)
        {
            fontSizePx = baseFontSize;
            if (string.IsNullOrWhiteSpace(input)) return false;

            string clean = input.Trim().ToLowerInvariant();

            if (clean.EndsWith("%"))
            {
                if (float.TryParse(clean.Replace("%", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float pct))
                {
                    fontSizePx = baseFontSize * (pct / 100f);
                    return true;
                }
            }

            if (clean.EndsWith("em"))
            {
                if (float.TryParse(clean.Replace("em", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float em))
                {
                    fontSizePx = baseFontSize * em;
                    return true;
                }
            }

            if (clean.EndsWith("rem"))
            {
                if (float.TryParse(clean.Replace("rem", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float rem))
                {
                    fontSizePx = 16f * rem;
                    return true;
                }
            }

            if (clean.EndsWith("px"))
            {
                if (float.TryParse(clean.Replace("px", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float px))
                {
                    fontSizePx = px;
                    return true;
                }
            }

            if (clean.EndsWith("pt"))
            {
                if (float.TryParse(clean.Replace("pt", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float pt))
                {
                    fontSizePx = pt * 1.333333f;
                    return true;
                }
            }

            switch (clean)
            {
                case "xx-small": fontSizePx = 9f; return true;
                case "x-small": fontSizePx = 10f; return true;
                case "small": fontSizePx = 12f; return true;
                case "medium": fontSizePx = 14f; return true;
                case "large": fontSizePx = 18f; return true;
                case "x-large": fontSizePx = 24f; return true;
                case "xx-large": fontSizePx = 32f; return true;
                case "smaller": fontSizePx = baseFontSize * 0.85f; return true;
                case "larger": fontSizePx = baseFontSize * 1.2f; return true;
            }

            if (float.TryParse(clean, NumberStyles.Float, CultureInfo.InvariantCulture, out float rawVal))
            {
                fontSizePx = rawVal;
                return true;
            }

            return false;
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
            else if (clean.EndsWith("vw"))
            {
                if (float.TryParse(clean.Replace("vw", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float valVw))
                {
                    length = GetViewportWidth() * (valVw / 100f);
                    return true;
                }
            }
            else if (clean.EndsWith("vh"))
            {
                if (float.TryParse(clean.Replace("vh", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float valVh))
                {
                    length = GetViewportHeight() * (valVh / 100f);
                    return true;
                }
            }
            else if (clean.EndsWith("vmin"))
            {
                if (float.TryParse(clean.Replace("vmin", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float valVmin))
                {
                    float vminBase = Mathf.Min(GetViewportWidth(), GetViewportHeight());
                    length = vminBase * (valVmin / 100f);
                    return true;
                }
            }
            else if (clean.EndsWith("vmax"))
            {
                if (float.TryParse(clean.Replace("vmax", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float valVmax))
                {
                    float vmaxBase = Mathf.Max(GetViewportWidth(), GetViewportHeight());
                    length = vmaxBase * (valVmax / 100f);
                    return true;
                }
            }
            else if (clean.EndsWith("px"))
            {
                string numStr = clean.Replace("px", "").Trim();
                if (float.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float px))
                {
                    length = px;
                    return true;
                }
            }
            else if (clean.EndsWith("pt"))
            {
                string numStr = clean.Replace("pt", "").Trim();
                if (float.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float pt))
                {
                    length = pt * (96f / 72f);
                    return true;
                }
            }
            else if (clean.EndsWith("cm"))
            {
                string numStr = clean.Replace("cm", "").Trim();
                if (float.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float cm))
                {
                    length = cm * (96f / 2.54f);
                    return true;
                }
            }
            else if (clean.EndsWith("mm"))
            {
                string numStr = clean.Replace("mm", "").Trim();
                if (float.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float mm))
                {
                    length = mm * (96f / 25.4f);
                    return true;
                }
            }
            else if (clean.EndsWith("in"))
            {
                string numStr = clean.Replace("in", "").Trim();
                if (float.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float inches))
                {
                    length = inches * 96f;
                    return true;
                }
            }
            else if (clean.EndsWith("pc"))
            {
                string numStr = clean.Replace("pc", "").Trim();
                if (float.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float pc))
                {
                    length = pc * 16f;
                    return true;
                }
            }
            else if (clean.EndsWith("em") || clean.EndsWith("rem"))
            {
                string numStr = clean.Replace("em", "").Replace("rem", "").Trim();
                if (float.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float em))
                {
                    length = em * 16f;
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

        public static float GetViewportWidth()
        {
            if (CSSParser.TargetViewportWidth > 0f) return CSSParser.TargetViewportWidth;
            if (UnityEngine.Screen.width > 0) return UnityEngine.Screen.width;
            return 1024f;
        }

        public static float GetViewportHeight()
        {
            if (CSSParser.TargetViewportHeight > 0f) return CSSParser.TargetViewportHeight;
            if (UnityEngine.Screen.height > 0) return UnityEngine.Screen.height;
            return 768f;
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
            if (clean == "thin") { val = 1f; return true; }
            if (clean == "medium") { val = 3f; return true; }
            if (clean == "thick") { val = 5f; return true; }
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
            string clean = input.Trim().ToLowerInvariant();

            if (clean == "transparent")
            {
                color = Color.clear;
                return true;
            }
            if (clean == "currentcolor")
            {
                color = new Color(0.15f, 0.15f, 0.15f, 1f);
                return true;
            }

            // 1. RGBA / RGB Parsing (commas or space-separated)
            if (clean.StartsWith("rgba(", StringComparison.OrdinalIgnoreCase) || clean.StartsWith("rgb(", StringComparison.OrdinalIgnoreCase))
            {
                int open = clean.IndexOf('(');
                int close = clean.LastIndexOf(')');
                if (open >= 0 && close > open)
                {
                    string body = clean.Substring(open + 1, close - open - 1).Replace('/', ',');
                    string[] parts = body.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 3)
                    {
                        if (TryParseColorComponent(parts[0], 255f, out float r) &&
                            TryParseColorComponent(parts[1], 255f, out float g) &&
                            TryParseColorComponent(parts[2], 255f, out float b))
                        {
                            float a = 1f;
                            if (parts.Length >= 4) TryParseColorComponent(parts[3], 1f, out a);
                            color = new Color(r, g, b, a);
                            return true;
                        }
                    }
                }
            }

            // 2. HSL / HSLA Parsing (hsl(9, 100%, 64%), hsla(9, 100%, 64%, 0.5))
            if (clean.StartsWith("hsla(", StringComparison.OrdinalIgnoreCase) || clean.StartsWith("hsl(", StringComparison.OrdinalIgnoreCase))
            {
                int open = clean.IndexOf('(');
                int close = clean.LastIndexOf(')');
                if (open >= 0 && close > open)
                {
                    string body = clean.Substring(open + 1, close - open - 1).Replace('/', ',');
                    string[] parts = body.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 3)
                    {
                        string hStr = parts[0].Replace("deg", "").Trim();
                        string sStr = parts[1].Replace("%", "").Trim();
                        string lStr = parts[2].Replace("%", "").Trim();

                        if (float.TryParse(hStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float h) &&
                            float.TryParse(sStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float s) &&
                            float.TryParse(lStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float l))
                        {
                            float a = 1f;
                            if (parts.Length >= 4) TryParseColorComponent(parts[3], 1f, out a);
                            color = HslToRgb(h, s / 100f, l / 100f, a);
                            return true;
                        }
                    }
                }
            }

            // 3. Named W3C Colors Lookup
            if (NamedCssColors.TryGetValue(clean, out string hex))
            {
                clean = hex;
            }

            // 4. Short Hex Expansion (#rgb -> #rrggbb, #rgba -> #rrggbbaa)
            if (clean.StartsWith("#"))
            {
                if (clean.Length == 4) // #rgb
                {
                    clean = $"#{clean[1]}{clean[1]}{clean[2]}{clean[2]}{clean[3]}{clean[3]}";
                }
                else if (clean.Length == 5) // #rgba
                {
                    clean = $"#{clean[1]}{clean[1]}{clean[2]}{clean[2]}{clean[3]}{clean[3]}{clean[4]}{clean[4]}";
                }
            }

            return ColorUtility.TryParseHtmlString(clean.StartsWith("#") ? clean : "#" + clean, out color);
        }

        private static bool TryParseColorComponent(string comp, float maxVal, out float result)
        {
            result = 0f;
            comp = comp.Trim();
            if (comp.EndsWith("%"))
            {
                if (float.TryParse(comp.Replace("%", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out float pct))
                {
                    result = Mathf.Clamp01(pct / 100f);
                    return true;
                }
            }
            else if (float.TryParse(comp, NumberStyles.Float, CultureInfo.InvariantCulture, out float val))
            {
                result = maxVal > 1f ? Mathf.Clamp01(val / maxVal) : Mathf.Clamp01(val);
                return true;
            }
            return false;
        }

        public static Color HslToRgb(float h, float s, float l, float a = 1f)
        {
            h = (h % 360f + 360f) % 360f / 360f;
            s = Mathf.Clamp01(s);
            l = Mathf.Clamp01(l);

            if (s == 0)
            {
                return new Color(l, l, l, a);
            }

            float q = l < 0.5f ? l * (1f + s) : l + s - l * s;
            float p = 2f * l - q;

            float r = HueToRgb(p, q, h + 1f / 3f);
            float g = HueToRgb(p, q, h);
            float b = HueToRgb(p, q, h - 1f / 3f);

            return new Color(r, g, b, a);
        }

        private static float HueToRgb(float p, float q, float t)
        {
            if (t < 0f) t += 1f;
            if (t > 1f) t -= 1f;
            if (t < 1f / 6f) return p + (q - p) * 6f * t;
            if (t < 1f / 2f) return q;
            if (t < 2f / 3f) return p + (q - p) * (2f / 3f - t) * 6f;
            return p;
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

        private static void SetColorOnVisualElementAndChildren(VisualElement ve, Color textCol)
        {
            if (ve == null) return;
            ve.style.color = textCol;
            if (ve is Label label) label.style.color = textCol;
            foreach (var child in ve.Children())
            {
                SetColorOnVisualElementAndChildren(child, textCol);
            }
        }
        public static void ApplyFontToElementAndChildren(VisualElement ve, Font font)
        {
            if (ve == null || font == null) return;
            var fontDef = FontDefinition.FromFont(font);
            ve.style.unityFont = font;
            ve.style.unityFontDefinition = fontDef;
            ve.MarkDirtyRepaint();

            SetStyleOnChildren(ve, c =>
            {
                c.style.unityFont = font;
                c.style.unityFontDefinition = fontDef;
                c.MarkDirtyRepaint();
            });
        }

        private static void UpdateFontStyleAndWeight(VisualElement ve, string? styleVal = null, string? weightVal = null)
        {
            if (ve == null) return;

            bool isBold = false;
            bool isItalic = false;

            if (ve.style.unityFontStyleAndWeight.keyword == StyleKeyword.Undefined)
            {
                var cur = ve.style.unityFontStyleAndWeight.value;
                if (cur == FontStyle.Bold || cur == FontStyle.BoldAndItalic) isBold = true;
                if (cur == FontStyle.Italic || cur == FontStyle.BoldAndItalic) isItalic = true;
            }

            if (!string.IsNullOrEmpty(weightVal))
            {
                string w = weightVal.Trim().ToLowerInvariant();
                if (w == "bold" || w == "bolder" || (int.TryParse(w, out int numW) && numW >= 700))
                {
                    isBold = true;
                }
                else if (w == "normal" || w == "lighter" || (int.TryParse(w, out int numW2) && numW2 < 700))
                {
                    isBold = false;
                }
            }

            if (!string.IsNullOrEmpty(styleVal))
            {
                string st = styleVal.Trim().ToLowerInvariant();
                if (st == "italic" || st == "oblique")
                {
                    isItalic = true;
                }
                else if (st == "normal")
                {
                    isItalic = false;
                }
            }

            FontStyle fontStyle;
            if (isBold && isItalic) fontStyle = FontStyle.BoldAndItalic;
            else if (isBold) fontStyle = FontStyle.Bold;
            else if (isItalic) fontStyle = FontStyle.Italic;
            else fontStyle = FontStyle.Normal;

            ve.style.unityFontStyleAndWeight = fontStyle;
            SetStyleOnChildren(ve, c => c.style.unityFontStyleAndWeight = fontStyle);
        }

        private static void ApplyFontShorthand(string val, VisualElement ve, WebUIBridge.Runtime.Assets.IWebUIAssetLoader? assetLoader = null)
        {
            if (string.IsNullOrWhiteSpace(val)) return;

            string trimmed = val.Trim();

            if (trimmed == "caption" || trimmed == "icon" || trimmed == "menu" || trimmed == "message-box" || trimmed == "small-caption" || trimmed == "status-bar")
            {
                ApplySingleProperty("font-family", "sans-serif", ve, assetLoader);
                ApplySingleProperty("font-size", "14px", ve, assetLoader);
                return;
            }

            var tokens = TokenizeCssValue(trimmed);
            if (tokens.Count == 0) return;

            string fontStyle = "normal";
            string fontVariant = "normal";
            string fontWeight = "normal";
            string fontStretch = "normal";
            string fontSize = "16px";
            string lineHeight = "";
            string fontFamily = "sans-serif";

            int idx = 0;

            while (idx < tokens.Count)
            {
                string t = tokens[idx].ToLowerInvariant();
                if (t == "italic" || t == "oblique") { fontStyle = t; idx++; }
                else if (t == "small-caps" || t == "all-small-caps") { fontVariant = t; idx++; }
                else if (t == "bold" || t == "bolder" || t == "lighter" || (int.TryParse(t, out int w) && w >= 100 && w <= 900)) { fontWeight = t; idx++; }
                else if (t.Contains("condensed") || t.Contains("expanded") || t == "normal") { fontStretch = t; idx++; }
                else break;
            }

            if (idx < tokens.Count)
            {
                string szToken = tokens[idx];
                idx++;

                if (szToken.Contains("/"))
                {
                    string[] szParts = szToken.Split('/');
                    fontSize = szParts[0].Trim();
                    if (szParts.Length > 1) lineHeight = szParts[1].Trim();
                }
                else
                {
                    fontSize = szToken;
                    if (idx < tokens.Count && tokens[idx].StartsWith("/"))
                    {
                        lineHeight = tokens[idx].Substring(1).Trim();
                        idx++;
                    }
                }
            }

            if (idx < tokens.Count)
            {
                fontFamily = string.Join(" ", tokens.GetRange(idx, tokens.Count - idx));
            }

            ApplySingleProperty("font-style", fontStyle, ve, assetLoader);
            ApplySingleProperty("font-variant", fontVariant, ve, assetLoader);
            ApplySingleProperty("font-weight", fontWeight, ve, assetLoader);
            ApplySingleProperty("font-stretch", fontStretch, ve, assetLoader);
            ApplySingleProperty("font-size", fontSize, ve, assetLoader);
            if (!string.IsNullOrEmpty(lineHeight))
            {
                ApplySingleProperty("line-height", lineHeight, ve, assetLoader);
            }
            ApplySingleProperty("font-family", fontFamily, ve, assetLoader);
        }

        private static void SetFontSizeOnVisualElementAndChildren(VisualElement ve, float fs)
        {
            if (ve == null) return;
            ve.style.fontSize = fs;
            if (ve is Label label) label.style.fontSize = fs;
            foreach (var child in ve.Children())
            {
                SetFontSizeOnVisualElementAndChildren(child, fs);
            }
        }

        private static void ResetFontSizeOnVisualElementAndChildren(VisualElement ve)
        {
            if (ve == null) return;
            ve.style.fontSize = StyleKeyword.Null;
            if (ve is Label label) label.style.fontSize = StyleKeyword.Null;
            foreach (var child in ve.Children())
            {
                ResetFontSizeOnVisualElementAndChildren(child);
            }
        }

        private static void ResetFontOnVisualElementAndChildren(VisualElement ve)
        {
            if (ve == null) return;
            ve.style.unityFont = StyleKeyword.Null;
            ve.style.unityFontDefinition = StyleKeyword.Null;
            if (ve is Label label)
            {
                label.style.unityFont = StyleKeyword.Null;
                label.style.unityFontDefinition = StyleKeyword.Null;
            }
            foreach (var child in ve.Children())
            {
                ResetFontOnVisualElementAndChildren(child);
            }
        }

        private static void ParseFlexShorthand(string val, out float flexGrow, out float flexShrink, out Length flexBasis, out bool hasBasis)
        {
            flexGrow = 1f;
            flexShrink = 1f;
            flexBasis = new Length(0, LengthUnit.Pixel);
            hasBasis = false;

            if (string.IsNullOrWhiteSpace(val)) return;
            string[] parts = val.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 1)
            {
                if (float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float g))
                {
                    flexGrow = g;
                    flexShrink = 1f;
                }
                else if (parts[0].Equals("auto", StringComparison.OrdinalIgnoreCase))
                {
                    flexGrow = 1f;
                    flexShrink = 1f;
                    flexBasis = Length.Auto();
                    hasBasis = true;
                }
                else if (parts[0].Equals("none", StringComparison.OrdinalIgnoreCase))
                {
                    flexGrow = 0f;
                    flexShrink = 0f;
                    flexBasis = Length.Auto();
                    hasBasis = true;
                }
            }
            else if (parts.Length >= 2)
            {
                if (float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float g)) flexGrow = g;
                if (float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float s)) flexShrink = s;
                if (parts.Length >= 3 && TryParseLength(parts[2], out Length b))
                {
                    flexBasis = b;
                    hasBasis = true;
                }
            }
        }

        public static string ExtractUrlFromCss(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;
            int urlIdx = input.IndexOf("url(", StringComparison.OrdinalIgnoreCase);
            if (urlIdx >= 0)
            {
                int openParen = urlIdx + 4;
                int closeParen = input.IndexOf(')', openParen);
                if (closeParen > openParen)
                {
                    string rawUrl = input.Substring(openParen, closeParen - openParen).Trim();
                    return rawUrl.Trim('\'', '"', ' ');
                }
            }
            return string.Empty;
        }

        public static Texture2D? LoadTextureFromUrlOrPath(string src, WebUIBridge.Runtime.Assets.IWebUIAssetLoader? assetLoader = null)
        {
            if (string.IsNullOrWhiteSpace(src)) return null;

            try
            {
                Texture2D? tex = assetLoader?.LoadTexture(src);
                if (tex != null) return tex;

                if (System.IO.File.Exists(src))
                {
                    byte[] fileData = System.IO.File.ReadAllBytes(src);
                    var loadedTex = new Texture2D(2, 2);
                    if (UnityEngine.ImageConversion.LoadImage(loadedTex, fileData)) return loadedTex;
                }

                string combined = System.IO.Path.Combine(UnityEngine.Application.dataPath, src);
                if (System.IO.File.Exists(combined))
                {
                    byte[] fileData = System.IO.File.ReadAllBytes(combined);
                    var loadedTex = new Texture2D(2, 2);
                    if (UnityEngine.ImageConversion.LoadImage(loadedTex, fileData)) return loadedTex;
                }
            }
            catch { }

            return null;
        }

        public static void ApplyBackgroundRepeat(VisualElement ve, string val)
        {
            if (ve == null || string.IsNullOrWhiteSpace(val)) return;
            val = val.ToLowerInvariant().Trim();

            if (val == "no-repeat")
            {
                ve.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
            }
            else if (val == "repeat")
            {
                ve.style.backgroundRepeat = new BackgroundRepeat(Repeat.Repeat, Repeat.Repeat);
            }
            else if (val == "repeat-x")
            {
                ve.style.backgroundRepeat = new BackgroundRepeat(Repeat.Repeat, Repeat.NoRepeat);
            }
            else if (val == "repeat-y")
            {
                ve.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.Repeat);
            }
            else if (val == "space")
            {
                ve.style.backgroundRepeat = new BackgroundRepeat(Repeat.Space, Repeat.Space);
            }
            else if (val == "round")
            {
                ve.style.backgroundRepeat = new BackgroundRepeat(Repeat.Round, Repeat.Round);
            }
        }

        public static void ApplyBackgroundPosition(VisualElement ve, string prop, string val)
        {
            if (ve == null || string.IsNullOrWhiteSpace(val)) return;
            val = val.ToLowerInvariant().Trim();
            string[] parts = val.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 1)
            {
                string p = parts[0];
                if (p == "right")
                {
                    ve.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Right);
                    ve.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
                }
                else if (p == "left")
                {
                    ve.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Left);
                    ve.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
                }
                else if (p == "top")
                {
                    ve.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
                    ve.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Top);
                }
                else if (p == "bottom")
                {
                    ve.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
                    ve.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Bottom);
                }
                else if (p == "center")
                {
                    ve.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
                    ve.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
                }
                else if (TryParseLength(p, out Length len))
                {
                    if (prop.EndsWith("-y")) ve.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Top, len);
                    else ve.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Left, len);
                }
            }
            else if (parts.Length >= 2)
            {
                string pX = parts[0];
                string pY = parts[1];

                if (pX == "right") ve.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Right);
                else if (pX == "left") ve.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Left);
                else if (pX == "center") ve.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
                else if (TryParseLength(pX, out Length lenX)) ve.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Left, lenX);

                if (pY == "top") ve.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Top);
                else if (pY == "bottom") ve.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Bottom);
                else if (pY == "center") ve.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
                else if (TryParseLength(pY, out Length lenY)) ve.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Top, lenY);
            }
        }

        private static void ApplyFourSidesLength(string val, Action<Length, Length, Length, Length> apply)
        {
            if (string.IsNullOrWhiteSpace(val)) return;
            string[] parts = val.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1)
            {
                if (TryParseLength(parts[0], out Length m)) apply(m, m, m, m);
            }
            else if (parts.Length == 2)
            {
                if (TryParseLength(parts[0], out Length tb) && TryParseLength(parts[1], out Length rl))
                    apply(tb, rl, tb, rl);
            }
            else if (parts.Length == 3)
            {
                if (TryParseLength(parts[0], out Length t) && TryParseLength(parts[1], out Length rl) && TryParseLength(parts[2], out Length b))
                    apply(t, rl, b, rl);
            }
            else if (parts.Length >= 4)
            {
                if (TryParseLength(parts[0], out Length t) && TryParseLength(parts[1], out Length r) && TryParseLength(parts[2], out Length b) && TryParseLength(parts[3], out Length l))
                    apply(t, r, b, l);
            }
        }

        private static void ApplyFourSidesMargin(IStyle s, string val, Action<StyleLength, StyleLength, StyleLength, StyleLength> apply, VisualElement? ve = null)
        {
            if (string.IsNullOrWhiteSpace(val)) return;
            string clean = val.Trim().ToLowerInvariant();

            if (clean == "inherit" && ve?.parent != null)
            {
                apply(ve.parent.style.marginTop, ve.parent.style.marginRight, ve.parent.style.marginBottom, ve.parent.style.marginLeft);
                return;
            }

            string[] parts = val.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            StyleLength ParseMarginSide(string part, VisualElement? visualElem, string side)
            {
                string p = part.Trim().ToLowerInvariant();
                if (p == "auto") return StyleKeyword.Auto;
                if (p == "inherit" && visualElem?.parent != null)
                {
                    if (side == "top") return visualElem.parent.style.marginTop;
                    if (side == "right") return visualElem.parent.style.marginRight;
                    if (side == "bottom") return visualElem.parent.style.marginBottom;
                    if (side == "left") return visualElem.parent.style.marginLeft;
                }
                if (TryParseLength(p, out Length l)) return l;
                return 0f;
            }

            if (parts.Length == 1)
            {
                StyleLength m = ParseMarginSide(parts[0], ve, "top");
                apply(m, m, m, m);
                if (parts[0].ToLowerInvariant() == "auto") s.alignSelf = Align.Center;
            }
            else if (parts.Length == 2)
            {
                StyleLength tb = ParseMarginSide(parts[0], ve, "top");
                StyleLength rl = ParseMarginSide(parts[1], ve, "right");
                apply(tb, rl, tb, rl);
                if (parts[1].ToLowerInvariant() == "auto") s.alignSelf = Align.Center;
            }
            else if (parts.Length == 3)
            {
                StyleLength t = ParseMarginSide(parts[0], ve, "top");
                StyleLength rl = ParseMarginSide(parts[1], ve, "right");
                StyleLength b = ParseMarginSide(parts[2], ve, "bottom");
                apply(t, rl, b, rl);
                if (parts[1].ToLowerInvariant() == "auto") s.alignSelf = Align.Center;
            }
            else if (parts.Length >= 4)
            {
                StyleLength t = ParseMarginSide(parts[0], ve, "top");
                StyleLength r = ParseMarginSide(parts[1], ve, "right");
                StyleLength b = ParseMarginSide(parts[2], ve, "bottom");
                StyleLength l = ParseMarginSide(parts[3], ve, "left");
                apply(t, r, b, l);
                if (parts[1].ToLowerInvariant() == "auto" && parts[3].ToLowerInvariant() == "auto")
                {
                    s.alignSelf = Align.Center;
                }
                else if (parts[3].ToLowerInvariant() == "auto")
                {
                    s.alignSelf = Align.FlexEnd;
                }
                else if (parts[1].ToLowerInvariant() == "auto")
                {
                    s.alignSelf = Align.FlexStart;
                }
            }
        }

        private static void ApplyFourSidesPadding(IStyle s, string val, Action<StyleLength, StyleLength, StyleLength, StyleLength> apply, VisualElement? ve = null)
        {
            if (string.IsNullOrWhiteSpace(val)) return;
            string clean = val.Trim().ToLowerInvariant();

            if (clean == "inherit" && ve?.parent != null)
            {
                apply(ve.parent.style.paddingTop, ve.parent.style.paddingRight, ve.parent.style.paddingBottom, ve.parent.style.paddingLeft);
                return;
            }

            string[] parts = val.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            StyleLength ParsePaddingSide(string part, VisualElement? visualElem, string side)
            {
                string p = part.Trim().ToLowerInvariant();
                if (p == "inherit" && visualElem?.parent != null)
                {
                    if (side == "top") return visualElem.parent.style.paddingTop;
                    if (side == "right") return visualElem.parent.style.paddingRight;
                    if (side == "bottom") return visualElem.parent.style.paddingBottom;
                    if (side == "left") return visualElem.parent.style.paddingLeft;
                }
                if (TryParseLength(p, out Length l))
                {
                    if (l.unit == LengthUnit.Pixel && l.value < 0) return 0f;
                    if (l.unit == LengthUnit.Percent && l.value < 0) return Length.Percent(0);
                    return l;
                }
                return 0f;
            }

            if (parts.Length == 1)
            {
                StyleLength p = ParsePaddingSide(parts[0], ve, "top");
                apply(p, p, p, p);
            }
            else if (parts.Length == 2)
            {
                StyleLength tb = ParsePaddingSide(parts[0], ve, "top");
                StyleLength rl = ParsePaddingSide(parts[1], ve, "right");
                apply(tb, rl, tb, rl);
            }
            else if (parts.Length == 3)
            {
                StyleLength t = ParsePaddingSide(parts[0], ve, "top");
                StyleLength rl = ParsePaddingSide(parts[1], ve, "right");
                StyleLength b = ParsePaddingSide(parts[2], ve, "bottom");
                apply(t, rl, b, rl);
            }
            else if (parts.Length >= 4)
            {
                StyleLength t = ParsePaddingSide(parts[0], ve, "top");
                StyleLength r = ParsePaddingSide(parts[1], ve, "right");
                StyleLength b = ParsePaddingSide(parts[2], ve, "bottom");
                StyleLength l = ParsePaddingSide(parts[3], ve, "left");
                apply(t, r, b, l);
            }
        }

        private static void ApplyFourSidesFloat(IStyle s, string val, Action<float, float, float, float> apply, VisualElement? ve = null)
        {
            if (string.IsNullOrWhiteSpace(val)) return;
            string[] parts = val.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            float t = 0, r = 0, b = 0, l = 0;
            if (parts.Length == 1 && TryParseFloat(parts[0], out float f1))
            {
                t = r = b = l = f1;
            }
            else if (parts.Length == 2 && TryParseFloat(parts[0], out float fTb) && TryParseFloat(parts[1], out float fRl))
            {
                t = b = fTb; r = l = fRl;
            }
            else if (parts.Length == 3 && TryParseFloat(parts[0], out float fT) && TryParseFloat(parts[1], out float fRl3) && TryParseFloat(parts[2], out float fB))
            {
                t = fT; r = l = fRl3; b = fB;
            }
            else if (parts.Length >= 4 && TryParseFloat(parts[0], out float fT4) && TryParseFloat(parts[1], out float fR4) && TryParseFloat(parts[2], out float fB4) && TryParseFloat(parts[3], out float fL4))
            {
                t = fT4; r = fR4; b = fB4; l = fL4;
            }

            apply(t, r, b, l);

            if (ve != null)
            {
                var bd = WebUIBridge.Runtime.Rendering.WebUICustomBorderRenderer.GetOrCreateBorderData(ve);
                bd.TopWidth = t; bd.RightWidth = r; bd.BottomWidth = b; bd.LeftWidth = l;
                if (bd.RequiresCustomRenderer)
                {
                    s.borderTopWidth = 0f; s.borderRightWidth = 0f; s.borderBottomWidth = 0f; s.borderLeftWidth = 0f;
                }
            }
        }

        private static void ApplyFourSidesColor(IStyle s, string val, VisualElement? ve = null)
        {
            if (string.IsNullOrWhiteSpace(val)) return;
            string[] parts = val.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            Color cT = Color.black, cR = Color.black, cB = Color.black, cL = Color.black;
            if (parts.Length == 1 && ParseColor(parts[0], out Color c1))
            {
                cT = cR = cB = cL = c1;
            }
            else if (parts.Length == 2 && ParseColor(parts[0], out Color cTb) && ParseColor(parts[1], out Color cRl))
            {
                cT = cB = cTb; cR = cL = cRl;
            }
            else if (parts.Length == 3 && ParseColor(parts[0], out Color cT3) && ParseColor(parts[1], out Color cR3) && ParseColor(parts[2], out Color cB3))
            {
                cT = cT3; cR = cL = cR3; cB = cB3;
            }
            else if (parts.Length >= 4 && ParseColor(parts[0], out Color cT4) && ParseColor(parts[1], out Color cR4) && ParseColor(parts[2], out Color cB4) && ParseColor(parts[3], out Color cL4))
            {
                cT = cT4; cR = cR4; cB = cB4; cL = cL4;
            }

            s.borderTopColor = cT; s.borderRightColor = cR; s.borderBottomColor = cB; s.borderLeftColor = cL;

            if (ve != null)
            {
                var bd = WebUIBridge.Runtime.Rendering.WebUICustomBorderRenderer.GetOrCreateBorderData(ve);
                bd.TopColor = cT; bd.RightColor = cR; bd.BottomColor = cB; bd.LeftColor = cL;
            }
        }

        private static void ApplyFourSidesBorderStyle(IStyle s, string val, VisualElement? ve = null)
        {
            if (string.IsNullOrWhiteSpace(val)) return;
            string[] parts = val.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1)
            {
                ApplyBorderStyle(s, "all", parts[0], ve);
            }
            else if (parts.Length == 2)
            {
                ApplyBorderStyle(s, "top", parts[0], ve);
                ApplyBorderStyle(s, "bottom", parts[0], ve);
                ApplyBorderStyle(s, "right", parts[1], ve);
                ApplyBorderStyle(s, "left", parts[1], ve);
            }
            else if (parts.Length == 3)
            {
                ApplyBorderStyle(s, "top", parts[0], ve);
                ApplyBorderStyle(s, "right", parts[1], ve);
                ApplyBorderStyle(s, "left", parts[1], ve);
                ApplyBorderStyle(s, "bottom", parts[2], ve);
            }
            else if (parts.Length >= 4)
            {
                ApplyBorderStyle(s, "top", parts[0], ve);
                ApplyBorderStyle(s, "right", parts[1], ve);
                ApplyBorderStyle(s, "bottom", parts[2], ve);
                ApplyBorderStyle(s, "left", parts[3], ve);
            }
        }

        private static void ApplyBorderStyle(IStyle s, string side, string styleVal, VisualElement? ve = null)
        {
            if (string.IsNullOrWhiteSpace(styleVal)) return;
            styleVal = styleVal.ToLowerInvariant().Trim();

            float defaultWidth = (styleVal == "none" || styleVal == "hidden") ? 0f :
                                 (styleVal == "double" || styleVal == "groove" || styleVal == "ridge" || styleVal == "inset" || styleVal == "outset") ? 3f : 2f;

            Color curColor = GetEffectiveBorderColor(s, side);

            if (side == "top" || side == "all")
            {
                if (s.borderTopWidth.value == 0 && defaultWidth > 0) s.borderTopWidth = defaultWidth;
                if (defaultWidth == 0) s.borderTopWidth = 0f;

                if (styleVal == "inset" || styleVal == "groove") s.borderTopColor = MultiplyColor(curColor, 0.6f);
                else if (styleVal == "outset" || styleVal == "ridge") s.borderTopColor = LightenColor(curColor, 0.3f);
                else if (s.borderTopColor.value == Color.clear || s.borderTopColor.value.a == 0) s.borderTopColor = curColor;
            }

            if (side == "right" || side == "all")
            {
                if (s.borderRightWidth.value == 0 && defaultWidth > 0) s.borderRightWidth = defaultWidth;
                if (defaultWidth == 0) s.borderRightWidth = 0f;

                if (styleVal == "inset" || styleVal == "groove") s.borderRightColor = LightenColor(curColor, 0.3f);
                else if (styleVal == "outset" || styleVal == "ridge") s.borderRightColor = MultiplyColor(curColor, 0.6f);
                else if (s.borderRightColor.value == Color.clear || s.borderRightColor.value.a == 0) s.borderRightColor = curColor;
            }

            if (side == "bottom" || side == "all")
            {
                if (s.borderBottomWidth.value == 0 && defaultWidth > 0) s.borderBottomWidth = defaultWidth;
                if (defaultWidth == 0) s.borderBottomWidth = 0f;

                if (styleVal == "inset" || styleVal == "groove") s.borderBottomColor = LightenColor(curColor, 0.3f);
                else if (styleVal == "outset" || styleVal == "ridge") s.borderBottomColor = MultiplyColor(curColor, 0.6f);
                else if (s.borderBottomColor.value == Color.clear || s.borderBottomColor.value.a == 0) s.borderBottomColor = curColor;
            }

            if (side == "left" || side == "all")
            {
                if (s.borderLeftWidth.value == 0 && defaultWidth > 0) s.borderLeftWidth = defaultWidth;
                if (defaultWidth == 0) s.borderLeftWidth = 0f;

                if (styleVal == "inset" || styleVal == "groove") s.borderLeftColor = MultiplyColor(curColor, 0.6f);
                else if (styleVal == "outset" || styleVal == "ridge") s.borderLeftColor = LightenColor(curColor, 0.3f);
                else if (s.borderLeftColor.value == Color.clear || s.borderLeftColor.value.a == 0) s.borderLeftColor = curColor;
            }

            if (ve != null)
            {
                var bd = WebUIBridge.Runtime.Rendering.WebUICustomBorderRenderer.GetOrCreateBorderData(ve);

                if (side == "top" || side == "all")
                {
                    bd.TopStyle = styleVal;
                    bd.TopWidth = s.borderTopWidth.value > 0 ? s.borderTopWidth.value : defaultWidth;
                    bd.TopColor = (s.borderTopColor.value != Color.clear && s.borderTopColor.value.a > 0) ? s.borderTopColor.value : curColor;
                }
                if (side == "right" || side == "all")
                {
                    bd.RightStyle = styleVal;
                    bd.RightWidth = s.borderRightWidth.value > 0 ? s.borderRightWidth.value : defaultWidth;
                    bd.RightColor = (s.borderRightColor.value != Color.clear && s.borderRightColor.value.a > 0) ? s.borderRightColor.value : curColor;
                }
                if (side == "bottom" || side == "all")
                {
                    bd.BottomStyle = styleVal;
                    bd.BottomWidth = s.borderBottomWidth.value > 0 ? s.borderBottomWidth.value : defaultWidth;
                    bd.BottomColor = (s.borderBottomColor.value != Color.clear && s.borderBottomColor.value.a > 0) ? s.borderBottomColor.value : curColor;
                }
                if (side == "left" || side == "all")
                {
                    bd.LeftStyle = styleVal;
                    bd.LeftWidth = s.borderLeftWidth.value > 0 ? s.borderLeftWidth.value : defaultWidth;
                    bd.LeftColor = (s.borderLeftColor.value != Color.clear && s.borderLeftColor.value.a > 0) ? s.borderLeftColor.value : curColor;
                }

                if (bd.RequiresCustomRenderer)
                {
                    s.borderTopWidth = 0f;
                    s.borderRightWidth = 0f;
                    s.borderBottomWidth = 0f;
                    s.borderLeftWidth = 0f;
                }
            }
        }

        private static void ApplyBorderShorthand(IStyle s, string side, string val, VisualElement? ve = null)
        {
            if (string.IsNullOrWhiteSpace(val)) return;
            string[] parts = val.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            float width = 2f;
            string style = "solid";
            Color color = Color.clear;
            bool colorFound = false;

            foreach (var part in parts)
            {
                if (TryParseFloat(part, out float w))
                {
                    width = w;
                }
                else if (ParseColor(part, out Color c))
                {
                    color = c;
                    colorFound = true;
                }
                else if (IsBorderStyleKeyword(part))
                {
                    style = part.ToLowerInvariant();
                }
            }

            if (!colorFound) color = GetEffectiveBorderColor(s, side);

            if (side == "top" || side == "all")
            {
                s.borderTopWidth = width;
                s.borderTopColor = color;
                ApplyBorderStyle(s, "top", style, ve);
            }
            if (side == "right" || side == "all")
            {
                s.borderRightWidth = width;
                s.borderRightColor = color;
                ApplyBorderStyle(s, "right", style, ve);
            }
            if (side == "bottom" || side == "all")
            {
                s.borderBottomWidth = width;
                s.borderBottomColor = color;
                ApplyBorderStyle(s, "bottom", style, ve);
            }
            if (side == "left" || side == "all")
            {
                s.borderLeftWidth = width;
                s.borderLeftColor = color;
                ApplyBorderStyle(s, "left", style, ve);
            }
        }

        private static bool IsBorderStyleKeyword(string kw)
        {
            if (string.IsNullOrWhiteSpace(kw)) return false;
            kw = kw.ToLowerInvariant().Trim();
            return kw == "solid" || kw == "dotted" || kw == "dashed" || kw == "double" ||
                   kw == "groove" || kw == "ridge" || kw == "inset" || kw == "outset" ||
                   kw == "none" || kw == "hidden";
        }

        private static bool TryParseOutlineWidth(string val, out float width)
        {
            width = 3f;
            if (string.IsNullOrWhiteSpace(val)) return false;
            val = val.Trim().ToLowerInvariant();
            if (val == "thin") { width = 1f; return true; }
            if (val == "medium") { width = 3f; return true; }
            if (val == "thick") { width = 5f; return true; }
            if (TryParseLength(val, out Length len) && len.unit == LengthUnit.Pixel)
            {
                width = len.value;
                return true;
            }
            return TryParseFloat(val, out width);
        }

        private static bool ParseOutlineColor(string val, VisualElement? ve, out Color color)
        {
            color = Color.black;
            if (string.IsNullOrWhiteSpace(val)) return false;
            val = val.Trim().ToLowerInvariant();

            if (val == "invert")
            {
                Color bg = Color.white;
                if (ve != null && ve.style.backgroundColor.keyword == StyleKeyword.Undefined && ve.style.backgroundColor.value.a > 0)
                {
                    bg = ve.style.backgroundColor.value;
                }
                else if (ve?.parent != null && ve.parent.style.backgroundColor.keyword == StyleKeyword.Undefined && ve.parent.style.backgroundColor.value.a > 0)
                {
                    bg = ve.parent.style.backgroundColor.value;
                }
                color = new Color(1f - bg.r, 1f - bg.g, 1f - bg.b, 1f);
                return true;
            }

            return ParseColor(val, out color);
        }

        private static void ApplyOutlineShorthand(IStyle s, string val, VisualElement? ve = null)
        {
            if (string.IsNullOrWhiteSpace(val)) return;
            string[] parts = val.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            float width = 3f;
            string style = "solid";
            Color color = Color.clear;
            bool colorFound = false;

            foreach (var part in parts)
            {
                if (TryParseOutlineWidth(part, out float w))
                {
                    width = w;
                }
                else if (ParseOutlineColor(part, ve, out Color c))
                {
                    color = c;
                    colorFound = true;
                }
                else if (IsBorderStyleKeyword(part))
                {
                    style = part.ToLowerInvariant();
                }
            }

            if (!colorFound) color = s.color.value.a > 0 ? s.color.value : new Color(0.2f, 0.2f, 0.2f, 1f);

            if (ve != null)
            {
                var data = WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(ve);
                data.Width = width;
                data.Style = style;
                data.Color = color;
            }
        }

        public static void SetStyleOnChildren(VisualElement ve, Action<VisualElement> action)
        {
            if (ve == null || action == null) return;
            foreach (var child in ve.Children())
            {
                if (child != null)
                {
                    action(child);
                    SetStyleOnChildren(child, action);
                }
            }
        }

        private static Color GetEffectiveBorderColor(IStyle s, string side)
        {
            if (side == "top" && s.borderTopColor.value.a > 0 && s.borderTopColor.value != Color.clear) return s.borderTopColor.value;
            if (side == "right" && s.borderRightColor.value.a > 0 && s.borderRightColor.value != Color.clear) return s.borderRightColor.value;
            if (side == "bottom" && s.borderBottomColor.value.a > 0 && s.borderBottomColor.value != Color.clear) return s.borderBottomColor.value;
            if (side == "left" && s.borderLeftColor.value.a > 0 && s.borderLeftColor.value != Color.clear) return s.borderLeftColor.value;
            if (s.color.value.a > 0 && s.color.value != Color.clear) return s.color.value;
            return new Color(0.2f, 0.2f, 0.2f, 1f);
        }

        private static Color MultiplyColor(Color c, float factor)
        {
            return new Color(Mathf.Clamp01(c.r * factor), Mathf.Clamp01(c.g * factor), Mathf.Clamp01(c.b * factor), c.a);
        }

        private static Color LightenColor(Color c, float amount)
        {
            return new Color(Mathf.Clamp01(c.r + amount), Mathf.Clamp01(c.g + amount), Mathf.Clamp01(c.b + amount), c.a);
        }

        private static void ApplyFourSidesBorderRadius(IStyle s, string val)
        {
            if (string.IsNullOrWhiteSpace(val)) return;
            string[] parts = val.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1 && TryParseLength(parts[0], out Length r1))
            {
                s.borderTopLeftRadius = r1; s.borderTopRightRadius = r1;
                s.borderBottomRightRadius = r1; s.borderBottomLeftRadius = r1;
            }
            else if (parts.Length == 2 && TryParseLength(parts[0], out Length rTlBr) && TryParseLength(parts[1], out Length rTrBl))
            {
                s.borderTopLeftRadius = rTlBr; s.borderBottomRightRadius = rTlBr;
                s.borderTopRightRadius = rTrBl; s.borderBottomLeftRadius = rTrBl;
            }
            else if (parts.Length == 3 && TryParseLength(parts[0], out Length rTl) && TryParseLength(parts[1], out Length rTrBl3) && TryParseLength(parts[2], out Length rBr))
            {
                s.borderTopLeftRadius = rTl; s.borderBottomRightRadius = rBr;
                s.borderTopRightRadius = rTrBl3; s.borderBottomLeftRadius = rTrBl3;
            }
            else if (parts.Length >= 4 && TryParseLength(parts[0], out Length rTl4) && TryParseLength(parts[1], out Length rTr4) && TryParseLength(parts[2], out Length rBr4) && TryParseLength(parts[3], out Length rBl4))
            {
                s.borderTopLeftRadius = rTl4; s.borderTopRightRadius = rTr4;
                s.borderBottomRightRadius = rBr4; s.borderBottomLeftRadius = rBl4;
            }
        }

        public static void ApplyMarginCollapse(VisualElement container)
        {
            if (container == null || container.childCount <= 1) return;

            float previousBottomMargin = 0f;
            for (int i = 0; i < container.childCount; i++)
            {
                var child = container.ElementAt(i);
                if (child == null || child.style.display.value == DisplayStyle.None || child.style.position.value == Position.Absolute)
                    continue;

                float currentTopMargin = (child.style.marginTop.keyword == StyleKeyword.Undefined && !child.style.marginTop.value.unit.Equals(LengthUnit.Percent)) ? child.style.marginTop.value.value : 0f;
                float currentBottomMargin = (child.style.marginBottom.keyword == StyleKeyword.Undefined && !child.style.marginBottom.value.unit.Equals(LengthUnit.Percent)) ? child.style.marginBottom.value.value : 0f;

                if (i > 0 && previousBottomMargin > 0 && currentTopMargin > 0)
                {
                    float collapsedTop = Mathf.Max(0f, currentTopMargin - previousBottomMargin);
                    child.style.marginTop = collapsedTop;
                }

                previousBottomMargin = currentBottomMargin;

                if (child.childCount > 1)
                {
                    ApplyMarginCollapse(child);
                }
            }
        }

        private static void ParseTextDecorationShorthand(string shorthand, out string line, out string color, out string style, out string thickness)
        {
            line = "";
            color = "";
            style = "";
            thickness = "";

            if (string.IsNullOrEmpty(shorthand)) return;

            string[] tokens = shorthand.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var lineList = new System.Collections.Generic.List<string>();

            foreach (var token in tokens)
            {
                string t = token.ToLowerInvariant().Trim();
                if (t == "none" || t == "underline" || t == "overline" || t == "line-through" || t == "strikethrough")
                {
                    lineList.Add(t);
                }
                else if (t == "solid" || t == "double" || t == "dotted" || t == "dashed" || t == "wavy")
                {
                    style = t;
                }
                else if (t == "auto" || t == "from-font" || TryParseLength(t, out _))
                {
                    thickness = t;
                }
                else if (ParseColor(t, out _))
                {
                    color = t;
                }
            }

            line = string.Join(" ", lineList);
        }

        private static bool ParseTextShadow(string shadowStr, out TextShadow textShadow, VisualElement? ve = null)
        {
            var list = ParseTextShadowList(shadowStr, ve);
            if (list.Count > 0)
            {
                textShadow = list[0];
                return true;
            }
            textShadow = default;
            return false;
        }

        public static System.Collections.Generic.List<TextShadow> ParseTextShadowList(string shadowStr, VisualElement? ve = null)
        {
            var list = new System.Collections.Generic.List<TextShadow>();
            if (string.IsNullOrWhiteSpace(shadowStr)) return list;

            string trimmed = shadowStr.Trim();
            if (trimmed.Equals("none", StringComparison.OrdinalIgnoreCase) ||
                trimmed.Equals("initial", StringComparison.OrdinalIgnoreCase) ||
                trimmed.Equals("unset", StringComparison.OrdinalIgnoreCase))
            {
                return list;
            }

            var shadowParts = SplitCssValueByCommas(trimmed);
            float baseFontSize = GetEffectiveFontSize(ve);

            foreach (var part in shadowParts)
            {
                if (ParseSingleTextShadow(part, baseFontSize, out TextShadow ts, ve))
                {
                    list.Add(ts);
                }
            }

            return list;
        }

        private static float GetEffectiveFontSize(VisualElement? ve)
        {
            if (ve != null && ve.style.fontSize.keyword == StyleKeyword.Undefined)
            {
                var fs = ve.style.fontSize.value;
                if (fs.value > 0f) return fs.value;
            }
            return 16f;
        }

        private static System.Collections.Generic.List<string> SplitCssValueByCommas(string input)
        {
            var result = new System.Collections.Generic.List<string>();
            if (string.IsNullOrWhiteSpace(input)) return result;

            int depth = 0;
            int start = 0;
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (c == '(') depth++;
                else if (c == ')') depth--;
                else if (c == ',' && depth == 0)
                {
                    string sub = input.Substring(start, i - start).Trim();
                    if (!string.IsNullOrEmpty(sub)) result.Add(sub);
                    start = i + 1;
                }
            }

            if (start < input.Length)
            {
                string sub = input.Substring(start).Trim();
                if (!string.IsNullOrEmpty(sub)) result.Add(sub);
            }

            return result;
        }

        private static bool ParseSingleTextShadow(string shadowStr, float fontSize, out TextShadow textShadow, VisualElement? ve = null)
        {
            textShadow = new TextShadow();
            if (string.IsNullOrWhiteSpace(shadowStr)) return false;

            var parts = TokenizeCssValue(shadowStr);
            if (parts.Count < 2) return false;

            var lengthValues = new System.Collections.Generic.List<float>();
            Color parsedColor = Color.black;
            bool colorFound = false;

            if (ve != null && ve.style.color.keyword != StyleKeyword.Null && ve.style.color.keyword != StyleKeyword.Undefined)
            {
                parsedColor = ve.style.color.value;
            }

            foreach (var part in parts)
            {
                string token = part.Trim();
                if (string.IsNullOrEmpty(token)) continue;

                if (!colorFound && ParseColor(token, out Color c))
                {
                    parsedColor = c;
                    colorFound = true;
                }
                else if (TryParseShadowLength(token, fontSize, out float lenVal))
                {
                    lengthValues.Add(lenVal);
                }
            }

            if (lengthValues.Count < 2) return false;

            textShadow.offset = new Vector2(lengthValues[0], lengthValues[1]);
            textShadow.blurRadius = lengthValues.Count >= 3 ? lengthValues[2] : 0f;
            textShadow.color = parsedColor;
            return true;
        }

        private static bool TryParseShadowLength(string input, float fontSize, out float val)
        {
            val = 0f;
            if (string.IsNullOrWhiteSpace(input)) return false;
            string clean = input.Trim().ToLowerInvariant();

            if (clean.EndsWith("em") || clean.EndsWith("rem"))
            {
                string numStr = clean.Replace("em", "").Replace("rem", "").Trim();
                if (float.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float emVal))
                {
                    val = emVal * fontSize;
                    return true;
                }
            }
            else if (clean.EndsWith("px") || clean.EndsWith("pt"))
            {
                string numStr = clean.Replace("px", "").Replace("pt", "").Trim();
                if (float.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float pxVal))
                {
                    val = pxVal;
                    return true;
                }
            }
            else if (float.TryParse(clean, NumberStyles.Float, CultureInfo.InvariantCulture, out float numVal))
            {
                val = numVal;
                return true;
            }

            return false;
        }

        private static System.Collections.Generic.List<string> TokenizeCssValue(string input)
        {
            var tokens = new System.Collections.Generic.List<string>();
            if (string.IsNullOrWhiteSpace(input)) return tokens;

            int depth = 0;
            int start = 0;

            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (c == '(') depth++;
                else if (c == ')') depth--;
                else if (char.IsWhiteSpace(c) && depth == 0)
                {
                    if (i > start)
                    {
                        string token = input.Substring(start, i - start).Trim();
                        if (token.Length > 0) tokens.Add(token);
                    }
                    start = i + 1;
                }
            }

            if (start < input.Length)
            {
                string token = input.Substring(start).Trim();
                if (token.Length > 0) tokens.Add(token);
            }

            return tokens;
        }

        public static void ApplyTextShadowToElement(VisualElement ve, string shadowCss)
        {
            if (ve == null) return;
            var shadows = ParseTextShadowList(shadowCss, ve);

            if (ve is Label label)
            {
                ApplyTextShadowsToLabel(label, shadows);
            }
            else
            {
                var children = new System.Collections.Generic.List<VisualElement>();
                foreach (var child in ve.Children())
                {
                    if (child != null && child.name != "__webui_text_shadow__")
                    {
                        children.Add(child);
                    }
                }

                foreach (var child in children)
                {
                    ApplyTextShadowToElement(child, shadowCss);
                }
            }
        }

        public static void ApplyTextShadowToElement(VisualElement ve, TextShadow ts)
        {
            if (ve == null) return;
            ve.style.textShadow = ts;

            if (ve is Label label)
            {
                ApplyTextShadowsToLabel(label, new System.Collections.Generic.List<TextShadow> { ts });
            }
            else
            {
                var children = new System.Collections.Generic.List<VisualElement>();
                foreach (var child in ve.Children())
                {
                    if (child != null && child.name != "__webui_text_shadow__")
                    {
                        children.Add(child);
                    }
                }

                foreach (var child in children)
                {
                    ApplyTextShadowToElement(child, ts);
                }
            }
        }

        private static void ApplyTextShadowsToLabel(Label label, System.Collections.Generic.List<TextShadow> shadows)
        {
            if (label == null) return;

            RemoveExistingTextShadow(label);

            if (shadows == null || shadows.Count == 0) return;

            VisualElement? parent = label.parent;
            if (parent == null)
            {
                label.RegisterCallback<AttachToPanelEvent>(evt =>
                {
                    ApplyTextShadowsToLabel(label, shadows);
                });
                return;
            }

            var shadowGroup = new VisualElement();
            shadowGroup.name = "__webui_text_shadow__";
            shadowGroup.userData = label;
            shadowGroup.pickingMode = PickingMode.Ignore;
            shadowGroup.style.position = Position.Absolute;

            void SyncGeometry()
            {
                if (label == null || shadowGroup == null) return;
                shadowGroup.style.left = label.layout.x;
                shadowGroup.style.top = label.layout.y;
                shadowGroup.style.width = label.layout.width;
                shadowGroup.style.height = label.layout.height;

                foreach (var child in shadowGroup.Children())
                {
                    if (child is Label sl)
                    {
                        if (sl.text != label.text) sl.text = label.text;
                        if (!float.IsNaN(label.layout.width) && label.layout.width > 0) sl.style.width = label.layout.width;
                        if (!float.IsNaN(label.layout.height) && label.layout.height > 0) sl.style.height = label.layout.height;
                        if (label.style.unityTextAlign.keyword == StyleKeyword.Undefined) sl.style.unityTextAlign = label.style.unityTextAlign;
                    }
                }
            }

            if (!float.IsNaN(label.layout.width) && label.layout.width > 0)
            {
                SyncGeometry();
            }

            label.RegisterCallback<GeometryChangedEvent>(evt => SyncGeometry());

            foreach (var ts in shadows)
            {
                float ox = ts.offset.x;
                float oy = ts.offset.y;
                float blur = ts.blurRadius;
                Color baseColor = ts.color;

                if (blur <= 0f)
                {
                    var shadowLabel = CreateShadowLabel(label, baseColor, ox, oy);
                    shadowGroup.Add(shadowLabel);
                }
                else
                {
                    int rings = blur > 15f ? 3 : (blur > 5f ? 2 : 1);
                    float stepR = blur / (rings * 1.5f);

                    var offsets = new System.Collections.Generic.List<(Vector2 off, float alpha)>();
                    offsets.Add((new Vector2(ox, oy), 0.40f));

                    for (int r = 1; r <= rings; r++)
                    {
                        float radius = r * stepR;
                        float alpha = 0.25f / r;

                        offsets.Add((new Vector2(ox + radius, oy), alpha));
                        offsets.Add((new Vector2(ox - radius, oy), alpha));
                        offsets.Add((new Vector2(ox, oy + radius), alpha));
                        offsets.Add((new Vector2(ox, oy - radius), alpha));
                        offsets.Add((new Vector2(ox + radius * 0.707f, oy + radius * 0.707f), alpha * 0.8f));
                        offsets.Add((new Vector2(ox - radius * 0.707f, oy + radius * 0.707f), alpha * 0.8f));
                        offsets.Add((new Vector2(ox + radius * 0.707f, oy - radius * 0.707f), alpha * 0.8f));
                        offsets.Add((new Vector2(ox - radius * 0.707f, oy - radius * 0.707f), alpha * 0.8f));
                    }

                    foreach (var (off, aMult) in offsets)
                    {
                        Color c = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * aMult);
                        var shadowLabel = CreateShadowLabel(label, c, off.x, off.y);
                        shadowGroup.Add(shadowLabel);
                    }
                }
            }

            int labelIndex = parent.IndexOf(label);
            if (labelIndex >= 0)
            {
                parent.Insert(labelIndex, shadowGroup);
            }
            else
            {
                parent.Add(shadowGroup);
            }
        }

        private static void RemoveExistingTextShadow(Label label)
        {
            if (label == null || label.parent == null) return;
            var parent = label.parent;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.ElementAt(i);
                if (child != null && child.name == "__webui_text_shadow__" && (child.userData == label || child.userData == null))
                {
                    parent.RemoveAt(i);
                }
            }
        }

        private static Label CreateShadowLabel(Label src, Color color, float offsetX, float offsetY)
        {
            var shadowLabel = new Label(src.text);
            shadowLabel.pickingMode = PickingMode.Ignore;
            shadowLabel.style.position = Position.Absolute;
            shadowLabel.style.left = offsetX;
            shadowLabel.style.top = offsetY;
            if (!float.IsNaN(src.layout.width) && src.layout.width > 0)
            {
                shadowLabel.style.width = src.layout.width;
            }
            if (!float.IsNaN(src.layout.height) && src.layout.height > 0)
            {
                shadowLabel.style.height = src.layout.height;
            }
            shadowLabel.style.color = color;

            if (src.style.fontSize.keyword == StyleKeyword.Undefined) shadowLabel.style.fontSize = src.style.fontSize;
            if (src.style.unityFont.keyword == StyleKeyword.Undefined) shadowLabel.style.unityFont = src.style.unityFont;
            if (src.style.unityFontDefinition.keyword == StyleKeyword.Undefined) shadowLabel.style.unityFontDefinition = src.style.unityFontDefinition;
            if (src.style.unityFontStyleAndWeight.keyword == StyleKeyword.Undefined) shadowLabel.style.unityFontStyleAndWeight = src.style.unityFontStyleAndWeight;
            if (src.style.unityTextAlign.keyword == StyleKeyword.Undefined) shadowLabel.style.unityTextAlign = src.style.unityTextAlign;
            if (src.style.whiteSpace.keyword == StyleKeyword.Undefined) shadowLabel.style.whiteSpace = src.style.whiteSpace;
            if (src.style.letterSpacing.keyword == StyleKeyword.Undefined) shadowLabel.style.letterSpacing = src.style.letterSpacing;
            if (src.style.wordSpacing.keyword == StyleKeyword.Undefined) shadowLabel.style.wordSpacing = src.style.wordSpacing;

            return shadowLabel;
        }

        public struct GridColumnDefinition
        {
            public bool IsPercent;
            public float PercentValue;
            public bool IsPixel;
            public float PixelValue;
            public bool IsFraction;
            public float FractionValue;
            public bool IsAuto;
        }

        public static List<GridColumnDefinition> ParseGridTemplateColumns(string template)
        {
            var result = new List<GridColumnDefinition>();
            if (string.IsNullOrWhiteSpace(template)) return result;

            string input = template.Trim();

            var repeatRegex = new System.Text.RegularExpressions.Regex(@"repeat\(\s*(\d+)\s*,\s*([^)]+)\s*\)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            input = repeatRegex.Replace(input, match =>
            {
                if (int.TryParse(match.Groups[1].Value, out int count))
                {
                    string inner = match.Groups[2].Value.Trim();
                    var sb = new System.Text.StringBuilder();
                    for (int i = 0; i < count; i++)
                    {
                        if (i > 0) sb.Append(" ");
                        sb.Append(inner);
                    }
                    return sb.ToString();
                }
                return match.Value;
            });

            string[] tokens = System.Text.RegularExpressions.Regex.Split(input, @"\s+");
            float totalFractions = 0f;

            foreach (var token in tokens)
            {
                string t = token.Trim().ToLowerInvariant();
                if (string.IsNullOrEmpty(t)) continue;

                if (t.EndsWith("fr") && float.TryParse(t.Substring(0, t.Length - 2), NumberStyles.Float, CultureInfo.InvariantCulture, out float fr))
                {
                    totalFractions += fr;
                }
            }

            foreach (var token in tokens)
            {
                string t = token.Trim().ToLowerInvariant();
                if (string.IsNullOrEmpty(t)) continue;

                var def = new GridColumnDefinition();

                if (t.EndsWith("%") && float.TryParse(t.Substring(0, t.Length - 1), NumberStyles.Float, CultureInfo.InvariantCulture, out float pct))
                {
                    def.IsPercent = true;
                    def.PercentValue = pct;
                }
                else if (t.EndsWith("fr") && float.TryParse(t.Substring(0, t.Length - 2), NumberStyles.Float, CultureInfo.InvariantCulture, out float fr))
                {
                    def.IsFraction = true;
                    def.FractionValue = fr;
                    def.PercentValue = (totalFractions > 0) ? (fr / totalFractions) * 100f : 100f / Math.Max(1, tokens.Length);
                }
                else if (t == "auto")
                {
                    def.IsAuto = true;
                    def.IsFraction = true;
                    def.FractionValue = 1f;
                    def.PercentValue = 100f / Math.Max(1, tokens.Length);
                }
                else if (TryParseLength(t, out Length len))
                {
                    if (len.unit == LengthUnit.Percent)
                    {
                        def.IsPercent = true;
                        def.PercentValue = len.value;
                    }
                    else
                    {
                        def.IsPixel = true;
                        def.PixelValue = len.value;
                    }
                }
                else
                {
                    def.IsAuto = true;
                    def.PercentValue = 100f / Math.Max(1, tokens.Length);
                }

                result.Add(def);
            }

            return result;
        }

        public static void ApplyGridColumnsToChildren(VisualElement ve, string templateColumns)
        {
            if (ve == null || string.IsNullOrWhiteSpace(templateColumns)) return;
            var colDefs = ParseGridTemplateColumns(templateColumns);
            if (colDefs.Count == 0) return;

            for (int i = 0; i < ve.childCount; i++)
            {
                var child = ve[i];
                int colIndex = i % colDefs.Count;
                var col = colDefs[colIndex];
                if (col.IsFraction)
                {
                    child.style.flexGrow = col.FractionValue;
                    child.style.flexShrink = 1f;
                    child.style.width = Length.Percent(col.PercentValue);
                }
                else if (col.IsPercent)
                {
                    child.style.width = Length.Percent(col.PercentValue);
                    child.style.flexShrink = 0f;
                    child.style.flexGrow = 0f;
                }
                else if (col.IsPixel)
                {
                    child.style.width = col.PixelValue;
                    child.style.flexShrink = 0f;
                    child.style.flexGrow = 0f;
                }
                else if (col.IsAuto)
                {
                    child.style.flexGrow = 1f;
                    child.style.flexShrink = 1f;
                }
            }
        }

        private static void ApplyBoxSizing(CSSStyleDeclaration cssStyle, VisualElement ve)
        {
            if (cssStyle == null || ve == null) return;

            string boxSizing = cssStyle.GetPropertyValue("box-sizing")?.Trim().ToLowerInvariant() ?? "";
            if (boxSizing == "inherit" && ve.parent != null)
            {
                boxSizing = "content-box";
            }

            float padLeft = (ve.style.paddingLeft.keyword == StyleKeyword.Undefined && ve.style.paddingLeft.value.unit == LengthUnit.Pixel) ? ve.style.paddingLeft.value.value : 0f;
            float padRight = (ve.style.paddingRight.keyword == StyleKeyword.Undefined && ve.style.paddingRight.value.unit == LengthUnit.Pixel) ? ve.style.paddingRight.value.value : 0f;
            float padTop = (ve.style.paddingTop.keyword == StyleKeyword.Undefined && ve.style.paddingTop.value.unit == LengthUnit.Pixel) ? ve.style.paddingTop.value.value : 0f;
            float padBottom = (ve.style.paddingBottom.keyword == StyleKeyword.Undefined && ve.style.paddingBottom.value.unit == LengthUnit.Pixel) ? ve.style.paddingBottom.value.value : 0f;
            float borderLeft = GetEffectiveBorderWidth(ve, "left");
            float borderRight = GetEffectiveBorderWidth(ve, "right");
            float borderTop = GetEffectiveBorderWidth(ve, "top");
            float borderBottom = GetEffectiveBorderWidth(ve, "bottom");

            float extraWidth = padLeft + padRight + borderLeft + borderRight;
            float extraHeight = padTop + padBottom + borderTop + borderBottom;

            // In CSS, default is content-box unless specified as border-box
            if (boxSizing != "border-box")
            {
                // content-box: if fixed width, height, min-width, max-width, min-height, max-height are specified, expand by padding and border
                string widthProp = cssStyle.GetPropertyValue("width")?.Trim().ToLowerInvariant() ?? "";
                if (!string.IsNullOrEmpty(widthProp) && widthProp != "auto" && widthProp != "fit-content" && widthProp != "max-content" && widthProp != "min-content" && !widthProp.EndsWith("%"))
                {
                    if (TryParseLength(widthProp, out Length contentW) && contentW.unit == LengthUnit.Pixel)
                    {
                        ve.style.width = contentW.value + extraWidth;
                    }
                }

                string heightProp = cssStyle.GetPropertyValue("height")?.Trim().ToLowerInvariant() ?? "";
                if (!string.IsNullOrEmpty(heightProp) && heightProp != "auto" && heightProp != "fit-content" && heightProp != "max-content" && heightProp != "min-content" && !heightProp.EndsWith("%"))
                {
                    if (TryParseLength(heightProp, out Length contentH) && contentH.unit == LengthUnit.Pixel)
                    {
                        ve.style.height = contentH.value + extraHeight;
                    }
                }

                string minWidthProp = cssStyle.GetPropertyValue("min-width")?.Trim().ToLowerInvariant() ?? "";
                if (!string.IsNullOrEmpty(minWidthProp) && minWidthProp != "auto" && minWidthProp != "none" && !minWidthProp.EndsWith("%"))
                {
                    if (TryParseLength(minWidthProp, out Length minW) && minW.unit == LengthUnit.Pixel)
                    {
                        ve.style.minWidth = minW.value + extraWidth;
                    }
                }

                string maxWidthProp = cssStyle.GetPropertyValue("max-width")?.Trim().ToLowerInvariant() ?? "";
                if (!string.IsNullOrEmpty(maxWidthProp) && maxWidthProp != "none" && maxWidthProp != "auto" && !maxWidthProp.EndsWith("%"))
                {
                    if (TryParseLength(maxWidthProp, out Length maxW) && maxW.unit == LengthUnit.Pixel)
                    {
                        ve.style.maxWidth = maxW.value + extraWidth;
                    }
                }

                string minHeightProp = cssStyle.GetPropertyValue("min-height")?.Trim().ToLowerInvariant() ?? "";
                if (!string.IsNullOrEmpty(minHeightProp) && minHeightProp != "auto" && minHeightProp != "none" && !minHeightProp.EndsWith("%"))
                {
                    if (TryParseLength(minHeightProp, out Length minH) && minH.unit == LengthUnit.Pixel)
                    {
                        ve.style.minHeight = minH.value + extraHeight;
                    }
                }

                string maxHeightProp = cssStyle.GetPropertyValue("max-height")?.Trim().ToLowerInvariant() ?? "";
                if (!string.IsNullOrEmpty(maxHeightProp) && maxHeightProp != "none" && maxHeightProp != "auto" && !maxHeightProp.EndsWith("%"))
                {
                    if (TryParseLength(maxHeightProp, out Length maxH) && maxH.unit == LengthUnit.Pixel)
                    {
                        ve.style.maxHeight = maxH.value + extraHeight;
                    }
                }
            }
            else
            {
                // border-box: ensure width, height, min/max dimensions are the exact specified box values
                string widthProp = cssStyle.GetPropertyValue("width")?.Trim().ToLowerInvariant() ?? "";
                if (!string.IsNullOrEmpty(widthProp) && widthProp != "auto" && TryParseLength(widthProp, out Length w))
                {
                    ve.style.width = w;
                }

                string heightProp = cssStyle.GetPropertyValue("height")?.Trim().ToLowerInvariant() ?? "";
                if (!string.IsNullOrEmpty(heightProp) && heightProp != "auto" && TryParseLength(heightProp, out Length h))
                {
                    ve.style.height = h;
                }

                string minWidthProp = cssStyle.GetPropertyValue("min-width")?.Trim().ToLowerInvariant() ?? "";
                if (!string.IsNullOrEmpty(minWidthProp) && minWidthProp != "auto" && minWidthProp != "none" && TryParseLength(minWidthProp, out Length minW))
                {
                    ve.style.minWidth = minW;
                }

                string maxWidthProp = cssStyle.GetPropertyValue("max-width")?.Trim().ToLowerInvariant() ?? "";
                if (!string.IsNullOrEmpty(maxWidthProp) && maxWidthProp != "none" && maxWidthProp != "auto" && TryParseLength(maxWidthProp, out Length maxW))
                {
                    ve.style.maxWidth = maxW;
                }

                string minHeightProp = cssStyle.GetPropertyValue("min-height")?.Trim().ToLowerInvariant() ?? "";
                if (!string.IsNullOrEmpty(minHeightProp) && minHeightProp != "auto" && minHeightProp != "none" && TryParseLength(minHeightProp, out Length minH))
                {
                    ve.style.minHeight = minH;
                }

                string maxHeightProp = cssStyle.GetPropertyValue("max-height")?.Trim().ToLowerInvariant() ?? "";
                if (!string.IsNullOrEmpty(maxHeightProp) && maxHeightProp != "none" && maxHeightProp != "auto" && TryParseLength(maxHeightProp, out Length maxH))
                {
                    ve.style.maxHeight = maxH;
                }
            }
        }

        private static float GetEffectiveBorderWidth(VisualElement ve, string side)
        {
            if (ve == null) return 0f;
            var bd = WebUIBridge.Runtime.Rendering.WebUICustomBorderRenderer.GetBorderData(ve);
            if (bd != null && bd.RequiresCustomRenderer)
            {
                if (side == "left") return bd.LeftWidth;
                if (side == "right") return bd.RightWidth;
                if (side == "top") return bd.TopWidth;
                if (side == "bottom") return bd.BottomWidth;
            }

            if (side == "left") return (ve.style.borderLeftWidth.keyword == StyleKeyword.Undefined) ? ve.style.borderLeftWidth.value : 0f;
            if (side == "right") return (ve.style.borderRightWidth.keyword == StyleKeyword.Undefined) ? ve.style.borderRightWidth.value : 0f;
            if (side == "top") return (ve.style.borderTopWidth.keyword == StyleKeyword.Undefined) ? ve.style.borderTopWidth.value : 0f;
            if (side == "bottom") return (ve.style.borderBottomWidth.keyword == StyleKeyword.Undefined) ? ve.style.borderBottomWidth.value : 0f;
            return 0f;
        }

        public static string ApplyTextTransform(string content, string textTransform)
        {
            if (string.IsNullOrEmpty(content) || string.IsNullOrEmpty(textTransform)) return content;
            textTransform = textTransform.ToLowerInvariant().Trim();
            if (textTransform == "uppercase") return content.ToUpperInvariant();
            if (textTransform == "lowercase") return content.ToLowerInvariant();
            if (textTransform == "capitalize")
            {
                var ti = System.Globalization.CultureInfo.InvariantCulture.TextInfo;
                return ti.ToTitleCase(content);
            }
            return content;
        }

        public void Dispose()
        {
            IsDirty = false;
        }
    }
}
