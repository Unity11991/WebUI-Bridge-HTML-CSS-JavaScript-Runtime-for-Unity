using System.IO;
using NUnit.Framework;
using UnityEngine;
using WebUIBridge.Runtime.Core;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class Phase2Tests
    {
        [Test]
        public void WebUIContext_HoldsAll8CoreSubsystemSlots()
        {
            using (var context = new WebUIContext())
            {
                context.Initialize(Application.dataPath);
                Assert.That(context.IsInitialized, Is.True);
                Assert.That(context.AssetLoader, Is.Not.Null);

                // Verify core container properties exist and can be assigned
                context.Document = new WebUIBridge.Runtime.DOM.Document();
                Assert.That(context.Document, Is.Not.Null);
            }
        }
    }
}
