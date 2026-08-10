namespace WebUIBridge.Runtime.Events
{
    public class KeyboardEvent : DOMEvent
    {
        public string Key { get; }
        public string Code { get; }
        public bool ShiftKey { get; }
        public bool CtrlKey { get; }
        public bool AltKey { get; }

        public KeyboardEvent(string type, string key, string code = "", bool shiftKey = false, bool ctrlKey = false, bool altKey = false, bool bubbles = true, bool cancelable = true)
            : base(type, bubbles, cancelable)
        {
            Key = key ?? string.Empty;
            Code = code ?? string.Empty;
            ShiftKey = shiftKey;
            CtrlKey = ctrlKey;
            AltKey = altKey;
        }
    }
}
