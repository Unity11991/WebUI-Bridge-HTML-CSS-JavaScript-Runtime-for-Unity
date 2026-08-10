using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WebUIBridge.Runtime.Style
{
    public class CSSStyleDeclaration
    {
        private readonly Dictionary<string, string> _properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _importantProperties = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyDictionary<string, string> Properties => _properties;

        public void SetProperty(string propertyName, string value, bool isImportant = false)
        {
            if (string.IsNullOrWhiteSpace(propertyName)) return;
            string key = propertyName.Trim().ToLowerInvariant();
            string val = value?.Trim() ?? string.Empty;

            if (val.EndsWith("!important", StringComparison.OrdinalIgnoreCase))
            {
                val = val.Substring(0, val.Length - 10).Trim();
                isImportant = true;
            }

            // Only overwrite if existing property is not !important or incoming property is !important
            if (isImportant || !_importantProperties.Contains(key))
            {
                _properties[key] = val;
                if (isImportant) _importantProperties.Add(key);
                else _importantProperties.Remove(key);
            }
        }

        public bool IsPropertyImportant(string propertyName)
        {
            if (string.IsNullOrWhiteSpace(propertyName)) return false;
            return _importantProperties.Contains(propertyName.Trim().ToLowerInvariant());
        }

        public string GetPropertyValue(string propertyName)
        {
            if (string.IsNullOrWhiteSpace(propertyName)) return string.Empty;
            return _properties.TryGetValue(propertyName.Trim().ToLowerInvariant(), out string val) ? val : string.Empty;
        }

        public void Merge(CSSStyleDeclaration other)
        {
            if (other == null) return;
            foreach (var kvp in other._properties)
            {
                bool isOtherImportant = other.IsPropertyImportant(kvp.Key);
                SetProperty(kvp.Key, kvp.Value, isOtherImportant);
            }
        }

        public CSSStyleDeclaration ResolveVariables(CSSStyleDeclaration? rootVars = null)
        {
            var resolved = new CSSStyleDeclaration();
            foreach (var kvp in _properties)
            {
                string val = kvp.Value;
                if (val.Contains("var("))
                {
                    val = ResolveVarString(val, rootVars ?? this);
                }
                resolved.SetProperty(kvp.Key, val, IsPropertyImportant(kvp.Key));
            }
            return resolved;
        }

        private string ResolveVarString(string input, CSSStyleDeclaration varLookup)
        {
            return Regex.Replace(input, @"var\(\s*(--[a-zA-Z0-9_-]+)\s*(?:,\s*([^)]+))?\)", match =>
            {
                string varName = match.Groups[1].Value.Trim();
                string fallback = match.Groups[2].Success ? match.Groups[2].Value.Trim() : string.Empty;
                string found = varLookup.GetPropertyValue(varName);
                if (string.IsNullOrEmpty(found) && varLookup != this)
                {
                    found = this.GetPropertyValue(varName);
                }
                return !string.IsNullOrEmpty(found) ? found : fallback;
            });
        }
    }
}
