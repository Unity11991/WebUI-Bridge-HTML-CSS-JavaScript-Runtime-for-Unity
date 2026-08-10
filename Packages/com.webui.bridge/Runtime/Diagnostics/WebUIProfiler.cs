using System;
using System.Diagnostics;

namespace WebUIBridge.Runtime.Diagnostics
{
    public static class WebUIProfiler
    {
        public struct ProfileMarker : IDisposable
        {
            private readonly string _name;
            private readonly Stopwatch _sw;

            public ProfileMarker(string name)
            {
                _name = name;
                _sw = Stopwatch.StartNew();
            }

            public void Dispose()
            {
                _sw.Stop();
                LastExecutionTimeMs = _sw.Elapsed.TotalMilliseconds;
            }
        }

        public static double LastExecutionTimeMs { get; private set; }
        public static int ActiveNodeCount { get; set; }
        public static int ActiveRuleCount { get; set; }

        public static ProfileMarker Auto(string markerName)
        {
            return new ProfileMarker(markerName);
        }
    }
}
