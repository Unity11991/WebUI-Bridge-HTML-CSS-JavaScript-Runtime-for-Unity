using NUnit.Framework;
using UnityEngine.UIElements;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.HTML;
using WebUIBridge.Runtime.Rendering;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class RendererTests
    {
        [Test]
        public void WebUIRenderer_ConvertsDOMTree_ToVisualElements()
        {
            string html = @"
                <div id='formContainer'>
                    <h1 id='title'>Settings</h1>
                    <input type='text' id='username' value='Sawan' />
                    <input type='checkbox' id='sound' checked='true' />
                    <button id='submitBtn'>Save Settings</button>
                    <hr />
                </div>";

            Document doc = HTMLParser.ParseDocument(html);
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc);

            Assert.That(rootVe, Is.Not.Null);

            Element titleElem = doc.GetElementById("title");
            Assert.That(titleElem, Is.Not.Null);
            Assert.That(renderer.NodeToVeMap.ContainsKey(titleElem), Is.True);

            VisualElement titleVe = renderer.NodeToVeMap[titleElem];
            Assert.That(titleVe, Is.InstanceOf<Label>());
            Assert.That(((Label)titleVe).text, Is.EqualTo("Settings"));

            Element btnElem = doc.GetElementById("submitBtn");
            Assert.That(btnElem, Is.Not.Null);
            VisualElement btnVe = renderer.NodeToVeMap[btnElem];
            Assert.That(btnVe, Is.InstanceOf<Button>());
            Assert.That(((Button)btnVe).text, Is.EqualTo("Save Settings"));
        }

        [Test]
        public void WebUIRenderer_ParsesHeadStyles_AndAppliesBodyBackgroundColor()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <head>
                    <style>
                        body { background-color: rgb(42, 116, 126); }
                    </style>
                </head>
                <body>
                    <h1>Title</h1>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            Assert.That(rootVe, Is.Not.Null);
            VisualElement bodyVe = renderer.NodeToVeMap[doc.Body];
            Assert.That(bodyVe, Is.Not.Null);

            UnityEngine.Color expectedColor = new UnityEngine.Color(42f / 255f, 116f / 255f, 126f / 255f, 1f);
            Assert.That(bodyVe.style.backgroundColor.value.r, Is.EqualTo(expectedColor.r).Within(0.01f));
            Assert.That(bodyVe.style.backgroundColor.value.g, Is.EqualTo(expectedColor.g).Within(0.01f));
            Assert.That(bodyVe.style.backgroundColor.value.b, Is.EqualTo(expectedColor.b).Within(0.01f));
        }
    }
}
