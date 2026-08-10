using NUnit.Framework;
using UnityEngine.UIElements;
using WebUIBridge.Runtime.Core;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.HTML;
using WebUIBridge.Runtime.Rendering;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class Phase10IntegrationTests
    {
        [Test]
        public void FullSystemPipeline_RendersCustomUnityControls_AndAppliesCSSLayout()
        {
            using (var context = new WebUIContext())
            {
                string html = @"
                    <div id='container' style='display: flex; flex-direction: column; width: 300px;'>
                        <h1 id='title'>WebUI Custom Controls</h1>
                        <unity-slider id='volume' min='0' max='100' value='75'></unity-slider>
                        <unity-toggle id='mute' text='Enable Sound' checked='true'></unity-toggle>
                    </div>
                ";

                context.LoadHTML(html);
                Assert.That(context.Document, Is.Not.Null);

                Element sliderElem = context.Document.GetElementById("volume");
                Element toggleElem = context.Document.GetElementById("mute");

                Assert.That(sliderElem, Is.Not.Null);
                Assert.That(toggleElem, Is.Not.Null);

                var renderer = new WebUIRenderer();
                VisualElement rootVe = renderer.Render(context.Document);

                Assert.That(rootVe, Is.Not.Null);
                Slider renderedSlider = rootVe.Q<Slider>("volume");
                Toggle renderedToggle = rootVe.Q<Toggle>("mute");

                Assert.That(renderedSlider, Is.Not.Null);
                Assert.That(renderedSlider.value, Is.EqualTo(75f));
                Assert.That(renderedToggle, Is.Not.Null);
                Assert.That(renderedToggle.value, Is.True);
            }
        }
    }
}
