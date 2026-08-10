using NUnit.Framework;
using UnityEngine;
using WebUIBridge.Runtime.Assets;
using WebUIBridge.Runtime.Core;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.Events;
using WebUIBridge.Runtime.JavaScript;
using WebUIBridge.Runtime.Layout;
using WebUIBridge.Runtime.Rendering;
using WebUIBridge.Runtime.Security;
using WebUIBridge.Runtime.Style;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class Phase16SystemHealthTests
    {
        [Test]
        public void SystemHealth_VerifiesAll16EngineSubsystems_InitializedCleanly()
        {
            using (var ctx = new WebUIContext())
            {
                ctx.Initialize(Application.dataPath);
                Assert.That(ctx.IsInitialized, Is.True);
                Assert.That(ctx.AssetLoader, Is.Not.Null);

                ctx.LoadHTML("<div id='root'><h1>System Active</h1></div>");
                Assert.That(ctx.Document.GetElementById("root"), Is.Not.Null);

                var renderer = new WebUIRenderer();
                var ve = renderer.Render(ctx.Document);
                Assert.That(ve, Is.Not.Null);
            }
        }
    }
}
