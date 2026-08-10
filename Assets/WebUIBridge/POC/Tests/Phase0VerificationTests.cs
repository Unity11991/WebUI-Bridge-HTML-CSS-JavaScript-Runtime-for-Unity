using NUnit.Framework;

namespace WebUIBridge.POC.Tests
{
    [TestFixture]
    public class Phase0VerificationTests
    {
        [Test]
        public void POC02_JavaScript_Engine_Operations_Pass()
        {
            var jsPOC = new JavaScriptPOC();
            
            var r1 = jsPOC.TestArithmetic();
            Assert.That(r1.Success, Is.True, $"Arithmetic failed: {r1.Error}");

            var r2 = jsPOC.TestFunctions();
            Assert.That(r2.Success, Is.True, $"Functions failed: {r2.Error}");

            var r3 = jsPOC.TestObjectsAndArrays();
            Assert.That(r3.Success, Is.True, $"Objects/Arrays failed: {r3.Error}");

            var r4 = jsPOC.TestPromisesAndAsync();
            Assert.That(r4.Success, Is.True, $"Promises/Async failed: {r4.Error}");

            var r5 = jsPOC.TestExceptionHandling();
            Assert.That(r5.Success, Is.True, $"Exception handling failed: {r5.Error}");
        }

        [Test]
        public void POC04_UIToolkit_VisualTree_Adapter_Passes()
        {
            var uiPOC = new UIToolkitPOC();
            bool result = uiPOC.VerifyPOCTree();
            Assert.That(result, Is.True, "UI Toolkit POC VisualTree conversion or event binding failed");
        }

        [Test]
        public void POC05_Bidirectional_UnityBridge_Passes()
        {
            var bridgePOC = new UnityBridgePOC();

            bool jsToCSharpPass = bridgePOC.TestJSCallsCSharp();
            Assert.That(jsToCSharpPass, Is.True, "JS -> C# call (Unity.Game.start()) failed");

            bool csharpToJSPass = bridgePOC.TestCSharpCallsJS();
            Assert.That(csharpToJSPass, Is.True, "C# -> JS call (CallJavaScript/setPlayerName) failed");
        }
    }
}
