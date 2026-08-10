using NUnit.Framework;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.JavaScript;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class JintRuntimeTests
    {
        [Test]
        public void JintJavaScriptRuntime_ExecutesScript_AndEvaluatesExpression()
        {
            using (var js = new JintJavaScriptRuntime())
            {
                js.ExecuteScript("var x = 15; var y = 25; function add() { return x + y; }");
                object result = js.Evaluate("add()");
                Assert.That(result, Is.EqualTo(40));

                object invokeResult = js.Invoke("add");
                Assert.That(invokeResult, Is.EqualTo(40));
            }
        }

        [Test]
        public void JintJavaScriptRuntime_BindsDocument_AndExecutesTimers()
        {
            Document doc = new Document();
            using (var js = new JintJavaScriptRuntime(doc))
            {
                js.ExecuteScript("var timerFired = false; setTimeout(function() { timerFired = true; }, 100);");
                js.UpdateTimers(0.2f);

                object timerFired = js.Evaluate("timerFired");
                Assert.That(timerFired, Is.EqualTo(true));
            }
        }
    }
}
