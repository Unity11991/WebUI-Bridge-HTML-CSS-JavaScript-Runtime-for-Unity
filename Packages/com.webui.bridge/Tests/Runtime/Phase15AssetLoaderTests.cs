using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using WebUIBridge.Runtime.Assets;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class Phase15AssetLoaderTests
    {
        [Test]
        public async Task AssetLoader_LoadsTextAsync_AndCachesResult()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "WebUITestAssets");
            Directory.CreateDirectory(tempDir);
            string testFile = "sample.txt";
            string fullPath = Path.Combine(tempDir, testFile);
            File.WriteAllText(fullPath, "Hello WebUI Async");

            try
            {
                var loader = new WebUIAssetLoader(tempDir);
                string content1 = await loader.LoadTextAsync(testFile);
                Assert.That(content1, Is.EqualTo("Hello WebUI Async"));

                // Delete file to verify cache hit
                File.Delete(fullPath);
                string content2 = loader.LoadText(testFile);
                Assert.That(content2, Is.EqualTo("Hello WebUI Async"));
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }
    }
}
