using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using WebUIBridge.Runtime.Security;

namespace WebUIBridge.Runtime.Assets
{
    public class WebUIAssetLoader : IWebUIAssetLoader
    {
        private readonly Dictionary<string, object> _cache = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

        public string BaseDirectory { get; }

        public WebUIAssetLoader(string baseDirectory)
        {
            BaseDirectory = baseDirectory ?? Application.dataPath;
        }

        public string ResolvePath(string relativePath)
        {
            return WebUISecuritySanitizer.SanitizePath(BaseDirectory, relativePath);
        }

        public bool AssetExists(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath)) return false;
            try
            {
                string fullPath = ResolvePath(relativePath);
                return File.Exists(fullPath);
            }
            catch
            {
                return false;
            }
        }

        public string LoadTextAsset(string relativePath)
        {
            return LoadText(relativePath);
        }

        public Task<string> LoadTextAssetAsync(string relativePath)
        {
            return LoadTextAsync(relativePath);
        }

        public string LoadText(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath)) return string.Empty;

            if (_cache.TryGetValue(relativePath, out var cached) && cached is string cachedText)
            {
                return cachedText;
            }

            string fullPath = ResolvePath(relativePath);
            if (File.Exists(fullPath))
            {
                string text = File.ReadAllText(fullPath);
                _cache[relativePath] = text;
                return text;
            }

            return string.Empty;
        }

        public async Task<string> LoadTextAsync(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath)) return string.Empty;

            if (_cache.TryGetValue(relativePath, out var cached) && cached is string cachedText)
            {
                return cachedText;
            }

            string fullPath = ResolvePath(relativePath);
            if (File.Exists(fullPath))
            {
                string text = await File.ReadAllTextAsync(fullPath);
                _cache[relativePath] = text;
                return text;
            }

            return string.Empty;
        }

        public Texture2D? LoadTexture(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath)) return null;

            if (_cache.TryGetValue(relativePath, out var cached) && cached is Texture2D cachedTex)
            {
                return cachedTex;
            }

            string fullPath = ResolvePath(relativePath);
            if (File.Exists(fullPath))
            {
                byte[] fileData = File.ReadAllBytes(fullPath);
                var tex = new Texture2D(2, 2);
                if (tex.LoadImage(fileData))
                {
                    _cache[relativePath] = tex;
                    return tex;
                }
            }

            return null;
        }

        public void ClearCache()
        {
            _cache.Clear();
        }
    }
}
