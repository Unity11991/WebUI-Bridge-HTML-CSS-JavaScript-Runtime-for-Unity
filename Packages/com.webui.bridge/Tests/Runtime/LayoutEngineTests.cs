using NUnit.Framework;
using UnityEngine.UIElements;
using WebUIBridge.Runtime.Events;
using WebUIBridge.Runtime.Layout;
using WebUIBridge.Runtime.Style;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class LayoutEngineTests
    {
        [Test]
        public void LayoutEngine_TranslatesFlexboxProperties_ToUIStyle()
        {
            var styleDecl = new CSSStyleDeclaration();
            styleDecl.SetProperty("display", "flex");
            styleDecl.SetProperty("flex-direction", "row");
            styleDecl.SetProperty("justify-content", "center");
            styleDecl.SetProperty("align-items", "center");
            styleDecl.SetProperty("width", "250px");
            styleDecl.SetProperty("height", "100%");
            styleDecl.SetProperty("position", "absolute");

            var ve = new VisualElement();
            WebUILayoutEngine.ApplyStyleToVisualElement(styleDecl, ve);

            Assert.That(ve.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(ve.style.flexDirection.value, Is.EqualTo(FlexDirection.Row));
            Assert.That(ve.style.justifyContent.value, Is.EqualTo(Justify.Center));
            Assert.That(ve.style.alignItems.value, Is.EqualTo(Align.Center));
            Assert.That(ve.style.width.value.value, Is.EqualTo(250f));
            Assert.That(ve.style.height.value.unit, Is.EqualTo(LengthUnit.Percent));
            Assert.That(ve.style.position.value, Is.EqualTo(Position.Absolute));
        }

        [Test]
        public void LayoutEngine_InheritsCssProperties_FromParentElement()
        {
            var styleEngine = new WebUIStyleEngine();
            styleEngine.ParseStyleSheet("header { color: white; text-align: center; }");

            var doc = new WebUIBridge.Runtime.DOM.Document();
            var header = doc.CreateElement("header");
            doc.Body.AppendChild(header);

            var h2 = doc.CreateElement("h2");
            header.AppendChild(h2);

            var computed = styleEngine.ResolveComputedStyle(h2) as CSSStyleDeclaration;
            Assert.That(computed, Is.Not.Null);
            Assert.That(computed.GetPropertyValue("color"), Is.EqualTo("white"));
            Assert.That(computed.GetPropertyValue("text-align"), Is.EqualTo("center"));
        }

        [Test]
        public void LayoutEngine_ConfiguresRowLayout_ForFloatedChildren()
        {
            string html = @"
                <section>
                    <nav style='float: left; width: 30%;'></nav>
                    <article style='float: left; width: 70%;'></article>
                </section>";

            var doc = WebUIBridge.Runtime.HTML.HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIStyleEngine();
            var renderer = new WebUIBridge.Runtime.Rendering.WebUIRenderer();
            var rootVe = renderer.Render(doc, styleEngine);

            var sectionElem = doc.QuerySelector("section");
            Assert.That(sectionElem, Is.Not.Null);

            VisualElement sectionVe = renderer.NodeToVeMap[sectionElem];
            Assert.That(sectionVe.style.flexDirection.value, Is.EqualTo(FlexDirection.Row));
            Assert.That(sectionVe.style.flexWrap.value, Is.EqualTo(Wrap.Wrap));
        }

        [Test]
        public void LayoutEngine_ParsesFlexboxShorthand_AndVendorPrefixes()
        {
            string html = @"
                <section style='display: -webkit-flex;'>
                    <nav style='-webkit-flex: 1;'></nav>
                    <article style='-webkit-flex: 3;'></article>
                </section>";

            var doc = WebUIBridge.Runtime.HTML.HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIStyleEngine();
            var renderer = new WebUIBridge.Runtime.Rendering.WebUIRenderer();
            var rootVe = renderer.Render(doc, styleEngine);

            var sectionElem = doc.QuerySelector("section");
            var navElem = doc.QuerySelector("nav");
            var articleElem = doc.QuerySelector("article");

            Assert.That(sectionElem, Is.Not.Null);
            Assert.That(navElem, Is.Not.Null);
            Assert.That(articleElem, Is.Not.Null);

            VisualElement sectionVe = renderer.NodeToVeMap[sectionElem];
            VisualElement navVe = renderer.NodeToVeMap[navElem];
            VisualElement articleVe = renderer.NodeToVeMap[articleElem];

            Assert.That(sectionVe.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(sectionVe.style.flexDirection.value, Is.EqualTo(FlexDirection.Row));
            Assert.That(navVe.style.flexGrow.value, Is.EqualTo(1f));
            Assert.That(articleVe.style.flexGrow.value, Is.EqualTo(3f));
        }

        [Test]
        public void LayoutEngine_EvaluatesMediaQueries_AndMatchesDescendantSelectors()
        {
            string css = @"
                section { display: flex; }
                nav ul { list-style-type: none; }
                @media (max-width: 600px) {
                    section { flex-direction: column; }
                }";

            string html = @"
                <section>
                    <nav><ul><li>Link</li></ul></nav>
                    <article>Content</article>
                </section>";

            var doc = WebUIBridge.Runtime.HTML.HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIStyleEngine();
            styleEngine.ParseStyleSheet(css);
            var renderer = new WebUIBridge.Runtime.Rendering.WebUIRenderer();
            var rootVe = renderer.Render(doc, styleEngine);

            var sectionElem = doc.QuerySelector("section");
            var ulElem = doc.QuerySelector("ul");

            Assert.That(sectionElem, Is.Not.Null);
            Assert.That(ulElem, Is.Not.Null);

            VisualElement sectionVe = renderer.NodeToVeMap[sectionElem];
            Assert.That(sectionVe.style.flexDirection.value, Is.EqualTo(FlexDirection.Row));

            var ulComputed = styleEngine.ResolveComputedStyle(ulElem) as CSSStyleDeclaration;
            Assert.That(ulComputed, Is.Not.Null);
            Assert.That(ulComputed.GetPropertyValue("list-style-type"), Is.EqualTo("none"));
        }

        [Test]
        public void LayoutEngine_EvaluatesMultiBreakpointResponsiveMediaQueries()
        {
            string css = @"
                .menu { width: 20%; }
                .main { width: 60%; }
                .right { width: 20%; }

                @media screen and (max-width: 800px) {
                    .left, .main, .right { width: 100%; }
                }";

            var parsed = WebUIBridge.Runtime.Style.CSSParser.ParseFullStylesheet(css);
            var mainElem = new WebUIBridge.Runtime.DOM.Element("div");
            mainElem.SetAttribute("class", "main");

            // Desktop width (1024px > 800px): @media rule does NOT match
            WebUIBridge.Runtime.Style.CSSParser.TargetViewportWidth = 1024f;
            var matchingDesktop = parsed.Rules.FindAll(r => r.Matches(mainElem));
            Assert.That(matchingDesktop.Exists(r => r.Style.GetPropertyValue("width") == "100%"), Is.False);

            // Mobile/Tablet width (700px <= 800px): @media rule DOES match
            WebUIBridge.Runtime.Style.CSSParser.TargetViewportWidth = 700f;
            var matchingMobile = parsed.Rules.FindAll(r => r.Matches(mainElem));
            Assert.That(matchingMobile.Exists(r => r.Style.GetPropertyValue("width") == "100%"), Is.True);

            WebUIBridge.Runtime.Style.CSSParser.TargetViewportWidth = 0f;
        }

        [Test]
        public void LayoutEngine_ParsesViewportUnits_AndUpdatesTextSizeOnResize()
        {
            WebUIBridge.Runtime.Style.CSSParser.TargetViewportWidth = 1000f;
            WebUIBridge.Runtime.Style.CSSParser.TargetViewportHeight = 600f;

            bool success = WebUILayoutEngine.TryParseLength("10vw", out Length lenVw);
            Assert.That(success, Is.True);
            Assert.That(lenVw.value, Is.EqualTo(100f)); // 10% of 1000px = 100px

            bool successVh = WebUILayoutEngine.TryParseLength("5vh", out Length lenVh);
            Assert.That(successVh, Is.True);
            Assert.That(lenVh.value, Is.EqualTo(30f)); // 5% of 600px = 30px

            WebUIBridge.Runtime.Style.CSSParser.TargetViewportWidth = 0f;
            WebUIBridge.Runtime.Style.CSSParser.TargetViewportHeight = 0f;
        }

        [Test]
        public void Renderer_LoadsExternalStyleSheetsFromLinkTags()
        {
            string tempCssPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "test_style.css");
            System.IO.File.WriteAllText(tempCssPath, ".test-box { background-color: rgb(255, 0, 0); }");

            try
            {
                string html = $"<html><head><link rel=\"stylesheet\" href=\"{tempCssPath.Replace("\\", "/")}\"></head><body><div class=\"test-box\">Content</div></body></html>";
                var doc = WebUIBridge.Runtime.HTML.HTMLParser.ParseDocument(html);
                var styleEngine = new WebUIStyleEngine();
                var renderer = new WebUIBridge.Runtime.Rendering.WebUIRenderer();
                var rootVe = renderer.Render(doc, styleEngine);

                var boxElem = doc.QuerySelector(".test-box");
                Assert.That(boxElem, Is.Not.Null);
                var computed = styleEngine.ResolveComputedStyle(boxElem) as CSSStyleDeclaration;
                Assert.That(computed, Is.Not.Null);
                Assert.That(computed.GetPropertyValue("background-color"), Is.EqualTo("rgb(255, 0, 0)"));
            }
            finally
            {
                if (System.IO.File.Exists(tempCssPath))
                {
                    System.IO.File.Delete(tempCssPath);
                }
            }
        }

        [Test]
        public void Renderer_RendersHTMLComputerCodeElements_Cleanly()
        {
            string html = @"
                <html>
                <body>
                    <code>x = 10;</code>
                    <kbd>Ctrl + S</kbd>
                    <samp>Success</samp>
                    <pre>var a = 1;</pre>
                    <var>radius</var>
                </body>
                </html>";

            var doc = WebUIBridge.Runtime.HTML.HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIStyleEngine();
            var renderer = new WebUIBridge.Runtime.Rendering.WebUIRenderer();
            var rootVe = renderer.Render(doc, styleEngine);

            Assert.That(rootVe, Is.Not.Null);
            Assert.That(doc.QuerySelector("code"), Is.Not.Null);
            Assert.That(doc.QuerySelector("kbd"), Is.Not.Null);
            Assert.That(doc.QuerySelector("samp"), Is.Not.Null);
            Assert.That(doc.QuerySelector("pre"), Is.Not.Null);
            Assert.That(doc.QuerySelector("var"), Is.Not.Null);
        }

        [Test]
        public void HTMLTokenizer_DecodesHTMLEntities_NamedAndNumeric()
        {
            string html = "<p>Copyright &copy; 2026 &bull; 5 &lt; 10 &amp; 10 &gt; 5 &euro;100 &#169; &#x2660;</p>";
            var doc = WebUIBridge.Runtime.HTML.HTMLParser.ParseDocument(html);
            var pElem = doc.QuerySelector("p");
            Assert.That(pElem, Is.Not.Null);

            string text = pElem.TextContent;
            Assert.That(text, Does.Contain("©"));
            Assert.That(text, Does.Contain("•"));
            Assert.That(text, Does.Contain("<"));
            Assert.That(text, Does.Contain(">"));
            Assert.That(text, Does.Contain("&"));
            Assert.That(text, Does.Contain("€"));
            Assert.That(text, Does.Contain("♠"));
        }

        [Test]
        public void Renderer_RendersHTMLFormsAndControls_Cleanly()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <body>
                    <form id='testForm'>
                        <fieldset>
                            <legend>User Details</legend>
                            <label for='passInput'>Password</label>
                            <input type='password' id='passInput' value='SecretPass'>
                            <input type='radio' name='role' id='roleA' checked>
                            <input type='radio' name='role' id='roleB'>
                            <select id='countrySelect'>
                                <option value='us'>USA</option>
                                <option value='uk' selected>UK</option>
                            </select>
                        </fieldset>
                    </form>
                </body>
                </html>";

            var doc = WebUIBridge.Runtime.HTML.HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIStyleEngine();
            var renderer = new WebUIBridge.Runtime.Rendering.WebUIRenderer();
            var rootVe = renderer.Render(doc, styleEngine);

            Assert.That(rootVe, Is.Not.Null);
            Assert.That(doc.QuerySelector("form"), Is.Not.Null);
            Assert.That(doc.QuerySelector("fieldset"), Is.Not.Null);
            Assert.That(doc.QuerySelector("legend"), Is.Not.Null);
            Assert.That(doc.QuerySelector("input[type='password']"), Is.Not.Null);
            Assert.That(doc.QuerySelector("input[type='radio']"), Is.Not.Null);
            Assert.That(doc.QuerySelector("select"), Is.Not.Null);
        }

        [Test]
        public void Form_ExecutesFormAction_WithQueryStringAndTarget()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <body>
                    <form id='targetForm' action='/action_page' target='_blank'>
                        <input type='text' name='fname' value='John'>
                        <input type='text' name='lname' value='Doe'>
                        <input type='submit' id='subBtn' value='Submit'>
                    </form>
                </body>
                </html>";

            var doc = WebUIBridge.Runtime.HTML.HTMLParser.ParseDocument(html);
            var eventSystem = new WebUIEventSystem();
            var form = doc.GetElementById("targetForm");
            var subBtn = doc.GetElementById("subBtn");

            Assert.That(form, Is.Not.Null);
            Assert.That(subBtn, Is.Not.Null);

            eventSystem.HandleButtonClick(subBtn);

            string lastSubmittedUrl = form.GetAttribute("data-last-submitted-url");
            Assert.That(lastSubmittedUrl, Is.EqualTo("/action_page?fname=John&lname=Doe"));
        }

        [Test]
        public void Form_ValidatesRequiredFields_AndRendersAllInputTypesAndAttributes()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <body>
                    <form id='reqForm' action='/submit'>
                        <input type='text' id='reqInput' name='username' required>
                        <input type='color' id='colorInput' value='#38bdf8'>
                        <input type='file' id='fileInput'>
                        <input type='hidden' id='hiddenInput' value='SecretVal'>
                        <output id='outElem'>Result</output>
                        <select id='grpSelect' name='selectVal'>
                            <optgroup label='Group1'>
                                <option value='v1' selected>Val 1</option>
                            </optgroup>
                        </select>
                        <input type='submit' id='subBtn' value='Submit'>
                    </form>
                </body>
                </html>";

            var doc = WebUIBridge.Runtime.HTML.HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIStyleEngine();
            var renderer = new WebUIBridge.Runtime.Rendering.WebUIRenderer();
            var rootVe = renderer.Render(doc, styleEngine);
            var eventSystem = new WebUIEventSystem();
            var form = doc.GetElementById("reqForm");
            var reqInput = doc.GetElementById("reqInput");
            var subBtn = doc.GetElementById("subBtn");

            Assert.That(rootVe, Is.Not.Null);
            Assert.That(doc.QuerySelector("output"), Is.Not.Null);
            Assert.That(doc.QuerySelector("input[type='color']"), Is.Not.Null);
            Assert.That(doc.QuerySelector("input[type='file']"), Is.Not.Null);

            // Required field empty -> form submit blocked
            eventSystem.HandleButtonClick(subBtn);
            Assert.That(form.HasAttribute("data-last-submitted-url"), Is.False);

            // Fill required field -> form submit proceeds
            reqInput.SetAttribute("value", "Alice");
            eventSystem.HandleButtonClick(subBtn);
            Assert.That(form.GetAttribute("data-last-submitted-url"), Is.EqualTo("/submit?username=Alice&selectVal=Group1%3A%20Val%201"));
        }
    }
}
