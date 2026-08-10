using System;
using System.Collections.Generic;
using Jint;
using Jint.Native;
using UnityEngine;

namespace WebUIBridge.POC
{
    /// <summary>
    /// Technical Validation POC 0.5: Bidirectional JS ↔ C# Unity Bridge Verification.
    /// Demonstrates JS calling C# methods (Unity.Game.start()) and C# executing JS functions (setPlayerName).
    /// </summary>
    public class UnityBridgePOC
    {
        private Engine _jsEngine;
        private Dictionary<string, string> _mockDOM = new Dictionary<string, string>();
        public bool GameStarted { get; private set; }

        public void Initialize()
        {
            _jsEngine = new Engine();
            _mockDOM.Clear();
            _mockDOM["playerName"] = "Loading...";
            GameStarted = false;

            // 1. Expose Unity global API namespace to JavaScript
            var unityObj = new Dictionary<string, object>();
            
            var gameObj = new Dictionary<string, object>();
            gameObj["start"] = new Action(OnUnityGameStart);
            unityObj["Game"] = gameObj;

            _jsEngine.SetValue("Unity", unityObj);

            // 2. Expose basic mock DOM document APIs to JavaScript
            var documentObj = new Dictionary<string, object>();
            documentObj["getElementById"] = new Func<string, object>(GetMockElement);
            _jsEngine.SetValue("document", documentObj);

            // 3. Expose console log
            _jsEngine.SetValue("console", new
            {
                log = new Action<object>(msg => Debug.Log($"[JS] {msg}"))
            });
        }

        private void OnUnityGameStart()
        {
            GameStarted = true;
            Debug.Log("[UnityBridgePOC] C# Received JS Call: Unity.Game.start()");
        }

        private object GetMockElement(string id)
        {
            var elementObj = new Dictionary<string, object>();
            elementObj["id"] = id;

            // element.textContent getter/setter mapping
            elementObj["textContent"] = _mockDOM.ContainsKey(id) ? _mockDOM[id] : string.Empty;

            elementObj["addEventListener"] = new Action<string, JsValue>((evt, callback) =>
            {
                if (evt == "click" && callback != null)
                {
                    // Store click listener
                    _jsEngine.SetValue($"__onClick_{id}", callback);
                }
            });

            return elementObj;
        }

        public bool TestJSCallsCSharp()
        {
            Initialize();

            // Execute JavaScript code binding play button click to Unity.Game.start()
            string script = @"
                const playBtn = document.getElementById('playButton');
                playBtn.addEventListener('click', () => {
                    Unity.Game.start();
                });
            ";

            _jsEngine.Execute(script);

            // Trigger the click handler stored in JavaScript engine
            _jsEngine.Execute("__onClick_playButton();");

            return GameStarted;
        }

        public bool TestCSharpCallsJS()
        {
            Initialize();

            // Register JS handler function setPlayerName
            string script = @"
                function setPlayerName(name) {
                    // Update mock DOM state
                    const nameElem = document.getElementById('playerName');
                    nameElem.textContent = name;
                    return nameElem.textContent;
                }
            ";

            _jsEngine.Execute(script);

            // C# calls JS function: page.CallJavaScript("setPlayerName", "Player")
            JsValue result = _jsEngine.Invoke("setPlayerName", "Player");

            string updatedText = result.AsString();
            return updatedText == "Player";
        }

        public bool RunBridgeValidation()
        {
            bool pass1 = TestJSCallsCSharp();
            bool pass2 = TestCSharpCallsJS();

            Debug.Log($"[UnityBridgePOC] JS -> C# Bridge (Unity.Game.start): {(pass1 ? "PASS" : "FAIL")}");
            Debug.Log($"[UnityBridgePOC] C# -> JS Bridge (CallJavaScript): {(pass2 ? "PASS" : "FAIL")}");

            return pass1 && pass2;
        }
    }
}
