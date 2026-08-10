using System;
using System.Collections.Generic;
using WebUIBridge.Runtime.Events;
using WebUIBridge.Runtime.Style;

namespace WebUIBridge.Runtime.DOM
{
    public static class DOMObjectPool
    {
        private static readonly Stack<DOMEvent> _eventPool = new Stack<DOMEvent>(64);
        private static readonly Stack<CSSStyleDeclaration> _stylePool = new Stack<CSSStyleDeclaration>(64);

        public static DOMEvent GetEvent(string type, bool bubbles = true, bool cancelable = true)
        {
            if (_eventPool.Count > 0)
            {
                var evt = _eventPool.Pop();
                evt.Target = null;
                evt.CurrentTarget = null;
                evt.EventPhase = EventPhase.None;
                return evt;
            }
            return new DOMEvent(type, bubbles, cancelable);
        }

        public static void ReleaseEvent(DOMEvent evt)
        {
            if (evt == null || _eventPool.Count >= 128) return;
            evt.Target = null;
            evt.CurrentTarget = null;
            _eventPool.Push(evt);
        }

        public static CSSStyleDeclaration GetStyleDeclaration()
        {
            if (_stylePool.Count > 0)
            {
                var style = _stylePool.Pop();
                return style;
            }
            return new CSSStyleDeclaration();
        }

        public static void ReleaseStyleDeclaration(CSSStyleDeclaration style)
        {
            if (style == null || _stylePool.Count >= 128) return;
            _stylePool.Push(style);
        }

        public static void Clear()
        {
            _eventPool.Clear();
            _stylePool.Clear();
        }
    }
}
