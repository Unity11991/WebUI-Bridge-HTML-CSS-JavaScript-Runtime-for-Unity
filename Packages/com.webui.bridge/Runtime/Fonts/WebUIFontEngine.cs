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

        public static event Action<string, Font>? OnFontLoaded;

        public static void RegisterCustomFont(string fontFamilyName, Font font)
        {
            if (string.IsNullOrWhiteSpace(fontFamilyName) || font == null) return;
            string cleanName = ExtractPrimaryFontName(fontFamilyName);
            _fontCache[cleanName] = font;
            OnFontLoaded?.Invoke(cleanName, font);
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

        private static bool IsValidTtfOrOtf(byte[] data)
        {
            if (data == null || data.Length < 4) return false;
            if (data[0] == 0x00 && data[1] == 0x01 && data[2] == 0x00 && data[3] == 0x00) return true;
            if (data[0] == 0x74 && data[1] == 0x72 && data[2] == 0x75 && data[3] == 0x65) return true;
            if (data[0] == 0x4F && data[1] == 0x54 && data[2] == 0x54 && data[3] == 0x4F) return true;
            return false;
        }

        public static async void LoadFontFromUrl(string fontName, string fontUrl, Action<Font?> callback)
        {
            if (string.IsNullOrEmpty(fontUrl)) return;

            string cleanName = ExtractPrimaryFontName(fontName);
            if (cleanName.StartsWith("var(") || cleanName == "inherit" || cleanName == "initial" || cleanName == "unset")
            {
                callback?.Invoke(GetFont(cleanName) ?? GetDefaultBuiltinFont());
                return;
            }

            if (fontUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                fontUrl = "https://" + fontUrl.Substring(7);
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
                    www.SetRequestHeader("User-Agent", "Mozilla/4.0 (compatible; MSIE 8.0; Windows NT 6.1; Trident/4.0)");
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
                            if (WebUIWoff2Decoder.IsWoff2(fontData))
                            {
                                byte[]? decompressed = WebUIWoff2Decoder.DecompressWoff2ToTtf(fontData);
                                if (decompressed != null && decompressed.Length > 0)
                                {
                                    fontData = decompressed;
                                }
                            }

                            if (IsValidTtfOrOtf(fontData))
                            {
                                string fontFolder = System.IO.Path.Combine(Application.dataPath, "WebUIBridge", "Resources", "WebUIFonts");
                                if (!System.IO.Directory.Exists(fontFolder)) System.IO.Directory.CreateDirectory(fontFolder);

                                string relPath = $"Assets/WebUIBridge/Resources/WebUIFonts/{cleanName}.ttf";
                                string absPath = System.IO.Path.Combine(fontFolder, $"{cleanName}.ttf");
                                System.IO.File.WriteAllBytes(absPath, fontData);

                                Font? fontFromFile = null;
#if UNITY_EDITOR
                                UnityEditor.AssetDatabase.ImportAsset(relPath, UnityEditor.ImportAssetOptions.ForceUpdate);
                                fontFromFile = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>(relPath);
#endif
                                if (fontFromFile == null)
                                {
                                    fontFromFile = Resources.Load<Font>($"WebUIFonts/{cleanName}");
                                }
                                if (fontFromFile == null)
                                {
                                    fontFromFile = new Font(absPath);
                                }

                                if (fontFromFile != null)
                                {
                                    _fontCache[cleanName] = fontFromFile;
                                    OnFontLoaded?.Invoke(cleanName, fontFromFile);
                                    callback?.Invoke(fontFromFile);
                                    return;
                                }
                            }
                            else
                            {
                                DownloadGoogleFontByName(cleanName, callback);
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

            callback?.Invoke(GetFont(cleanName) ?? GetDefaultBuiltinFont());
        }

        public static async void LoadGoogleFontCss(string cssUrl, Action<Dictionary<string, Font>> callback)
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
                    www.SetRequestHeader("User-Agent", "Mozilla/4.0 (compatible; MSIE 8.0; Windows NT 6.1; Trident/4.0)");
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
            var fontFaceMatches = Regex.Matches(cssContent, @"@font-face\s*\{([^}]+)\}", RegexOptions.IgnoreCase);

            foreach (Match match in fontFaceMatches)
            {
                string block = match.Groups[1].Value;
                var familyMatch = Regex.Match(block, @"font-family:\s*['""]?([^'"";\r\n]+)['""]?;", RegexOptions.IgnoreCase);
                var urlMatch = Regex.Match(block, @"src:\s*url\s*\(\s*['""]?([^'"";\)\s]+)['""]?\s*\)", RegexOptions.IgnoreCase);
                if (!urlMatch.Success)
                {
                    urlMatch = Regex.Match(block, @"url\s*\(\s*['""]?([^'"";\)\s]+)['""]?\s*\)", RegexOptions.IgnoreCase);
                }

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
