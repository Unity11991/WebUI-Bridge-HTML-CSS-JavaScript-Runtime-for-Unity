using System;
using System.Collections.Generic;
using UnityEngine;

namespace WebUIBridge.Runtime.WebAPIs
{
    public class WebStorageJSProxy
    {
        private readonly bool _isLocal;
        private static readonly Dictionary<string, string> _sessionStore = new Dictionary<string, string>();
        private const string PlayerPrefsPrefix = "WebUI_LS_";

        public WebStorageJSProxy(bool isLocal)
        {
            _isLocal = isLocal;
        }

        public int length
        {
            get
            {
                if (_isLocal)
                {
                    return GetAllLocalStorageKeys().Count;
                }
                return _sessionStore.Count;
            }
        }

        public string getItem(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;

            if (_isLocal)
            {
                string prefKey = PlayerPrefsPrefix + key;
                return PlayerPrefs.HasKey(prefKey) ? PlayerPrefs.GetString(prefKey) : null;
            }
            else
            {
                return _sessionStore.TryGetValue(key, out var val) ? val : null;
            }
        }

        public void setItem(string key, string value)
        {
            if (string.IsNullOrEmpty(key)) return;
            string valStr = value ?? "";

            if (_isLocal)
            {
                string prefKey = PlayerPrefsPrefix + key;
                PlayerPrefs.SetString(prefKey, valStr);
                RegisterLocalStorageKey(key);
                PlayerPrefs.Save();
            }
            else
            {
                _sessionStore[key] = valStr;
            }
        }

        public void removeItem(string key)
        {
            if (string.IsNullOrEmpty(key)) return;

            if (_isLocal)
            {
                string prefKey = PlayerPrefsPrefix + key;
                if (PlayerPrefs.HasKey(prefKey))
                {
                    PlayerPrefs.DeleteKey(prefKey);
                    UnregisterLocalStorageKey(key);
                    PlayerPrefs.Save();
                }
            }
            else
            {
                _sessionStore.Remove(key);
            }
        }

        public void clear()
        {
            if (_isLocal)
            {
                var keys = GetAllLocalStorageKeys();
                foreach (var k in keys)
                {
                    PlayerPrefs.DeleteKey(PlayerPrefsPrefix + k);
                }
                PlayerPrefs.DeleteKey("WebUI_LS_Registry");
                PlayerPrefs.Save();
            }
            else
            {
                _sessionStore.Clear();
            }
        }

        public string key(int index)
        {
            if (_isLocal)
            {
                var keys = GetAllLocalStorageKeys();
                if (index >= 0 && index < keys.Count) return keys[index];
                return null;
            }
            else
            {
                var keys = new List<string>(_sessionStore.Keys);
                if (index >= 0 && index < keys.Count) return keys[index];
                return null;
            }
        }

        private List<string> GetAllLocalStorageKeys()
        {
            string reg = PlayerPrefs.GetString("WebUI_LS_Registry", "");
            if (string.IsNullOrEmpty(reg)) return new List<string>();
            return new List<string>(reg.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
        }

        private void RegisterLocalStorageKey(string key)
        {
            var keys = GetAllLocalStorageKeys();
            if (!keys.Contains(key))
            {
                keys.Add(key);
                PlayerPrefs.SetString("WebUI_LS_Registry", string.Join(";", keys));
            }
        }

        private void UnregisterLocalStorageKey(string key)
        {
            var keys = GetAllLocalStorageKeys();
            if (keys.Remove(key))
            {
                PlayerPrefs.SetString("WebUI_LS_Registry", string.Join(";", keys));
            }
        }
    }
}
