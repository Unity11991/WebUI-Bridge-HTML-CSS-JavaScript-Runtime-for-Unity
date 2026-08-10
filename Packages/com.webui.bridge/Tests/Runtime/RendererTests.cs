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
    }
}
