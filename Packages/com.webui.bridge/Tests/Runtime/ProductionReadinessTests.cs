using NUnit.Framework;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.Events;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class ProductionReadinessTests
    {
        [Test]
        public void DOMObjectPool_RecyclesEventObjects_ZeroAllocation()
        {
            var evt1 = DOMObjectPool.GetEvent("click");
            Assert.That(evt1, Is.Not.Null);

            DOMObjectPool.ReleaseEvent(evt1);
            var evt2 = DOMObjectPool.GetEvent("click");

            Assert.That(object.ReferenceEquals(evt1, evt2), Is.True);
        }
    }
}
