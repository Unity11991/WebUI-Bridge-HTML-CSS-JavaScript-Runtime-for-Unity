using System;
using System.Collections.Generic;
using UnityEngine;

namespace WebUIBridge.Runtime.Rendering
{
    public static class WebUICursorEngine
    {
        private static readonly Dictionary<string, (Texture2D Texture, Vector2 Hotspot)> _cursorCache = new Dictionary<string, (Texture2D, Vector2)>(StringComparer.OrdinalIgnoreCase);
        private static string _currentCursor = "default";

        private static readonly string[] PointerHandBitmap = new string[]
        {
            "       #                ",
            "      #.#               ",
            "      #.#               ",
            "      #.#               ",
            "      #.#               ",
            "      #.#   #   #       ",
            "      #.#  #.# #.#      ",
            "      #.#  #.# #.#  #   ",
            "      #.#  #.# #.# #.#  ",
            "  #   #.#  #.# #.# #.#  ",
            " #.#  #.#  #.# #.# #.#  ",
            " #.#  #.#  #.# #.# #.#  ",
            " #.####.####.###.###.#  ",
            " #...................#  ",
            "  #..................#  ",
            "  #..................#  ",
            "   #.................#  ",
            "   #................#   ",
            "    #...............#   ",
            "    #..............#    ",
            "     #.............#    ",
            "     #............#     ",
            "      ############      ",
            "                        "
        };

        private static readonly string[] TextIBeamBitmap = new string[]
        {
            "######",
            "  ##  ",
            "  ##  ",
            "  ##  ",
            "  ##  ",
            "  ##  ",
            "  ##  ",
            "  ##  ",
            "  ##  ",
            "  ##  ",
            "  ##  ",
            "######"
        };

        private static readonly string[] NotAllowedBitmap = new string[]
        {
            "    ####    ",
            "  ##....##  ",
            " #.#....#.# ",
            " #..#...#.# ",
            "#....#...#.#",
            "#.....#..#.#",
            "#..#...#.#.#",
            "#.#.#...#..#",
            "#.#..#...#.#",
            " #.#..#...# ",
            " #.#...#.#  ",
            "  ##....##  ",
            "    ####    "
        };

        public static void SetCursor(string cursorType)
        {
            if (string.IsNullOrWhiteSpace(cursorType)) cursorType = "default";
            cursorType = cursorType.Trim().ToLowerInvariant();

            if (cursorType == "auto" || cursorType == "default" || cursorType == "inherit" || cursorType == "initial")
            {
                ResetCursor();
                return;
            }

            if (_currentCursor.Equals(cursorType, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _currentCursor = cursorType;

            if (!_cursorCache.TryGetValue(cursorType, out var cursorData))
            {
                cursorData = CreateCursorTexture(cursorType);
                if (cursorData.Texture != null)
                {
                    _cursorCache[cursorType] = cursorData;
                }
            }

            if (cursorData.Texture != null)
            {
                Cursor.SetCursor(cursorData.Texture, cursorData.Hotspot, CursorMode.Auto);
            }
            else
            {
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            }
        }

        public static void ResetCursor()
        {
            if (_currentCursor != "default")
            {
                _currentCursor = "default";
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            }
        }

        private static (Texture2D? Texture, Vector2 Hotspot) CreateCursorTexture(string type)
        {
            switch (type)
            {
                case "pointer":
                case "hand":
                    return (CreateTextureFromPattern(PointerHandBitmap, 24, 24), new Vector2(7, 1));

                case "text":
                    return (CreateTextureFromPattern(TextIBeamBitmap, 6, 12), new Vector2(3, 6));

                case "not-allowed":
                case "no-drop":
                    return (CreateTextureFromPattern(NotAllowedBitmap, 12, 13), new Vector2(6, 6));

                default:
                    return (null, Vector2.zero);
            }
        }

        private static Texture2D CreateTextureFromPattern(string[] pattern, int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                int patternY = height - 1 - y; // Flip Y for Unity texture coordinates
                string row = patternY < pattern.Length ? pattern[patternY] : "";

                for (int x = 0; x < width; x++)
                {
                    char c = x < row.Length ? row[x] : ' ';
                    Color col = Color.clear;
                    if (c == '#')
                    {
                        col = new Color(0f, 0f, 0f, 1f); // Black border
                    }
                    else if (c == '.')
                    {
                        col = new Color(1f, 1f, 1f, 1f); // White fill
                    }
                    pixels[y * width + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }
    }
}
