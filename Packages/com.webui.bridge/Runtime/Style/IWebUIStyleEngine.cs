using System;

namespace WebUIBridge.Runtime.Style
{
    /// <summary>
    /// Contract for CSS parsing, cascade resolution, specificity calculation, and computed styles.
    /// </summary>
    public interface IWebUIStyleEngine : IDisposable
    {
        bool IsDirty { get; }
        void MarkDirty();
        void ParseStyleSheet(string cssSource);
        object ResolveComputedStyle(object domElement);
    }
}
