using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using WebUIBridge.Runtime;
using WebUIBridge.Runtime.Assets;
using WebUIBridge.Runtime.Core;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class FoundationTests
    {
        [Test]
        public void WebUIAssetLoader_NormalizesPath_AndBlocksPathTraversal()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "WebUIBridgeTestDir_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);

            try
            {
                var loader = new WebUIAssetLoader(tempDir);

                // Valid path resolution
                string validResolved = loader.ResolvePath("sub/file.html");
                Assert.That(validResolved.StartsWith(tempDir, StringComparison.OrdinalIgnoreCase), Is.True);

                // Path traversal security check
                Assert.Throws<UnauthorizedAccessException>(() =>
                {
                    loader.ResolvePath("../../secret.txt");
                });
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        [Test]
        public void WebUIContext_InitializesCorrectly()
        {
            using (var context = new WebUIContext())
            {
                context.Initialize(Application.dataPath);
                Assert.That(context.IsInitialized, Is.True);
                Assert.That(context.AssetLoader, Is.Not.Null);
            }
        }

        [Test]
        public void WebUIPage_Component_Lifecycle_Succeeds()
        {
            var go = new GameObject("TestWebUIPage");
            try
            {
                var page = go.AddComponent<WebUIPage>();
                page.Load("MainMenu/index.html");

                Assert.That(page.IsLoaded, Is.True);
                Assert.That(page.PagePath, Is.EqualTo("MainMenu/index.html"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
