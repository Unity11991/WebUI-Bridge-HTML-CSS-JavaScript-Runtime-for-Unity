using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WebUIBridge.Runtime.Rendering
{
    public class WebUIOutlineData
    {
        public string Style = "none";
        public float Width = 3f; // Default medium width in CSS spec
        public Color Color = Color.black;
        public float Offset = 0f;

        public bool HasOutline => Width > 0 && Style != "none" && Style != "hidden" && Color.a > 0;
    }

    public static class WebUICustomOutlineRenderer
    {
        private static readonly Dictionary<VisualElement, WebUIOutlineData> _outlineMap = new Dictionary<VisualElement, WebUIOutlineData>();
        private static readonly HashSet<VisualElement> _registeredElements = new HashSet<VisualElement>();

        public static WebUIOutlineData GetOrCreateOutlineData(VisualElement ve)
        {
            if (!_outlineMap.TryGetValue(ve, out var data))
            {
                data = new WebUIOutlineData();
                _outlineMap[ve] = data;
            }
            EnsureRegistered(ve);
            return data;
        }

        private static void EnsureRegistered(VisualElement ve)
        {
            if (!_registeredElements.Contains(ve))
            {
                _registeredElements.Add(ve);
                ve.generateVisualContent += OnGenerateVisualContent;
            }
        }

        private static void OnGenerateVisualContent(MeshGenerationContext mgc)
        {
            var ve = mgc.visualElement;
            if (!_outlineMap.TryGetValue(ve, out var data) || !data.HasOutline) return;

            var painter = mgc.painter2D;
            float boxW = ve.layout.width > 0 ? ve.layout.width : (ve.contentRect.width > 0 ? ve.contentRect.width : (ve.style.width.keyword == StyleKeyword.Undefined ? ve.style.width.value.value : 0f));
            float boxH = ve.layout.height > 0 ? ve.layout.height : (ve.contentRect.height > 0 ? ve.contentRect.height : (ve.style.height.keyword == StyleKeyword.Undefined ? ve.style.height.value.value : 0f));
            float off = data.Offset;
            float w = data.Width;
            Color color = data.Color;
            string style = data.Style?.ToLowerInvariant().Trim() ?? "none";

            if (boxW <= 0 || boxH <= 0 || w <= 0) return;

            float x0 = -off - w;
            float y0 = -off - w;
            float x1 = boxW + off + w;
            float y1 = boxH + off + w;

            float rTL = ve.style.borderTopLeftRadius.keyword == StyleKeyword.Undefined ? ve.style.borderTopLeftRadius.value.value : 0f;
            float rTR = ve.style.borderTopRightRadius.keyword == StyleKeyword.Undefined ? ve.style.borderTopRightRadius.value.value : 0f;
            float rBR = ve.style.borderBottomRightRadius.keyword == StyleKeyword.Undefined ? ve.style.borderBottomRightRadius.value.value : 0f;
            float rBL = ve.style.borderBottomLeftRadius.keyword == StyleKeyword.Undefined ? ve.style.borderBottomLeftRadius.value.value : 0f;

            if (rTL > 0) rTL = Mathf.Max(0f, rTL + off);
            if (rTR > 0) rTR = Mathf.Max(0f, rTR + off);
            if (rBR > 0) rBR = Mathf.Max(0f, rBR + off);
            if (rBL > 0) rBL = Mathf.Max(0f, rBL + off);

            switch (style)
            {
                case "dotted":
                    DrawDottedOutline(painter, x0, y0, x1, y1, w, color, rTL, rTR, rBR, rBL);
                    break;
                case "dashed":
                    DrawDashedOutline(painter, x0, y0, x1, y1, w, color, rTL, rTR, rBR, rBL);
                    break;
                case "double":
                    DrawDoubleOutline(painter, x0, y0, x1, y1, w, color, rTL, rTR, rBR, rBL);
                    break;
                case "groove":
                    DrawGrooveOutline(painter, x0, y0, x1, y1, w, color, rTL, rTR, rBR, rBL);
                    break;
                case "ridge":
                    DrawRidgeOutline(painter, x0, y0, x1, y1, w, color, rTL, rTR, rBR, rBL);
                    break;
                case "inset":
                    DrawInsetOutline(painter, x0, y0, x1, y1, w, color);
                    break;
                case "outset":
                    DrawOutsetOutline(painter, x0, y0, x1, y1, w, color);
                    break;
                case "solid":
                default:
                    DrawSolidOutline(painter, x0, y0, x1, y1, w, color, rTL, rTR, rBR, rBL);
                    break;
            }
        }

        private static void DrawCornerArc(Painter2D painter, Vector2 center, float radius, float startDeg, float endDeg, int steps = 8)
        {
            if (radius <= 0) return;
            for (int i = 0; i <= steps; i++)
            {
                float rad = Mathf.Lerp(startDeg, endDeg, i / (float)steps) * Mathf.Deg2Rad;
                Vector2 pt = center + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius;
                painter.LineTo(pt);
            }
        }

        private static void DrawSolidOutline(Painter2D painter, float x0, float y0, float x1, float y1, float w, Color color, float rtl = 0, float rtr = 0, float rbr = 0, float rbl = 0)
        {
            painter.strokeColor = color;
            painter.lineWidth = w;
            painter.lineCap = LineCap.Butt;

            float halfW = w * 0.5f;
            float l = x0 + halfW;
            float t = y0 + halfW;
            float r = x1 - halfW;
            float b = y1 - halfW;

            painter.BeginPath();
            if (rtl > 0 || rtr > 0 || rbr > 0 || rbl > 0)
            {
                painter.MoveTo(new Vector2(l + rtl, t));
                painter.LineTo(new Vector2(r - rtr, t));
                if (rtr > 0) DrawCornerArc(painter, new Vector2(r - rtr, t + rtr), rtr, 270f, 360f);
                painter.LineTo(new Vector2(r, b - rbr));
                if (rbr > 0) DrawCornerArc(painter, new Vector2(r - rbr, b - rbr), rbr, 0f, 90f);
                painter.LineTo(new Vector2(l + rbl, b));
                if (rbl > 0) DrawCornerArc(painter, new Vector2(l + rbl, b - rbl), rbl, 90f, 180f);
                painter.LineTo(new Vector2(l, t + rtl));
                if (rtl > 0) DrawCornerArc(painter, new Vector2(l + rtl, t + rtl), rtl, 180f, 270f);
            }
            else
            {
                painter.MoveTo(new Vector2(l, t));
                painter.LineTo(new Vector2(r, t));
                painter.LineTo(new Vector2(r, b));
                painter.LineTo(new Vector2(l, b));
            }
            painter.ClosePath();
            painter.Stroke();
        }

        private static List<Vector2> BuildOutlinePolyline(float l, float t, float r, float b, float rtl, float rtr, float rbr, float rbl, int steps = 6)
        {
            var points = new List<Vector2>();

            points.Add(new Vector2(l + rtl, t));
            points.Add(new Vector2(r - rtr, t));

            if (rtr > 0)
            {
                Vector2 cTR = new Vector2(r - rtr, t + rtr);
                for (int i = 1; i <= steps; i++)
                {
                    float rad = Mathf.Lerp(270f, 360f, i / (float)steps) * Mathf.Deg2Rad;
                    points.Add(cTR + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * rtr);
                }
            }

            points.Add(new Vector2(r, b - rbr));

            if (rbr > 0)
            {
                Vector2 cBR = new Vector2(r - rbr, b - rbr);
                for (int i = 1; i <= steps; i++)
                {
                    float rad = Mathf.Lerp(0f, 90f, i / (float)steps) * Mathf.Deg2Rad;
                    points.Add(cBR + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * rbr);
                }
            }

            points.Add(new Vector2(l + rbl, b));

            if (rbl > 0)
            {
                Vector2 cBL = new Vector2(l + rbl, b - rbl);
                for (int i = 1; i <= steps; i++)
                {
                    float rad = Mathf.Lerp(90f, 180f, i / (float)steps) * Mathf.Deg2Rad;
                    points.Add(cBL + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * rbl);
                }
            }

            points.Add(new Vector2(l, t + rtl));

            if (rtl > 0)
            {
                Vector2 cTL = new Vector2(l + rtl, t + rtl);
                for (int i = 1; i <= steps; i++)
                {
                    float rad = Mathf.Lerp(180f, 270f, i / (float)steps) * Mathf.Deg2Rad;
                    points.Add(cTL + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * rtl);
                }
            }

            return points;
        }

        private static void DrawDottedOutline(Painter2D painter, float x0, float y0, float x1, float y1, float w, Color color, float rtl = 0, float rtr = 0, float rbr = 0, float rbl = 0)
        {
            float halfW = w * 0.5f;
            float l = x0 + halfW;
            float t = y0 + halfW;
            float r = x1 - halfW;
            float b = y1 - halfW;

            var poly = BuildOutlinePolyline(l, t, r, b, rtl, rtr, rbr, rbl);
            float dotSize = Mathf.Max(w, 2f);
            float step = dotSize * 2f;

            if (poly == null || poly.Count < 2) return;
            painter.strokeColor = color;
            painter.lineWidth = dotSize;
            painter.lineCap = LineCap.Round;

            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 pStart = poly[i];
                Vector2 pEnd = poly[(i + 1) % poly.Count];
                float segLen = Vector2.Distance(pStart, pEnd);
                if (segLen <= 0) continue;
                Vector2 dir = (pEnd - pStart) / segLen;

                for (float d = 0; d < segLen; d += step)
                {
                    Vector2 pt1 = pStart + dir * d;
                    Vector2 pt2 = pStart + dir * Mathf.Min(d + 0.1f, segLen);
                    painter.BeginPath();
                    painter.MoveTo(pt1);
                    painter.LineTo(pt2);
                    painter.Stroke();
                }
            }
        }

        private static void DrawDashedOutline(Painter2D painter, float x0, float y0, float x1, float y1, float w, Color color, float rtl = 0, float rtr = 0, float rbr = 0, float rbl = 0)
        {
            float halfW = w * 0.5f;
            float l = x0 + halfW;
            float t = y0 + halfW;
            float r = x1 - halfW;
            float b = y1 - halfW;

            var poly = BuildOutlinePolyline(l, t, r, b, rtl, rtr, rbr, rbl);
            float dashLen = Mathf.Max(w * 3f, 6f);
            float gapLen = Mathf.Max(w * 2f, 4f);
            float step = dashLen + gapLen;

            if (poly == null || poly.Count < 2) return;
            painter.strokeColor = color;
            painter.lineWidth = w;
            painter.lineCap = LineCap.Butt;

            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 pStart = poly[i];
                Vector2 pEnd = poly[(i + 1) % poly.Count];
                float segLen = Vector2.Distance(pStart, pEnd);
                if (segLen <= 0) continue;
                Vector2 dir = (pEnd - pStart) / segLen;

                for (float d = 0; d < segLen; d += step)
                {
                    Vector2 pt1 = pStart + dir * d;
                    Vector2 pt2 = pStart + dir * Mathf.Min(d + dashLen, segLen);
                    painter.BeginPath();
                    painter.MoveTo(pt1);
                    painter.LineTo(pt2);
                    painter.Stroke();
                }
            }
        }

        private static void DrawDoubleOutline(Painter2D painter, float x0, float y0, float x1, float y1, float w, Color color, float rtl = 0, float rtr = 0, float rbr = 0, float rbl = 0)
        {
            float subW = Mathf.Max(1f, w / 3f);
            DrawSolidOutline(painter, x0, y0, x1, y1, subW, color, rtl, rtr, rbr, rbl);
            DrawSolidOutline(painter, x0 + subW * 2f, y0 + subW * 2f, x1 - subW * 2f, y1 - subW * 2f, subW, color, Mathf.Max(0, rtl - subW * 2f), Mathf.Max(0, rtr - subW * 2f), Mathf.Max(0, rbr - subW * 2f), Mathf.Max(0, rbl - subW * 2f));
        }

        private static void DrawGrooveOutline(Painter2D painter, float x0, float y0, float x1, float y1, float w, Color color, float rtl = 0, float rtr = 0, float rbr = 0, float rbl = 0)
        {
            float subW = Mathf.Max(1f, w * 0.5f);
            Color dark = MultiplyColor(color, 0.5f);
            Color light = LightenColor(color, 0.4f);
            DrawSolidOutline(painter, x0, y0, x1, y1, subW, dark, rtl, rtr, rbr, rbl);
            DrawSolidOutline(painter, x0 + subW, y0 + subW, x1 - subW, y1 - subW, subW, light, Mathf.Max(0, rtl - subW), Mathf.Max(0, rtr - subW), Mathf.Max(0, rbr - subW), Mathf.Max(0, rbl - subW));
        }

        private static void DrawRidgeOutline(Painter2D painter, float x0, float y0, float x1, float y1, float w, Color color, float rtl = 0, float rtr = 0, float rbr = 0, float rbl = 0)
        {
            float subW = Mathf.Max(1f, w * 0.5f);
            Color dark = MultiplyColor(color, 0.5f);
            Color light = LightenColor(color, 0.4f);
            DrawSolidOutline(painter, x0, y0, x1, y1, subW, light, rtl, rtr, rbr, rbl);
            DrawSolidOutline(painter, x0 + subW, y0 + subW, x1 - subW, y1 - subW, subW, dark, Mathf.Max(0, rtl - subW), Mathf.Max(0, rtr - subW), Mathf.Max(0, rbr - subW), Mathf.Max(0, rbl - subW));
        }

        private static void DrawInsetOutline(Painter2D painter, float x0, float y0, float x1, float y1, float w, Color color)
        {
            Color dark = MultiplyColor(color, 0.5f);
            Color light = LightenColor(color, 0.4f);
            float halfW = w * 0.5f;

            DrawSolidEdge(painter, new Vector2(x0 + halfW, y0 + halfW), new Vector2(x1 - halfW, y0 + halfW), w, dark);
            DrawSolidEdge(painter, new Vector2(x0 + halfW, y1 - halfW), new Vector2(x0 + halfW, y0 + halfW), w, dark);

            DrawSolidEdge(painter, new Vector2(x1 - halfW, y0 + halfW), new Vector2(x1 - halfW, y1 - halfW), w, light);
            DrawSolidEdge(painter, new Vector2(x1 - halfW, y1 - halfW), new Vector2(x0 + halfW, y1 - halfW), w, light);
        }

        private static void DrawOutsetOutline(Painter2D painter, float x0, float y0, float x1, float y1, float w, Color color)
        {
            Color dark = MultiplyColor(color, 0.5f);
            Color light = LightenColor(color, 0.4f);
            float halfW = w * 0.5f;

            DrawSolidEdge(painter, new Vector2(x0 + halfW, y0 + halfW), new Vector2(x1 - halfW, y0 + halfW), w, light);
            DrawSolidEdge(painter, new Vector2(x0 + halfW, y1 - halfW), new Vector2(x0 + halfW, y0 + halfW), w, light);

            DrawSolidEdge(painter, new Vector2(x1 - halfW, y0 + halfW), new Vector2(x1 - halfW, y1 - halfW), w, dark);
            DrawSolidEdge(painter, new Vector2(x1 - halfW, y1 - halfW), new Vector2(x0 + halfW, y1 - halfW), w, dark);
        }

        private static void DrawSolidEdge(Painter2D painter, Vector2 start, Vector2 end, float w, Color color)
        {
            painter.strokeColor = color;
            painter.lineWidth = w;
            painter.lineCap = LineCap.Butt;
            painter.BeginPath();
            painter.MoveTo(start);
            painter.LineTo(end);
            painter.Stroke();
        }

        private static Color MultiplyColor(Color c, float factor)
        {
            return new Color(Mathf.Clamp01(c.r * factor), Mathf.Clamp01(c.g * factor), Mathf.Clamp01(c.b * factor), c.a);
        }

        private static Color LightenColor(Color c, float amount)
        {
            return new Color(Mathf.Clamp01(c.r + amount), Mathf.Clamp01(c.g + amount), Mathf.Clamp01(c.b + amount), c.a);
        }
    }
}
