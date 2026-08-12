using System;
using System.Threading.Tasks;
using UnityEngine;

namespace WebUIBridge.Runtime.Fonts
{
    public class WebUIFontFace
    {
        public string family { get; set; } = "Arial";
        public string style { get; set; } = "normal";
        public string weight { get; set; } = "normal";
        public string stretch { get; set; } = "normal";
        public string unicodeRange { get; set; } = "U+0-10FFFF";
        public string variant { get; set; } = "normal";
        public string featureSettings { get; set; } = "normal";
        public string variationSettings { get; set; } = "normal";
        public string display { get; set; } = "auto";
        public string ascentOverride { get; set; } = "normal";
        public string descentOverride { get; set; } = "normal";
        public string lineGapOverride { get; set; } = "normal";
        public string status { get; private set; } = "unloaded";

        public string Source { get; set; } = string.Empty;
        public Font? LoadedFont { get; private set; }

        public event Action<WebUIFontFace>? OnLoaded;
        public event Action<WebUIFontFace, string>? OnError;

        public WebUIFontFace(string family, string source, object? descriptors = null)
        {
            this.family = string.IsNullOrWhiteSpace(family) ? "Arial" : family.Trim().Trim('\'', '"');
            this.Source = source ?? string.Empty;

            if (descriptors != null)
            {
                ApplyDescriptors(descriptors);
            }
        }

        private void ApplyDescriptors(object descriptors)
        {
            if (descriptors is System.Collections.Generic.IDictionary<string, object> dict)
            {
                if (dict.TryGetValue("style", out var s) && s != null) style = s.ToString() ?? "normal";
                if (dict.TryGetValue("weight", out var w) && w != null) weight = w.ToString() ?? "normal";
                if (dict.TryGetValue("stretch", out var st) && st != null) stretch = st.ToString() ?? "normal";
                if (dict.TryGetValue("unicodeRange", out var ur) && ur != null) unicodeRange = ur.ToString() ?? "U+0-10FFFF";
                if (dict.TryGetValue("variant", out var v) && v != null) variant = v.ToString() ?? "normal";
                if (dict.TryGetValue("featureSettings", out var fs) && fs != null) featureSettings = fs.ToString() ?? "normal";
                if (dict.TryGetValue("variationSettings", out var vs) && vs != null) variationSettings = vs.ToString() ?? "normal";
                if (dict.TryGetValue("display", out var d) && d != null) display = d.ToString() ?? "auto";
                if (dict.TryGetValue("ascentOverride", out var ao) && ao != null) ascentOverride = ao.ToString() ?? "normal";
                if (dict.TryGetValue("descentOverride", out var dover) && dover != null) descentOverride = dover.ToString() ?? "normal";
                if (dict.TryGetValue("lineGapOverride", out var lgo) && lgo != null) lineGapOverride = lgo.ToString() ?? "normal";
            }
        }

        public Task<WebUIFontFace> LoadAsync()
        {
            var tcs = new TaskCompletionSource<WebUIFontFace>();

            if (status == "loaded" && LoadedFont != null)
            {
                tcs.SetResult(this);
                return tcs.Task;
            }

            status = "loading";

            string fontUrl = ExtractUrlFromSource(Source);

            if (string.IsNullOrEmpty(fontUrl))
            {
                Font? localFont = WebUIFontEngine.GetFont(family);
                if (localFont != null)
                {
                    LoadedFont = localFont;
                    status = "loaded";
                    WebUIFontEngine.RegisterCustomFont(family, localFont);
                    OnLoaded?.Invoke(this);
                    tcs.SetResult(this);
                    return tcs.Task;
                }

                status = "error";
                string err = $"Failed to resolve font source for family '{family}'";
                OnError?.Invoke(this, err);
                tcs.SetException(new Exception(err));
                return tcs.Task;
            }

            WebUIFontEngine.LoadFontFromUrl(family, fontUrl, loadedFont =>
            {
                if (loadedFont != null)
                {
                    LoadedFont = loadedFont;
                    status = "loaded";
                    WebUIFontEngine.RegisterCustomFont(family, loadedFont);
                    OnLoaded?.Invoke(this);
                    tcs.SetResult(this);
                }
                else
                {
                    status = "error";
                    string err = $"Failed to load font '{family}' from URL '{fontUrl}'";
                    OnError?.Invoke(this, err);
                    tcs.SetException(new Exception(err));
                }
            });

            return tcs.Task;
        }

        private string ExtractUrlFromSource(string src)
        {
            if (string.IsNullOrWhiteSpace(src)) return string.Empty;
            string trimmed = src.Trim();

            var match = System.Text.RegularExpressions.Regex.Match(trimmed, @"url\s*\(\s*['""]?(.*?)['""]?\s*\)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (match.Success)
            {
                return match.Groups[1].Value;
            }

            if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed;
            }

            return string.Empty;
        }
    }
}
