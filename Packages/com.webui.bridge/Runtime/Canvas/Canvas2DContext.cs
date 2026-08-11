using System;
using System.Collections.Generic;
using UnityEngine;

namespace WebUIBridge.Runtime.Canvas
{
    public class Canvas2DContext
    {
        private Texture2D _texture;
        private Color[] _pixels;
        private int _width;
        private int _height;

        public Color FillColor { get; set; } = Color.black;
        public Color StrokeColor { get; set; } = Color.black;
        public float LineWidth { get; set; } = 1.0f;
        public string Font { get; set; } = "10px sans-serif";
        public string TextAlign { get; set; } = "left";
        public string TextBaseline { get; set; } = "alphabetic";

        private List<Vector2> _currentPath = new List<Vector2>();

        public Texture2D Texture => _texture;
        public int Width => _width;
        public int Height => _height;

        public Action OnCanvasUpdated;

        public Canvas2DContext(int width = 300, int height = 150)
        {
            _width = Mathf.Max(1, width);
            _height = Mathf.Max(1, height);
            _texture = new Texture2D(_width, _height, TextureFormat.RGBA32, false);
            _texture.filterMode = FilterMode.Bilinear;
            _texture.wrapMode = TextureWrapMode.Clamp;
            _pixels = new Color[_width * _height];
            ClearRect(0, 0, _width, _height);
        }

        public void Resize(int width, int height)
        {
            if (width <= 0 || height <= 0) return;
            if (_width == width && _height == height) return;

            _width = width;
            _height = height;
            _texture = new Texture2D(_width, _height, TextureFormat.RGBA32, false);
            _texture.filterMode = FilterMode.Bilinear;
            _texture.wrapMode = TextureWrapMode.Clamp;
            _pixels = new Color[_width * _height];
            ClearRect(0, 0, _width, _height);
        }

        public void SetFillStyle(string colorStr)
        {
            FillColor = ParseColor(colorStr);
        }

        public void SetStrokeStyle(string colorStr)
        {
            StrokeColor = ParseColor(colorStr);
        }

        public void FillRect(float x, float y, float w, float h)
        {
            int startX = Mathf.Clamp((int)x, 0, _width);
            int startY = Mathf.Clamp((int)(_height - (y + h)), 0, _height);
            int endX = Mathf.Clamp((int)(x + w), 0, _width);
            int endY = Mathf.Clamp((int)(_height - y), 0, _height);

            for (int py = startY; py < endY; py++)
            {
                for (int px = startX; px < endX; px++)
                {
                    _pixels[py * _width + px] = FillColor;
                }
            }
            Apply();
        }

        public void StrokeRect(float x, float y, float w, float h)
        {
            DrawLine(x, y, x + w, y, StrokeColor, LineWidth);
            DrawLine(x + w, y, x + w, y + h, StrokeColor, LineWidth);
            DrawLine(x + w, y + h, x, y + h, StrokeColor, LineWidth);
            DrawLine(x, y + h, x, y, StrokeColor, LineWidth);
            Apply();
        }

        public void ClearRect(float x, float y, float w, float h)
        {
            int startX = Mathf.Clamp((int)x, 0, _width);
            int startY = Mathf.Clamp((int)(_height - (y + h)), 0, _height);
            int endX = Mathf.Clamp((int)(x + w), 0, _width);
            int endY = Mathf.Clamp((int)(_height - y), 0, _height);

            for (int py = startY; py < endY; py++)
            {
                for (int px = startX; px < endX; px++)
                {
                    _pixels[py * _width + px] = Color.clear;
                }
            }
            Apply();
        }

        public void BeginPath()
        {
            _currentPath.Clear();
        }

        public void ClosePath()
        {
            if (_currentPath.Count > 2)
            {
                _currentPath.Add(_currentPath[0]);
            }
        }

        public void MoveTo(float x, float y)
        {
            _currentPath.Add(new Vector2(x, y));
        }

        public void LineTo(float x, float y)
        {
            _currentPath.Add(new Vector2(x, y));
        }

        public void Rect(float x, float y, float w, float h)
        {
            BeginPath();
            MoveTo(x, y);
            LineTo(x + w, y);
            LineTo(x + w, y + h);
            LineTo(x, y + h);
            ClosePath();
        }

        public void Arc(float cx, float cy, float radius, float startAngle, float endAngle, bool counterclockwise = false)
        {
            int steps = Mathf.Max(12, (int)(radius * 0.8f));
            float angleSpan = endAngle - startAngle;
            if (counterclockwise && angleSpan > 0) angleSpan -= 2 * Mathf.PI;
            if (!counterclockwise && angleSpan < 0) angleSpan += 2 * Mathf.PI;

            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float angle = startAngle + t * angleSpan;
                float px = cx + Mathf.Cos(angle) * radius;
                float py = cy + Mathf.Sin(angle) * radius;
                _currentPath.Add(new Vector2(px, py));
            }
        }

        public void Stroke()
        {
            if (_currentPath.Count < 2) return;
            for (int i = 0; i < _currentPath.Count - 1; i++)
            {
                Vector2 p1 = _currentPath[i];
                Vector2 p2 = _currentPath[i + 1];
                DrawLine(p1.x, p1.y, p2.x, p2.y, StrokeColor, LineWidth);
            }
            Apply();
        }

        public void Fill()
        {
            if (_currentPath.Count < 3) return;
            // Simple bounding box polygon fill algorithm
            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;

            foreach (var p in _currentPath)
            {
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.y < minY) minY = p.y;
                if (p.y > maxY) maxY = p.y;
            }

            int iMinX = Mathf.Clamp((int)minX, 0, _width);
            int iMaxX = Mathf.Clamp((int)maxX, 0, _width);
            int iMinY = Mathf.Clamp((int)minY, 0, _height);
            int iMaxY = Mathf.Clamp((int)maxY, 0, _height);

            for (int y = iMinY; y < iMaxY; y++)
            {
                for (int x = iMinX; x < iMaxX; x++)
                {
                    if (IsPointInPolygon(new Vector2(x + 0.5f, y + 0.5f), _currentPath))
                    {
                        int py = _height - 1 - y;
                        if (py >= 0 && py < _height && x >= 0 && x < _width)
                        {
                            _pixels[py * _width + x] = FillColor;
                        }
                    }
                }
            }
            Apply();
        }

        public void DrawImage(Texture2D image, float dx, float dy, float dw = -1, float dh = -1)
        {
            if (image == null) return;
            float targetW = dw > 0 ? dw : image.width;
            float targetH = dh > 0 ? dh : image.height;

            int startX = Mathf.Clamp((int)dx, 0, _width);
            int startY = Mathf.Clamp((int)(_height - (dy + targetH)), 0, _height);
            int endX = Mathf.Clamp((int)(dx + targetW), 0, _width);
            int endY = Mathf.Clamp((int)(_height - dy), 0, _height);

            for (int py = startY; py < endY; py++)
            {
                float uY = 1.0f - (float)(py - startY) / targetH;
                for (int px = startX; px < endX; px++)
                {
                    float uX = (float)(px - startX) / targetW;
                    Color srcCol = image.GetPixelBilinear(uX, uY);
                    if (srcCol.a > 0.01f)
                    {
                        _pixels[py * _width + px] = Color.Lerp(_pixels[py * _width + px], srcCol, srcCol.a);
                    }
                }
            }
            Apply();
        }

        private void DrawLine(float x0, float y0, float x1, float y1, Color color, float width)
        {
            int w = (int)Mathf.Max(1, width);
            float dx = Mathf.Abs(x1 - x0);
            float dy = Mathf.Abs(y1 - y0);
            int steps = (int)Mathf.Max(dx, dy);

            if (steps == 0) return;

            float xInc = (x1 - x0) / steps;
            float yInc = (y1 - y0) / steps;

            float cx = x0;
            float cy = y0;

            for (int i = 0; i <= steps; i++)
            {
                int px = (int)cx;
                int py = _height - 1 - (int)cy;

                for (int wx = -w / 2; wx <= w / 2; wx++)
                {
                    for (int wy = -w / 2; wy <= w / 2; wy++)
                    {
                        int ix = px + wx;
                        int iy = py + wy;
                        if (ix >= 0 && ix < _width && iy >= 0 && iy < _height)
                        {
                            _pixels[iy * _width + ix] = color;
                        }
                    }
                }

                cx += xInc;
                cy += yInc;
            }
        }

        private bool IsPointInPolygon(Vector2 p, List<Vector2> poly)
        {
            bool inside = false;
            int j = poly.Count - 1;
            for (int i = 0; i < poly.Count; i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                {
                    inside = !inside;
                }
                j = i;
            }
            return inside;
        }

        public void Apply()
        {
            _texture.SetPixels(_pixels);
            _texture.Apply();
            OnCanvasUpdated?.Invoke();
        }

        public static Color ParseColor(string colorStr)
        {
            if (string.IsNullOrWhiteSpace(colorStr)) return Color.black;
            if (ColorUtility.TryParseHtmlString(colorStr, out Color c)) return c;
            return Color.black;
        }
    }
}
