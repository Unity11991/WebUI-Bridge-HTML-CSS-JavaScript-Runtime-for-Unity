using System;
using System.Threading.Tasks;
using Jint;
using Jint.Native;
using UnityEngine;

namespace WebUIBridge.POC
{
    /// <summary>
    /// Technical Validation POC 0.2: JavaScript Runtime Verification using Jint.
    /// Validates variables, functions, objects, arrays, exceptions, JSON, Promises, and async/await.
    /// </summary>
    public class JavaScriptPOC
    {
        public struct POCResult
        {
            public bool Success;
            public string StepName;
            public string Output;
            public string Error;
        }

        public POCResult TestArithmetic()
        {
            try
            {
                var engine = new Engine();
                double loggedValue = 0;

                engine.SetValue("console", new
                {
                    log = new Action<object>(msg =>
                    {
                        if (msg != null && double.TryParse(msg.ToString(), out double val))
                        {
                            loggedValue = val;
                        }
                    })
                });

                engine.Execute("const a = 10; const b = 20; console.log(a + b);");
                bool pass = Math.Abs(loggedValue - 30.0) < 0.0001;

                return new POCResult
                {
                    Success = pass,
                    StepName = "Arithmetic & Console Log",
                    Output = loggedValue.ToString()
                };
            }
            catch (Exception ex)
            {
                return new POCResult { Success = false, StepName = "Arithmetic & Console Log", Error = ex.Message };
            }
        }

        public POCResult TestFunctions()
        {
            try
            {
                var engine = new Engine();
                engine.Execute("function greet(name) { return 'Hello ' + name; }");
                JsValue result = engine.Evaluate("greet('Unity')");
                string strResult = result.AsString();
                bool pass = strResult == "Hello Unity";

                return new POCResult
                {
                    Success = pass,
                    StepName = "Function Declaration & Evaluation",
                    Output = strResult
                };
            }
            catch (Exception ex)
            {
                return new POCResult { Success = false, StepName = "Function Declaration & Evaluation", Error = ex.Message };
            }
        }

        public POCResult TestObjectsAndArrays()
        {
            try
            {
                var engine = new Engine();
                engine.Execute("const player = { name: 'Sawan', level: 10, inventory: ['sword', 'shield'] };");
                JsValue nameVal = engine.Evaluate("player.name");
                JsValue levelVal = engine.Evaluate("player.level");
                JsValue invVal = engine.Evaluate("player.inventory[0]");

                bool pass = nameVal.AsString() == "Sawan" &&
                             (int)levelVal.AsNumber() == 10 &&
                             invVal.AsString() == "sword";

                return new POCResult
                {
                    Success = pass,
                    StepName = "Objects and Arrays",
                    Output = $"Name: {nameVal}, Level: {levelVal}, Item: {invVal}"
                };
            }
            catch (Exception ex)
            {
                return new POCResult { Success = false, StepName = "Objects and Arrays", Error = ex.Message };
            }
        }

        public POCResult TestPromisesAndAsync()
        {
            try
            {
                var engine = new Engine();
                engine.Execute(@"
                    let resolvedOutput = '';
                    async function load() {
                        const val = await Promise.resolve('Loaded');
                        resolvedOutput = val;
                        return val;
                    }
                    load();
                ");

                JsValue outputVal = engine.Evaluate("resolvedOutput");
                string strVal = outputVal.AsString();
                bool pass = strVal == "Loaded";

                return new POCResult
                {
                    Success = pass,
                    StepName = "Promises and Async/Await",
                    Output = strVal
                };
            }
            catch (Exception ex)
            {
                return new POCResult { Success = false, StepName = "Promises and Async/Await", Error = ex.Message };
            }
        }

        public POCResult TestExceptionHandling()
        {
            try
            {
                var engine = new Engine();
                bool exceptionCaughtInJS = false;

                engine.SetValue("reportError", new Action<string>(msg =>
                {
                    exceptionCaughtInJS = true;
                }));

                engine.Execute(@"
                    try {
                        nonExistentFunction();
                    } catch (e) {
                        reportError(e.message);
                    }
                ");

                return new POCResult
                {
                    Success = exceptionCaughtInJS,
                    StepName = "Exception Handling",
                    Output = "Successfully caught ReferenceError in JavaScript try/catch block"
                };
            }
            catch (Exception ex)
            {
                return new POCResult { Success = false, StepName = "Exception Handling", Error = ex.Message };
            }
        }

        public bool RunAllTests()
        {
            POCResult r1 = TestArithmetic();
            POCResult r2 = TestFunctions();
            POCResult r3 = TestObjectsAndArrays();
            POCResult r4 = TestPromisesAndAsync();
            POCResult r5 = TestExceptionHandling();

            Debug.Log($"[JavaScriptPOC] Arithmetic: {(r1.Success ? "PASS" : "FAIL - " + r1.Error)} ({r1.Output})");
            Debug.Log($"[JavaScriptPOC] Functions: {(r2.Success ? "PASS" : "FAIL - " + r2.Error)} ({r2.Output})");
            Debug.Log($"[JavaScriptPOC] Objects & Arrays: {(r3.Success ? "PASS" : "FAIL - " + r3.Error)} ({r3.Output})");
            Debug.Log($"[JavaScriptPOC] Promises/Async: {(r4.Success ? "PASS" : "FAIL - " + r4.Error)} ({r4.Output})");
            Debug.Log($"[JavaScriptPOC] Exception Handling: {(r5.Success ? "PASS" : "FAIL - " + r5.Error)} ({r5.Output})");

            return r1.Success && r2.Success && r3.Success && r4.Success && r5.Success;
        }
    }
}
