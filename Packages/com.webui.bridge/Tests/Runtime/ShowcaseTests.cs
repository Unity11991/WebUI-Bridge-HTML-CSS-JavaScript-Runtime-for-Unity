using System.IO;
using NUnit.Framework;
using UnityEngine;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.HTML;
using WebUIBridge.Runtime.JavaScript;
using WebUIBridge.Runtime.Style;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class ShowcaseTests
    {
        [Test]
        public void ShowcaseFiles_ParseHTMLCSSAndExecuteJS_Cleanly()
        {
            string sampleDir = Path.Combine(Application.dataPath, "WebUIBridge", "Samples", "Showcase");
            string htmlPath = Path.Combine(sampleDir, "index.html");
            string cssPath = Path.Combine(sampleDir, "style.css");
            string jsPath = Path.Combine(sampleDir, "app.js");

            Assert.That(File.Exists(htmlPath), Is.True, "index.html must exist.");
            Assert.That(File.Exists(cssPath), Is.True, "style.css must exist.");
            Assert.That(File.Exists(jsPath), Is.True, "app.js must exist.");

            string html = File.ReadAllText(htmlPath);
            string css = File.ReadAllText(cssPath);
            string js = File.ReadAllText(jsPath);

            Document doc = HTMLParser.ParseDocument(html);
            Assert.That(doc, Is.Not.Null);

            var stylesheet = CSSParser.ParseStylesheet(css);
            Assert.That(stylesheet.Count, Is.GreaterThan(0));

            using (var jsRuntime = new JintJavaScriptRuntime())
            {
                jsRuntime.Initialize(doc);
                Assert.DoesNotThrow(() => jsRuntime.Evaluate(js));
            }
        }
    }
}
