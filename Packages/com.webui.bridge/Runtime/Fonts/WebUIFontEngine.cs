using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace WebUIBridge.Runtime.Fonts
{
    public static class WebUIFontEngine
    {
        private static readonly Dictionary<string, Font> _fontCache = new Dictionary<string, Font>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> _fontAliasMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "courier", "Courier New" },
            { "monospace", "Courier New" },
            { "serif", "Times New Roman" },
            { "sans-serif", "Arial" },
            { "verdana", "Verdana" },
            { "arial", "Arial" },
            { "georgia", "Georgia" },
            { "trebuchet", "Trebuchet MS" },
            { "impact", "Impact" },
            { "comic sans", "Comic Sans MS" },
            { "cursive", "Comic Sans MS" },
            { "handwriting", "Segoe Script" },
            { "script", "Brush Script MT" },
            { "pacifico", "Comic Sans MS" },
            { "dancing script", "Comic Sans MS" },
            { "caveat", "Comic Sans MS" }
        };

        public static Font? GetFont(string fontFamilyName)
        {
            if (string.IsNullOrWhiteSpace(fontFamilyName)) return null;

            string cleanName = ExtractPrimaryFontName(fontFamilyName);

            if (_fontCache.TryGetValue(cleanName, out var cachedFont) && cachedFont != null)
            {
                return cachedFont;
            }

            if (_fontAliasMap.TryGetValue(cleanName, out var aliasName))
            {
                if (_fontCache.TryGetValue(aliasName, out var aliasFont) && aliasFont != null)
                {
                    return aliasFont;
                }
                cleanName = aliasName;
            }

            string[] osFonts = Font.GetOSInstalledFontNames();
            if (osFonts != null)
            {
                foreach (var f in osFonts)
                {
                    if (f.Equals(cleanName, StringComparison.OrdinalIgnoreCase))
                    {
                        try
                        {
                            Font osFont = Font.CreateDynamicFontFromOSFont(cleanName, 14);
                            if (osFont != null)
                            {
                                _fontCache[cleanName] = osFont;
                                return osFont;
                            }
                        }
                        catch { }
                    }
                }
            }

            return null;
        }

        public static Font? GetFontOrDownload(string fontFamilyName, Action<Font?>? onFontLoaded = null)
        {
            if (string.IsNullOrWhiteSpace(fontFamilyName)) return GetDefaultBuiltinFont();

            string cleanName = ExtractPrimaryFontName(fontFamilyName);

            if (_fontCache.TryGetValue(cleanName, out var cachedFont) && cachedFont != null)
            {
                return cachedFont;
            }

            if (_fontAliasMap.TryGetValue(cleanName, out var aliasName))
            {
                if (_fontCache.TryGetValue(aliasName, out var aliasFont) && aliasFont != null)
                {
                    return aliasFont;
                }
                cleanName = aliasName;
            }

            try
            {
                Font osFont = Font.CreateDynamicFontFromOSFont(cleanName, 14);
                if (osFont != null && osFont.fontNames != null && osFont.fontNames.Length > 0)
                {
                    _fontCache[cleanName] = osFont;
                    return osFont;
                }
            }
            catch { }

            // Trigger Google Font Auto-Download in background
            DownloadGoogleFontByName(cleanName, onFontLoaded);

            return GetDefaultBuiltinFont();
        }

        public static async void DownloadGoogleFontByName(string fontName, Action<Font?>? callback)
        {
            if (string.IsNullOrWhiteSpace(fontName)) return;

            string url = $"https://fonts.googleapis.com/css2?family={fontName.Trim().Replace(" ", "+")}:wght@400;600;700&display=swap";
            LoadGoogleFontCss(url, loadedFonts =>
            {
                if (loadedFonts != null && loadedFonts.TryGetValue(fontName, out var font) && font != null)
                {
                    callback?.Invoke(font);
                }
            });
        }

        public static Font? GetDefaultBuiltinFont()
        {
            if (_fontCache.TryGetValue("Default", out var cachedDefault) && cachedDefault != null)
            {
                return cachedDefault;
            }

            try
            {
                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font != null)
                {
                    _fontCache["Default"] = font;
                    return font;
                }
            }
            catch { }

            return null;
        }

        public static string ExtractPrimaryFontName(string fontFamilyStr)
        {
            if (string.IsNullOrWhiteSpace(fontFamilyStr)) return "Arial";
            string[] parts = fontFamilyStr.Split(',');
            string primary = parts[0].Trim().Trim('\'', '"');
            return string.IsNullOrWhiteSpace(primary) ? "Arial" : primary;
        }

        public static async void LoadFontFromUrl(string fontName, string fontUrl, Action<Font?> callback)
        {
            if (string.IsNullOrEmpty(fontUrl)) return;

            string cleanName = ExtractPrimaryFontName(fontName);
            if (_fontCache.TryGetValue(cleanName, out var cached) && cached != null)
            {
                callback?.Invoke(cached);
                return;
            }

            try
            {
                using (var www = UnityWebRequest.Get(fontUrl))
                {
                    www.downloadHandler = new DownloadHandlerBuffer();
                    www.SetRequestHeader("User-Agent", "Mozilla/5.0 (Windows NT 6.1; WOW64; rv:27.0) Gecko/20100101 Firefox/27.0");
                    var op = www.SendWebRequest();
                    while (!op.isDone)
                    {
                        await System.Threading.Tasks.Task.Yield();
                    }

                    if (www.result == UnityWebRequest.Result.Success)
                    {
                        byte[] fontData = www.downloadHandler.data;
                        if (fontData != null && fontData.Length > 0)
                        {
                            string cacheDir = System.IO.Path.Combine(Application.temporaryCachePath, "WebUIFonts");
                            if (!System.IO.Directory.Exists(cacheDir)) System.IO.Directory.CreateDirectory(cacheDir);

                            string fontFilePath = System.IO.Path.Combine(cacheDir, $"{cleanName}.ttf");
                            System.IO.File.WriteAllBytes(fontFilePath, fontData);

                            Font fontFromFile = new Font(fontFilePath);
                            if (fontFromFile != null)
                            {
                                _fontCache[cleanName] = fontFromFile;
                                callback?.Invoke(fontFromFile);
                                return;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WebUIFontEngine] Exception downloading font '{fontName}' from {fontUrl}: {ex.Message}");
            }

            callback?.Invoke(GetFont(cleanName));
        }

        public static async void LoadGoogleFontCss(string cssUrl, Action<Dictionary<string, Font>> callback)
        {
            if (string.IsNullOrEmpty(cssUrl)) return;

            try
            {
                using (var www = UnityWebRequest.Get(cssUrl))
                {
                    www.downloadHandler = new DownloadHandlerBuffer();
                    www.SetRequestHeader("User-Agent", "Mozilla/5.0 (Windows NT 6.1; WOW64; rv:27.0) Gecko/20100101 Firefox/27.0");
                    var op = www.SendWebRequest();
                    while (!op.isDone)
                    {
                        await System.Threading.Tasks.Task.Yield();
                    }

                    if (www.result == UnityWebRequest.Result.Success)
                    {
                        string cssText = www.downloadHandler.text;
                        ParseFontCssAndLoad(cssText, callback);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WebUIFontEngine] Exception downloading Google Font CSS from {cssUrl}: {ex.Message}");
            }
        }

        public static void ParseFontCssAndLoad(string cssContent, Action<Dictionary<string, Font>>? callback = null)
        {
            if (string.IsNullOrWhiteSpace(cssContent)) return;

            var loadedFonts = new Dictionary<string, Font>();
            var fontFamilyMatches = Regex.Matches(cssContent, @"font-family:\s*['""]?([^'"";\r\n]+)['""]?;");
            var fontUrlMatches = Regex.Matches(cssContent, @"https?://[^\s""'\)]+");

            for (int i = 0; i < fontFamilyMatches.Count; i++)
            {
                string family = ExtractPrimaryFontName(fontFamilyMatches[i].Groups[1].Value);
                string url = i < fontUrlMatches.Count ? fontUrlMatches[i].Value : "";

                if (!string.IsNullOrEmpty(family))
                {
                    if (!string.IsNullOrEmpty(url))
                    {
                        LoadFontFromUrl(family, url, loadedFont =>
                        {
                            if (loadedFont != null)
                            {
                                loadedFonts[family] = loadedFont;
                            }
                        });
                    }
                    else
                    {
                        Font? sysFont = GetFont(family);
                        if (sysFont != null) loadedFonts[family] = sysFont;
                    }
                }
            }

            callback?.Invoke(loadedFonts);
        }
    }
}
