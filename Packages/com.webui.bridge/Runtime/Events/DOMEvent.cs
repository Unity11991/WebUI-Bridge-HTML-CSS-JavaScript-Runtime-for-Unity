using System;
using WebUIBridge.Runtime.DOM;

namespace WebUIBridge.Runtime.Events
{
    public enum EventPhase
    {
        None = 0,
        CapturingPhase = 1,
        AtTarget = 2,
        BubblingPhase = 3
    }

    public class DOMEvent
    {
        public string Type { get; }
        public Node? Target { get; set; }
        public Node? CurrentTarget { get; set; }
        public EventPhase EventPhase { get; set; }
        public bool Bubbles { get; }
        public bool Cancelable { get; }
        public bool DefaultPrevented { get; private set; }
        public bool PropagationStopped { get; private set; }
        public bool ImmediatePropagationStopped { get; private set; }
        public double TimeStamp { get; }
        public float clientX { get; set; }
        public float clientY { get; set; }
        public object? DataTransfer { get; set; }

        public DOMEvent(string type, bool bubbles = true, bool cancelable = true)
        {
            Type = type ?? string.Empty;
            Bubbles = bubbles;
            Cancelable = cancelable;
            TimeStamp = DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1)).TotalMilliseconds;
        }

        public DOMEvent(string type, Node target, bool bubbles = true, bool cancelable = true) : this(type, bubbles, cancelable)
        {
            Target = target;
        }

        public void StopPropagation()
        {
            PropagationStopped = true;
        }

        public void StopImmediatePropagation()
        {
            PropagationStopped = true;
            ImmediatePropagationStopped = true;
        }

        public void PreventDefault()
        {
            if (Cancelable)
            {
                DefaultPrevented = true;
            }
        }
    }
}
