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
        public static WebUIFontFaceSet DocumentFonts { get; } = new WebUIFontFaceSet();

        public static void RegisterCustomFont(string fontFamilyName, Font font)
        {
            if (string.IsNullOrWhiteSpace(fontFamilyName) || font == null) return;
            string cleanName = ExtractPrimaryFontName(fontFamilyName);
            _fontCache[cleanName] = font;
        }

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

            // Check local Unity project directories (e.g. Assets/Fonts/Name.ttf)
            string[] searchPaths = new string[]
            {
                Path.Combine(Application.dataPath, "Fonts", $"{cleanName}.ttf"),
                Path.Combine(Application.dataPath, "Fonts", $"{cleanName}.otf"),
                Path.Combine(Application.dataPath, "Fonts", $"{cleanName}-Regular.ttf"),
                Path.Combine(Directory.GetCurrentDirectory(), "Assets", "Fonts", $"{cleanName}.ttf"),
                Path.Combine(Directory.GetCurrentDirectory(), "Assets", "Fonts", $"{cleanName}.otf"),
                Path.Combine(Directory.GetCurrentDirectory(), "Assets", "Fonts", $"{cleanName}-Regular.ttf")
            };

            foreach (var path in searchPaths)
            {
                if (File.Exists(path))
                {
                    try
                    {
                        Font localFont = new Font(path);
                        if (localFont != null)
                        {
                            _fontCache[cleanName] = localFont;
                            return localFont;
                        }
                    }
                    catch { }
                }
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
                            Font osFont = Font.CreateDynamicFontFromOSFont(f, 14);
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
            if (string.IsNullOrWhiteSpace(fontFamilyName)) return null;

            Font? localFont = GetFont(fontFamilyName);
            if (localFont != null) return localFont;

            string cleanName = ExtractPrimaryFontName(fontFamilyName);
            if (_fontAliasMap.TryGetValue(cleanName, out var aliasName) && !string.IsNullOrEmpty(aliasName))
            {
                Font? aliasFont = GetFont(aliasName);
                if (aliasFont != null) return aliasFont;
                cleanName = aliasName;
            }

            DownloadGoogleFontByName(cleanName, onFontLoaded);
            return null;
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
            if (cleanName.StartsWith("var(") || cleanName == "inherit" || cleanName == "initial" || cleanName == "unset")
            {
                callback?.Invoke(GetFont(cleanName));
                return;
            }

            if (fontUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                fontUrl = "https://" + fontUrl.Substring(7);
            }

            if (fontUrl.Contains("w3.org") || (!fontUrl.Contains("fonts.gstatic.com") && !fontUrl.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) && !fontUrl.EndsWith(".otf", StringComparison.OrdinalIgnoreCase) && !fontUrl.EndsWith(".woff", StringComparison.OrdinalIgnoreCase) && !fontUrl.EndsWith(".woff2", StringComparison.OrdinalIgnoreCase)))
            {
                callback?.Invoke(GetFont(cleanName));
                return;
            }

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
                            string assetsFontsDir = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "Assets", "Fonts");
                            if (!System.IO.Directory.Exists(assetsFontsDir))
                            {
                                System.IO.Directory.CreateDirectory(assetsFontsDir);
                            }
                            string assetFontPath = System.IO.Path.Combine(assetsFontsDir, $"{cleanName}.ttf");
                            try { System.IO.File.WriteAllBytes(assetFontPath, fontData); } catch { }

                            string cacheDir = System.IO.Path.Combine(Application.temporaryCachePath, "WebUIFonts");
                            if (!System.IO.Directory.Exists(cacheDir)) System.IO.Directory.CreateDirectory(cacheDir);

                            string fontFilePath = System.IO.Path.Combine(cacheDir, $"{cleanName}.ttf");
                            try { System.IO.File.WriteAllBytes(fontFilePath, fontData); } catch { }

                            Font fontFromFile = new Font(System.IO.File.Exists(assetFontPath) ? assetFontPath : fontFilePath);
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

        public static async void LoadGoogleFontCss(string cssUrl, Action<Dictionary<string, Font>>? callback = null)
        {
            if (string.IsNullOrEmpty(cssUrl)) return;

            if (cssUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                cssUrl = "https://" + cssUrl.Substring(7);
            }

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

        public static void ProcessImportFontUrl(string importUrl)
        {
            if (string.IsNullOrWhiteSpace(importUrl)) return;

            var familyMatches = Regex.Matches(importUrl, @"family=([^&:#\s]+)", RegexOptions.IgnoreCase);
            foreach (Match m in familyMatches)
            {
                string rawName = m.Groups[1].Value;
                string cleanName = System.Uri.UnescapeDataString(rawName).Replace("+", " ").Trim();
                if (!string.IsNullOrEmpty(cleanName))
                {
                    Font? localFont = GetFont(cleanName);
                    if (localFont == null)
                    {
                        Debug.Log($"[WebUIFontEngine] Font '{cleanName}' not found in Assets/Fonts/. Downloading to Assets/Fonts/{cleanName}.ttf...");
                    }
                    else
                    {
                        Debug.Log($"[WebUIFontEngine] Font '{cleanName}' loaded locally from Assets/Fonts/.");
                    }
                }
            }

            LoadGoogleFontCss(importUrl, null);
        }

        public static void ParseFontCssAndLoad(string cssContent, Action<Dictionary<string, Font>>? callback = null)
        {
            if (string.IsNullOrWhiteSpace(cssContent)) return;

            var loadedFonts = new Dictionary<string, Font>();
            var fontFaceMatches = Regex.Matches(cssContent, @"@font-face\s*\{([^}]+)\}", RegexOptions.IgnoreCase);

            foreach (Match match in fontFaceMatches)
            {
                string block = match.Groups[1].Value;
                var familyMatch = Regex.Match(block, @"font-family:\s*['""]?([^'"";\r\n]+)['""]?;", RegexOptions.IgnoreCase);
                var urlMatch = Regex.Match(block, @"url\s*\(\s*['""]?(https?://[^\s""'\)]+)['""]?\s*\)", RegexOptions.IgnoreCase);

                if (familyMatch.Success)
                {
                    string family = ExtractPrimaryFontName(familyMatch.Groups[1].Value);
                    string url = urlMatch.Success ? urlMatch.Groups[1].Value : "";

                    if (!string.IsNullOrEmpty(family) && !family.StartsWith("var(") && family != "inherit" && family != "initial")
                    {
                        var face = new WebUIFontFace(family, !string.IsNullOrEmpty(url) ? $"url('{url}')" : "");
                        DocumentFonts.add(face);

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
            }

            callback?.Invoke(loadedFonts);
        }
    }
}
