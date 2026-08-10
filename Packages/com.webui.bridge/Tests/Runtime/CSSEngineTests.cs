using NUnit.Framework;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.Style;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class CSSEngineTests
    {
        [Test]
        public void CSSParser_ParsesStyleSheet_AndCalculatesSpecificity()
        {
            string css = @"
                button { background-color: blue; color: white; }
                .btn { color: yellow; }
                #playButton { color: green; font-size: 18px; }
            ";

            var rules = CSSParser.ParseStyleSheet(css);
            Assert.That(rules.Count, Is.EqualTo(3));

            Assert.That(rules[0].Specificity.ToString(), Is.EqualTo("(0,0,0,1)"));
            Assert.That(rules[1].Specificity.ToString(), Is.EqualTo("(0,0,1,0)"));
            Assert.That(rules[2].Specificity.ToString(), Is.EqualTo("(0,1,0,0)"));
        }

        [Test]
        public void WebUIStyleEngine_ResolvesComputedStyle_WithSpecificityCascade()
        {
            var styleEngine = new WebUIStyleEngine();
            styleEngine.ParseStyleSheet(@"
                button { color: blue; font-size: 14px; }
                .primary { color: yellow; }
                #submit { color: green; }
            ");

            Document doc = new Document();
            Element btn = doc.CreateElement("button");
            btn.Id = "submit";
            btn.ClassList.Add("primary");

            var computed = (CSSStyleDeclaration)styleEngine.ResolveComputedStyle(btn);
            Assert.That(computed.GetPropertyValue("color"), Is.EqualTo("green")); // ID #submit wins over .primary and button
            Assert.That(computed.GetPropertyValue("font-size"), Is.EqualTo("14px"));
        }
    }
}
