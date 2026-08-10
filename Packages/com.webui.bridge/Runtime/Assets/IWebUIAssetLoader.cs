using System.Threading.Tasks;
using UnityEngine;

namespace WebUIBridge.Runtime.Assets
{
    /// <summary>
    /// Contract for WebUI asset discovery, loading, and secure path resolution.
    /// </summary>
    public interface IWebUIAssetLoader
    {
        string BaseDirectory { get; }
        string ResolvePath(string relativePath);
        Task<string> LoadTextAssetAsync(string relativePath);
        string LoadTextAsset(string relativePath);
        Texture2D? LoadTexture(string relativePath);
        bool AssetExists(string relativePath);
    }
}
