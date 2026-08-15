using System;

namespace WebUIBridge.Runtime.DOM
{
    public class DOMRect
    {
        public float x { get; set; }
        public float y { get; set; }
        public float width { get; set; }
        public float height { get; set; }
        public float top => y;
        public float right => x + width;
        public float bottom => y + height;
        public float left => x;

        public DOMRect(float x = 0, float y = 0, float width = 0, float height = 0)
        {
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
        }
    }
}
