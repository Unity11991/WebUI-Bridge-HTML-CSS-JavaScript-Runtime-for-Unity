using System;
using System.Collections.Generic;

namespace WebUIBridge.Runtime.Style
{
    public class KeyframeStop
    {
        public float Percent { get; set; } // 0.0 to 1.0
        public Dictionary<string, string> Declarations { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    public class KeyframeAnimation
    {
        public string Name { get; set; } = string.Empty;
        public List<KeyframeStop> Stops { get; } = new List<KeyframeStop>();

        public void SortStops()
        {
            Stops.Sort((a, b) => a.Percent.CompareTo(b.Percent));
        }
    }
}
