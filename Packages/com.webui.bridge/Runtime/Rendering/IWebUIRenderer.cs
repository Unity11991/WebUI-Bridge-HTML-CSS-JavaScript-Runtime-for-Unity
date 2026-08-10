using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using WebUIBridge.Runtime.Assets;
using WebUIBridge.Runtime.DOM;

namespace WebUIBridge.Runtime.Rendering
{
    /// <summary>
    /// Contract for mapping DOM Document trees into native Unity UI Toolkit VisualElement trees.
    /// </summary>
    public interface IWebUIRenderer : IDisposable
    {
        IReadOnlyDictionary<Node, VisualElement> NodeToVeMap { get; }
        IReadOnlyDictionary<VisualElement, Node> VeToNodeMap { get; }

        VisualElement Render(Document document, WebUIBridge.Runtime.Style.IWebUIStyleEngine? styleEngine = null, IWebUIAssetLoader? assetLoader = null);
        VisualElement RenderNode(Node node, WebUIBridge.Runtime.Style.IWebUIStyleEngine? styleEngine = null, IWebUIAssetLoader? assetLoader = null);
    }
}
