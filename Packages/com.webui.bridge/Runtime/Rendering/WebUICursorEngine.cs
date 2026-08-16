using System;
using System.Collections.Generic;
using UnityEngine;

namespace WebUIBridge.Runtime.Rendering
{
    public static class WebUICursorEngine
    {
        private static readonly Dictionary<string, (Texture2D Texture, Vector2 Hotspot)> _cursorCache = new Dictionary<string, (Texture2D, Vector2)>(StringComparer.OrdinalIgnoreCase);
        private static string _currentCursor = "default";

        public static string CurrentCursor => _currentCursor;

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

        private static readonly string[] CrosshairBitmap = new string[]
        {
            "       #       ",
            "       #       ",
            "       #       ",
            "       #       ",
            "       #       ",
            "               ",
            "               ",
            "#####     #####",
            "               ",
            "               ",
            "       #       ",
            "       #       ",
            "       #       ",
            "       #       ",
            "       #       "
        };

        private static readonly string[] HelpBitmap = new string[]
        {
            "#               ",
            "##              ",
            "#.#             ",
            "#..#            ",
            "#...#           ",
            "#....#          ",
            "#.....#         ",
            "#......#  ###   ",
            "#....#####.#.#  ",
            "#..#..#   #..#  ",
            "##  #..#    #   ",
            "#    #..#   #   ",
            "      #..#      ",
            "       ##   #   ",
            "            #   ",
            "                "
        };

        private static readonly string[] MoveBitmap = new string[]
        {
            "        #        ",
            "       ###       ",
            "      ##.##      ",
            "     ##...##     ",
            "       #.#       ",
            "       #.#       ",
            "  #    #.#    #  ",
            " ###   #.#   ### ",
            "##.#####.#####.##",
            " ###   #.#   ### ",
            "  #    #.#    #  ",
            "       #.#       ",
            "       #.#       ",
            "     ##...##     ",
            "      ##.##      ",
            "       ###       ",
            "        #        "
        };

        private static readonly string[] NSResizeBitmap = new string[]
        {
            "     #     ",
            "    ###    ",
            "   ##.##   ",
            "  ##...##  ",
            "    #.#    ",
            "    #.#    ",
            "    #.#    ",
            "    #.#    ",
            "    #.#    ",
            "    #.#    ",
            "    #.#    ",
            "    #.#    ",
            "    #.#    ",
            "  ##...##  ",
            "   ##.##   ",
            "    ###    ",
            "     #     "
        };

        private static readonly string[] EWResizeBitmap = new string[]
        {
            "     #           #     ",
            "    ##           ##    ",
            "   ###           ###   ",
            "  ####           ####  ",
            "#######################",
            " #...................# ",
            "#######################",
            "  ####           ####  ",
            "   ###           ###   ",
            "    ##           ##    ",
            "     #           #     "
        };

        private static readonly string[] NWSEResizeBitmap = new string[]
        {
            "######         ",
            "#....#         ",
            "#...#          ",
            "#..#.#         ",
            "#.#  #.#       ",
            "##    #.#      ",
            "       #.#     ",
            "        #.#    ",
            "         #.#   ",
            "      ##  #.#  ",
            "       #.#  #.#",
            "         #.#..#",
            "          #...#",
            "         #....#",
            "         ######"
        };

        private static readonly string[] NESWResizeBitmap = new string[]
        {
            "         ######",
            "         #....#",
            "          #...#",
            "         #.#..#",
            "       #.#  #.#",
            "      #.#    ##",
            "     #.#       ",
            "    #.#        ",
            "   #.#         ",
            "  #.#  ##      ",
            "#.#  #.#       ",
            "#..#.#         ",
            "#...#          ",
            "#....#         ",
            "######         "
        };

        private static readonly string[] WaitBitmap = new string[]
        {
            "#############",
            "#...........#",
            " #.........# ",
            "  #.......#  ",
            "   #.....#   ",
            "    #...#    ",
            "     #.#     ",
            "     #.#     ",
            "    #...#    ",
            "   #.....#   ",
            "  #.......#  ",
            " #.........# ",
            "#...........#",
            "#############"
        };

        private static readonly string[] ProgressBitmap = new string[]
        {
            "#               ",
            "##              ",
            "#.#             ",
            "#..#            ",
            "#...#  #######  ",
            "#....# #.....#  ",
            "#.....# #...#   ",
            "#......# #.#    ",
            "#....#####.#    ",
            "#..#..# #...#   ",
            "##  #..##.....# ",
            "#    #..####### ",
            "      #..#      ",
            "       ##       ",
            "                ",
            "                "
        };

        private static readonly string[] GrabBitmap = new string[]
        {
            "   #   #   #    ",
            "  #.# #.# #.#   ",
            "  #.# #.# #.#   ",
            "  #.# #.# #.#   ",
            "  #.# #.# #.# # ",
            "  #.# #.# #.# #.",
            "# #.# #.# #.# #.",
            "#.#.# #.# #.# #.",
            "#.#.###.###.###.",
            "#...............",
            " #..............",
            " #..............",
            "  #.............",
            "  #............#",
            "   #..........# ",
            "    ##########  "
        };

        private static readonly string[] GrabbingBitmap = new string[]
        {
            "                ",
            "  #####         ",
            " #.....# #####  ",
            "#.......#.....# ",
            "#.............# ",
            "#.............# ",
            " #............# ",
            " #............# ",
            "  #..........#  ",
            "  #..........#  ",
            "   #........#   ",
            "   #........#   ",
            "    #......#    ",
            "    #......#    ",
            "     ######     ",
            "                "
        };

        private static readonly string[] ZoomInBitmap = new string[]
        {
            "   #####        ",
            "  #.....#       ",
            " #...#...#      ",
            " #...#...#      ",
            "#..#####..#     ",
            "#....#....#     ",
            "#....#....#     ",
            " #...#...#      ",
            "  #.....#       ",
            "   #####.#      ",
            "        #.#     ",
            "         #.#    ",
            "          #.#   ",
            "           #.#  ",
            "            ##  ",
            "                "
        };

        private static readonly string[] ZoomOutBitmap = new string[]
        {
            "   #####        ",
            "  #.....#       ",
            " #.......#      ",
            " #.......#      ",
            "#..#####..#     ",
            "#.........#     ",
            "#.........#     ",
            " #.......#      ",
            "  #.....#       ",
            "   #####.#      ",
            "        #.#     ",
            "         #.#    ",
            "          #.#   ",
            "           #.#  ",
            "            ##  ",
            "                "
        };

        private static readonly string[] CopyBitmap = new string[]
        {
            "#               ",
            "##              ",
            "#.#             ",
            "#..#            ",
            "#...#   ###     ",
            "#....#   #      ",
            "#.....#######   ",
            "#......# #      ",
            "#....#####      ",
            "#..#..#         ",
            "##  #..#        ",
            "#    #..#       ",
            "      #..#      ",
            "       ##       ",
            "                ",
            "                "
        };

        private static readonly string[] CellBitmap = new string[]
        {
            "     #####     ",
            "     #...#     ",
            "     #...#     ",
            "     #...#     ",
            "     #...#     ",
            "######...######",
            "#.............#",
            "#.............#",
            "#.............#",
            "######...######",
            "     #...#     ",
            "     #...#     ",
            "     #...#     ",
            "     #...#     ",
            "     #####     "
        };

        private static readonly string[] NoneBitmap = new string[]
        {
            " "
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
            _currentCursor = "default";
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }

        private static (Texture2D? Texture, Vector2 Hotspot) CreateCursorTexture(string type)
        {
            switch (type)
            {
                case "pointer":
                case "hand":
                    return (CreateTextureFromPattern(PointerHandBitmap, 24, 24), new Vector2(7, 1));

                case "text":
                case "vertical-text":
                    return (CreateTextureFromPattern(TextIBeamBitmap, 6, 12), new Vector2(3, 6));

                case "not-allowed":
                case "no-drop":
                    return (CreateTextureFromPattern(NotAllowedBitmap, 12, 13), new Vector2(6, 6));

                case "crosshair":
                    return (CreateTextureFromPattern(CrosshairBitmap, 15, 15), new Vector2(7, 7));

                case "help":
                    return (CreateTextureFromPattern(HelpBitmap, 16, 16), new Vector2(1, 1));

                case "move":
                case "all-scroll":
                    return (CreateTextureFromPattern(MoveBitmap, 17, 17), new Vector2(8, 8));

                case "n-resize":
                case "s-resize":
                case "ns-resize":
                case "row-resize":
                    return (CreateTextureFromPattern(NSResizeBitmap, 11, 17), new Vector2(5, 8));

                case "e-resize":
                case "w-resize":
                case "ew-resize":
                case "col-resize":
                    return (CreateTextureFromPattern(EWResizeBitmap, 23, 11), new Vector2(11, 5));

                case "ne-resize":
                case "sw-resize":
                case "nesw-resize":
                    return (CreateTextureFromPattern(NESWResizeBitmap, 15, 15), new Vector2(7, 7));

                case "nw-resize":
                case "se-resize":
                case "nwse-resize":
                    return (CreateTextureFromPattern(NWSEResizeBitmap, 15, 15), new Vector2(7, 7));

                case "wait":
                    return (CreateTextureFromPattern(WaitBitmap, 13, 14), new Vector2(6, 7));

                case "progress":
                    return (CreateTextureFromPattern(ProgressBitmap, 16, 16), new Vector2(1, 1));

                case "grab":
                    return (CreateTextureFromPattern(GrabBitmap, 16, 16), new Vector2(7, 7));

                case "grabbing":
                    return (CreateTextureFromPattern(GrabbingBitmap, 16, 16), new Vector2(7, 7));

                case "zoom-in":
                    return (CreateTextureFromPattern(ZoomInBitmap, 16, 16), new Vector2(6, 6));

                case "zoom-out":
                    return (CreateTextureFromPattern(ZoomOutBitmap, 16, 16), new Vector2(6, 6));

                case "copy":
                case "alias":
                    return (CreateTextureFromPattern(CopyBitmap, 16, 16), new Vector2(1, 1));

                case "cell":
                    return (CreateTextureFromPattern(CellBitmap, 15, 15), new Vector2(7, 7));

                case "none":
                    return (CreateTextureFromPattern(NoneBitmap, 1, 1), Vector2.zero);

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
