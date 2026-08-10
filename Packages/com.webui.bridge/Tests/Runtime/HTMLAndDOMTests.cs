using NUnit.Framework;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.HTML;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class HTMLAndDOMTests
    {
        [Test]
        public void HTMLParser_ParsesHtmlString_IntoDOMTree()
        {
            string html = @"
                <div id='container' class='panel dark'>
                    <h1 id='title'>WebUI Bridge Demo</h1>
                    <p class='description'>HTML + DOM Runtime</p>
                    <button id='actionBtn' class='btn primary'>Click Me</button>
                    <img src='logo.png' />
                </div>";

            Document doc = HTMLParser.ParseDocument(html);
            Assert.That(doc, Is.Not.Null);

            Element container = doc.GetElementById("container");
            Assert.That(container, Is.Not.Null);
            Assert.That(container.TagName, Is.EqualTo("DIV"));
            Assert.That(container.ClassList.Contains("panel"), Is.True);
            Assert.That(container.ClassList.Contains("dark"), Is.True);

            Element title = doc.GetElementById("title");
            Assert.That(title, Is.Not.Null);
            Assert.That(title.TextContent, Is.EqualTo("WebUI Bridge Demo"));

            Element btn = doc.QuerySelector("button.btn");
            Assert.That(btn, Is.Not.Null);
            Assert.That(btn.Id, Is.EqualTo("actionBtn"));

            Element img = doc.QuerySelector("img");
            Assert.That(img, Is.Not.Null);
            Assert.That(img.GetAttribute("src"), Is.EqualTo("logo.png"));
        }

        [Test]
        public void DOM_Mutation_And_ClassList_Operations()
        {
            Document doc = new Document();
            Element btn = doc.CreateElement("button");
            btn.Id = "myBtn";
            doc.Body.AppendChild(btn);

            btn.ClassList.Add("btn-large");
            btn.ClassList.Add("active");
            Assert.That(btn.ClassList.Contains("btn-large"), Is.True);

            btn.ClassList.Remove("active");
            Assert.That(btn.ClassList.Contains("active"), Is.False);

            bool toggled = btn.ClassList.Toggle("highlight");
            Assert.That(toggled, Is.True);
            Assert.That(btn.ClassList.Contains("highlight"), Is.True);

            btn.SetAttribute("disabled", "true");
            Assert.That(btn.GetAttribute("disabled"), Is.EqualTo("true"));
            btn.RemoveAttribute("disabled");
            Assert.That(btn.HasAttribute("disabled"), Is.False);
        }
    }
}
