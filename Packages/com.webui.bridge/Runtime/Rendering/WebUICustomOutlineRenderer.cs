using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WebUIBridge.Runtime.Rendering
{
    public class WebUIOutlineData
    {
        public string Style = "solid";
        public float Width = 0f;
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

            float x = r.x - off - w;
            float y = r.y - off - w;
            float width = r.width + (off + w) * 2f;
            float height = r.height + (off + w) * 2f;

            painter.strokeColor = data.Color;
            painter.lineWidth = w;
            painter.lineCap = LineCap.Butt;

            painter.BeginPath();
            painter.MoveTo(new Vector2(x + w * 0.5f, y + w * 0.5f));
            painter.LineTo(new Vector2(x + width - w * 0.5f, y + w * 0.5f));
            painter.LineTo(new Vector2(x + width - w * 0.5f, y + height - w * 0.5f));
            painter.LineTo(new Vector2(x + w * 0.5f, y + height - w * 0.5f));
            painter.ClosePath();
            painter.Stroke();
        }
    }
}
