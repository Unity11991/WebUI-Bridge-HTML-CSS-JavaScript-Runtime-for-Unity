using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using WebUIBridge.Runtime.Bridge;
using WebUIBridge.Runtime.Core;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.Events;
using WebUIBridge.Runtime.Security;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class FullRoadmapTests
    {
        [Test]
        public void UnityBridge_RegistersAndInvokesHandler_Securely()
        {
            var bridge = new Runtime.Bridge.WebUIBridge();
            bridge.Register("Game.start", new System.Action(() => { }));

            Assert.DoesNotThrow(() => bridge.Invoke("Game.start"));
            Assert.Throws<System.UnauthorizedAccessException>(() => bridge.Invoke("Unregistered.api"));
        }

        [Test]
        public async Task UnityBridge_SupportsAsyncPromises()
        {
            var bridge = new Runtime.Bridge.WebUIBridge();
            bridge.Register("Player.getProfile", new System.Func<Task<string>>(async () =>
            {
                await Task.Yield();
                return "Player123";
            }));

            var result = await bridge.InvokeAsync("Player.getProfile");
            Assert.That(result, Is.EqualTo("Player123"));
        }
    }
}
