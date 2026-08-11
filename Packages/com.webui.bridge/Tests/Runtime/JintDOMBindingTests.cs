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

        [Test]
        public void JintDOMBridge_ExecutesExternalScript_FromScriptSrc()
        {
            string tempJsPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "test_cdn_script.js");
            System.IO.File.WriteAllText(tempJsPath, "var externalScriptLoaded = true;");

            try
            {
                var engine = new Engine();
                var doc = new Document();
                var evtSys = new WebUIEventSystem();

                Element scriptElem = doc.CreateElement("script");
                scriptElem.SetAttribute("src", tempJsPath.Replace("\\", "/"));
                doc.Body.AppendChild(scriptElem);

                var bridge = new JintDOMBridge(engine, doc, evtSys);
                bridge.BindGlobals();

                var val = engine.Evaluate("externalScriptLoaded");
                Assert.That(val.AsBoolean(), Is.True);
            }
            finally
            {
                if (System.IO.File.Exists(tempJsPath))
                {
                    System.IO.File.Delete(tempJsPath);
                }
            }
        }
    }
}
