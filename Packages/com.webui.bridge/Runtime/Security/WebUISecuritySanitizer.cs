using System;
using System.IO;
using System.Text.RegularExpressions;

namespace WebUIBridge.Runtime.Security
{
    public static class WebUISecuritySanitizer
    {
        public static string SanitizeHTML(string html, bool allowInlineScripts = false)
        {
            if (string.IsNullOrWhiteSpace(html)) return string.Empty;

            string sanitized = html;

            if (!allowInlineScripts)
            {
                // Strip <script>...</script> tags
                sanitized = Regex.Replace(sanitized, @"<script[\s\S]*?>[\s\S]*?</script>", "", RegexOptions.IgnoreCase);
                // Strip inline javascript: event handlers
                sanitized = Regex.Replace(sanitized, @"on\w+\s*=\s*[""'].*?[""']", "", RegexOptions.IgnoreCase);
                sanitized = Regex.Replace(sanitized, @"href\s*=\s*[""']javascript:.*?[""']", "", RegexOptions.IgnoreCase);
            }

            return sanitized;
        }

        public static string SanitizePath(string basePath, string relativePath)
        {
            if (string.IsNullOrWhiteSpace(basePath)) throw new ArgumentException("Base path cannot be empty.", nameof(basePath));
            if (string.IsNullOrWhiteSpace(relativePath)) return basePath;

            string fullBasePath = Path.GetFullPath(basePath);
            string combinedPath = Path.GetFullPath(Path.Combine(fullBasePath, relativePath));

            if (!combinedPath.StartsWith(fullBasePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException($"Security Error: Path traversal attack detected! Access to '{relativePath}' outside root '{basePath}' is forbidden.");
            }

            return combinedPath;
        }
    }
}
