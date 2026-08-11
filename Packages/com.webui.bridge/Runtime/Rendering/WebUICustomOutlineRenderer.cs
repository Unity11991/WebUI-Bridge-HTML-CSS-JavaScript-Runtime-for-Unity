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
            Rect r = ve.contentRect;
            float off = data.Offset;
            float w = data.Width;
            Color color = data.Color;
            string style = data.Style.ToLowerInvariant().Trim();

            if (r.width <= 0 || r.height <= 0 || w <= 0) return;

            float x0 = r.x - off - w;
            float y0 = r.y - off - w;
            float x1 = r.x + r.width + off + w;
            float y1 = r.y + r.height + off + w;

            switch (style)
            {
                case "dotted":
                    DrawDottedOutline(painter, x0, y0, x1, y1, w, color);
                    break;
                case "dashed":
                    DrawDashedOutline(painter, x0, y0, x1, y1, w, color);
                    break;
                case "double":
                    DrawDoubleOutline(painter, x0, y0, x1, y1, w, color);
                    break;
                case "groove":
                    DrawGrooveOutline(painter, x0, y0, x1, y1, w, color);
                    break;
                case "ridge":
                    DrawRidgeOutline(painter, x0, y0, x1, y1, w, color);
                    break;
                case "inset":
                    DrawInsetOutline(painter, x0, y0, x1, y1, w, color);
                    break;
                case "outset":
                    DrawOutsetOutline(painter, x0, y0, x1, y1, w, color);
                    break;
                case "solid":
                default:
                    DrawSolidOutline(painter, x0, y0, x1, y1, w, color);
                    break;
            }
        }

        private static void DrawSolidOutline(Painter2D painter, float x0, float y0, float x1, float y1, float w, Color color)
        {
            painter.strokeColor = color;
            painter.lineWidth = w;
            painter.lineCap = LineCap.Butt;

            float halfW = w * 0.5f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(x0 + halfW, y0 + halfW));
            painter.LineTo(new Vector2(x1 - halfW, y0 + halfW));
            painter.LineTo(new Vector2(x1 - halfW, y1 - halfW));
            painter.LineTo(new Vector2(x0 + halfW, y1 - halfW));
            painter.ClosePath();
            painter.Stroke();
        }

        private static void DrawDottedOutline(Painter2D painter, float x0, float y0, float x1, float y1, float w, Color color)
        {
            float halfW = w * 0.5f;
            Vector2 pTL = new Vector2(x0 + halfW, y0 + halfW);
            Vector2 pTR = new Vector2(x1 - halfW, y0 + halfW);
            Vector2 pBR = new Vector2(x1 - halfW, y1 - halfW);
            Vector2 pBL = new Vector2(x0 + halfW, y1 - halfW);

            DrawDottedEdge(painter, pTL, pTR, w, color);
            DrawDottedEdge(painter, pTR, pBR, w, color);
            DrawDottedEdge(painter, pBR, pBL, w, color);
            DrawDottedEdge(painter, pBL, pTL, w, color);
        }

        private static void DrawDottedEdge(Painter2D painter, Vector2 start, Vector2 end, float w, Color color)
        {
            float dotSize = Mathf.Max(w, 2f);
            float step = dotSize * 2f;
            float totalLen = Vector2.Distance(start, end);
            if (totalLen <= 0) return;

            Vector2 dir = (end - start).normalized;
            painter.strokeColor = color;
            painter.lineWidth = dotSize;
            painter.lineCap = LineCap.Round;

            for (float d = 0; d < totalLen; d += step)
            {
                Vector2 p1 = start + dir * d;
                Vector2 p2 = start + dir * Mathf.Min(d + 0.1f, totalLen);
                painter.BeginPath();
                painter.MoveTo(p1);
                painter.LineTo(p2);
                painter.Stroke();
            }
        }

        private static void DrawDashedOutline(Painter2D painter, float x0, float y0, float x1, float y1, float w, Color color)
        {
            float halfW = w * 0.5f;
            Vector2 pTL = new Vector2(x0 + halfW, y0 + halfW);
            Vector2 pTR = new Vector2(x1 - halfW, y0 + halfW);
            Vector2 pBR = new Vector2(x1 - halfW, y1 - halfW);
            Vector2 pBL = new Vector2(x0 + halfW, y1 - halfW);

            DrawDashedEdge(painter, pTL, pTR, w, color);
            DrawDashedEdge(painter, pTR, pBR, w, color);
            DrawDashedEdge(painter, pBR, pBL, w, color);
            DrawDashedEdge(painter, pBL, pTL, w, color);
        }

        private static void DrawDashedEdge(Painter2D painter, Vector2 start, Vector2 end, float w, Color color)
        {
            float dashLen = Mathf.Max(w * 3f, 6f);
            float gapLen = Mathf.Max(w * 2f, 4f);
            float step = dashLen + gapLen;
            float totalLen = Vector2.Distance(start, end);
            if (totalLen <= 0) return;

            Vector2 dir = (end - start).normalized;
            painter.strokeColor = color;
            painter.lineWidth = w;
            painter.lineCap = LineCap.Butt;

            for (float d = 0; d < totalLen; d += step)
            {
                Vector2 p1 = start + dir * d;
                Vector2 p2 = start + dir * Mathf.Min(d + dashLen, totalLen);
                painter.BeginPath();
                painter.MoveTo(p1);
                painter.LineTo(p2);
                painter.Stroke();
            }
        }

        private static void DrawDoubleOutline(Painter2D painter, float x0, float y0, float x1, float y1, float w, Color color)
        {
            float subW = Mathf.Max(1f, w / 3f);
            DrawSolidOutline(painter, x0, y0, x1, y1, subW, color);
            DrawSolidOutline(painter, x0 + subW * 2f, y0 + subW * 2f, x1 - subW * 2f, y1 - subW * 2f, subW, color);
        }

        private static void DrawGrooveOutline(Painter2D painter, float x0, float y0, float x1, float y1, float w, Color color)
        {
            float subW = Mathf.Max(1f, w * 0.5f);
            Color dark = MultiplyColor(color, 0.5f);
            Color light = LightenColor(color, 0.4f);
            DrawSolidOutline(painter, x0, y0, x1, y1, subW, dark);
            DrawSolidOutline(painter, x0 + subW, y0 + subW, x1 - subW, y1 - subW, subW, light);
        }

        private static void DrawRidgeOutline(Painter2D painter, float x0, float y0, float x1, float y1, float w, Color color)
        {
            float subW = Mathf.Max(1f, w * 0.5f);
            Color dark = MultiplyColor(color, 0.5f);
            Color light = LightenColor(color, 0.4f);
            DrawSolidOutline(painter, x0, y0, x1, y1, subW, light);
            DrawSolidOutline(painter, x0 + subW, y0 + subW, x1 - subW, y1 - subW, subW, dark);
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
