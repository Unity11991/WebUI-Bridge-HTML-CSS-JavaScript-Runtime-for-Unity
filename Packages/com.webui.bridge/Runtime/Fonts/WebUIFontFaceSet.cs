using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace WebUIBridge.Runtime.Fonts
{
    public class FontFaceSetLoadEvent
    {
        public string type { get; }
        public List<WebUIFontFace> fontfaces { get; }

        public FontFaceSetLoadEvent(string type, List<WebUIFontFace>? fontfaces = null)
        {
            this.type = type;
            this.fontfaces = fontfaces ?? new List<WebUIFontFace>();
        }
    }

    public class WebUIFontFaceSet
    {
        private readonly List<WebUIFontFace> _faces = new List<WebUIFontFace>();
        private readonly Dictionary<string, List<Action<object>>> _listeners = new Dictionary<string, List<Action<object>>>(StringComparer.OrdinalIgnoreCase);

        public int size => _faces.Count;
        public string status => _faces.Any(f => f.status == "loading") ? "loading" : "loaded";

        public event Action<FontFaceSetLoadEvent>? OnLoading;
        public event Action<FontFaceSetLoadEvent>? OnLoadingDone;
        public event Action<FontFaceSetLoadEvent>? OnLoadingError;

        public WebUIFontFaceSet()
        {
        }

        public WebUIFontFace add(WebUIFontFace face)
        {
            if (face != null && !_faces.Contains(face))
            {
                _faces.Add(face);
                face.OnLoaded += Face_OnLoaded;
                face.OnError += Face_OnError;
            }
            return face!;
        }

        public bool delete(WebUIFontFace face)
        {
            if (face == null) return false;
            bool removed = _faces.Remove(face);
            if (removed)
            {
                face.OnLoaded -= Face_OnLoaded;
                face.OnError -= Face_OnError;
            }
            return removed;
        }

        public void clear()
        {
            foreach (var face in _faces)
            {
                face.OnLoaded -= Face_OnLoaded;
                face.OnError -= Face_OnError;
            }
            _faces.Clear();
        }

        public bool has(WebUIFontFace face)
        {
            return face != null && _faces.Contains(face);
        }

        public List<WebUIFontFace> values() => new List<WebUIFontFace>(_faces);

        private void Face_OnLoaded(WebUIFontFace face)
        {
            var evt = new FontFaceSetLoadEvent("loadingdone", new List<WebUIFontFace> { face });
            OnLoadingDone?.Invoke(evt);
            DispatchEvent("loadingdone", evt);
        }

        private void Face_OnError(WebUIFontFace face, string error)
        {
            var evt = new FontFaceSetLoadEvent("loadingerror", new List<WebUIFontFace> { face });
            OnLoadingError?.Invoke(evt);
            DispatchEvent("loadingerror", evt);
        }

        public bool check(string fontSpec, string text = "")
        {
            if (string.IsNullOrWhiteSpace(fontSpec)) return false;

            string primaryName = WebUIFontEngine.ExtractPrimaryFontName(fontSpec);
            var face = _faces.FirstOrDefault(f => f.family.Equals(primaryName, StringComparison.OrdinalIgnoreCase));
            if (face != null)
            {
                return face.status == "loaded";
            }

            return WebUIFontEngine.GetFont(primaryName) != null;
        }

        public async Task<List<WebUIFontFace>> load(string fontSpec, string text = "")
        {
            string primaryName = WebUIFontEngine.ExtractPrimaryFontName(fontSpec);
            var matchingFaces = _faces.Where(f => f.family.Equals(primaryName, StringComparison.OrdinalIgnoreCase)).ToList();

            var loadingEvt = new FontFaceSetLoadEvent("loading", matchingFaces);
            OnLoading?.Invoke(loadingEvt);
            DispatchEvent("loading", loadingEvt);

            if (matchingFaces.Count == 0)
            {
                var newFace = new WebUIFontFace(primaryName, "");
                add(newFace);
                matchingFaces.Add(newFace);
            }

            var loadedList = new List<WebUIFontFace>();
            foreach (var face in matchingFaces)
            {
                try
                {
                    await face.LoadAsync();
                    loadedList.Add(face);
                }
                catch { }
            }

            var doneEvt = new FontFaceSetLoadEvent("loadingdone", loadedList);
            OnLoadingDone?.Invoke(doneEvt);
            DispatchEvent("loadingdone", doneEvt);

            return loadedList;
        }

        public async Task<WebUIFontFaceSet> GetReadyPromise()
        {
            var pendingTasks = _faces.Where(f => f.status == "loading").Select(f => f.LoadAsync()).ToArray();
            if (pendingTasks.Length > 0)
            {
                try
                {
                    await Task.WhenAll(pendingTasks);
                }
                catch { }
            }
            return this;
        }

        public void addEventListener(string type, Action<object> listener)
        {
            if (string.IsNullOrWhiteSpace(type) || listener == null) return;
            if (!_listeners.TryGetValue(type, out var list))
            {
                list = new List<Action<object>>();
                _listeners[type] = list;
            }
            if (!list.Contains(listener)) list.Add(listener);
        }

        public void removeEventListener(string type, Action<object> listener)
        {
            if (string.IsNullOrWhiteSpace(type) || listener == null) return;
            if (_listeners.TryGetValue(type, out var list))
            {
                list.Remove(listener);
            }
        }

        private void DispatchEvent(string type, object eventData)
        {
            if (_listeners.TryGetValue(type, out var list))
            {
                foreach (var callback in list.ToArray())
                {
                    try { callback(eventData); } catch { }
                }
            }
        }
    }
}
