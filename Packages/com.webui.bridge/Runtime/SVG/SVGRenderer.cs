using System;
using System.Collections.Generic;
using UnityEngine;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.Canvas;

namespace WebUIBridge.Runtime.SVG
{
    public static class SVGRenderer
    {
        public static Texture2D RenderSVGToTexture(Element svgElem, int defaultWidth = 300, int defaultHeight = 150)
        {
            int w = defaultWidth;
            int h = defaultHeight;

            if (int.TryParse(svgElem.GetAttribute("width"), out int parsedW)) w = parsedW;
            if (int.TryParse(svgElem.GetAttribute("height"), out int parsedH)) h = parsedH;

            var ctx = new Canvas2DContext(w, h);
            ctx.ClearRect(0, 0, w, h);

            RenderNode(svgElem, ctx);

            return ctx.Texture;
        }

        private static void RenderNode(Node node, Canvas2DContext ctx)
        {
            foreach (var child in node.ChildNodes)
            {
                if (child is Element elem)
                {
                    RenderElement(elem, ctx);
                }
            }
        }

        private static void RenderElement(Element elem, Canvas2DContext ctx)
        {
            string tag = elem.TagName.ToLowerInvariant();
            string fill = elem.GetAttribute("fill") ?? "#000000";
            string stroke = elem.GetAttribute("stroke") ?? "none";
            float strokeWidth = 1.0f;
            if (float.TryParse(elem.GetAttribute("stroke-width"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float sw))
            {
                strokeWidth = sw;
            }

            bool hasFill = !string.Equals(fill, "none", StringComparison.OrdinalIgnoreCase);
            bool hasStroke = !string.Equals(stroke, "none", StringComparison.OrdinalIgnoreCase);

            ctx.SetFillStyle(fill);
            ctx.SetStrokeStyle(stroke);
            ctx.LineWidth = strokeWidth;

            switch (tag)
            {
                case "rect":
                    float rx = ParseFloat(elem.GetAttribute("x"));
                    float ry = ParseFloat(elem.GetAttribute("y"));
                    float rw = ParseFloat(elem.GetAttribute("width"));
                    float rh = ParseFloat(elem.GetAttribute("height"));
                    if (hasFill) ctx.FillRect(rx, ry, rw, rh);
                    if (hasStroke) ctx.StrokeRect(rx, ry, rw, rh);
                    break;

                case "circle":
                    float cx = ParseFloat(elem.GetAttribute("cx"));
                    float cy = ParseFloat(elem.GetAttribute("cy"));
                    float r = ParseFloat(elem.GetAttribute("r"));
                    ctx.BeginPath();
                    ctx.Arc(cx, cy, r, 0, (float)(2 * System.Math.PI));
                    if (hasFill) ctx.Fill();
                    if (hasStroke) ctx.Stroke();
                    break;

                case "ellipse":
                    float ecx = ParseFloat(elem.GetAttribute("cx"));
                    float ecy = ParseFloat(elem.GetAttribute("cy"));
                    float erx = ParseFloat(elem.GetAttribute("rx"));
                    float ery = ParseFloat(elem.GetAttribute("ry"));
                    ctx.BeginPath();
                    ctx.Arc(ecx, ecy, (erx + ery) / 2f, 0, (float)(2 * System.Math.PI));
                    if (hasFill) ctx.Fill();
                    if (hasStroke) ctx.Stroke();
                    break;

                case "line":
                    float lx1 = ParseFloat(elem.GetAttribute("x1"));
                    float ly1 = ParseFloat(elem.GetAttribute("y1"));
                    float lx2 = ParseFloat(elem.GetAttribute("x2"));
                    float ly2 = ParseFloat(elem.GetAttribute("y2"));
                    ctx.BeginPath();
                    ctx.MoveTo(lx1, ly1);
                    ctx.LineTo(lx2, ly2);
                    if (hasStroke) ctx.Stroke();
                    break;

                case "polyline":
                case "polygon":
                    string pointsStr = elem.GetAttribute("points") ?? "";
                    var pts = ParsePoints(pointsStr);
                    if (pts.Count > 1)
                    {
                        ctx.BeginPath();
                        ctx.MoveTo(pts[0].x, pts[0].y);
                        for (int i = 1; i < pts.Count; i++) ctx.LineTo(pts[i].x, pts[i].y);
                        if (tag == "polygon") ctx.ClosePath();
                        if (hasFill && tag == "polygon") ctx.Fill();
                        if (hasStroke) ctx.Stroke();
                    }
                    break;

                case "path":
                    string pathData = elem.GetAttribute("d") ?? "";
                    ParseAndDrawPath(pathData, ctx, hasFill, hasStroke);
                    break;

                case "g":
                    RenderNode(elem, ctx);
                    break;
            }
        }

        private static List<Vector2> ParsePoints(string pointsStr)
        {
            var list = new List<Vector2>();
            if (string.IsNullOrWhiteSpace(pointsStr)) return list;

            string[] tokens = pointsStr.Split(new[] { ' ', ',', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < tokens.Length - 1; i += 2)
            {
                if (float.TryParse(tokens[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float px) &&
                    float.TryParse(tokens[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float py))
                {
                    list.Add(new Vector2(px, py));
                }
            }
            return list;
        }

        private static void ParseAndDrawPath(string pathData, Canvas2DContext ctx, bool hasFill, bool hasStroke)
        {
            if (string.IsNullOrWhiteSpace(pathData)) return;

            ctx.BeginPath();
            int idx = 0;
            Vector2 currentPos = Vector2.zero;

            while (idx < pathData.Length)
            {
                char cmd = pathData[idx];
                if (char.IsWhiteSpace(cmd) || cmd == ',') { idx++; continue; }

                if (char.IsLetter(cmd))
                {
                    idx++;
                    switch (cmd)
                    {
                        case 'M':
                            currentPos = ReadVector2(pathData, ref idx);
                            ctx.MoveTo(currentPos.x, currentPos.y);
                            break;
                        case 'm':
                            currentPos += ReadVector2(pathData, ref idx);
                            ctx.MoveTo(currentPos.x, currentPos.y);
                            break;
                        case 'L':
                            currentPos = ReadVector2(pathData, ref idx);
                            ctx.LineTo(currentPos.x, currentPos.y);
                            break;
                        case 'l':
                            currentPos += ReadVector2(pathData, ref idx);
                            ctx.LineTo(currentPos.x, currentPos.y);
                            break;
                        case 'H':
                            currentPos.x = ReadFloat(pathData, ref idx);
                            ctx.LineTo(currentPos.x, currentPos.y);
                            break;
                        case 'h':
                            currentPos.x += ReadFloat(pathData, ref idx);
                            ctx.LineTo(currentPos.x, currentPos.y);
                            break;
                        case 'V':
                            currentPos.y = ReadFloat(pathData, ref idx);
                            ctx.LineTo(currentPos.x, currentPos.y);
                            break;
                        case 'v':
                            currentPos.y += ReadFloat(pathData, ref idx);
                            ctx.LineTo(currentPos.x, currentPos.y);
                            break;
                        case 'Z':
                        case 'z':
                            ctx.ClosePath();
                            break;
                    }
                }
                else
                {
                    idx++;
                }
            }

            if (hasFill) ctx.Fill();
            if (hasStroke) ctx.Stroke();
        }

        private static Vector2 ReadVector2(string s, ref int idx)
        {
            float x = ReadFloat(s, ref idx);
            float y = ReadFloat(s, ref idx);
            return new Vector2(x, y);
        }

        private static float ReadFloat(string s, ref int idx)
        {
            while (idx < s.Length && (char.IsWhiteSpace(s[idx]) || s[idx] == ',')) idx++;
            int start = idx;
            if (idx < s.Length && (s[idx] == '-' || s[idx] == '+')) idx++;
            while (idx < s.Length && (char.IsDigit(s[idx]) || s[idx] == '.')) idx++;

            if (start < idx && float.TryParse(s.Substring(start, idx - start), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float val))
            {
                return val;
            }
            return 0f;
        }

        private static float ParseFloat(string valStr)
        {
            if (float.TryParse(valStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float val))
            {
                return val;
            }
            return 0f;
        }
    }
}
