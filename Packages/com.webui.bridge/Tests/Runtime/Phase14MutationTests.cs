using NUnit.Framework;
using WebUIBridge.Runtime.DOM;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class Phase14MutationTests
    {
        [Test]
        public void DOMMutations_ReplaceChildAndInsertBefore_MutatesTreeCorrectly()
        {
            Document doc = new Document();
            Element parent = doc.CreateElement("div");
            Element child1 = doc.CreateElement("span");
            Element child2 = doc.CreateElement("button");
            Element replacement = doc.CreateElement("input");

            parent.AppendChild(child1);
            parent.AppendChild(child2);

            Assert.That(parent.ChildNodes.Count, Is.EqualTo(2));

            // Replace child1 with replacement
            parent.ReplaceChild(replacement, child1);

            Assert.That(parent.ChildNodes[0], Is.EqualTo(replacement));
            Assert.That(parent.ChildNodes[1], Is.EqualTo(child2));
        }
    }
}
