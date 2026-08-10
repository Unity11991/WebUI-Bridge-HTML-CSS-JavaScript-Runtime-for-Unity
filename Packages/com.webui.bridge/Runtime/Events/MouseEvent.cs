namespace WebUIBridge.Runtime.Events
{
    public class MouseEvent : DOMEvent
    {
        public float ClientX { get; }
        public float ClientY { get; }
        public int Button { get; }

        public MouseEvent(string type, float clientX = 0, float clientY = 0, int button = 0, bool bubbles = true, bool cancelable = true)
            : base(type, bubbles, cancelable)
        {
            ClientX = clientX;
            ClientY = clientY;
            Button = button;
        }
    }
}
