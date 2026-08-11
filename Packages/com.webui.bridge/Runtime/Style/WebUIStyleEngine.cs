using System;
using System.Collections.Generic;
using WebUIBridge.Runtime.DOM;

namespace WebUIBridge.Runtime.Style
{
    public class WebUIStyleEngine : IWebUIStyleEngine
    {
        private readonly List<CSSRule> _rules = new List<CSSRule>();
        private readonly Dictionary<string, KeyframeAnimation> _keyframes = new Dictionary<string, KeyframeAnimation>(StringComparer.OrdinalIgnoreCase);

        public bool IsDirty { get; private set; }
        public IReadOnlyList<CSSRule> Rules => _rules;
        public IReadOnlyDictionary<string, KeyframeAnimation> Keyframes => _keyframes;

        public void MarkDirty()
        {
            IsDirty = true;
        }

        public void ParseStyleSheet(string cssSource)
        {
            if (string.IsNullOrWhiteSpace(cssSource)) return;
            var parsed = CSSParser.ParseFullStylesheet(cssSource);
            _rules.AddRange(parsed.Rules);
            foreach (var kvp in parsed.Keyframes)
            {
                _keyframes[kvp.Key] = kvp.Value;
            }
            IsDirty = true;

            ProcessImportsAndFontLinks(cssSource);
        }

        public static async void ProcessImportsAndFontLinks(string cssSource, Document? doc = null, Action? onComplete = null)
        {
            var urlsToFetch = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(cssSource))
            {
                var matches = System.Text.RegularExpressions.Regex.Matches(cssSource, @"@import\s+(?:url\(['""]?([^'""\)]+)['""]?\)|['""]([^'"";]+)['""]);", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                foreach (System.Text.RegularExpressions.Match m in matches)
                {
                    string url = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                    if (!string.IsNullOrWhiteSpace(url)) urlsToFetch.Add(url);
                }
            }

            if (doc != null)
            {
                ScanNodeForStyleAndLinks(doc.DocumentElement ?? doc.Body, urlsToFetch);
            }

            foreach (var url in urlsToFetch)
            {
                if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    await FetchAndRegisterExternalCssFont(url);
                }
            }

            onComplete?.Invoke();
        }

        private static void ScanNodeForStyleAndLinks(Node node, HashSet<string> urls)
        {
            if (node is Element elem)
            {
                if (elem.TagName.Equals("link", StringComparison.OrdinalIgnoreCase))
                {
                    string href = elem.GetAttribute("href");
                    string rel = elem.GetAttribute("rel");
                    if (!string.IsNullOrEmpty(href) && (string.IsNullOrEmpty(rel) || rel.Equals("stylesheet", StringComparison.OrdinalIgnoreCase)))
                    {
                        urls.Add(href);
                    }
                }
                else if (elem.TagName.Equals("style", StringComparison.OrdinalIgnoreCase))
                {
                    string inlineCss = elem.TextContent;
                    var matches = System.Text.RegularExpressions.Regex.Matches(inlineCss, @"@import\s+(?:url\(['""]?([^'""\)]+)['""]?\)|['""]([^'"";]+)['""]);", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    foreach (System.Text.RegularExpressions.Match m in matches)
                    {
                        string url = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                        if (!string.IsNullOrWhiteSpace(url)) urls.Add(url);
                    }
                }

                foreach (var child in elem.ChildNodes)
                {
                    ScanNodeForStyleAndLinks(child, urls);
                }
            }
        }

        public static async System.Threading.Tasks.Task FetchAndRegisterExternalCssFont(string url)
        {
            try
            {
                using (var www = UnityEngine.Networking.UnityWebRequest.Get(url))
                {
                    www.SetRequestHeader("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
                    var op = www.SendWebRequest();
                    while (!op.isDone) await System.Threading.Tasks.Task.Yield();

                    if (www.result == UnityEngine.Networking.UnityWebRequest.Result.Success && !string.IsNullOrEmpty(www.downloadHandler.text))
                    {
                        string cssText = www.downloadHandler.text;

                        var fontFaceMatches = System.Text.RegularExpressions.Regex.Matches(cssText, @"@font-face\s*\{([^}]+)\}", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                        foreach (System.Text.RegularExpressions.Match ff in fontFaceMatches)
                        {
                            string body = ff.Groups[1].Value;
                            string family = "";
                            string ttfUrl = "";

                            var famMatch = System.Text.RegularExpressions.Regex.Match(body, @"font-family\s*:\s*['""]?([^'"";]+)['""]?", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                            if (famMatch.Success) family = famMatch.Groups[1].Value.Trim();

                            var srcMatch = System.Text.RegularExpressions.Regex.Match(body, @"url\(['""]?([^'""\)]+)['""]?\)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                            if (srcMatch.Success) ttfUrl = srcMatch.Groups[1].Value.Trim();

                            if (!string.IsNullOrEmpty(family) && !string.IsNullOrEmpty(ttfUrl))
                            {
                                await Layout.WebUILayoutEngine.DownloadAndRegisterFontTtf(family, ttfUrl);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[WebUI Font Fetch Error] {ex.Message} for URL: {url}");
            }
        }

        public void ApplyStyles(Document doc, List<CSSRule> rules)
        {
            if (doc == null || rules == null) return;
            _rules.Clear();
            _rules.AddRange(rules);
            IsDirty = true;
        }

        public object ResolveComputedStyle(object domElement)
        {
            if (!(domElement is Element element)) return new CSSStyleDeclaration();

            var computed = new CSSStyleDeclaration();
            var matchingRules = new List<CSSRule>();

            foreach (var rule in _rules)
            {
                if (rule.Matches(element))
                {
                    matchingRules.Add(rule);
                }
            }

            // Sort rules by specificity
            matchingRules.Sort((a, b) => a.Specificity.CompareTo(b.Specificity));

            foreach (var rule in matchingRules)
            {
                computed.Merge(rule.Style);
            }

            // Apply element inline style with highest specificity
            foreach (var inline in element.InlineStyles)
            {
                computed.SetProperty(inline.Key, inline.Value);
            }

            IsDirty = false;
            return computed;
        }

        public void Dispose()
        {
            _rules.Clear();
            _keyframes.Clear();
            IsDirty = false;
        }
    }
}
