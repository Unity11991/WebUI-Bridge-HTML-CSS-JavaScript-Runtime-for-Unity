using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace WebUIBridge.Runtime.Canvas
{
    public class CanvasGradient
    {
        public struct ColorStop
        {
            public float Offset;
            public Color Color;
        }

        public bool IsRadial { get; set; }
        public float X0 { get; set; }
        public float Y0 { get; set; }
        public float R0 { get; set; }
        public float X1 { get; set; }
        public float Y1 { get; set; }
        public float R1 { get; set; }

        public List<ColorStop> ColorStops { get; } = new List<ColorStop>();

        public void AddColorStop(float offset, string colorStr)
        {
            Color c = Canvas2DContext.ParseColor(colorStr);
            ColorStops.Add(new ColorStop { Offset = Mathf.Clamp01(offset), Color = c });
            ColorStops.Sort((a, b) => a.Offset.CompareTo(b.Offset));
        }

        public Color Evaluate(float x, float y)
        {
            if (ColorStops.Count == 0) return Color.black;
            if (ColorStops.Count == 1) return ColorStops[0].Color;

            float t = 0f;
            if (!IsRadial)
            {
                // Linear gradient along vector (X0, Y0) -> (X1, Y1)
                float dx = X1 - X0;
                float dy = Y1 - Y0;
                float lenSq = dx * dx + dy * dy;
                if (lenSq > 0.0001f)
                {
                    t = ((x - X0) * dx + (y - Y0) * dy) / lenSq;
                }
            }
            else
            {
                // Radial / circular gradient from (X0, Y0, R0) to (X1, Y1, R1)
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(X0, Y0));
                float rDiff = R1 - R0;
                if (Mathf.Abs(rDiff) > 0.0001f)
                {
                    t = (dist - R0) / rDiff;
                }
                else if (R1 > 0)
                {
                    t = dist / R1;
                }
            }

            t = Mathf.Clamp01(t);

            if (t <= ColorStops[0].Offset) return ColorStops[0].Color;
            if (t >= ColorStops[ColorStops.Count - 1].Offset) return ColorStops[ColorStops.Count - 1].Color;

            for (int i = 0; i < ColorStops.Count - 1; i++)
            {
                if (t >= ColorStops[i].Offset && t <= ColorStops[i + 1].Offset)
                {
                    float span = ColorStops[i + 1].Offset - ColorStops[i].Offset;
                    float localT = (span > 0) ? (t - ColorStops[i].Offset) / span : 0f;
                    return Color.Lerp(ColorStops[i].Color, ColorStops[i + 1].Color, localT);
                }
            }

            return ColorStops[ColorStops.Count - 1].Color;
        }
    }

    public class TextMetrics
    {
        public float width { get; set; }
    }

    public class Canvas2DContext
    {
        private Texture2D _texture;
        private Color[] _pixels;
        private int _width;
        private int _height;

        private object _fillStyle = Color.black;
        private object _strokeStyle = Color.black;

        public object FillStyle
        {
            get => _fillStyle;
            set
            {
                _fillStyle = value;
                if (value is Color c) FillColor = c;
                else if (value is string s) FillColor = ParseColor(s);
            }
        }

        public object StrokeStyle
        {
            get => _strokeStyle;
            set
            {
                _strokeStyle = value;
                if (value is Color c) StrokeColor = c;
                else if (value is string s) StrokeColor = ParseColor(s);
            }
        }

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
            FillStyle = colorStr;
            FillColor = ParseColor(colorStr);
        }

        public void SetStrokeStyle(string colorStr)
        {
            StrokeStyle = colorStr;
            StrokeColor = ParseColor(colorStr);
        }

        public CanvasGradient CreateLinearGradient(float x0, float y0, float x1, float y1)
        {
            return new CanvasGradient
            {
                IsRadial = false,
                X0 = x0,
                Y0 = y0,
                X1 = x1,
                Y1 = y1
            };
        }

        public CanvasGradient CreateRadialGradient(float x0, float y0, float r0, float x1, float y1, float r1)
        {
            return new CanvasGradient
            {
                IsRadial = true,
                X0 = x0,
                Y0 = y0,
                R0 = r0,
                X1 = x1,
                Y1 = y1,
                R1 = r1
            };
        }

        public Color GetFillColorAt(float x, float y)
        {
            if (FillStyle is CanvasGradient grad)
            {
                return grad.Evaluate(x, y);
            }
            return FillColor;
        }

        public Color GetStrokeColorAt(float x, float y)
        {
            if (StrokeStyle is CanvasGradient grad)
            {
                return grad.Evaluate(x, y);
            }
            return StrokeColor;
        }

        public void FillRect(float x, float y, float w, float h)
        {
            int startX = Mathf.Clamp((int)x, 0, _width);
            int startY = Mathf.Clamp((int)(_height - (y + h)), 0, _height);
            int endX = Mathf.Clamp((int)(x + w), 0, _width);
            int endY = Mathf.Clamp((int)(_height - y), 0, _height);

            for (int py = startY; py < endY; py++)
            {
                float canvasY = _height - 1 - py;
                for (int px = startX; px < endX; px++)
                {
                    float canvasX = px;
                    Color col = GetFillColorAt(canvasX, canvasY);
                    if (col.a > 0.001f)
                    {
                        if (col.a >= 0.999f)
                            _pixels[py * _width + px] = col;
                        else
                            _pixels[py * _width + px] = Color.Lerp(_pixels[py * _width + px], col, col.a);
                    }
                }
            }
            Apply();
        }

        public void StrokeRect(float x, float y, float w, float h)
        {
            DrawLine(x, y, x + w, y, LineWidth, true);
            DrawLine(x + w, y, x + w, y + h, LineWidth, true);
            DrawLine(x + w, y + h, x, y + h, LineWidth, true);
            DrawLine(x, y + h, x, y, LineWidth, true);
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
                DrawLine(p1.x, p1.y, p2.x, p2.y, LineWidth, true);
            }
            Apply();
        }

        public void Fill()
        {
            if (_currentPath.Count < 3) return;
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
                            Color col = GetFillColorAt(x, y);
                            if (col.a >= 0.999f)
                                _pixels[py * _width + x] = col;
                            else
                                _pixels[py * _width + x] = Color.Lerp(_pixels[py * _width + x], col, col.a);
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

            DrawImage(image, 0, 0, image.width, image.height, dx, dy, targetW, targetH);
        }

        public void DrawImage(Texture2D image, float sx, float sy, float sw, float sh, float dx, float dy, float dw, float dh)
        {
            if (image == null) return;

            float targetW = dw > 0 ? dw : image.width;
            float targetH = dh > 0 ? dh : image.height;
            float srcW = sw > 0 ? sw : image.width;
            float srcH = sh > 0 ? sh : image.height;

            int minCanvasX = Mathf.Clamp((int)dx, 0, _width);
            int maxCanvasX = Mathf.Clamp((int)Math.Ceiling(dx + targetW), 0, _width);
            int minCanvasY = Mathf.Clamp((int)dy, 0, _height);
            int maxCanvasY = Mathf.Clamp((int)Math.Ceiling(dy + targetH), 0, _height);

            for (int canvasY = minCanvasY; canvasY < maxCanvasY; canvasY++)
            {
                float fracY = (canvasY - dy) / targetH;
                float srcPixelY = sy + fracY * srcH;
                float normY = 1.0f - (srcPixelY / image.height);
                int texY = _height - 1 - canvasY;

                for (int canvasX = minCanvasX; canvasX < maxCanvasX; canvasX++)
                {
                    float fracX = (canvasX - dx) / targetW;
                    float srcPixelX = sx + fracX * srcW;
                    float normX = srcPixelX / image.width;

                    Color srcCol = image.GetPixelBilinear(normX, normY);
                    if (srcCol.a > 0.01f)
                    {
                        _pixels[texY * _width + canvasX] = Color.Lerp(_pixels[texY * _width + canvasX], srcCol, srcCol.a);
                    }
                }
            }
            Apply();
        }

        public float GetCharacterWidth(char c, float fontSize)
        {
            if (c == 'i' || c == 'l' || c == '|' || c == '!' || c == ':' || c == ';' || c == '.' || c == '\'' || c == '`')
                return fontSize * 0.26f;
            if (c == 'r' || c == 't' || c == 'f' || c == 'j' || c == ' ' || c == '-' || c == '(' || c == ')' || c == '[' || c == ']')
                return fontSize * 0.38f;
            if (c == 'm' || c == 'w' || c == 'M' || c == 'W' || c == '@' || c == '%')
                return fontSize * 0.72f;
            if (char.IsUpper(c) || c == 'O' || c == 'Q' || c == '&' || c == '#')
                return fontSize * 0.58f;
            return fontSize * 0.48f;
        }

        public TextMetrics MeasureText(string text)
        {
            if (string.IsNullOrEmpty(text)) return new TextMetrics { width = 0 };
            float fontSize = ParseFontSize(Font);
            float totalW = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                totalW += GetCharacterWidth(text[i], fontSize);
            }
            return new TextMetrics { width = totalW };
        }

        public void FillText(string text, float x, float y, float maxWidth = -1)
        {
            DrawTextInternal(text, x, y, maxWidth, isStroke: false);
        }

        public void StrokeText(string text, float x, float y, float maxWidth = -1)
        {
            DrawTextInternal(text, x, y, maxWidth, isStroke: true);
        }

        private void DrawTextInternal(string text, float x, float y, float maxWidth, bool isStroke)
        {
            if (string.IsNullOrEmpty(text)) return;

            float fontSize = ParseFontSize(Font);
            float totalWidth = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                totalWidth += GetCharacterWidth(text[i], fontSize);
            }

            if (maxWidth > 0 && totalWidth > maxWidth)
            {
                float scaleFactor = maxWidth / totalWidth;
                totalWidth = maxWidth;
                fontSize *= scaleFactor;
            }

            float startX = x;
            string align = TextAlign?.ToLowerInvariant() ?? "left";
            if (align == "center") startX -= totalWidth / 2f;
            else if (align == "right" || align == "end") startX -= totalWidth;

            float baselineY = y;
            string baseline = TextBaseline?.ToLowerInvariant() ?? "alphabetic";
            if (baseline == "top" || baseline == "hanging") baselineY = y + fontSize * 0.75f;
            else if (baseline == "middle") baselineY = y + fontSize * 0.30f;
            else if (baseline == "bottom" || baseline == "ideographic") baselineY = y - fontSize * 0.15f;

            float curX = startX;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                float charW = GetCharacterWidth(c, fontSize);
                if (c != ' ')
                {
                    DrawGlyph(c, curX, baselineY, fontSize, charW, isStroke);
                }
                curX += charW;
            }

            Apply();
        }

        private void DrawGlyph(char c, float gx, float baselineY, float fontSize, float charW, bool isStroke)
        {
            byte[] glyph = GetGlyphData(c);

            float glyphHeight = fontSize * 0.95f;
            float topY = baselineY - fontSize * 0.75f;

            int minPx = Mathf.Clamp(Mathf.FloorToInt(gx - 1), 0, _width);
            int maxPx = Mathf.Clamp(Mathf.CeilToInt(gx + charW + 1), 0, _width);
            int minPy = Mathf.Clamp(Mathf.FloorToInt(topY - 1), 0, _height);
            int maxPy = Mathf.Clamp(Mathf.CeilToInt(topY + glyphHeight + 1), 0, _height);

            for (int py = minPy; py < maxPy; py++)
            {
                float v = (py - topY) / glyphHeight * 7.0f;
                int texY = _height - 1 - py;
                if (texY < 0 || texY >= _height) continue;

                for (int px = minPx; px < maxPx; px++)
                {
                    float u = (px - gx) / charW * 5.0f;
                    float val = SampleGlyph(glyph, u, v);

                    if (!isStroke)
                    {
                        if (val > 0.15f)
                        {
                            float alpha = Mathf.SmoothStep(0.2f, 0.75f, val);
                            Color col = GetFillColorAt(px, py);
                            _pixels[texY * _width + px] = Color.Lerp(_pixels[texY * _width + px], col, alpha * col.a);
                        }
                    }
                    else
                    {
                        float outline = Mathf.Clamp01(1.0f - Mathf.Abs(val - 0.45f) * 3.5f);
                        if (outline > 0.1f)
                        {
                            float alpha = Mathf.SmoothStep(0.15f, 0.8f, outline);
                            Color col = GetStrokeColorAt(px, py);
                            _pixels[texY * _width + px] = Color.Lerp(_pixels[texY * _width + px], col, alpha * col.a);
                        }
                    }
                }
            }
        }

        private float SampleGlyph(byte[] glyph, float u, float v)
        {
            if (u < -0.5f || u >= 5.5f || v < -0.5f || v >= 7.5f) return 0f;
            int u0 = Mathf.FloorToInt(u);
            int v0 = Mathf.FloorToInt(v);
            int u1 = u0 + 1;
            int v1 = v0 + 1;

            float fracU = u - u0;
            float fracV = v - v0;

            float s00 = GetBit(glyph, u0, v0);
            float s10 = GetBit(glyph, u1, v0);
            float s01 = GetBit(glyph, u0, v1);
            float s11 = GetBit(glyph, u1, v1);

            float topRow = Mathf.Lerp(s00, s10, fracU);
            float botRow = Mathf.Lerp(s01, s11, fracU);
            return Mathf.Lerp(topRow, botRow, fracV);
        }

        private float GetBit(byte[] glyph, int col, int row)
        {
            if (col < 0 || col >= 5 || row < 0 || row >= 7) return 0f;
            return ((glyph[col] >> row) & 1) == 1 ? 1f : 0f;
        }

        private float ParseFontSize(string fontStr)
        {
            if (string.IsNullOrWhiteSpace(fontStr)) return 14f;
            var match = System.Text.RegularExpressions.Regex.Match(fontStr, @"(\d+(\.\d+)?)px", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (match.Success && float.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float sz))
            {
                return sz;
            }
            return 14f;
        }

        private byte[] GetGlyphData(char c)
        {
            if (c >= 32 && c <= 126 && c - 32 < Font5x7.Length)
            {
                return Font5x7[c - 32];
            }
            return Font5x7['?' - 32];
        }

        private static readonly byte[][] Font5x7 = new byte[][]
        {
            new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00 }, // 32 ' '
            new byte[] { 0x00, 0x00, 0x5F, 0x00, 0x00 }, // 33 '!'
            new byte[] { 0x00, 0x07, 0x00, 0x07, 0x00 }, // 34 '"'
            new byte[] { 0x14, 0x7F, 0x14, 0x7F, 0x14 }, // 35 '#'
            new byte[] { 0x24, 0x2A, 0x7F, 0x2A, 0x12 }, // 36 '$'
            new byte[] { 0x23, 0x13, 0x08, 0x64, 0x62 }, // 37 '%'
            new byte[] { 0x36, 0x49, 0x55, 0x22, 0x50 }, // 38 '&'
            new byte[] { 0x00, 0x05, 0x03, 0x00, 0x00 }, // 39 '''
            new byte[] { 0x00, 0x1C, 0x22, 0x41, 0x00 }, // 40 '('
            new byte[] { 0x00, 0x41, 0x22, 0x1C, 0x00 }, // 41 ')'
            new byte[] { 0x14, 0x08, 0x3E, 0x08, 0x14 }, // 42 '*'
            new byte[] { 0x08, 0x08, 0x3E, 0x08, 0x08 }, // 43 '+'
            new byte[] { 0x00, 0x50, 0x30, 0x00, 0x00 }, // 44 ','
            new byte[] { 0x08, 0x08, 0x08, 0x08, 0x08 }, // 45 '-'
            new byte[] { 0x00, 0x60, 0x60, 0x00, 0x00 }, // 46 '.'
            new byte[] { 0x20, 0x10, 0x08, 0x04, 0x02 }, // 47 '/'
            new byte[] { 0x3E, 0x51, 0x49, 0x45, 0x3E }, // 48 '0'
            new byte[] { 0x00, 0x42, 0x7F, 0x40, 0x00 }, // 49 '1'
            new byte[] { 0x42, 0x61, 0x51, 0x49, 0x46 }, // 50 '2'
            new byte[] { 0x21, 0x41, 0x45, 0x4B, 0x31 }, // 51 '3'
            new byte[] { 0x18, 0x14, 0x12, 0x7F, 0x10 }, // 52 '4'
            new byte[] { 0x27, 0x45, 0x45, 0x45, 0x39 }, // 53 '5'
            new byte[] { 0x3C, 0x4A, 0x49, 0x49, 0x30 }, // 54 '6'
            new byte[] { 0x01, 0x71, 0x09, 0x05, 0x03 }, // 55 '7'
            new byte[] { 0x36, 0x49, 0x49, 0x49, 0x36 }, // 56 '8'
            new byte[] { 0x06, 0x49, 0x49, 0x29, 0x1E }, // 57 '9'
            new byte[] { 0x00, 0x36, 0x36, 0x00, 0x00 }, // 58 ':'
            new byte[] { 0x00, 0x56, 0x36, 0x00, 0x00 }, // 59 ';'
            new byte[] { 0x08, 0x14, 0x22, 0x41, 0x00 }, // 60 '<'
            new byte[] { 0x14, 0x14, 0x14, 0x14, 0x14 }, // 61 '='
            new byte[] { 0x00, 0x41, 0x22, 0x14, 0x08 }, // 62 '>'
            new byte[] { 0x02, 0x01, 0x51, 0x09, 0x06 }, // 63 '?'
            new byte[] { 0x32, 0x49, 0x79, 0x41, 0x3E }, // 64 '@'
            new byte[] { 0x7E, 0x11, 0x11, 0x11, 0x7E }, // 65 'A'
            new byte[] { 0x7F, 0x49, 0x49, 0x49, 0x36 }, // 66 'B'
            new byte[] { 0x3E, 0x41, 0x41, 0x41, 0x22 }, // 67 'C'
            new byte[] { 0x7F, 0x41, 0x41, 0x22, 0x1C }, // 68 'D'
            new byte[] { 0x7F, 0x49, 0x49, 0x49, 0x41 }, // 69 'E'
            new byte[] { 0x7F, 0x09, 0x09, 0x09, 0x01 }, // 70 'F'
            new byte[] { 0x3E, 0x41, 0x49, 0x49, 0x7A }, // 71 'G'
            new byte[] { 0x7F, 0x08, 0x08, 0x08, 0x7F }, // 72 'H'
            new byte[] { 0x00, 0x41, 0x7F, 0x41, 0x00 }, // 73 'I'
            new byte[] { 0x20, 0x40, 0x41, 0x3F, 0x01 }, // 74 'J'
            new byte[] { 0x7F, 0x08, 0x14, 0x22, 0x41 }, // 75 'K'
            new byte[] { 0x7F, 0x40, 0x40, 0x40, 0x40 }, // 76 'L'
            new byte[] { 0x7F, 0x02, 0x0C, 0x02, 0x7F }, // 77 'M'
            new byte[] { 0x7F, 0x04, 0x08, 0x10, 0x7F }, // 78 'N'
            new byte[] { 0x3E, 0x41, 0x41, 0x41, 0x3E }, // 79 'O'
            new byte[] { 0x7F, 0x09, 0x09, 0x09, 0x06 }, // 80 'P'
            new byte[] { 0x3E, 0x41, 0x51, 0x21, 0x5E }, // 81 'Q'
            new byte[] { 0x7F, 0x09, 0x19, 0x29, 0x46 }, // 82 'R'
            new byte[] { 0x46, 0x49, 0x49, 0x49, 0x31 }, // 83 'S'
            new byte[] { 0x01, 0x01, 0x7F, 0x01, 0x01 }, // 84 'T'
            new byte[] { 0x3F, 0x40, 0x40, 0x40, 0x3F }, // 85 'U'
            new byte[] { 0x1F, 0x20, 0x40, 0x20, 0x1F }, // 86 'V'
            new byte[] { 0x7F, 0x20, 0x18, 0x20, 0x7F }, // 87 'W'
            new byte[] { 0x63, 0x14, 0x08, 0x14, 0x63 }, // 88 'X'
            new byte[] { 0x07, 0x08, 0x70, 0x08, 0x07 }, // 89 'Y'
            new byte[] { 0x61, 0x51, 0x49, 0x45, 0x43 }, // 90 'Z'
            new byte[] { 0x00, 0x7F, 0x41, 0x41, 0x00 }, // 91 '['
            new byte[] { 0x02, 0x04, 0x08, 0x10, 0x20 }, // 92 '\\'
            new byte[] { 0x00, 0x41, 0x41, 0x7F, 0x00 }, // 93 ']'
            new byte[] { 0x04, 0x02, 0x01, 0x02, 0x04 }, // 94 '^'
            new byte[] { 0x40, 0x40, 0x40, 0x40, 0x40 }, // 95 '_'
            new byte[] { 0x00, 0x01, 0x02, 0x04, 0x00 }, // 96 '`'
            new byte[] { 0x20, 0x54, 0x54, 0x54, 0x78 }, // 97 'a'
            new byte[] { 0x7F, 0x48, 0x44, 0x44, 0x38 }, // 98 'b'
            new byte[] { 0x38, 0x44, 0x44, 0x44, 0x20 }, // 99 'c'
            new byte[] { 0x38, 0x44, 0x44, 0x48, 0x7F }, // 100 'd'
            new byte[] { 0x38, 0x54, 0x54, 0x54, 0x18 }, // 101 'e'
            new byte[] { 0x08, 0x7E, 0x09, 0x01, 0x02 }, // 102 'f'
            new byte[] { 0x0C, 0x52, 0x52, 0x52, 0x3E }, // 103 'g'
            new byte[] { 0x7F, 0x08, 0x04, 0x04, 0x78 }, // 104 'h'
            new byte[] { 0x00, 0x44, 0x7D, 0x40, 0x00 }, // 105 'i'
            new byte[] { 0x20, 0x40, 0x44, 0x3D, 0x00 }, // 106 'j'
            new byte[] { 0x7F, 0x10, 0x28, 0x44, 0x00 }, // 107 'k'
            new byte[] { 0x00, 0x41, 0x7F, 0x40, 0x00 }, // 108 'l'
            new byte[] { 0x7C, 0x04, 0x18, 0x04, 0x78 }, // 109 'm'
            new byte[] { 0x7C, 0x08, 0x04, 0x04, 0x78 }, // 110 'n'
            new byte[] { 0x38, 0x44, 0x44, 0x44, 0x38 }, // 111 'o'
            new byte[] { 0x7C, 0x14, 0x14, 0x14, 0x08 }, // 112 'p'
            new byte[] { 0x08, 0x14, 0x14, 0x18, 0x7C }, // 113 'q'
            new byte[] { 0x7C, 0x08, 0x04, 0x04, 0x08 }, // 114 'r'
            new byte[] { 0x48, 0x54, 0x54, 0x54, 0x20 }, // 115 's'
            new byte[] { 0x04, 0x3F, 0x44, 0x40, 0x20 }, // 116 't'
            new byte[] { 0x3C, 0x40, 0x40, 0x20, 0x7C }, // 117 'u'
            new byte[] { 0x1C, 0x20, 0x40, 0x20, 0x1C }, // 118 'v'
            new byte[] { 0x3C, 0x40, 0x30, 0x40, 0x3C }, // 119 'w'
            new byte[] { 0x44, 0x28, 0x10, 0x28, 0x44 }, // 120 'x'
            new byte[] { 0x0C, 0x50, 0x50, 0x50, 0x3C }, // 121 'y'
            new byte[] { 0x44, 0x64, 0x54, 0x4C, 0x44 }, // 122 'z'
            new byte[] { 0x00, 0x08, 0x36, 0x41, 0x00 }, // 123 '{'
            new byte[] { 0x00, 0x00, 0x7F, 0x00, 0x00 }, // 124 '|'
            new byte[] { 0x00, 0x41, 0x36, 0x08, 0x00 }, // 125 '}'
            new byte[] { 0x08, 0x04, 0x08, 0x10, 0x08 }  // 126 '~'
        };

        private void DrawLine(float x0, float y0, float x1, float y1, float width, bool isStroke)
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
                            Color color = isStroke ? GetStrokeColorAt(cx, cy) : GetFillColorAt(cx, cy);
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
