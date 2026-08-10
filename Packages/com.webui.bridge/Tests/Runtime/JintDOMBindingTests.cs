using Jint;
using NUnit.Framework;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.Events;
using WebUIBridge.Runtime.JavaScript;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class JintDOMBindingTests
    {
        [Test]
        public void JintDOMBridge_ManipulatesDOM_FromJavaScript()
        {
            var engine = new Engine();
            var doc = new Document();
            var evtSys = new WebUIEventSystem();
            var bridge = new JintDOMBridge(engine, doc, evtSys);
            bridge.BindGlobals();

            Element btn = doc.CreateElement("button");
            btn.Id = "submitBtn";
            btn.TextContent = "Original Text";
            doc.Body.AppendChild(btn);

            string script = @"
                const btn = document.getElementById('submitBtn');
                btn.textContent = 'Updated via JS';
                btn.setAttribute('data-tested', 'true');
            ";

            engine.Execute(script);

            Assert.That(btn.TextContent, Is.EqualTo("Updated via JS"));
            Assert.That(btn.GetAttribute("data-tested"), Is.EqualTo("true"));
        }
    }
}
