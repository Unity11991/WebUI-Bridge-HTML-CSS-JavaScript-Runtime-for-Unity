using NUnit.Framework;
using UnityEngine.UIElements;
using WebUIBridge.Runtime.Layout;
using WebUIBridge.Runtime.Style;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class LayoutEngineTests
    {
        [Test]
        public void LayoutEngine_TranslatesFlexboxProperties_ToUIStyle()
        {
            var styleDecl = new CSSStyleDeclaration();
            styleDecl.SetProperty("display", "flex");
            styleDecl.SetProperty("flex-direction", "row");
            styleDecl.SetProperty("justify-content", "center");
            styleDecl.SetProperty("align-items", "center");
            styleDecl.SetProperty("width", "250px");
            styleDecl.SetProperty("height", "100%");
            styleDecl.SetProperty("position", "absolute");

            var ve = new VisualElement();
            WebUILayoutEngine.ApplyStyleToVisualElement(styleDecl, ve);

            Assert.That(ve.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(ve.style.flexDirection.value, Is.EqualTo(FlexDirection.Row));
            Assert.That(ve.style.justifyContent.value, Is.EqualTo(Justify.Center));
            Assert.That(ve.style.alignItems.value, Is.EqualTo(Align.Center));
            Assert.That(ve.style.width.value.value, Is.EqualTo(250f));
            Assert.That(ve.style.height.value.unit, Is.EqualTo(LengthUnit.Percent));
            Assert.That(ve.style.position.value, Is.EqualTo(Position.Absolute));
        }
    }
}
