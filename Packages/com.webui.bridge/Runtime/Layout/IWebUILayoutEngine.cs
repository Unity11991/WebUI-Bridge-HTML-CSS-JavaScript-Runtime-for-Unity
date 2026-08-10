using System;

namespace WebUIBridge.Runtime.Layout
{
    /// <summary>
    /// Contract for WebUI layout calculations and flexbox layout hierarchy mapping.
    /// </summary>
    public interface IWebUILayoutEngine : IDisposable
    {
        bool IsDirty { get; }
        void MarkDirty();
        void CalculateLayout(object renderTreeRoot);
    }
}
