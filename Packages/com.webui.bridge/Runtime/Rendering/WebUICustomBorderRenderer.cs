using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WebUIBridge.Runtime.Rendering
{
    public class WebUIBorderData
    {
        public string TopStyle = "solid";
        public string RightStyle = "solid";
        public string BottomStyle = "solid";
        public string LeftStyle = "solid";

        public float TopWidth = 0f;
        public float RightWidth = 0f;
        public float BottomWidth = 0f;
        public float LeftWidth = 0f;

        public Color TopColor = Color.black;
        public Color RightColor = Color.black;
        public Color BottomColor = Color.black;
        public Color LeftColor = Color.black;

        public bool HasBorder =>
            (TopWidth > 0 && TopStyle != "none" && TopStyle != "hidden") ||
            (RightWidth > 0 && RightStyle != "none" && RightStyle != "hidden") ||
            (BottomWidth > 0 && BottomStyle != "none" && BottomStyle != "hidden") ||
            (LeftWidth > 0 && LeftStyle != "none" && LeftStyle != "hidden");
    }

    public static class WebUICustomBorderRenderer
    {
        private static readonly Dictionary<VisualElement, WebUIBorderData> _borderMap = new Dictionary<VisualElement, WebUIBorderData>();
        private static readonly HashSet<VisualElement> _registeredElements = new HashSet<VisualElement>();

        public static WebUIBorderData GetOrCreateBorderData(VisualElement ve)
        {
            if (!_borderMap.TryGetValue(ve, out var data))
            {
                data = new WebUIBorderData();
                _borderMap[ve] = data;
            }
            EnsureRegistered(ve);
            return data;
        }

        private static void EnsureRegistered(VisualElement ve)
        {
            if (_registeredElements.Contains(ve)) return;
            _registeredElements.Add(ve);

            ve.generateVisualContent += OnGenerateVisualContent;
        }

        private static void OnGenerateVisualContent(MeshGenerationContext mgc)
        {
            VisualElement ve = mgc.visualElement;
            if (!_borderMap.TryGetValue(ve, out var data) || data == null || !data.HasBorder) return;

            Rect rect = ve.contentRect;
            float w = rect.width;
            float h = rect.height;

            if (w <= 0 || h <= 0) return;

            float x0 = rect.x;
            float y0 = rect.y;
            float x1 = rect.x + w;
            float y1 = rect.y + h;

            var painter = mgc.painter2D;

            // Render Top Border
            DrawBorderEdge(painter, "top", data.TopStyle, data.TopWidth, data.TopColor, x0, y0 + data.TopWidth * 0.5f, x1, y0 + data.TopWidth * 0.5f);

            // Render Right Border
            DrawBorderEdge(painter, "right", data.RightStyle, data.RightWidth, data.RightColor, x1 - data.RightWidth * 0.5f, y0, x1 - data.RightWidth * 0.5f, y1);

            // Render Bottom Border
            DrawBorderEdge(painter, "bottom", data.BottomStyle, data.BottomWidth, data.BottomColor, x1, y1 - data.BottomWidth * 0.5f, x0, y1 - data.BottomWidth * 0.5f);

            // Render Left Border
            DrawBorderEdge(painter, "left", data.LeftStyle, data.LeftWidth, data.LeftColor, x0 + data.LeftWidth * 0.5f, y1, x0 + data.LeftWidth * 0.5f, y0);
        }

        private static void DrawBorderEdge(Painter2D painter, string side, string style, float width, Color color, float startX, float startY, float endX, float endY)
        {
            if (width <= 0 || style == "none" || style == "hidden" || color.a <= 0) return;

            style = style.ToLowerInvariant().Trim();

            if (style == "inset" || style == "groove")
            {
                color = (side == "top" || side == "left") ? MultiplyColor(color, 0.5f) : LightenColor(color, 0.4f);
                if (style == "inset" || style == "groove") style = "solid";
            }
            else if (style == "outset" || style == "ridge")
            {
                color = (side == "top" || side == "left") ? LightenColor(color, 0.4f) : MultiplyColor(color, 0.5f);
                if (style == "outset" || style == "ridge") style = "solid";
            }

            Vector2 start = new Vector2(startX, startY);
            Vector2 end = new Vector2(endX, endY);
            Vector2 dir = (end - start).normalized;
            float totalLen = Vector2.Distance(start, end);

            if (totalLen <= 0) return;

            if (style == "dotted")
            {
                float dotSize = Mathf.Max(width, 2f);
                float step = dotSize * 2f;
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
            else if (style == "dashed")
            {
                float dashLen = Mathf.Max(width * 3f, 6f);
                float gapLen = Mathf.Max(width * 2f, 4f);
                float step = dashLen + gapLen;
                painter.strokeColor = color;
                painter.lineWidth = width;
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
            else if (style == "double")
            {
                float subW = Mathf.Max(1f, width / 3f);
                Vector2 normal = new Vector2(-dir.y, dir.x);

                // Outer line
                Vector2 p1Outer = start - normal * (subW);
                Vector2 p2Outer = end - normal * (subW);
                painter.strokeColor = color;
                painter.lineWidth = subW;
                painter.BeginPath();
                painter.MoveTo(p1Outer);
                painter.LineTo(p2Outer);
                painter.Stroke();

                // Inner line
                Vector2 p1Inner = start + normal * (subW);
                Vector2 p2Inner = end + normal * (subW);
                painter.strokeColor = color;
                painter.lineWidth = subW;
                painter.BeginPath();
                painter.MoveTo(p1Inner);
                painter.LineTo(p2Inner);
                painter.Stroke();
            }
            else // solid
            {
                painter.strokeColor = color;
                painter.lineWidth = width;
                painter.lineCap = LineCap.Butt;
                painter.BeginPath();
                painter.MoveTo(start);
                painter.LineTo(end);
                painter.Stroke();
            }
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
