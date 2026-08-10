using NUnit.Framework;
using UnityEngine.UIElements;
using WebUIBridge.Runtime.Core;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.Layout;
using WebUIBridge.Runtime.Rendering;
using WebUIBridge.Runtime.Style;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class SampleProjectTests
    {
        [Test]
        public void CSSAnimations_AppliesTransitionDurationAndOpacity_ToUIStyle()
        {
            var styleDecl = new CSSStyleDeclaration();
            styleDecl.SetProperty("opacity", "0.8");
            styleDecl.SetProperty("border-radius", "12px");
            styleDecl.SetProperty("transition-duration", "0.5s");

            var ve = new VisualElement();
            WebUILayoutEngine.ApplyStyleToVisualElement(styleDecl, ve);

            Assert.That(ve.style.opacity.value, Is.EqualTo(0.8f));
            Assert.That(ve.style.borderTopLeftRadius.value.value, Is.EqualTo(12f));
            Assert.That(ve.style.transitionDuration.value[0].value, Is.EqualTo(0.5f));
        }
    }
}
