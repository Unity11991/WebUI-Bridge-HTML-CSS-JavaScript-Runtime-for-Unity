using System;
using System.Collections.Generic;
using NUnit.Framework;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.Events;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class DOMEventTests
    {
        [Test]
        public void DOMEventSystem_FiresCapture_Target_And_BubblingPhases()
        {
            var eventSystem = new WebUIEventSystem();
            var doc = new Document();

            Element parent = doc.CreateElement("div");
            parent.Id = "parent";
            doc.Body.AppendChild(parent);

            Element child = doc.CreateElement("button");
            child.Id = "child";
            parent.AppendChild(child);

            var firedPhases = new List<string>();

            // Capture listener on parent
            eventSystem.AddEventListener(parent, "click", new Action<DOMEvent>(e =>
            {
                firedPhases.Add($"Parent-Capture:{e.EventPhase}");
            }), useCapture: true);

            // Target listener on child
            eventSystem.AddEventListener(child, "click", new Action<DOMEvent>(e =>
            {
                firedPhases.Add($"Child-Target:{e.EventPhase}");
            }));

            // Bubble listener on parent
            eventSystem.AddEventListener(parent, "click", new Action<DOMEvent>(e =>
            {
                firedPhases.Add($"Parent-Bubble:{e.EventPhase}");
            }), useCapture: false);

            var clickEvent = new DOMEvent("click", bubbles: true) { Target = child };
            eventSystem.DispatchEvent(clickEvent);

            Assert.That(firedPhases.Count, Is.EqualTo(3));
            Assert.That(firedPhases[0], Is.EqualTo("Parent-Capture:CapturingPhase"));
            Assert.That(firedPhases[1], Is.EqualTo("Child-Target:AtTarget"));
            Assert.That(firedPhases[2], Is.EqualTo("Parent-Bubble:BubblingPhase"));
        }

        [Test]
        public void DOMEventSystem_StopPropagation_HaltsEventBubble()
        {
            var eventSystem = new WebUIEventSystem();
            var doc = new Document();

            Element parent = doc.CreateElement("div");
            doc.Body.AppendChild(parent);

            Element child = doc.CreateElement("button");
            parent.AppendChild(child);

            bool parentFired = false;
            eventSystem.AddEventListener(child, "click", new Action<DOMEvent>(e =>
            {
                e.StopPropagation();
            }));

            eventSystem.AddEventListener(parent, "click", new Action<DOMEvent>(e =>
            {
                parentFired = true;
            }));

            var clickEvent = new DOMEvent("click", bubbles: true) { Target = child };
            eventSystem.DispatchEvent(clickEvent);

            Assert.That(parentFired, Is.False);
            Assert.That(clickEvent.PropagationStopped, Is.True);
        }
    }
}
