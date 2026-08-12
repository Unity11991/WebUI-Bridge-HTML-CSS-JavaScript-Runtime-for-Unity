using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.Layout;
using WebUIBridge.Runtime.Style;

namespace WebUIBridge.Runtime.Animation
{
    public class ActiveAnimationInstance
    {
        public VisualElement Element { get; }
        public KeyframeAnimation Animation { get; }
        public float Duration { get; set; } = 1.0f;
        public bool Infinite { get; set; } = true;
        public float ElapsedTime { get; set; } = 0.0f;

        public ActiveAnimationInstance(VisualElement element, KeyframeAnimation animation)
        {
            Element = element;
            Animation = animation;
        }
    }

    public class WebUIAnimationEngine
    {
        private readonly List<ActiveAnimationInstance> _activeAnimations = new List<ActiveAnimationInstance>();

        public void Clear()
        {
            _activeAnimations.Clear();
        }

        public void BindAnimations(VisualElement rootVe, IReadOnlyDictionary<Node, VisualElement> map, WebUIStyleEngine styleEngine)
        {
            if (map == null || styleEngine == null) return;
            _activeAnimations.Clear();

            foreach (var kvp in map)
            {
                if (kvp.Key is Element elem && kvp.Value is VisualElement ve)
                {
                    CSSStyleDeclaration computed = (CSSStyleDeclaration)styleEngine.ResolveComputedStyle(elem);
                    string animName = computed.GetPropertyValue("animation-name");
                    string animShorthand = computed.GetPropertyValue("animation");
                    string durationStr = computed.GetPropertyValue("animation-duration");
                    string iterStr = computed.GetPropertyValue("animation-iteration-count");

                    float duration = 1.0f;
                    bool infinite = true;

                    if (!string.IsNullOrEmpty(animShorthand))
                    {
                        string[] parts = animShorthand.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length > 0) animName = parts[0];
                        if (parts.Length > 1) ParseDuration(parts[1], ref duration);
                        if (parts.Length > 2 && parts[2].Equals("infinite", StringComparison.OrdinalIgnoreCase)) infinite = true;
                    }

                    if (!string.IsNullOrEmpty(durationStr)) ParseDuration(durationStr, ref duration);
                    if (!string.IsNullOrEmpty(iterStr) && !iterStr.Equals("infinite", StringComparison.OrdinalIgnoreCase)) infinite = false;

                    if (!string.IsNullOrEmpty(animName) && styleEngine.Keyframes.TryGetValue(animName, out var keyframeAnim))
                    {
                        var instance = new ActiveAnimationInstance(ve, keyframeAnim)
                        {
                            Duration = Mathf.Max(0.05f, duration),
                            Infinite = infinite
                        };
                        _activeAnimations.Add(instance);
                    }
                }
            }
        }

        private void ParseDuration(string str, ref float duration)
        {
            if (str.EndsWith("ms", StringComparison.OrdinalIgnoreCase))
            {
                if (float.TryParse(str.Replace("ms", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float ms))
                    duration = ms / 1000f;
            }
            else if (str.EndsWith("s", StringComparison.OrdinalIgnoreCase))
            {
                if (float.TryParse(str.Replace("s", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float s))
                    duration = s;
            }
            else if (float.TryParse(str.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float val))
            {
                duration = val;
            }
        }

        public void Update(float deltaTime)
        {
            if (_activeAnimations.Count == 0) return;

            for (int i = _activeAnimations.Count - 1; i >= 0; i--)
            {
                var anim = _activeAnimations[i];
                anim.ElapsedTime += deltaTime;

                if (!anim.Infinite && anim.ElapsedTime >= anim.Duration)
                {
                    EvaluateAnimation(anim, 1.0f);
                    _activeAnimations.RemoveAt(i);
                    continue;
                }

                float progress = (anim.ElapsedTime % anim.Duration) / anim.Duration;
                EvaluateAnimation(anim, progress);
            }
        }

        private void EvaluateAnimation(ActiveAnimationInstance animInstance, float progress)
        {
            var stops = animInstance.Animation.Stops;
            if (stops.Count == 0) return;

            KeyframeStop start = stops[0];
            KeyframeStop end = stops[stops.Count - 1];

            if (progress <= start.Percent)
            {
                ApplyDeclarations(animInstance.Element, start.Declarations);
                return;
            }
            if (progress >= end.Percent)
            {
                ApplyDeclarations(animInstance.Element, end.Declarations);
                return;
            }

            for (int i = 0; i < stops.Count - 1; i++)
            {
                if (progress >= stops[i].Percent && progress <= stops[i + 1].Percent)
                {
                    start = stops[i];
                    end = stops[i + 1];
                    break;
                }
            }

            float range = end.Percent - start.Percent;
            float localFactor = range > 0.0001f ? (progress - start.Percent) / range : 0f;

            var ve = animInstance.Element;

            foreach (var kvp in start.Declarations)
            {
                string prop = kvp.Key;
                string valA = kvp.Value;
                end.Declarations.TryGetValue(prop, out string? valB);

                if (valB != null)
                {
                    InterpolateAndApplyProperty(ve, prop, valA, valB, localFactor);
                }
                else
                {
                    ApplyProperty(ve, prop, valA);
                }
            }
        }

        private void InterpolateAndApplyProperty(VisualElement ve, string prop, string valA, string valB, float factor)
        {
            switch (prop.ToLowerInvariant())
            {
                case "opacity":
                    if (float.TryParse(valA, NumberStyles.Float, CultureInfo.InvariantCulture, out float opA) &&
                        float.TryParse(valB, NumberStyles.Float, CultureInfo.InvariantCulture, out float opB))
                    {
                        ve.style.opacity = Mathf.Lerp(opA, opB, factor);
                    }
                    break;

                case "background-color":
                    if (WebUILayoutEngine.ParseColor(valA, out Color bgA) &&
                        WebUILayoutEngine.ParseColor(valB, out Color bgB))
                    {
                        ve.style.backgroundColor = Color.Lerp(bgA, bgB, factor);
                    }
                    break;

                case "color":
                    if (WebUILayoutEngine.ParseColor(valA, out Color cA) &&
                        WebUILayoutEngine.ParseColor(valB, out Color cB))
                    {
                        Color lerpCol = Color.Lerp(cA, cB, factor);
                        ve.style.color = lerpCol;
                        if (ve is Label lbl) lbl.style.color = lerpCol;
                    }
                    break;

                case "font-palette":
                    Color palA = GetPaletteColor(valA);
                    Color palB = GetPaletteColor(valB);
                    Color lerpPal = Color.Lerp(palA, palB, factor);
                    ve.style.color = lerpPal;
                    if (ve is Label lblPal) lblPal.style.color = lerpPal;
                    WebUILayoutEngine.SetStyleOnChildren(ve, child =>
                    {
                        child.style.color = lerpPal;
                        if (child is Label cLbl) cLbl.style.color = lerpPal;
                    });
                    break;

                case "rotate":
                    if (valA.EndsWith("deg") && valB.EndsWith("deg"))
                    {
                        if (float.TryParse(valA.Replace("deg", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float rA) &&
                            float.TryParse(valB.Replace("deg", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float rB))
                        {
                            ve.style.rotate = new Rotate(Angle.Degrees(Mathf.Lerp(rA, rB, factor)));
                        }
                    }
                    break;

                case "scale":
                    if (float.TryParse(valA, NumberStyles.Float, CultureInfo.InvariantCulture, out float scA) &&
                        float.TryParse(valB, NumberStyles.Float, CultureInfo.InvariantCulture, out float scB))
                    {
                        float lerpSc = Mathf.Lerp(scA, scB, factor);
                        ve.style.scale = new Scale(new Vector2(lerpSc, lerpSc));
                    }
                    break;

                case "width":
                    if (valA.EndsWith("px") && valB.EndsWith("px"))
                    {
                        if (float.TryParse(valA.Replace("px", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float wA) &&
                            float.TryParse(valB.Replace("px", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float wB))
                        {
                            ve.style.width = Mathf.Lerp(wA, wB, factor);
                        }
                    }
                    break;

                case "height":
                    if (valA.EndsWith("px") && valB.EndsWith("px"))
                    {
                        if (float.TryParse(valA.Replace("px", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float hA) &&
                            float.TryParse(valB.Replace("px", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float hB))
                        {
                            ve.style.height = Mathf.Lerp(hA, hB, factor);
                        }
                    }
                    break;
            }
        }

        private void ApplyDeclarations(VisualElement ve, Dictionary<string, string> declarations)
        {
            foreach (var kvp in declarations)
            {
                ApplyProperty(ve, kvp.Key, kvp.Value);
            }
        }

        private void ApplyProperty(VisualElement ve, string prop, string val)
        {
            switch (prop.ToLowerInvariant())
            {
                case "opacity":
                    if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float op)) ve.style.opacity = op;
                    break;
                case "background-color":
                    if (WebUILayoutEngine.ParseColor(val, out Color bg)) ve.style.backgroundColor = bg;
                    break;
                case "color":
                    if (WebUILayoutEngine.ParseColor(val, out Color c)) { ve.style.color = c; if (ve is Label lbl) lbl.style.color = c; }
                    break;
                case "font-palette":
                    Color fontPal = GetPaletteColor(val);
                    ve.style.color = fontPal;
                    if (ve is Label lblP) lblP.style.color = fontPal;
                    WebUILayoutEngine.SetStyleOnChildren(ve, child =>
                    {
                        child.style.color = fontPal;
                        if (child is Label cLbl) cLbl.style.color = fontPal;
                    });
                    break;
                case "rotate":
                    if (val.EndsWith("deg") && float.TryParse(val.Replace("deg", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float deg))
                        ve.style.rotate = new Rotate(Angle.Degrees(deg));
                    break;
                case "scale":
                    if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float sc))
                        ve.style.scale = new Scale(new Vector2(sc, sc));
                    break;
            }
        }

        private static Color GetPaletteColor(string val)
        {
            if (string.IsNullOrWhiteSpace(val)) return new Color(0.25f, 0.77f, 1.0f);
            if (val.Contains("blue") || val == "2") return new Color(0.25f, 0.77f, 1.0f);
            if (val.Contains("grey") || val.Contains("gray") || val == "3") return new Color(0.6f, 0.65f, 0.75f);
            if (WebUILayoutEngine.ParseColor(val, out Color parsed)) return parsed;
            return new Color(0.25f, 0.77f, 1.0f);
        }
    }
}
