using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.Style;
using WebUIBridge.Runtime.Layout;

namespace WebUIBridge.Runtime.Fonts
{
    public static class WebUIIconEngine
    {
        // Comprehensive Font Awesome & CSS Icon Unicode and symbol mappings
        private static readonly Dictionary<string, (string unicode, string displayChar)> _iconMap = new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase)
        {
            // Web / UI Essentials
            { "cloud", ("\uf0c2", "☁") },
            { "heart", ("\uf004", "♥") },
            { "car", ("\uf1b9", "🚗") },
            { "file", ("\uf15b", "📄") },
            { "file-text", ("\uf15c", "📝") },
            { "file-alt", ("\uf15c", "📝") },
            { "file-code", ("\uf1c9", "📄") },
            { "file-pdf", ("\uf1c1", "📄") },
            { "bars", ("\uf0c9", "☰") },
            { "navicon", ("\uf0c9", "☰") },
            { "reorder", ("\uf0c9", "☰") },
            { "search", ("\uf002", "🔍") },
            { "home", ("\uf015", "🏠") },
            { "house", ("\uf015", "🏠") },
            { "user", ("\uf007", "👤") },
            { "users", ("\uf0c0", "👥") },
            { "user-plus", ("\uf234", "👤+") },
            { "star", ("\uf005", "★") },
            { "star-o", ("\uf006", "☆") },
            { "star-half", ("\uf089", "⯨") },
            { "check", ("\uf00c", "✓") },
            { "check-circle", ("\uf058", "✔") },
            { "check-square", ("\uf14a", "☑") },
            { "times", ("\uf00d", "✕") },
            { "times-circle", ("\uf057", "✖") },
            { "close", ("\uf00d", "✕") },
            { "remove", ("\uf00d", "✕") },
            { "xmark", ("\uf00d", "✕") },
            { "trash", ("\uf1f8", "🗑") },
            { "trash-o", ("\uf014", "🗑") },
            { "trash-alt", ("\uf2ed", "🗑") },
            { "envelope", ("\uf0e0", "✉") },
            { "envelope-o", ("\uf003", "✉") },
            { "envelope-open", ("\uf2b6", "✉") },
            { "mail", ("\uf0e0", "✉") },
            { "phone", ("\uf095", "📞") },
            { "phone-alt", ("\uf879", "📞") },
            { "mobile", ("\uf10b", "📱") },
            { "mobile-alt", ("\uf3cd", "📱") },
            { "tablet", ("\uf10a", "📱") },
            { "laptop", ("\uf109", "💻") },
            { "desktop", ("\uf108", "🖥") },
            { "camera", ("\uf030", "📷") },
            { "camera-retro", ("\uf083", "📷") },
            { "music", ("\uf001", "🎵") },
            { "video", ("\uf03d", "🎥") },
            { "video-camera", ("\uf03d", "🎥") },
            { "film", ("\uf008", "🎞") },
            { "image", ("\uf03e", "🖼") },
            { "photo", ("\uf03e", "🖼") },
            { "picture-o", ("\uf03e", "🖼") },
            { "gear", ("\uf013", "⚙") },
            { "gears", ("\uf085", "⚙⚙") },
            { "cog", ("\uf013", "⚙") },
            { "cogs", ("\uf085", "⚙⚙") },
            { "wrench", ("\uf0ad", "🔧") },
            { "lock", ("\uf023", "🔒") },
            { "unlock", ("\uf09c", "🔓") },
            { "unlock-alt", ("\uf13e", "🔓") },
            { "bell", ("\uf0f3", "🔔") },
            { "bell-o", ("\uf0a2", "🔔") },
            { "bell-slash", ("\uf1f6", "🔕") },
            { "calendar", ("\uf073", "📅") },
            { "calendar-o", ("\uf133", "📅") },
            { "calendar-alt", ("\uf073", "📅") },
            { "clock-o", ("\uf017", "🕒") },
            { "clock", ("\uf017", "🕒") },
            { "folder", ("\uf07b", "📁") },
            { "folder-o", ("\uf114", "📁") },
            { "folder-open", ("\uf07c", "📂") },
            { "folder-open-o", ("\uf115", "📂") },
            { "download", ("\uf019", "📥") },
            { "upload", ("\uf093", "📤") },
            { "inbox", ("\uf01c", "📥") },
            { "globe", ("\uf0ac", "🌐") },
            { "bookmark", ("\uf02e", "🔖") },
            { "bookmark-o", ("\uf097", "🔖") },
            { "tag", ("\uf02b", "🏷") },
            { "tags", ("\uf02c", "🏷🏷") },
            { "flag", ("\uf024", "🚩") },
            { "flag-o", ("\uf11d", "🚩") },
            { "bolt", ("\uf0e7", "⚡") },
            { "flash", ("\uf0e7", "⚡") },
            { "shield", ("\uf132", "🛡") },
            { "shield-alt", ("\uf3ed", "🛡") },
            { "key", ("\uf084", "🔑") },
            { "code", ("\uf121", "⌨") },
            { "code-fork", ("\uf126", "⑂") },
            { "terminal", ("\uf120", "💻") },

            // Arrows & Navigation
            { "arrow-up", ("\uf062", "↑") },
            { "arrow-down", ("\uf063", "↓") },
            { "arrow-left", ("\uf060", "←") },
            { "arrow-right", ("\uf061", "→") },
            { "arrows", ("\uf047", "✢") },
            { "arrows-alt", ("\uf0b2", "⤢") },
            { "chevron-up", ("\uf077", "▲") },
            { "chevron-down", ("\uf078", "▼") },
            { "chevron-left", ("\uf053", "◀") },
            { "chevron-right", ("\uf054", "▶") },
            { "chevron-circle-up", ("\uf139", "▲") },
            { "chevron-circle-down", ("\uf13a", "▼") },
            { "chevron-circle-left", ("\uf137", "◀") },
            { "chevron-circle-right", ("\uf138", "▶") },
            { "caret-up", ("\uf0d8", "▴") },
            { "caret-down", ("\uf0d7", "▾") },
            { "caret-left", ("\uf0d9", "◂") },
            { "caret-right", ("\uf0da", "▸") },
            { "exchange", ("\uf0ec", "⇄") },
            { "refresh", ("\uf021", "↻") },
            { "sync", ("\uf021", "↻") },
            { "sync-alt", ("\uf2f1", "↻") },
            { "undo", ("\uf0e2", "↺") },
            { "redo", ("\uf01e", "↻") },
            { "repeat", ("\uf01e", "↻") },
            { "rotate-left", ("\uf0e2", "↺") },
            { "rotate-right", ("\uf01e", "↻") },

            // Media Controls
            { "play", ("\uf04b", "▶") },
            { "play-circle", ("\uf144", "▶") },
            { "pause", ("\uf04c", "❚❚") },
            { "pause-circle", ("\uf28b", "❚❚") },
            { "stop", ("\uf04d", "■") },
            { "stop-circle", ("\uf28d", "■") },
            { "forward", ("\uf04e", "▶▶") },
            { "backward", ("\uf04a", "◀◀") },
            { "fast-forward", ("\uf050", "▶▶|") },
            { "fast-backward", ("\uf049", "|◀◀") },
            { "step-forward", ("\uf051", "▶|") },
            { "step-backward", ("\uf048", "|◀") },
            { "volume-up", ("\uf028", "🔊") },
            { "volume-down", ("\uf027", "🔉") },
            { "volume-off", ("\uf026", "🔈") },
            { "volume-mute", ("\uf6a9", "🔇") },
            { "microphone", ("\uf130", "🎤") },
            { "microphone-slash", ("\uf131", "🎙") },
            { "headphones", ("\uf025", "🎧") },

            // Feedback & Status
            { "spinner", ("\uf110", "◐") },
            { "circle-notch", ("\uf1ce", "◌") },
            { "circle-o-notch", ("\uf1ce", "◌") },
            { "circle", ("\uf111", "●") },
            { "circle-o", ("\uf10c", "○") },
            { "dot-circle-o", ("\uf192", "⦿") },
            { "info", ("\uf129", "ℹ") },
            { "info-circle", ("\uf05a", "ℹ") },
            { "question", ("\uf128", "?") },
            { "question-circle", ("\uf059", "?") },
            { "question-circle-o", ("\uf29c", "?") },
            { "exclamation", ("\uf12a", "!") },
            { "exclamation-circle", ("\uf06a", "!") },
            { "exclamation-triangle", ("\uf071", "⚠") },
            { "warning", ("\uf071", "⚠") },
            { "eye", ("\uf06e", "👁") },
            { "eye-slash", ("\uf070", "🚫") },
            { "thumbs-up", ("\uf164", "👍") },
            { "thumbs-o-up", ("\uf087", "👍") },
            { "thumbs-down", ("\uf165", "👎") },
            { "thumbs-o-down", ("\uf088", "👎") },
            { "comment", ("\uf075", "💬") },
            { "comment-o", ("\uf0e5", "💬") },
            { "comments", ("\uf086", "💬💬") },
            { "comments-o", ("\uf0e6", "💬💬") },
            { "share", ("\uf064", "➔") },
            { "share-alt", ("\uf1e0", "⤹") },
            { "plus", ("\uf067", "+") },
            { "plus-circle", ("\uf055", "⊕") },
            { "plus-square", ("\uf0fe", "⊞") },
            { "minus", ("\uf068", "−") },
            { "minus-circle", ("\uf056", "⊖") },
            { "minus-square", ("\uf146", "⊟") },

            // Weather & Nature
            { "sun-o", ("\uf185", "☀") },
            { "sun", ("\uf185", "☀") },
            { "moon-o", ("\uf186", "☾") },
            { "moon", ("\uf186", "☾") },
            { "cloud-rain", ("\uf73d", "🌧") },
            { "snowflake-o", ("\uf2dc", "❄") },
            { "snowflake", ("\uf2dc", "❄") },
            { "fire", ("\uf06d", "🔥") },
            { "tree", ("\uf1bb", "🌲") },

            // Emojis & Faces
            { "smile-o", ("\uf118", "☺") },
            { "smile", ("\uf118", "☺") },
            { "frown-o", ("\uf119", "☹") },
            { "frown", ("\uf119", "☹") },
            { "meh-o", ("\uf11a", "😐") },
            { "meh", ("\uf11a", "😐") },

            // Brand & Social
            { "twitter", ("\uf099", "𝕏") },
            { "twitter-square", ("\uf081", "𝕏") },
            { "facebook", ("\uf09a", "f") },
            { "facebook-f", ("\uf09a", "f") },
            { "facebook-square", ("\uf082", "f") },
            { "github", ("\uf09b", "🐙") },
            { "github-alt", ("\uf113", "🐙") },
            { "github-square", ("\uf092", "🐙") },
            { "youtube", ("\uf167", "▶") },
            { "youtube-play", ("\uf167", "▶") },
            { "youtube-square", ("\uf431", "▶") },
            { "instagram", ("\uf16d", "📷") },
            { "linkedin", ("\uf0e1", "in") },
            { "linkedin-square", ("\uf08c", "in") },
            { "google", ("\uf1a0", "G") },
            { "google-plus", ("\uf0d5", "g+") },
            { "apple", ("\uf179", "🍏") },
            { "android", ("\uf17b", "🤖") },
            { "windows", ("\uf17a", "🪟") },
            { "unity", ("\uf6a9", "⬡") },
            { "html5", ("\uf13b", "5") },
            { "css3", ("\uf13c", "3") },
            { "js", ("\uf3b8", "JS") },
            { "font-awesome", ("\uf2b4", "🚩") },
            { "fort-awesome", ("\uf286", "🏰") }
        };

        public static bool IsIconElement(Element elem)
        {
            if (elem == null) return false;
            string tag = elem.TagName.ToLowerInvariant();
            if (tag != "i" && tag != "span" && tag != "em" && tag != "b") return false;

            if (elem.ClassList == null || elem.ClassList.Count == 0) return false;

            foreach (var cls in elem.ClassList)
            {
                string c = cls.ToLowerInvariant();
                if (c == "fa" || c == "fas" || c == "far" || c == "fab" || c == "fal" || c == "fad" ||
                    c == "fa-solid" || c == "fa-regular" || c == "fa-brands" || c == "fa-light" ||
                    c == "glyphicon" || c == "bi" || c == "material-icons" || c.StartsWith("fa-"))
                {
                    return true;
                }
            }

            return false;
        }

        public static string ExtractIconName(Element elem)
        {
            if (elem == null || elem.ClassList == null) return string.Empty;

            foreach (var cls in elem.ClassList)
            {
                string c = cls.ToLowerInvariant();
                if (c.StartsWith("fa-") &&
                    c != "fa-solid" && c != "fa-regular" && c != "fa-brands" && c != "fa-light" && c != "fa-duotone" &&
                    c != "fa-xs" && c != "fa-sm" && c != "fa-lg" &&
                    c != "fa-2x" && c != "fa-3x" && c != "fa-4x" && c != "fa-5x" &&
                    c != "fa-6x" && c != "fa-7x" && c != "fa-8x" && c != "fa-9x" && c != "fa-10x" &&
                    c != "fa-fw" && c != "fa-ul" && c != "fa-li" && c != "fa-border" &&
                    c != "fa-pull-left" && c != "fa-pull-right" &&
                    c != "fa-spin" && c != "fa-pulse" &&
                    c != "fa-rotate-90" && c != "fa-rotate-180" && c != "fa-rotate-270" &&
                    c != "fa-flip-horizontal" && c != "fa-flip-vertical")
                {
                    return c.Substring(3); // strip "fa-"
                }
                else if (c.StartsWith("glyphicon-"))
                {
                    return c.Substring(10);
                }
                else if (c.StartsWith("bi-"))
                {
                    return c.Substring(3);
                }
            }

            // Fallback check text content if it's material-icons
            if (elem.ClassList.Contains("material-icons") && !string.IsNullOrWhiteSpace(elem.TextContent))
            {
                return elem.TextContent.Trim().ToLowerInvariant();
            }

            return string.Empty;
        }

        public static string GetIconDisplayChar(string iconName)
        {
            if (string.IsNullOrWhiteSpace(iconName)) return string.Empty;
            string clean = iconName.ToLowerInvariant().Trim();
            if (clean.StartsWith("fa-")) clean = clean.Substring(3);

            if (_iconMap.TryGetValue(clean, out var entry))
            {
                return entry.displayChar;
            }

            return "★"; // universal fallback icon
        }

        public static string GetIconUnicode(string iconName)
        {
            if (string.IsNullOrWhiteSpace(iconName)) return string.Empty;
            string clean = iconName.ToLowerInvariant().Trim();
            if (clean.StartsWith("fa-")) clean = clean.Substring(3);

            if (_iconMap.TryGetValue(clean, out var entry))
            {
                return entry.unicode;
            }

            return "\uf005"; // fallback star
        }

        public static void ApplyIconStyles(Element elem, VisualElement ve, IWebUIStyleEngine? styleEngine = null)
        {
            if (elem == null || ve == null) return;

            // Default Font Awesome base styling
            ve.style.unityFontStyleAndWeight = FontStyle.Normal;
            ve.style.alignSelf = Align.Center;

            if (elem.ClassList == null) return;

            foreach (var cls in elem.ClassList)
            {
                string c = cls.ToLowerInvariant();
                switch (c)
                {
                    // Size multipliers
                    case "fa-xs":
                        ve.style.fontSize = 10;
                        break;
                    case "fa-sm":
                        ve.style.fontSize = 12;
                        break;
                    case "fa-lg":
                        ve.style.fontSize = 18;
                        break;
                    case "fa-2x":
                        ve.style.fontSize = 28;
                        break;
                    case "fa-3x":
                        ve.style.fontSize = 42;
                        break;
                    case "fa-4x":
                        ve.style.fontSize = 56;
                        break;
                    case "fa-5x":
                        ve.style.fontSize = 70;
                        break;
                    case "fa-6x":
                        ve.style.fontSize = 84;
                        break;
                    case "fa-7x":
                        ve.style.fontSize = 98;
                        break;
                    case "fa-8x":
                        ve.style.fontSize = 112;
                        break;
                    case "fa-9x":
                        ve.style.fontSize = 126;
                        break;
                    case "fa-10x":
                        ve.style.fontSize = 140;
                        break;

                    // Fixed width
                    case "fa-fw":
                        ve.style.width = 20;
                        ve.style.unityTextAlign = TextAnchor.MiddleCenter;
                        break;

                    // Border & Pull utilities
                    case "fa-border":
                        ve.style.borderLeftWidth = 1;
                        ve.style.borderRightWidth = 1;
                        ve.style.borderTopWidth = 1;
                        ve.style.borderBottomWidth = 1;
                        Color borderCol = new Color(0.85f, 0.85f, 0.85f, 1f);
                        ve.style.borderLeftColor = borderCol;
                        ve.style.borderRightColor = borderCol;
                        ve.style.borderTopColor = borderCol;
                        ve.style.borderBottomColor = borderCol;
                        ve.style.borderTopLeftRadius = 4;
                        ve.style.borderTopRightRadius = 4;
                        ve.style.borderBottomLeftRadius = 4;
                        ve.style.borderBottomRightRadius = 4;
                        ve.style.paddingLeft = 4;
                        ve.style.paddingRight = 4;
                        ve.style.paddingTop = 2;
                        ve.style.paddingBottom = 2;
                        break;

                    case "fa-pull-left":
                        ve.style.alignSelf = Align.FlexStart;
                        ve.style.marginRight = 6;
                        break;

                    case "fa-pull-right":
                        ve.style.alignSelf = Align.FlexEnd;
                        ve.style.marginLeft = 6;
                        break;

                    // Transforms & Rotations
                    case "fa-rotate-90":
                        ve.style.rotate = new Rotate(Angle.Degrees(90));
                        break;
                    case "fa-rotate-180":
                        ve.style.rotate = new Rotate(Angle.Degrees(180));
                        break;
                    case "fa-rotate-270":
                        ve.style.rotate = new Rotate(Angle.Degrees(270));
                        break;
                    case "fa-flip-horizontal":
                        ve.style.scale = new Scale(new Vector3(-1, 1, 1));
                        break;
                    case "fa-flip-vertical":
                        ve.style.scale = new Scale(new Vector3(1, -1, 1));
                        break;
                }
            }

            // Check if FontAwesome custom font was registered
            Font? faFont = WebUIFontEngine.GetFont("FontAwesome");
            if (faFont != null)
            {
                ve.style.unityFont = faFont;
            }
        }
    }
}
