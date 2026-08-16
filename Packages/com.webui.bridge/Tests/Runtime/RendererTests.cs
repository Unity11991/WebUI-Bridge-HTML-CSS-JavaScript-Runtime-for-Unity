using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using WebUIBridge.Runtime.DOM;
using WebUIBridge.Runtime.HTML;
using WebUIBridge.Runtime.Rendering;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class RendererTests
    {
        [Test]
        public void WebUIRenderer_ConvertsDOMTree_ToVisualElements()
        {
            string html = @"
                <div id='formContainer'>
                    <h1 id='title'>Settings</h1>
                    <input type='text' id='username' value='Sawan' />
                    <input type='checkbox' id='sound' checked='true' />
                    <button id='submitBtn'>Save Settings</button>
                    <hr />
                </div>";

            Document doc = HTMLParser.ParseDocument(html);
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc);

            Assert.That(rootVe, Is.Not.Null);

            Element titleElem = doc.GetElementById("title");
            Assert.That(titleElem, Is.Not.Null);
            Assert.That(renderer.NodeToVeMap.ContainsKey(titleElem), Is.True);

            VisualElement titleVe = renderer.NodeToVeMap[titleElem];
            Assert.That(titleVe, Is.InstanceOf<Label>());
            Assert.That(((Label)titleVe).text, Is.EqualTo("Settings"));

            Element btnElem = doc.GetElementById("submitBtn");
            Assert.That(btnElem, Is.Not.Null);
            VisualElement btnVe = renderer.NodeToVeMap[btnElem];
            Assert.That(btnVe, Is.InstanceOf<Button>());
            Assert.That(((Button)btnVe).text, Is.EqualTo("Save Settings"));
        }

        [Test]
        public void WebUIRenderer_ParsesHeadStyles_AndAppliesBodyBackgroundColor()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <head>
                    <style>
                        body { background-color: rgb(42, 116, 126); }
                    </style>
                </head>
                <body>
                    <h1>Title</h1>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            Assert.That(rootVe, Is.Not.Null);
            VisualElement bodyVe = renderer.NodeToVeMap[doc.Body];
            Assert.That(bodyVe, Is.Not.Null);

            UnityEngine.Color expectedColor = new UnityEngine.Color(42f / 255f, 116f / 255f, 126f / 255f, 1f);
            Assert.That(bodyVe.style.backgroundColor.value.r, Is.EqualTo(expectedColor.r).Within(0.01f));
            Assert.That(bodyVe.style.backgroundColor.value.g, Is.EqualTo(expectedColor.g).Within(0.01f));
            Assert.That(bodyVe.style.backgroundColor.value.b, Is.EqualTo(expectedColor.b).Within(0.01f));
        }

        [Test]
        public void WebUIRenderer_RendersHtmlTable_WithNthChildAndCellStyles()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <head>
                <style>
                table {
                  font-family: arial, sans-serif;
                  border-collapse: collapse;
                  width: 100%;
                }
                td, th {
                  border: 1px solid #dddddd;
                  text-align: left;
                  padding: 8px;
                }
                tr:nth-child(even) {
                  background-color: #dddddd;
                }
                </style>
                </head>
                <body>
                <h2>HTML Table</h2>
                <table>
                  <tr>
                    <th>Company</th>
                    <th>Contact</th>
                    <th>Country</th>
                  </tr>
                  <tr>
                    <td>Alfreds Futterkiste</td>
                    <td>Maria Anders</td>
                    <td>Germany</td>
                  </tr>
                  <tr>
                    <td>Centro comercial Moctezuma</td>
                    <td>Francisco Chang</td>
                    <td>Mexico</td>
                  </tr>
                </table>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            Assert.That(rootVe, Is.Not.Null);

            var tables = doc.GetElementsByTagName("table");
            Assert.That(tables.Count, Is.EqualTo(1));
            VisualElement tableVe = renderer.NodeToVeMap[tables[0]];
            Assert.That(tableVe, Is.Not.Null);
            Assert.That(tableVe.style.flexDirection.value, Is.EqualTo(FlexDirection.Column));

            var rows = doc.GetElementsByTagName("tr");
            Assert.That(rows.Count, Is.EqualTo(3));

            // Row 1 (Header: index 1 -> odd) should NOT have #dddddd background
            VisualElement row1Ve = renderer.NodeToVeMap[rows[0]];
            Assert.That(row1Ve.style.flexDirection.value, Is.EqualTo(FlexDirection.Row));
            Assert.That(row1Ve.style.backgroundColor.keyword == StyleKeyword.Null || row1Ve.style.backgroundColor.value == UnityEngine.Color.clear, Is.True);

            // Row 2 (Data: index 2 -> even) SHOULD have #dddddd background from tr:nth-child(even)
            VisualElement row2Ve = renderer.NodeToVeMap[rows[1]];
            Assert.That(row2Ve.style.flexDirection.value, Is.EqualTo(FlexDirection.Row));
            UnityEngine.Color expectedGrey = new UnityEngine.Color(221f / 255f, 221f / 255f, 221f / 255f, 1f);
            Assert.That(row2Ve.style.backgroundColor.value.r, Is.EqualTo(expectedGrey.r).Within(0.01f));
            Assert.That(row2Ve.style.backgroundColor.value.g, Is.EqualTo(expectedGrey.g).Within(0.01f));
            Assert.That(row2Ve.style.backgroundColor.value.b, Is.EqualTo(expectedGrey.b).Within(0.01f));

            // Row 3 (Data: index 3 -> odd) should NOT have #dddddd background
            VisualElement row3Ve = renderer.NodeToVeMap[rows[2]];
            Assert.That(row3Ve.style.backgroundColor.keyword == StyleKeyword.Null || row3Ve.style.backgroundColor.value == UnityEngine.Color.clear, Is.True);

            // Check TH cell
            var ths = doc.GetElementsByTagName("th");
            Assert.That(ths.Count, Is.EqualTo(3));
            VisualElement th1Ve = renderer.NodeToVeMap[ths[0]];
            Assert.That(th1Ve.style.paddingLeft.value.value, Is.EqualTo(8f));
            Assert.That(th1Ve.style.borderTopWidth.value, Is.EqualTo(1f));
            Assert.That(th1Ve.style.borderLeftWidth.value, Is.EqualTo(1f));
            Assert.That(th1Ve.style.borderTopColor.value.r, Is.EqualTo(expectedGrey.r).Within(0.01f));
            Assert.That(th1Ve.style.flexGrow.value, Is.EqualTo(1f));

            // TH 2 (second column) should collapse left border (borderLeftWidth == 0)
            VisualElement th2Ve = renderer.NodeToVeMap[ths[1]];
            Assert.That(th2Ve.style.borderLeftWidth.value, Is.EqualTo(0f));
            Assert.That(th2Ve.style.borderTopWidth.value, Is.EqualTo(1f));

            // TD in row 2 (second row) should collapse top border (borderTopWidth == 0)
            var tds = doc.GetElementsByTagName("td");
            VisualElement td1Ve = renderer.NodeToVeMap[tds[0]]; // Alfreds Futterkiste (Row 2, Col 1)
            Assert.That(td1Ve.style.borderTopWidth.value, Is.EqualTo(0f));
            Assert.That(td1Ve.style.borderLeftWidth.value, Is.EqualTo(1f));

            VisualElement td2Ve = renderer.NodeToVeMap[tds[1]]; // Maria Anders (Row 2, Col 2)
            Assert.That(td2Ve.style.borderTopWidth.value, Is.EqualTo(0f));
            Assert.That(td2Ve.style.borderLeftWidth.value, Is.EqualTo(0f));

            // Check label inside cell
            var labels = th1Ve.Query<Label>().ToList();
            Assert.That(labels.Count, Is.EqualTo(1));
            Assert.That(labels[0].text, Is.EqualTo("Company"));
        }

        [Test]
        public void WebUIRenderer_TH_DefaultsToCentered_AndTD_DefaultsToLeft()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <head>
                <style>
                table, th, td {
                  border: 1px solid black;
                  border-collapse: collapse;
                }
                </style>
                </head>
                <body>
                <table>
                  <tr>
                    <th>Firstname</th>
                    <th>Lastname</th>
                  </tr>
                  <tr>
                    <td>Jill</td>
                    <td>Smith</td>
                  </tr>
                </table>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            Assert.That(rootVe, Is.Not.Null);

            var ths = doc.GetElementsByTagName("th");
            Assert.That(ths.Count, Is.EqualTo(2));
            VisualElement thVe = renderer.NodeToVeMap[ths[0]];
            Label thLabel = thVe.Q<Label>();
            Assert.That(thLabel, Is.Not.Null);
            Assert.That(thLabel.style.unityTextAlign.value, Is.EqualTo(TextAnchor.MiddleCenter));
            Assert.That(thVe.style.alignItems.value, Is.EqualTo(Align.Center));

            var tds = doc.GetElementsByTagName("td");
            Assert.That(tds.Count, Is.EqualTo(2));
            VisualElement tdVe = renderer.NodeToVeMap[tds[0]];
            Label tdLabel = tdVe.Q<Label>();
            Assert.That(tdLabel, Is.Not.Null);
            Assert.That(tdLabel.style.unityTextAlign.value, Is.EqualTo(TextAnchor.MiddleLeft));
            Assert.That(tdVe.style.alignItems.value, Is.EqualTo(Align.FlexStart));
        }

        [Test]
        public void WebUIRenderer_Colgroup_AndColSpan_StylesMultipleColumns()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <body>
                <table>
                  <colgroup>
                    <col span='2' style='background-color: rgb(214, 238, 238); width: 120px;'>
                    <col style='background-color: rgb(255, 255, 0); width: 80px;'>
                  </colgroup>
                  <tr>
                    <th>Col 1</th>
                    <th>Col 2</th>
                    <th>Col 3</th>
                  </tr>
                  <tr>
                    <td>Val 1</td>
                    <td>Val 2</td>
                    <td>Val 3</td>
                  </tr>
                </table>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            Assert.That(rootVe, Is.Not.Null);

            var tds = doc.GetElementsByTagName("td");
            Assert.That(tds.Count, Is.EqualTo(3));

            Color expectedCyan = new Color(214f / 255f, 238f / 255f, 238f / 255f, 1f);
            Color expectedYellow = new Color(1f, 1f, 0f, 1f);

            // Col 1 & Col 2 (under col span='2') should have cyan background and 120px width
            VisualElement td1 = renderer.NodeToVeMap[tds[0]];
            Assert.That(td1.style.backgroundColor.value.r, Is.EqualTo(expectedCyan.r).Within(0.01f));
            Assert.That(td1.style.width.value.value, Is.EqualTo(120f));

            VisualElement td2 = renderer.NodeToVeMap[tds[1]];
            Assert.That(td2.style.backgroundColor.value.r, Is.EqualTo(expectedCyan.r).Within(0.01f));
            Assert.That(td2.style.width.value.value, Is.EqualTo(120f));

            // Col 3 should have yellow background and 80px width
            VisualElement td3 = renderer.NodeToVeMap[tds[2]];
            Assert.That(td3.style.backgroundColor.value.r, Is.EqualTo(expectedYellow.r).Within(0.01f));
            Assert.That(td3.style.width.value.value, Is.EqualTo(80f));
        }

        [Test]
        public void WebUIRenderer_EmptyColgroup_SkipsColumnsBeforeStyledCol()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <body>
                <table>
                  <colgroup>
                    <col span='2'>
                    <col style='background-color: rgb(255, 192, 203);'>
                  </colgroup>
                  <tr>
                    <td>A</td>
                    <td>B</td>
                    <td>C</td>
                  </tr>
                </table>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var tds = doc.GetElementsByTagName("td");
            Assert.That(tds.Count, Is.EqualTo(3));

            // First 2 columns are unstyled
            VisualElement td1 = renderer.NodeToVeMap[tds[0]];
            Assert.That(td1.style.backgroundColor.keyword == StyleKeyword.Null || td1.style.backgroundColor.value == Color.clear, Is.True);

            VisualElement td2 = renderer.NodeToVeMap[tds[1]];
            Assert.That(td2.style.backgroundColor.keyword == StyleKeyword.Null || td2.style.backgroundColor.value == Color.clear, Is.True);

            // Third column has pink background
            VisualElement td3 = renderer.NodeToVeMap[tds[2]];
            Color expectedPink = new Color(255f / 255f, 192f / 255f, 203f / 255f, 1f);
            Assert.That(td3.style.backgroundColor.value.r, Is.EqualTo(expectedPink.r).Within(0.01f));
        }

        [Test]
        public void WebUIRenderer_CellSpacing_AndCellPadding_Attributes()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <body>
                <table cellspacing='12' cellpadding='8'>
                  <tr>
                    <td>Cell 1</td>
                    <td>Cell 2</td>
                  </tr>
                  <tr>
                    <td>Cell 3</td>
                    <td>Cell 4</td>
                  </tr>
                </table>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var table = doc.GetElementsByTagName("table")[0];
            VisualElement tableVe = renderer.NodeToVeMap[table];

            // Table padding from cellspacing
            Assert.That(tableVe.style.paddingLeft.value.value, Is.EqualTo(12f));
            Assert.That(tableVe.style.paddingTop.value.value, Is.EqualTo(12f));

            // Row 1 has margin bottom from cellspacing
            var rows = doc.GetElementsByTagName("tr");
            VisualElement row1 = renderer.NodeToVeMap[rows[0]];
            Assert.That(row1.style.marginBottom.value.value, Is.EqualTo(12f));

            // Cell 1 has margin right from cellspacing and padding from cellpadding
            var tds = doc.GetElementsByTagName("td");
            VisualElement td1 = renderer.NodeToVeMap[tds[0]];
            Assert.That(td1.style.marginRight.value.value, Is.EqualTo(12f));
            Assert.That(td1.style.paddingLeft.value.value, Is.EqualTo(8f));
            Assert.That(td1.style.paddingTop.value.value, Is.EqualTo(8f));
        }

        [Test]
        public void WebUIRenderer_ZebraStripedTable_ColumnAndRowStriping()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <head>
                <style>
                td:nth-child(even) { background-color: rgb(200, 200, 200); }
                </style>
                </head>
                <body>
                <table>
                  <tr>
                    <td>Col 1</td>
                    <td>Col 2</td>
                    <td>Col 3</td>
                    <td>Col 4</td>
                  </tr>
                </table>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var tds = doc.GetElementsByTagName("td");
            Assert.That(tds.Count, Is.EqualTo(4));

            Color expectedStripe = new Color(200f / 255f, 200f / 255f, 200f / 255f, 1f);

            // Odd column (Col 1)
            VisualElement td1 = renderer.NodeToVeMap[tds[0]];
            Assert.That(td1.style.backgroundColor.keyword == StyleKeyword.Null || td1.style.backgroundColor.value == Color.clear, Is.True);

            // Even column (Col 2)
            VisualElement td2 = renderer.NodeToVeMap[tds[1]];
            Assert.That(td2.style.backgroundColor.value.r, Is.EqualTo(expectedStripe.r).Within(0.01f));

            // Odd column (Col 3)
            VisualElement td3 = renderer.NodeToVeMap[tds[2]];
            Assert.That(td3.style.backgroundColor.keyword == StyleKeyword.Null || td3.style.backgroundColor.value == Color.clear, Is.True);

            // Even column (Col 4)
            VisualElement td4 = renderer.NodeToVeMap[tds[3]];
            Assert.That(td4.style.backgroundColor.value.r, Is.EqualTo(expectedStripe.r).Within(0.01f));
        }

        [Test]
        public void WebUIRenderer_StripedTable_EmptyCellsWithNonBreakingSpace()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <head>
                <style>
                table, th, td {
                  border: 1px solid black;
                  border-collapse: collapse;
                }
                tr:nth-child(even) {
                  background-color: rgba(150, 212, 212, 0.4);
                }
                th:nth-child(even), td:nth-child(even) {
                  background-color: rgba(150, 212, 212, 0.4);
                }
                </style>
                </head>
                <body>
                <table>
                  <tr>
                    <th>MON</th><th>TUE</th><th>WED</th><th>THU</th><th>FRI</th><th>SAT</th><th>SUN</th>
                  </tr>
                  <tr>
                    <td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td>
                  </tr>
                  <tr>
                    <td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td>
                  </tr>
                  <tr>
                    <td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td>
                  </tr>
                  <tr>
                    <td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td>
                  </tr>
                </table>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            Assert.That(rootVe, Is.Not.Null);

            var rows = doc.GetElementsByTagName("tr");
            Assert.That(rows.Count, Is.EqualTo(5));

            Color expectedRgba = new Color(150f / 255f, 212f / 255f, 212f / 255f, 0.4f);

            // Row 1 (Header: odd): TUE, THU, SAT are even columns with rgba background
            var ths = doc.GetElementsByTagName("th");
            Assert.That(ths.Count, Is.EqualTo(7));
            VisualElement th1 = renderer.NodeToVeMap[ths[0]]; // MON (odd)
            Assert.That(th1.style.backgroundColor.keyword == StyleKeyword.Null || th1.style.backgroundColor.value == Color.clear, Is.True);
            VisualElement th2 = renderer.NodeToVeMap[ths[1]]; // TUE (even)
            Assert.That(th2.style.backgroundColor.value.r, Is.EqualTo(expectedRgba.r).Within(0.01f));
            Assert.That(th2.style.backgroundColor.value.a, Is.EqualTo(expectedRgba.a).Within(0.01f));

            // All 5 rows have minHeight = 24 and are visible
            for (int r = 0; r < 5; r++)
            {
                VisualElement rowVe = renderer.NodeToVeMap[rows[r]];
                Assert.That(rowVe.style.minHeight.value.value, Is.EqualTo(24f));
            }

            // Row 2 (Data 1: even row): tr has background rgba
            VisualElement row2Ve = renderer.NodeToVeMap[rows[1]];
            Assert.That(row2Ve.style.backgroundColor.value.r, Is.EqualTo(expectedRgba.r).Within(0.01f));
            Assert.That(row2Ve.style.backgroundColor.value.a, Is.EqualTo(expectedRgba.a).Within(0.01f));

            // Row 4 (Data 3: even row): tr has background rgba
            VisualElement row4Ve = renderer.NodeToVeMap[rows[3]];
            Assert.That(row4Ve.style.backgroundColor.value.r, Is.EqualTo(expectedRgba.r).Within(0.01f));
            Assert.That(row4Ve.style.backgroundColor.value.a, Is.EqualTo(expectedRgba.a).Within(0.01f));

            // Row 3 (Data 2: odd row): tr is clear, but Col 2, 4, 6 have td:nth-child(even) rgba
            VisualElement row3Ve = renderer.NodeToVeMap[rows[2]];
            Assert.That(row3Ve.style.backgroundColor.keyword == StyleKeyword.Null || row3Ve.style.backgroundColor.value == Color.clear, Is.True);

            var tds = doc.GetElementsByTagName("td");
            Assert.That(tds.Count, Is.EqualTo(28));
            // Row 3 Col 1 (index 7): odd column
            VisualElement r3c1 = renderer.NodeToVeMap[tds[7]];
            Assert.That(r3c1.style.backgroundColor.keyword == StyleKeyword.Null || r3c1.style.backgroundColor.value == Color.clear, Is.True);
            // Row 3 Col 2 (index 8): even column
            VisualElement r3c2 = renderer.NodeToVeMap[tds[8]];
            Assert.That(r3c2.style.backgroundColor.value.r, Is.EqualTo(expectedRgba.r).Within(0.01f));
        }

        [Test]
        public void WebUIRenderer_HideColumns_WithVisibilityCollapse()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <body>
                <table>
                  <colgroup>
                    <col span='2'>
                    <col style='visibility: collapse'>
                  </colgroup>
                  <tr>
                    <th>MON</th>
                    <th>TUE</th>
                    <th>WED</th>
                  </tr>
                  <tr>
                    <td>1</td>
                    <td>2</td>
                    <td>3</td>
                  </tr>
                </table>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            Assert.That(rootVe, Is.Not.Null);

            var ths = doc.GetElementsByTagName("th");
            Assert.That(ths.Count, Is.EqualTo(3));
            VisualElement th1 = renderer.NodeToVeMap[ths[0]]; // MON
            VisualElement th2 = renderer.NodeToVeMap[ths[1]]; // TUE
            VisualElement th3 = renderer.NodeToVeMap[ths[2]]; // WED (collapsed)

            Assert.That(th1.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(th2.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(th3.style.display.value, Is.EqualTo(DisplayStyle.None));

            var tds = doc.GetElementsByTagName("td");
            Assert.That(tds.Count, Is.EqualTo(3));
            VisualElement td1 = renderer.NodeToVeMap[tds[0]]; // 1
            VisualElement td2 = renderer.NodeToVeMap[tds[1]]; // 2
            VisualElement td3 = renderer.NodeToVeMap[tds[2]]; // 3 (collapsed)

            Assert.That(td1.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(td2.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(td3.style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        [Test]
        public void WebUIRenderer_ListStyleType_Disc_Circle_Square_None()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <body>
                  <ul style='list-style-type: circle;'>
                    <li>Circle item</li>
                  </ul>
                  <ul style='list-style-type: square;'>
                    <li>Square item</li>
                  </ul>
                  <ul style='list-style-type: disc;'>
                    <li>Disc item</li>
                  </ul>
                  <ul style='list-style-type: none;'>
                    <li>No bullet item</li>
                  </ul>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            Assert.That(rootVe, Is.Not.Null);

            var lis = doc.GetElementsByTagName("li");
            Assert.That(lis.Count, Is.EqualTo(4));

            // Circle
            VisualElement liCircle = renderer.NodeToVeMap[lis[0]];
            Label bulletCircle = liCircle.Q<Label>();
            Assert.That(bulletCircle.text, Is.EqualTo("○"));

            // Square
            VisualElement liSquare = renderer.NodeToVeMap[lis[1]];
            Label bulletSquare = liSquare.Q<Label>();
            Assert.That(bulletSquare.text, Is.EqualTo("■"));

            // Disc
            VisualElement liDisc = renderer.NodeToVeMap[lis[2]];
            Label bulletDisc = liDisc.Q<Label>();
            Assert.That(bulletDisc.text, Is.EqualTo("•"));

            // None (no bullet Label created, first Label is the item text)
            VisualElement liNone = renderer.NodeToVeMap[lis[3]];
            var labelsNone = liNone.Query<Label>().ToList();
            Assert.That(labelsNone.Count, Is.EqualTo(1));
            Assert.That(labelsNone[0].text, Is.EqualTo("No bullet item"));
        }

        [Test]
        public void WebUIRenderer_NestedLists_RendersTreeStructure()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <body>
                <h2>A Nested List</h2>
                <p>Lists can be nested (list inside list):</p>
                <ul>
                  <li>Coffee</li>
                  <li>Tea
                    <ul>
                      <li>Black tea</li>
                      <li>Green tea</li>
                    </ul>
                  </li>
                  <li>Milk</li>
                </ul>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            Assert.That(rootVe, Is.Not.Null);

            var uls = doc.GetElementsByTagName("ul");
            Assert.That(uls.Count, Is.EqualTo(2));

            var lis = doc.GetElementsByTagName("li");
            Assert.That(lis.Count, Is.EqualTo(4));

            // Level 1 Coffee -> disc (•)
            VisualElement liCoffee = renderer.NodeToVeMap[lis[0]];
            Label bulletCoffee = liCoffee.Q<Label>();
            Assert.That(bulletCoffee.text, Is.EqualTo("•"));

            // Level 1 Tea -> Column layout containing row with disc (•) and nested ul
            VisualElement liTea = renderer.NodeToVeMap[lis[1]];
            Assert.That(liTea.style.flexDirection.value, Is.EqualTo(FlexDirection.Column));
            Label bulletTea = liTea.Q<Label>();
            Assert.That(bulletTea.text, Is.EqualTo("•"));

            // Nested ul inside Tea
            VisualElement nestedUl = renderer.NodeToVeMap[uls[1]];
            Assert.That(nestedUl.parent, Is.EqualTo(liTea));
            Assert.That(nestedUl.style.paddingLeft.value.value, Is.EqualTo(16f));

            // Nested Level 2 items -> circle (○)
            VisualElement liBlackTea = renderer.NodeToVeMap[lis[2]];
            Label bulletBlackTea = liBlackTea.Q<Label>();
            Assert.That(bulletBlackTea.text, Is.EqualTo("○"));

            VisualElement liGreenTea = renderer.NodeToVeMap[lis[3]];
            Label bulletGreenTea = liGreenTea.Q<Label>();
            Assert.That(bulletGreenTea.text, Is.EqualTo("○"));
        }

        [Test]
        public void WebUIRenderer_HorizontalNavigationMenu_FloatLeft()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <head>
                <style>
                ul {
                  list-style-type: none;
                  margin: 0;
                  padding: 0;
                  overflow: hidden;
                  background-color: #333333;
                }
                li {
                  float: left;
                }
                li a {
                  display: block;
                  color: white;
                  text-align: center;
                  padding: 16px;
                  text-decoration: none;
                }
                </style>
                </head>
                <body>
                <ul>
                  <li><a href='#home'>Home</a></li>
                  <li><a href='#news'>News</a></li>
                  <li><a href='#contact'>Contact</a></li>
                  <li><a href='#about'>About</a></li>
                </ul>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            Assert.That(rootVe, Is.Not.Null);

            var ul = doc.GetElementsByTagName("ul")[0];
            VisualElement ulVe = renderer.NodeToVeMap[ul];

            // ul is styled horizontally due to float: left on li children
            Assert.That(ulVe.style.flexDirection.value, Is.EqualTo(FlexDirection.Row));
            Assert.That(ulVe.style.paddingLeft.value.value, Is.EqualTo(0f));
            Assert.That(ulVe.style.backgroundColor.value, Is.EqualTo(new Color(0.2f, 0.2f, 0.2f, 1f)));

            var anchors = doc.GetElementsByTagName("a");
            Assert.That(anchors.Count, Is.EqualTo(4));

            VisualElement a1 = renderer.NodeToVeMap[anchors[0]];
            Assert.That(a1.style.color.value, Is.EqualTo(Color.white));
            Assert.That(a1.style.paddingTop.value.value, Is.EqualTo(16f));
            Assert.That(a1.style.paddingBottom.value.value, Is.EqualTo(16f));
            Assert.That(a1.style.paddingLeft.value.value, Is.EqualTo(16f));
            Assert.That(a1.style.paddingRight.value.value, Is.EqualTo(16f));
        }

        [Test]
        public void WebUICursorEngine_SetAndResetCursor_WorksCorrectly()
        {
            Assert.DoesNotThrow(() =>
            {
                WebUIBridge.Runtime.Rendering.WebUICursorEngine.SetCursor("pointer");
                WebUIBridge.Runtime.Rendering.WebUICursorEngine.SetCursor("text");
                WebUIBridge.Runtime.Rendering.WebUICursorEngine.SetCursor("not-allowed");
                WebUIBridge.Runtime.Rendering.WebUICursorEngine.ResetCursor();
            });
        }

        [Test]
        public void WebUIEventSystem_PointerCursor_TriggeredOnHover()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <body>
                  <a id='link1' href='#contact'>Contact</a>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var eventSystem = new WebUIBridge.Runtime.Events.WebUIEventSystem();
            eventSystem.BindUIElements(rootVe, renderer.NodeToVeMap);

            var link = doc.GetElementById("link1");
            Assert.That(link, Is.Not.Null);

            VisualElement linkVe = renderer.NodeToVeMap[link];
            Assert.That(linkVe, Is.Not.Null);

            // Simulate pointer enter
            using (var enterEvt = PointerEnterEvent.GetPooled())
            {
                enterEvt.target = linkVe;
                linkVe.SendEvent(enterEvt);
            }
            Assert.That(link.IsHovered, Is.True);

            // Simulate pointer leave
            using (var leaveEvt = PointerLeaveEvent.GetPooled())
            {
                leaveEvt.target = linkVe;
                linkVe.SendEvent(leaveEvt);
            }
            Assert.That(link.IsHovered, Is.False);
        }

        [Test]
        public void WebUIRenderer_NavigationMenu_HoverAppliesDarkBackground()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <head>
                <style>
                ul {
                  list-style-type: none;
                  margin: 0;
                  padding: 0;
                  overflow: hidden;
                  background-color: #333333;
                }
                li {
                  float: left;
                }
                li a {
                  display: block;
                  color: white;
                  text-align: center;
                  padding: 16px;
                  text-decoration: none;
                }
                li a:hover {
                  background-color: #111111;
                }
                </style>
                </head>
                <body>
                <ul>
                  <li><a id='contact-link' href='#contact'>Contact</a></li>
                </ul>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var contactLink = doc.GetElementById("contact-link");
            Assert.That(contactLink, Is.Not.Null);

            VisualElement aVe = renderer.NodeToVeMap[contactLink];
            Assert.That(aVe, Is.Not.Null);
            Assert.That(aVe.style.paddingTop.value.value, Is.EqualTo(16f));
            Assert.That(aVe.style.color.value, Is.EqualTo(Color.white));

            // Simulate Hover (PointerEnter)
            using (var enterEvt = PointerEnterEvent.GetPooled())
            {
                enterEvt.target = aVe;
                aVe.SendEvent(enterEvt);
            }

            Assert.That(contactLink.IsHovered, Is.True);
            // Verify background turns dark #111111 on hover
            Color hoverCol = aVe.style.backgroundColor.value;
            Assert.That(hoverCol.r, Is.EqualTo(17f / 255f).Within(0.01f));
            Assert.That(hoverCol.g, Is.EqualTo(17f / 255f).Within(0.01f));
            Assert.That(hoverCol.b, Is.EqualTo(17f / 255f).Within(0.01f));

            // Simulate Leave (PointerLeave)
            using (var leaveEvt = PointerLeaveEvent.GetPooled())
            {
                leaveEvt.target = aVe;
                aVe.SendEvent(leaveEvt);
            }
            Assert.That(contactLink.IsHovered, Is.False);
        }

        [Test]
        public void WebUIRenderer_Div_BlockLevelSection()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <body>
                  <div id='section1' style='background-color: #f0f0f0; padding: 20px;'>
                    <h2>Section Heading</h2>
                    <p>Paragraph inside div section.</p>
                  </div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            Assert.That(rootVe, Is.Not.Null);

            var divElem = doc.GetElementById("section1");
            Assert.That(divElem, Is.Not.Null);

            VisualElement divVe = renderer.NodeToVeMap[divElem];
            Assert.That(divVe, Is.Not.Null);
            Assert.That(divVe.style.flexDirection.value, Is.EqualTo(FlexDirection.Column));
            Assert.That(divVe.style.width.value.value, Is.EqualTo(100f));
            Assert.That(divVe.style.paddingTop.value.value, Is.EqualTo(20f));
            Assert.That(divVe.style.paddingBottom.value.value, Is.EqualTo(20f));
            Assert.That(divVe.style.paddingLeft.value.value, Is.EqualTo(20f));
            Assert.That(divVe.style.paddingRight.value.value, Is.EqualTo(20f));
        }

        [Test]
        public void WebUIRenderer_Span_InlineSectionInsideParagraph()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <body>
                  <p id='p1'>This is an inline span <span id='span1' style='border: 1px solid black;'>Hello World</span> element inside a paragraph.</p>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            Assert.That(rootVe, Is.Not.Null);

            var pElem = doc.GetElementById("p1");
            Assert.That(pElem, Is.Not.Null);

            VisualElement pVe = renderer.NodeToVeMap[pElem];
            Assert.That(pVe, Is.Not.Null);
            Assert.That(pVe.style.flexDirection.value, Is.EqualTo(FlexDirection.Row));
            Assert.That(pVe.style.flexWrap.value, Is.EqualTo(Wrap.Wrap));

            var spanElem = doc.GetElementById("span1");
            Assert.That(spanElem, Is.Not.Null);

            VisualElement spanVe = renderer.NodeToVeMap[spanElem];
            Assert.That(spanVe, Is.Not.Null);
            Assert.That(spanVe.style.borderTopWidth.value, Is.EqualTo(1f));
            Assert.That(spanVe.style.borderBottomWidth.value, Is.EqualTo(1f));
            Assert.That(spanVe.style.borderLeftWidth.value, Is.EqualTo(1f));
            Assert.That(spanVe.style.borderRightWidth.value, Is.EqualTo(1f));
            Assert.That(spanVe.style.borderTopColor.value, Is.EqualTo(Color.black));

            if (spanVe is Label spanLabel)
            {
                Assert.That(spanLabel.text, Is.EqualTo("Hello World"));
            }
            else
            {
                Label innerLabel = spanVe.Q<Label>();
                Assert.That(innerLabel.text, Is.EqualTo("Hello World"));
            }
        }

        [Test]
        public void WebUIRenderer_Div_CenterAlign_MarginAuto()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <head>
                <style>
                .center-div {
                    width: 300px;
                    margin: auto;
                    background-color: #f2f2f2;
                }
                </style>
                </head>
                <body>
                    <div id='centered' class='center-div'>Centered Box</div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var divElem = doc.GetElementById("centered");
            Assert.That(divElem, Is.Not.Null);

            VisualElement divVe = renderer.NodeToVeMap[divElem];
            Assert.That(divVe, Is.Not.Null);
            Assert.That(divVe.style.width.value.value, Is.EqualTo(300f));
            Assert.That(divVe.style.alignSelf.value, Is.EqualTo(Align.Center));
        }

        [Test]
        public void WebUIRenderer_Div_FloatLeft_SideBySide()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <head>
                <style>
                .float-box {
                    float: left;
                    width: 33.33%;
                    padding: 10px;
                }
                </style>
                </head>
                <body>
                    <div id='parent'>
                        <div id='box1' class='float-box'>Col 1</div>
                        <div id='box2' class='float-box'>Col 2</div>
                        <div id='box3' class='float-box'>Col 3</div>
                    </div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var parentElem = doc.GetElementById("parent");
            VisualElement parentVe = renderer.NodeToVeMap[parentElem];
            Assert.That(parentVe.style.flexDirection.value, Is.EqualTo(FlexDirection.Row));
            Assert.That(parentVe.style.flexWrap.value, Is.EqualTo(Wrap.Wrap));

            var box1Elem = doc.GetElementById("box1");
            VisualElement box1Ve = renderer.NodeToVeMap[box1Elem];
            Assert.That(box1Ve.style.width.value.value, Is.EqualTo(33.33f).Within(0.01f));
        }

        [Test]
        public void WebUIRenderer_Div_InlineBlock_SideBySide()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <head>
                <style>
                .inline-box {
                    display: inline-block;
                    width: 30%;
                }
                </style>
                </head>
                <body>
                    <div id='container'>
                        <div id='ibox1' class='inline-box'>Box 1</div>
                        <div id='ibox2' class='inline-box'>Box 2</div>
                        <div id='ibox3' class='inline-box'>Box 3</div>
                    </div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var containerElem = doc.GetElementById("container");
            VisualElement containerVe = renderer.NodeToVeMap[containerElem];
            Assert.That(containerVe.style.flexDirection.value, Is.EqualTo(FlexDirection.Row));
            Assert.That(containerVe.style.flexWrap.value, Is.EqualTo(Wrap.Wrap));

            var box1Elem = doc.GetElementById("ibox1");
            VisualElement box1Ve = renderer.NodeToVeMap[box1Elem];
            Assert.That(box1Ve.style.width.value.value, Is.EqualTo(30f));
        }

        [Test]
        public void WebUIRenderer_Div_Flex_SideBySide()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <head>
                <style>
                .flex-container {
                    display: flex;
                }
                .flex-container > div {
                    flex: 1;
                }
                </style>
                </head>
                <body>
                    <div id='fcontainer' class='flex-container'>
                        <div id='fbox1'>1</div>
                        <div id='fbox2'>2</div>
                        <div id='fbox3'>3</div>
                    </div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var fcontainerElem = doc.GetElementById("fcontainer");
            VisualElement fcontainerVe = renderer.NodeToVeMap[fcontainerElem];
            Assert.That(fcontainerVe.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(fcontainerVe.style.flexDirection.value, Is.EqualTo(FlexDirection.Row));

            var fbox1Elem = doc.GetElementById("fbox1");
            VisualElement fbox1Ve = renderer.NodeToVeMap[fbox1Elem];
            Assert.That(fbox1Ve.style.flexGrow.value, Is.EqualTo(1f));
        }

        [Test]
        public void WebUIRenderer_Div_Grid_TemplateColumns_ThreeSideBySide()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <head>
                <style>
                .grid-container {
                  display: grid;
                  grid-template-columns: 33% 33% 33%;
                }
                </style>
                </head>
                <body>
                <div id='gcontainer' class='grid-container'>
                  <div id='gbox1' style='background-color:#FFF4A3;'>
                    <h2>London</h2>
                    <p>London is the capital city of England.</p>
                  </div>
                  <div id='gbox2' style='background-color:#FFC0C7;'>
                    <h2>Oslo</h2>
                    <p>Oslo is the capital city of Norway.</p>
                  </div>
                  <div id='gbox3' style='background-color:#D9EEE1;'>
                    <h2>Rome</h2>
                    <p>Rome is the capital city of Italy.</p>
                  </div>
                </div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var gcontainerElem = doc.GetElementById("gcontainer");
            Assert.That(gcontainerElem, Is.Not.Null);

            VisualElement gcontainerVe = renderer.NodeToVeMap[gcontainerElem];
            Assert.That(gcontainerVe, Is.Not.Null);
            Assert.That(gcontainerVe.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(gcontainerVe.style.flexDirection.value, Is.EqualTo(FlexDirection.Row));
            Assert.That(gcontainerVe.style.flexWrap.value, Is.EqualTo(Wrap.Wrap));

            var gbox1Elem = doc.GetElementById("gbox1");
            var gbox2Elem = doc.GetElementById("gbox2");
            var gbox3Elem = doc.GetElementById("gbox3");

            VisualElement gbox1Ve = renderer.NodeToVeMap[gbox1Elem];
            VisualElement gbox2Ve = renderer.NodeToVeMap[gbox2Elem];
            VisualElement gbox3Ve = renderer.NodeToVeMap[gbox3Elem];

            Assert.That(gbox1Ve.style.width.value.value, Is.EqualTo(33f));
            Assert.That(gbox2Ve.style.width.value.value, Is.EqualTo(33f));
            Assert.That(gbox3Ve.style.width.value.value, Is.EqualTo(33f));
        }

        [Test]
        public void WebUIRenderer_Div_InlineBlock_InBody_DisplaysSideBySide()
        {
            string html = @"
                <!DOCTYPE html>
                <html>
                <style>
                div {
                  width:30%;  
                  display:inline-block;
                }
                </style>
                <body>

                <div id='box1' style='background-color:#FFF4A3;'>
                  <h2>London</h2>
                  <p>London is the capital city of England.</p>
                  <p>London has over 9 million inhabitants.</p>
                </div>

                <div id='box2' style='background-color:#FFC0C7;'>
                  <h2>Oslo</h2>
                  <p>Oslo is the capital city of Norway.</p>
                  <p>Oslo has over 700,000 inhabitants.</p>
                </div>

                <div id='box3' style='background-color:#D9EEE1;'>
                  <h2>Rome</h2>
                  <p>Rome is the capital city of Italy.</p>
                  <p>Rome has over 4 million inhabitants.</p>
                </div>

                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            VisualElement bodyVe = renderer.NodeToVeMap[doc.Body];
            Assert.That(bodyVe, Is.Not.Null);
            Assert.That(bodyVe.style.flexDirection.value, Is.EqualTo(FlexDirection.Row));
            Assert.That(bodyVe.style.flexWrap.value, Is.EqualTo(Wrap.Wrap));
            Assert.That(bodyVe.style.alignItems.value, Is.EqualTo(Align.FlexStart));

            var box1 = renderer.NodeToVeMap[doc.GetElementById("box1")];
            var box2 = renderer.NodeToVeMap[doc.GetElementById("box2")];
            var box3 = renderer.NodeToVeMap[doc.GetElementById("box3")];

            Assert.That(box1.style.width.value.value, Is.EqualTo(30f));
            Assert.That(box2.style.width.value.value, Is.EqualTo(30f));
            Assert.That(box3.style.width.value.value, Is.EqualTo(30f));
            Assert.That(box1.style.alignSelf.value, Is.EqualTo(Align.FlexStart));
            Assert.That(box2.style.alignSelf.value, Is.EqualTo(Align.FlexStart));
            Assert.That(box3.style.alignSelf.value, Is.EqualTo(Align.FlexStart));
        }

        [Test]
        public void WebUIRenderer_Canvas_DrawText_FillText()
        {
            var ctx = new WebUIBridge.Runtime.Canvas.Canvas2DContext(200, 100);
            ctx.Font = "30px Arial";
            ctx.FillColor = Color.blue;
            ctx.FillText("Hello World", 10, 50);

            // Verify texture was updated and has non-clear pixels
            Texture2D tex = ctx.Texture;
            Assert.That(tex, Is.Not.Null);

            bool foundBluePixel = false;
            Color[] pixels = tex.GetPixels();
            foreach (var p in pixels)
            {
                if (p.b > 0.5f && p.a > 0.5f)
                {
                    foundBluePixel = true;
                    break;
                }
            }
            Assert.That(foundBluePixel, Is.True, "Should have rendered blue text pixels on canvas");
        }

        [Test]
        public void WebUIRenderer_Canvas_StrokeText()
        {
            var ctx = new WebUIBridge.Runtime.Canvas.Canvas2DContext(200, 100);
            ctx.Font = "30px Arial";
            ctx.StrokeColor = Color.red;
            ctx.LineWidth = 2f;
            ctx.StrokeText("Hello World", 10, 50);

            Texture2D tex = ctx.Texture;
            Assert.That(tex, Is.Not.Null);

            bool foundRedPixel = false;
            Color[] pixels = tex.GetPixels();
            foreach (var p in pixels)
            {
                if (p.r > 0.5f && p.a > 0.5f)
                {
                    foundRedPixel = true;
                    break;
                }
            }
            Assert.That(foundRedPixel, Is.True, "Should have rendered red stroke text pixels on canvas");
        }

        [Test]
        public void WebUIRenderer_Canvas_DrawLinearGradient()
        {
            var ctx = new WebUIBridge.Runtime.Canvas.Canvas2DContext(200, 100);
            var grad = ctx.CreateLinearGradient(0, 0, 200, 0);
            grad.AddColorStop(0f, "red");
            grad.AddColorStop(1f, "blue");
            ctx.FillStyle = grad;

            ctx.FillRect(0, 0, 200, 100);

            Texture2D tex = ctx.Texture;
            Assert.That(tex, Is.Not.Null);

            // Left side should be reddish, right side should be bluish
            Color leftPixel = tex.GetPixel(10, 50);
            Color rightPixel = tex.GetPixel(190, 50);

            Assert.That(leftPixel.r, Is.GreaterThan(0.7f));
            Assert.That(rightPixel.b, Is.GreaterThan(0.7f));
        }

        [Test]
        public void WebUIRenderer_Canvas_DrawCircularGradient()
        {
            var ctx = new WebUIBridge.Runtime.Canvas.Canvas2DContext(200, 200);
            var grad = ctx.CreateRadialGradient(100, 100, 0, 100, 100, 80);
            grad.AddColorStop(0f, "yellow");
            grad.AddColorStop(1f, "green");
            ctx.FillStyle = grad;

            ctx.FillRect(0, 0, 200, 200);

            Texture2D tex = ctx.Texture;
            Assert.That(tex, Is.Not.Null);

            Color centerPixel = tex.GetPixel(100, 100);
            Color edgePixel = tex.GetPixel(175, 100);

            Assert.That(centerPixel.r, Is.GreaterThan(0.7f)); // Yellow
            Assert.That(centerPixel.g, Is.GreaterThan(0.7f));
            Assert.That(edgePixel.g, Is.GreaterThan(0.5f)); // Green
            Assert.That(edgePixel.r, Is.LessThan(0.4f));
        }

        [Test]
        public void WebUIRenderer_Canvas_DrawImage()
        {
            var ctx = new WebUIBridge.Runtime.Canvas.Canvas2DContext(100, 100);
            var srcTex = new Texture2D(10, 10, TextureFormat.RGBA32, false);
            Color[] srcPixels = new Color[100];
            // In Unity Texture2D: pixels 0..49 (bottom half in Unity) are green, pixels 50..99 (top half in Unity) are red
            for (int y = 0; y < 10; y++)
            {
                for (int x = 0; x < 10; x++)
                {
                    srcPixels[y * 10 + x] = (y >= 5) ? Color.red : Color.green;
                }
            }
            srcTex.SetPixels(srcPixels);
            srcTex.Apply();

            ctx.DrawImage(srcTex, 10, 10, 50, 50);

            Texture2D tex = ctx.Texture;
            // Canvas top (canvasY = 20): texY = 100 - 1 - 20 = 79. Should be RED.
            Color topDrawnPixel = tex.GetPixel(30, 79);
            Assert.That(topDrawnPixel.r, Is.GreaterThan(0.7f), "Top of image in canvas should be red");

            // Canvas bottom (canvasY = 50): texY = 100 - 1 - 50 = 49. Should be GREEN.
            Color botDrawnPixel = tex.GetPixel(30, 49);
            Assert.That(botDrawnPixel.g, Is.GreaterThan(0.7f), "Bottom of image in canvas should be green");
        }

        [Test]
        public void WebUIRenderer_Canvas_IgnoresFallbackChildNodes()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <body>
                <canvas id=""myCanvas"" width=""200"" height=""100"">
                Your browser does not support the HTML canvas tag.
                </canvas>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var canvasElem = doc.GetElementById("myCanvas");
            var canvasVe = renderer.NodeToVeMap[canvasElem];

            Assert.That(canvasVe, Is.Not.Null);
            Assert.That(canvasVe.childCount, Is.EqualTo(0), "Canvas should not render fallback text as child visual elements");
        }

        [Test]
        public void WebUIRenderer_YouTube_Embed_Iframe()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <body>
                <iframe id=""yt"" width=""420"" height=""315"" src=""https://www.youtube.com/embed/tgbNymZ7vqY"">
                </iframe>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var ytElem = doc.GetElementById("yt");
            var ytVe = renderer.NodeToVeMap[ytElem];

            Assert.That(ytVe, Is.Not.Null);
            Assert.That(ytVe.style.width.value.value, Is.EqualTo(420f));
            Assert.That(ytVe.style.height.value.value, Is.EqualTo(315f));

            // Verify YouTube video ID extraction
            string videoId = WebUIBridge.Runtime.Media.WebUIMediaEngine.ExtractYouTubeId(ytElem.GetAttribute("src"));
            Assert.That(videoId, Is.EqualTo("tgbNymZ7vqY"));
        }

        [Test]
        public void WebUIRenderer_YouTube_UrlParameterParsing()
        {
            string url1 = "https://www.youtube.com/embed/tgbNymZ7vqY?autoplay=1&mute=1&loop=1&controls=0";
            string id1 = WebUIBridge.Runtime.Media.WebUIMediaEngine.ExtractYouTubeId(url1);
            Assert.That(id1, Is.EqualTo("tgbNymZ7vqY"));

            string url2 = "https://youtu.be/dQw4w9WgXcQ?start=45";
            string id2 = WebUIBridge.Runtime.Media.WebUIMediaEngine.ExtractYouTubeId(url2);
            Assert.That(id2, Is.EqualTo("dQw4w9WgXcQ"));
        }

        [Test]
        public void WebUIRenderer_CSS_Margin_IndividualSides()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                p.test {
                    margin-top: 20px;
                    margin-right: 15px;
                    margin-bottom: 25px;
                    margin-left: 10px;
                }
                </style>
                </head>
                <body>
                <p id=""p1"" class=""test"">Test Margins</p>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var pElem = doc.GetElementById("p1");
            var pVe = renderer.NodeToVeMap[pElem];

            Assert.That(pVe.style.marginTop.value.value, Is.EqualTo(20f));
            Assert.That(pVe.style.marginRight.value.value, Is.EqualTo(15f));
            Assert.That(pVe.style.marginBottom.value.value, Is.EqualTo(25f));
            Assert.That(pVe.style.marginLeft.value.value, Is.EqualTo(10f));
        }

        [Test]
        public void WebUIRenderer_CSS_Margin_Shorthand_FourValues()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                div.ex4 {
                    margin: 25px 50px 75px 100px;
                }
                </style>
                </head>
                <body>
                <div id=""d1"" class=""ex4"">Four values margin</div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var dElem = doc.GetElementById("d1");
            var dVe = renderer.NodeToVeMap[dElem];

            Assert.That(dVe.style.marginTop.value.value, Is.EqualTo(25f));
            Assert.That(dVe.style.marginRight.value.value, Is.EqualTo(50f));
            Assert.That(dVe.style.marginBottom.value.value, Is.EqualTo(75f));
            Assert.That(dVe.style.marginLeft.value.value, Is.EqualTo(100f));
        }

        [Test]
        public void WebUIRenderer_CSS_Margin_Shorthand_OneTwoThreeValues()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                #one { margin: 20px; }
                #two { margin: 10px 30px; }
                #three { margin: 15px 25px 35px; }
                </style>
                </head>
                <body>
                <div id=""one"">One</div>
                <div id=""two"">Two</div>
                <div id=""three"">Three</div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var v1 = renderer.NodeToVeMap[doc.GetElementById("one")];
            Assert.That(v1.style.marginTop.value.value, Is.EqualTo(20f));
            Assert.That(v1.style.marginRight.value.value, Is.EqualTo(20f));
            Assert.That(v1.style.marginBottom.value.value, Is.EqualTo(20f));
            Assert.That(v1.style.marginLeft.value.value, Is.EqualTo(20f));

            var v2 = renderer.NodeToVeMap[doc.GetElementById("two")];
            Assert.That(v2.style.marginTop.value.value, Is.EqualTo(10f));
            Assert.That(v2.style.marginRight.value.value, Is.EqualTo(30f));
            Assert.That(v2.style.marginBottom.value.value, Is.EqualTo(10f));
            Assert.That(v2.style.marginLeft.value.value, Is.EqualTo(30f));

            var v3 = renderer.NodeToVeMap[doc.GetElementById("three")];
            Assert.That(v3.style.marginTop.value.value, Is.EqualTo(15f));
            Assert.That(v3.style.marginRight.value.value, Is.EqualTo(25f));
            Assert.That(v3.style.marginBottom.value.value, Is.EqualTo(35f));
            Assert.That(v3.style.marginLeft.value.value, Is.EqualTo(25f));
        }

        [Test]
        public void WebUIRenderer_CSS_Margin_Auto_Centering()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                #centered {
                    width: 300px;
                    margin: auto;
                }
                #zeroAuto {
                    width: 250px;
                    margin: 0 auto;
                }
                </style>
                </head>
                <body>
                <div id=""centered"">Centered Div</div>
                <div id=""zeroAuto"">Zero Auto Div</div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var v1 = renderer.NodeToVeMap[doc.GetElementById("centered")];
            Assert.That(v1.style.alignSelf.value, Is.EqualTo(Align.Center));

            var v2 = renderer.NodeToVeMap[doc.GetElementById("zeroAuto")];
            Assert.That(v2.style.alignSelf.value, Is.EqualTo(Align.Center));
            Assert.That(v2.style.marginTop.value.value, Is.EqualTo(0f));
            Assert.That(v2.style.marginBottom.value.value, Is.EqualTo(0f));
        }

        [Test]
        public void WebUIRenderer_CSS_Margin_Inherit_Value()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                div.container {
                    margin-left: 50px;
                    margin-top: 30px;
                }
                p.ex1 {
                    margin-left: inherit;
                    margin-top: inherit;
                }
                </style>
                </head>
                <body>
                <div class=""container"">
                    <p id=""pInherit"" class=""ex1"">Inherited margin</p>
                </div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var pVe = renderer.NodeToVeMap[doc.GetElementById("pInherit")];
            Assert.That(pVe.style.marginLeft.value.value, Is.EqualTo(50f));
            Assert.That(pVe.style.marginTop.value.value, Is.EqualTo(30f));
        }

        [Test]
        public void WebUIRenderer_CSS_Padding_IndividualSides()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                p.test {
                    padding-top: 20px;
                    padding-right: 15px;
                    padding-bottom: 25px;
                    padding-left: 10px;
                }
                </style>
                </head>
                <body>
                <p id=""p1"" class=""test"">Test Padding</p>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var pVe = renderer.NodeToVeMap[doc.GetElementById("p1")];
            Assert.That(pVe.style.paddingTop.value.value, Is.EqualTo(20f));
            Assert.That(pVe.style.paddingRight.value.value, Is.EqualTo(15f));
            Assert.That(pVe.style.paddingBottom.value.value, Is.EqualTo(25f));
            Assert.That(pVe.style.paddingLeft.value.value, Is.EqualTo(10f));
        }

        [Test]
        public void WebUIRenderer_CSS_Padding_Shorthand_FourValues()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                div.ex4 {
                    padding: 25px 50px 75px 100px;
                }
                </style>
                </head>
                <body>
                <div id=""d1"" class=""ex4"">Four values padding</div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var dVe = renderer.NodeToVeMap[doc.GetElementById("d1")];
            Assert.That(dVe.style.paddingTop.value.value, Is.EqualTo(25f));
            Assert.That(dVe.style.paddingRight.value.value, Is.EqualTo(50f));
            Assert.That(dVe.style.paddingBottom.value.value, Is.EqualTo(75f));
            Assert.That(dVe.style.paddingLeft.value.value, Is.EqualTo(100f));
        }

        [Test]
        public void WebUIRenderer_CSS_Padding_Shorthand_OneTwoThreeValues()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                #one { padding: 20px; }
                #two { padding: 10px 30px; }
                #three { padding: 15px 25px 35px; }
                </style>
                </head>
                <body>
                <div id=""one"">One</div>
                <div id=""two"">Two</div>
                <div id=""three"">Three</div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var v1 = renderer.NodeToVeMap[doc.GetElementById("one")];
            Assert.That(v1.style.paddingTop.value.value, Is.EqualTo(20f));
            Assert.That(v1.style.paddingRight.value.value, Is.EqualTo(20f));
            Assert.That(v1.style.paddingBottom.value.value, Is.EqualTo(20f));
            Assert.That(v1.style.paddingLeft.value.value, Is.EqualTo(20f));

            var v2 = renderer.NodeToVeMap[doc.GetElementById("two")];
            Assert.That(v2.style.paddingTop.value.value, Is.EqualTo(10f));
            Assert.That(v2.style.paddingRight.value.value, Is.EqualTo(30f));
            Assert.That(v2.style.paddingBottom.value.value, Is.EqualTo(10f));
            Assert.That(v2.style.paddingLeft.value.value, Is.EqualTo(30f));

            var v3 = renderer.NodeToVeMap[doc.GetElementById("three")];
            Assert.That(v3.style.paddingTop.value.value, Is.EqualTo(15f));
            Assert.That(v3.style.paddingRight.value.value, Is.EqualTo(25f));
            Assert.That(v3.style.paddingBottom.value.value, Is.EqualTo(35f));
            Assert.That(v3.style.paddingLeft.value.value, Is.EqualTo(25f));
        }

        [Test]
        public void WebUIRenderer_CSS_Padding_Inherit_Value()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                div.container {
                    padding-left: 50px;
                    padding-top: 30px;
                }
                p.ex1 {
                    padding-left: inherit;
                    padding-top: inherit;
                }
                </style>
                </head>
                <body>
                <div class=""container"">
                    <p id=""pInherit"" class=""ex1"">Inherited padding</p>
                </div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var pVe = renderer.NodeToVeMap[doc.GetElementById("pInherit")];
            Assert.That(pVe.style.paddingLeft.value.value, Is.EqualTo(50f));
            Assert.That(pVe.style.paddingTop.value.value, Is.EqualTo(30f));
        }

        [Test]
        public void WebUIRenderer_CSS_BoxSizing_ContentBox_And_BorderBox()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                .div1 {
                    width: 300px;
                    height: 100px;
                    border: 1px solid blue;
                    box-sizing: content-box;
                }
                .div2 {
                    width: 300px;
                    height: 100px;
                    padding: 50px;
                    border: 1px solid red;
                    box-sizing: border-box;
                }
                .div3 {
                    width: 300px;
                    height: 100px;
                    padding: 50px;
                    border: 1px solid green;
                    box-sizing: content-box;
                }
                </style>
                </head>
                <body>
                <div id=""d1"" class=""div1"">Content box no padding</div>
                <div id=""d2"" class=""div2"">Border box with padding</div>
                <div id=""d3"" class=""div3"">Content box with padding</div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var v1 = renderer.NodeToVeMap[doc.GetElementById("d1")];
            var v2 = renderer.NodeToVeMap[doc.GetElementById("d2")];
            var v3 = renderer.NodeToVeMap[doc.GetElementById("d3")];

            // .div1: width 300 + border 2 = 302px, height 100 + border 2 = 102px
            Assert.That(v1.style.width.value.value, Is.EqualTo(302f));
            Assert.That(v1.style.height.value.value, Is.EqualTo(102f));

            // .div2: border-box keeps total width at 300px, height at 100px
            Assert.That(v2.style.width.value.value, Is.EqualTo(300f));
            Assert.That(v2.style.height.value.value, Is.EqualTo(100f));

            // .div3: content-box: width 300 + padding (50+50) + border (1+1) = 402px, height 100 + padding (50+50) + border (1+1) = 202px
            Assert.That(v3.style.width.value.value, Is.EqualTo(402f));
            Assert.That(v3.style.height.value.value, Is.EqualTo(202f));
        }

        [Test]
        public void WebUIRenderer_CSS_Height_And_Width_Lengths_And_Percentages()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                div.ex1 {
                    height: 200px;
                    width: 50%;
                    background-color: powderblue;
                }
                div.ex2 {
                    height: 100px;
                    width: 500px;
                    background-color: yellow;
                }
                </style>
                </head>
                <body>
                <div id=""d1"" class=""ex1"">50% width and 200px height</div>
                <div id=""d2"" class=""ex2"">500px width and 100px height</div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var v1 = renderer.NodeToVeMap[doc.GetElementById("d1")];
            Assert.That(v1.style.height.value.value, Is.EqualTo(200f));
            Assert.That(v1.style.width.value.unit, Is.EqualTo(LengthUnit.Percent));
            Assert.That(v1.style.width.value.value, Is.EqualTo(50f));

            var v2 = renderer.NodeToVeMap[doc.GetElementById("d2")];
            Assert.That(v2.style.height.value.value, Is.EqualTo(100f));
            Assert.That(v2.style.width.value.value, Is.EqualTo(500f));
        }

        [Test]
        public void WebUIRenderer_CSS_Height_And_Width_Auto_And_Initial()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                div.autoBox {
                    width: auto;
                    height: auto;
                }
                div.initBox {
                    width: initial;
                    height: initial;
                }
                </style>
                </head>
                <body>
                <div id=""a1"" class=""autoBox"">Auto</div>
                <div id=""i1"" class=""initBox"">Initial</div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var a1 = renderer.NodeToVeMap[doc.GetElementById("a1")];
            Assert.That(a1.style.width.keyword, Is.EqualTo(StyleKeyword.Auto));
            Assert.That(a1.style.height.keyword, Is.EqualTo(StyleKeyword.Auto));

            var i1 = renderer.NodeToVeMap[doc.GetElementById("i1")];
            Assert.That(i1.style.width.keyword, Is.EqualTo(StyleKeyword.Auto));
            Assert.That(i1.style.height.keyword, Is.EqualTo(StyleKeyword.Auto));
        }

        [Test]
        public void WebUIRenderer_CSS_Height_And_Width_Inherit()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                div.parent {
                    width: 450px;
                    height: 250px;
                }
                div.child {
                    width: inherit;
                    height: inherit;
                }
                </style>
                </head>
                <body>
                <div class=""parent"">
                    <div id=""c1"" class=""child"">Inherited width/height</div>
                </div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var c1 = renderer.NodeToVeMap[doc.GetElementById("c1")];
            Assert.That(c1.style.width.value.value, Is.EqualTo(450f));
            Assert.That(c1.style.height.value.value, Is.EqualTo(250f));
        }

        [Test]
        public void WebUIRenderer_CSS_MaxWidth_And_MaxHeight()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                div.ex1 {
                    max-width: 500px;
                    max-height: 300px;
                    height: 100px;
                    background-color: powderblue;
                }
                div.ex2 {
                    max-width: none;
                    max-height: none;
                }
                </style>
                </head>
                <body>
                <div id=""d1"" class=""ex1"">Max dimensions test</div>
                <div id=""d2"" class=""ex2"">None max dimensions test</div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var v1 = renderer.NodeToVeMap[doc.GetElementById("d1")];
            Assert.That(v1.style.maxWidth.value.value, Is.EqualTo(500f));
            Assert.That(v1.style.maxHeight.value.value, Is.EqualTo(300f));

            var v2 = renderer.NodeToVeMap[doc.GetElementById("d2")];
            Assert.That(v2.style.maxWidth.keyword, Is.EqualTo(StyleKeyword.None));
            Assert.That(v2.style.maxHeight.keyword, Is.EqualTo(StyleKeyword.None));
        }

        [Test]
        public void WebUIRenderer_CSS_MinWidth_And_MinHeight()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                div.ex1 {
                    min-width: 200px;
                    min-height: 100px;
                }
                div.ex2 {
                    min-width: 50%;
                    min-height: 25%;
                }
                </style>
                </head>
                <body>
                <div id=""d1"" class=""ex1"">Min dimensions px</div>
                <div id=""d2"" class=""ex2"">Min dimensions %</div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var v1 = renderer.NodeToVeMap[doc.GetElementById("d1")];
            Assert.That(v1.style.minWidth.value.value, Is.EqualTo(200f));
            Assert.That(v1.style.minHeight.value.value, Is.EqualTo(100f));

            var v2 = renderer.NodeToVeMap[doc.GetElementById("d2")];
            Assert.That(v2.style.minWidth.value.unit, Is.EqualTo(LengthUnit.Percent));
            Assert.That(v2.style.minWidth.value.value, Is.EqualTo(50f));
            Assert.That(v2.style.minHeight.value.unit, Is.EqualTo(LengthUnit.Percent));
            Assert.That(v2.style.minHeight.value.value, Is.EqualTo(25f));
        }

        [Test]
        public void WebUIRenderer_CSS_BoxModel_Calculation_Content_Padding_Border_Margin()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                div.box {
                    width: 320px;
                    height: 100px;
                    padding: 10px;
                    border: 5px solid gray;
                    margin: 20px;
                    box-sizing: content-box;
                }
                </style>
                </head>
                <body>
                <div id=""myBox"" class=""box"">The CSS Box Model</div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var elem = doc.GetElementById("myBox");
            var ve = renderer.NodeToVeMap[elem];

            // 1. Content width = 320, padding = 10+10 = 20, border = 5+5 = 10 -> Rendered element width = 350px
            Assert.That(ve.style.width.value.value, Is.EqualTo(350f));
            Assert.That(ve.style.height.value.value, Is.EqualTo(130f));

            // 2. Padding
            Assert.That(ve.style.paddingTop.value.value, Is.EqualTo(10f));
            Assert.That(ve.style.paddingRight.value.value, Is.EqualTo(10f));
            Assert.That(ve.style.paddingBottom.value.value, Is.EqualTo(10f));
            Assert.That(ve.style.paddingLeft.value.value, Is.EqualTo(10f));

            // 3. Border
            Assert.That(ve.style.borderTopWidth.value, Is.EqualTo(5f));
            Assert.That(ve.style.borderRightWidth.value, Is.EqualTo(5f));
            Assert.That(ve.style.borderBottomWidth.value, Is.EqualTo(5f));
            Assert.That(ve.style.borderLeftWidth.value, Is.EqualTo(5f));

            // 4. Margin
            Assert.That(ve.style.marginTop.value.value, Is.EqualTo(20f));
            Assert.That(ve.style.marginRight.value.value, Is.EqualTo(20f));
            Assert.That(ve.style.marginBottom.value.value, Is.EqualTo(20f));
            Assert.That(ve.style.marginLeft.value.value, Is.EqualTo(20f));

            // 5. Box Model Geometry Metrics
            Assert.That(elem.OffsetWidth, Is.EqualTo(350f));
            Assert.That(elem.OffsetHeight, Is.EqualTo(130f));
            Assert.That(elem.ClientWidth, Is.EqualTo(340f)); // 350 - 10 (borders) = 340
            Assert.That(elem.ClientHeight, Is.EqualTo(120f)); // 130 - 10 (borders) = 120
            Assert.That(elem.ClientTop, Is.EqualTo(5f));
            Assert.That(elem.ClientLeft, Is.EqualTo(5f));
        }

        [Test]
        public void WebUIRenderer_CSS_BoxModel_JavaScript_DOM_Access()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                #box {
                    width: 200px;
                    height: 80px;
                    padding: 15px;
                    border: 4px solid black;
                    margin: 10px;
                }
                </style>
                </head>
                <body>
                <div id=""box"">Box</div>
                <div id=""out""></div>
                <script>
                    var b = document.getElementById('box');
                    var out = document.getElementById('out');
                    out.innerHTML = b.offsetWidth + ',' + b.clientWidth + ',' + b.clientTop;
                </script>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            using (var jsEngine = new WebUIBridge.Runtime.JavaScript.JintJavaScriptRuntime(doc))
            {
                jsEngine.ExecuteScript(@"
                    var b = document.getElementById('box');
                    var out = document.getElementById('out');
                    out.innerHTML = b.offsetWidth + ',' + b.clientWidth + ',' + b.clientTop;
                ");
            }

            var outElem = doc.GetElementById("out");
            // offsetWidth = 200 + 30 + 8 = 238, clientWidth = 238 - 8 = 230, clientTop = 4
            Assert.That(outElem.InnerHTML, Is.EqualTo("238,230,4"));
        }

        [Test]
        public void WebUIRenderer_CSS_Outline_Shorthand_And_Properties()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                p.test {
                    width: 200px;
                    height: 50px;
                    border: 2px solid black;
                    outline: 5px solid #00FF00;
                    outline-offset: 15px;
                }
                </style>
                </head>
                <body>
                <p id=""p1"" class=""test"">Outline paragraph</p>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var elem = doc.GetElementById("p1");
            var ve = renderer.NodeToVeMap[elem];

            var data = WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(ve);
            Assert.That(data.HasOutline, Is.True);
            Assert.That(data.Width, Is.EqualTo(5f));
            Assert.That(data.Style, Is.EqualTo("solid"));
            Assert.That(data.Offset, Is.EqualTo(15f));
            Assert.That(data.Color.g, Is.GreaterThan(0.9f));

            // Outline differs from borders! Outline DOES NOT affect element dimensions!
            // content 200 + border 4 = 204px (outline of 5px + offset 15px does NOT expand width)
            Assert.That(ve.style.width.value.value, Is.EqualTo(204f));
            Assert.That(elem.OffsetWidth, Is.EqualTo(204f));
        }

        [Test]
        public void WebUIRenderer_CSS_Outline_Styles_And_Keywords()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                #d1 {
                    outline-style: dotted;
                    outline-width: thick;
                    outline-color: #FF0000;
                }
                #d2 {
                    outline-style: double;
                    outline-width: thin;
                    outline-color: #0000FF;
                }
                #d3 {
                    outline: medium groove yellow;
                }
                </style>
                </head>
                <body>
                <div id=""d1"">Dotted</div>
                <div id=""d2"">Double</div>
                <div id=""d3"">Groove</div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var v1 = renderer.NodeToVeMap[doc.GetElementById("d1")];
            var data1 = WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(v1);
            Assert.That(data1.Style, Is.EqualTo("dotted"));
            Assert.That(data1.Width, Is.EqualTo(5f)); // thick = 5px
            Assert.That(data1.Color.r, Is.GreaterThan(0.9f));

            var v2 = renderer.NodeToVeMap[doc.GetElementById("d2")];
            var data2 = WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(v2);
            Assert.That(data2.Style, Is.EqualTo("double"));
            Assert.That(data2.Width, Is.EqualTo(1f)); // thin = 1px
            Assert.That(data2.Color.b, Is.GreaterThan(0.9f));

            var v3 = renderer.NodeToVeMap[doc.GetElementById("d3")];
            var data3 = WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(v3);
            Assert.That(data3.Style, Is.EqualTo("groove"));
            Assert.That(data3.Width, Is.EqualTo(3f)); // medium = 3px
        }

        [Test]
        public void WebUIRenderer_CSS_Outline_With_Rounded_Corners()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                #rounded {
                    width: 150px;
                    height: 80px;
                    border: 2px solid black;
                    border-radius: 10px;
                    outline: 4px solid red;
                    outline-offset: 5px;
                }
                </style>
                </head>
                <body>
                <div id=""rounded"">Rounded Outline</div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var elem = doc.GetElementById("rounded");
            var ve = renderer.NodeToVeMap[elem];

            Assert.That(ve.style.borderTopLeftRadius.value.value, Is.EqualTo(10f));
            var data = WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(ve);
            Assert.That(data.HasOutline, Is.True);
            Assert.That(data.Width, Is.EqualTo(4f));
            Assert.That(data.Offset, Is.EqualTo(5f));
            Assert.That(data.Style, Is.EqualTo("solid"));
        }

        [Test]
        public void WebUIRenderer_CSS_Outline_Color_Invert_And_Formats()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                #c1 {
                    background-color: #000000;
                    outline-color: invert;
                    outline-style: solid;
                    outline-width: 2px;
                }
                #c2 {
                    outline: solid 4px rgb(255, 0, 0);
                }
                #c3 {
                    outline: 3px dashed hsl(120, 100%, 50%);
                }
                </style>
                </head>
                <body>
                <div id=""c1"">Invert</div>
                <div id=""c2"">RGB</div>
                <div id=""c3"">HSL</div>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var v1 = renderer.NodeToVeMap[doc.GetElementById("c1")];
            var data1 = WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(v1);
            Assert.That(data1.Color.r, Is.EqualTo(1f)); // inverted from black -> white
            Assert.That(data1.Color.g, Is.EqualTo(1f));
            Assert.That(data1.Color.b, Is.EqualTo(1f));

            var v2 = renderer.NodeToVeMap[doc.GetElementById("c2")];
            var data2 = WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(v2);
            Assert.That(data2.Color.r, Is.EqualTo(1f));
            Assert.That(data2.Width, Is.EqualTo(4f));

            var v3 = renderer.NodeToVeMap[doc.GetElementById("c3")];
            var data3 = WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(v3);
            Assert.That(data3.Color.g, Is.EqualTo(1f));
            Assert.That(data3.Style, Is.EqualTo("dashed"));
        }

        [Test]
        public void WebUIRenderer_CSS_Outline_Shorthand_Showcase_Scenario()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                p {
                  border: 1px solid black;
                  padding: 5px;
                }
                p.ex1 {
                  outline: dashed;
                  border-radius: 8px;
                }
                p.ex2 {
                  outline: dotted red;
                  border-radius: 5px;
                }
                p.ex3 {
                  outline: 7px solid yellow;
                  border-radius: 5px;
                }
                p.ex4 {
                  outline: thick ridge pink;
                  border-radius: 8px;
                }
                p.ex5 {
                  outline: thick solid green;
                  border-radius: 10px;
                }
                </style>
                </head>
                <body>
                <h2>The outline shorthand Property</h2>
                <p class=""ex1"">A dashed outline.</p>
                <p class=""ex2"">A dotted red outline.</p>
                <p class=""ex3"">A 7px solid yellow outline.</p>
                <p class=""ex4"">A thick ridge pink outline.</p>
                <p class=""ex5"">A thick solid green outline.</p>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var ex1 = renderer.NodeToVeMap[doc.Body.QuerySelector(".ex1")];
            var d1 = WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(ex1);
            Assert.That(d1.Style, Is.EqualTo("dashed"));
            Assert.That(d1.Width, Is.EqualTo(3f)); // medium = 3px
            Assert.That(ex1.style.borderTopLeftRadius.value.value, Is.EqualTo(8f));

            var ex2 = renderer.NodeToVeMap[doc.Body.QuerySelector(".ex2")];
            var d2 = WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(ex2);
            Assert.That(d2.Style, Is.EqualTo("dotted"));
            Assert.That(d2.Color.r, Is.GreaterThan(0.9f));
            Assert.That(ex2.style.borderTopLeftRadius.value.value, Is.EqualTo(5f));

            var ex3 = renderer.NodeToVeMap[doc.Body.QuerySelector(".ex3")];
            var d3 = WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(ex3);
            Assert.That(d3.Style, Is.EqualTo("solid"));
            Assert.That(d3.Width, Is.EqualTo(7f));
            Assert.That(d3.Color.r, Is.GreaterThan(0.9f));
            Assert.That(d3.Color.g, Is.GreaterThan(0.9f));

            var ex4 = renderer.NodeToVeMap[doc.Body.QuerySelector(".ex4")];
            var d4 = WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(ex4);
            Assert.That(d4.Style, Is.EqualTo("ridge"));
            Assert.That(d4.Width, Is.EqualTo(5f)); // thick = 5px
            Assert.That(ex4.style.borderTopLeftRadius.value.value, Is.EqualTo(8f));

            var ex5 = renderer.NodeToVeMap[doc.Body.QuerySelector(".ex5")];
            var d5 = WebUIBridge.Runtime.Rendering.WebUICustomOutlineRenderer.GetOrCreateOutlineData(ex5);
            Assert.That(d5.Style, Is.EqualTo("solid"));
            Assert.That(d5.Width, Is.EqualTo(5f)); // thick = 5px
            Assert.That(d5.Color.g, Is.GreaterThan(0.4f));
            Assert.That(ex5.style.borderTopLeftRadius.value.value, Is.EqualTo(10f));
        }

        [Test]
        public void WebUIRenderer_CSS_Text_Color_And_Background_Color()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                body {
                  background-color: lightgrey;
                  color: blue;
                }
                h1 {
                  background-color: black;
                  color: white;
                }
                div {
                  background-color: blue;
                  color: white;
                }
                p.inherited {
                  font-size: 14px;
                }
                </style>
                </head>
                <body>
                <h1>Header text</h1>
                <div>Div text</div>
                <p class=""inherited"">Inherited blue text</p>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var bodyVe = renderer.NodeToVeMap[doc.Body];
            Assert.That(bodyVe.style.color.value.b, Is.GreaterThan(0.9f)); // blue

            var h1Ve = renderer.NodeToVeMap[doc.Body.QuerySelector("h1")];
            Assert.That(h1Ve.style.backgroundColor.value.r, Is.EqualTo(0f)); // black
            Assert.That(h1Ve.style.color.value.r, Is.EqualTo(1f)); // white

            var divVe = renderer.NodeToVeMap[doc.Body.QuerySelector("div")];
            Assert.That(divVe.style.backgroundColor.value.b, Is.GreaterThan(0.9f)); // blue
            Assert.That(divVe.style.color.value.r, Is.EqualTo(1f)); // white

            var pVe = renderer.NodeToVeMap[doc.Body.QuerySelector("p.inherited")];
            Assert.That(pVe.style.color.value.b, Is.GreaterThan(0.9f)); // inherited blue from body
        }

        [Test]
        public void WebUIRenderer_CSS_Text_Alignment_And_Direction()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                h1 { text-align: center; }
                h2 { text-align: left; }
                h3 { text-align: right; }
                p.last-right { text-align-last: right; }
                p.rtl-box { direction: rtl; unicode-bidi: bidi-override; }
                img.sub-img { vertical-align: sub; }
                img.super-img { vertical-align: super; }
                </style>
                </head>
                <body>
                <h1>Center</h1>
                <h2>Left</h2>
                <h3>Right</h3>
                <p class=""last-right"">Last line right</p>
                <p class=""rtl-box"">Hello</p>
                <img class=""sub-img"" src=""test.png"" />
                <img class=""super-img"" src=""test2.png"" />
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var h1 = renderer.NodeToVeMap[doc.Body.QuerySelector("h1")];
            Assert.That(h1.style.unityTextAlign.value, Is.EqualTo(TextAnchor.MiddleCenter));

            var h2 = renderer.NodeToVeMap[doc.Body.QuerySelector("h2")];
            Assert.That(h2.style.unityTextAlign.value, Is.EqualTo(TextAnchor.MiddleLeft));

            var h3 = renderer.NodeToVeMap[doc.Body.QuerySelector("h3")];
            Assert.That(h3.style.unityTextAlign.value, Is.EqualTo(TextAnchor.MiddleRight));

            var pLast = renderer.NodeToVeMap[doc.Body.QuerySelector("p.last-right")];
            Assert.That(pLast.style.unityTextAlign.value, Is.EqualTo(TextAnchor.MiddleRight));

            var pRtl = doc.Body.QuerySelector("p.rtl-box");
            var pRtlVe = renderer.NodeToVeMap[pRtl];
            Assert.That(pRtlVe.style.flexDirection.value, Is.EqualTo(FlexDirection.RowReverse));

            var subImg = renderer.NodeToVeMap[doc.Body.QuerySelector("img.sub-img")];
            Assert.That(subImg.style.alignSelf.value, Is.EqualTo(Align.FlexEnd));

            var superImg = renderer.NodeToVeMap[doc.Body.QuerySelector("img.super-img")];
            Assert.That(superImg.style.alignSelf.value, Is.EqualTo(Align.FlexStart));
        }

        [Test]
        public void WebUIRenderer_CSS_Text_Decoration_Lines_And_Colors()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                h1 {
                  text-decoration-line: overline;
                  text-decoration-color: red;
                }
                h2 {
                  text-decoration-line: line-through;
                  text-decoration-color: blue;
                }
                h3 {
                  text-decoration-line: underline;
                  text-decoration-color: green;
                }
                p.multi {
                  text-decoration-line: overline underline;
                  text-decoration-color: purple;
                }
                span.shorthand {
                  text-decoration: underline overline dotted blue 2px;
                }
                </style>
                </head>
                <body>
                <h1>Overline</h1>
                <h2>Line-through</h2>
                <h3>Underline</h3>
                <p class=""multi"">Multi line</p>
                <span class=""shorthand"">Shorthand</span>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var h1 = renderer.NodeToVeMap[doc.Body.QuerySelector("h1")];
            Assert.That(h1.style.borderTopWidth.value, Is.GreaterThan(0f));
            Assert.That(h1.style.borderTopColor.value.r, Is.GreaterThan(0.9f));

            var h2 = renderer.NodeToVeMap[doc.Body.QuerySelector("h2")];
            if (h2 is Label lH2) Assert.That(lH2.text, Does.Contain("<s>"));

            var h3 = renderer.NodeToVeMap[doc.Body.QuerySelector("h3")];
            Assert.That(h3.style.borderBottomWidth.value, Is.GreaterThan(0f));
            Assert.That(h3.style.borderBottomColor.value.g, Is.GreaterThan(0.4f));

            var pMulti = renderer.NodeToVeMap[doc.Body.QuerySelector("p.multi")];
            Assert.That(pMulti.style.borderTopWidth.value, Is.GreaterThan(0f));
            Assert.That(pMulti.style.borderBottomWidth.value, Is.GreaterThan(0f));

            var spanShort = renderer.NodeToVeMap[doc.Body.QuerySelector("span.shorthand")];
            Assert.That(spanShort.style.borderTopWidth.value, Is.EqualTo(2f));
            Assert.That(spanShort.style.borderBottomWidth.value, Is.EqualTo(2f));
            Assert.That(spanShort.style.borderBottomColor.value.b, Is.GreaterThan(0.9f));
        }

        [Test]
        public void WebUIRenderer_CSS_Text_Formatting_Advanced()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                #t1 { text-transform: uppercase; letter-spacing: 2px; }
                #t2 { text-transform: capitalize; word-spacing: 4px; }
                #t3 { text-transform: lowercase; line-height: 1.5; }
                #t4 { text-overflow: ellipsis; white-space: nowrap; }
                #t5 { text-indent: 25px; }
                </style>
                </head>
                <body>
                <p id=""t1"">hello world</p>
                <p id=""t2"">hello world</p>
                <p id=""t3"">HELLO WORLD</p>
                <p id=""t4"">Long text overflowing ellipsis</p>
                <p id=""t5"">Indented text</p>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var v1 = renderer.NodeToVeMap[doc.GetElementById("t1")];
            if (v1 is Label l1) Assert.That(l1.text, Does.Contain("HELLO WORLD"));
            Assert.That(v1.style.letterSpacing.value.value, Is.EqualTo(2f));

            var v2 = renderer.NodeToVeMap[doc.GetElementById("t2")];
            if (v2 is Label l2) Assert.That(l2.text, Does.Contain("Hello World"));
            Assert.That(v2.style.wordSpacing.value.value, Is.EqualTo(4f));

            var v3 = renderer.NodeToVeMap[doc.GetElementById("t3")];
            if (v3 is Label l3) Assert.That(l3.text, Does.Contain("hello world"));
            Assert.That(v3.style.unityParagraphSpacing.value, Is.EqualTo(1.5f));

            var v4 = renderer.NodeToVeMap[doc.GetElementById("t4")];
            Assert.That(v4.style.textOverflow.value, Is.EqualTo(TextOverflow.Ellipsis));
            Assert.That(v4.style.whiteSpace.value, Is.EqualTo(WhiteSpace.NoWrap));

            var v5 = renderer.NodeToVeMap[doc.GetElementById("t5")];
            Assert.That(v5.style.paddingLeft.value.value, Is.EqualTo(25f));
        }

        [Test]
        public void WebUIRenderer_CSS_Text_Decoration_Styles_Solid_Double_Dotted_Dashed_Wavy()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                h1 {
                  text-decoration-line: underline;
                  text-decoration-style: solid;
                }
                h2 {
                  text-decoration-line: underline;
                  text-decoration-style: double;
                }
                h3 {
                  text-decoration-line: underline;
                  text-decoration-style: dotted;
                }
                p.ex1 {
                  text-decoration-line: underline;
                  text-decoration-style: dashed;
                }
                p.ex2 {
                  text-decoration-line: underline;
                  text-decoration-style: wavy;
                }
                p.ex3 {
                  text-decoration-line: underline;
                  text-decoration-color: red;
                  text-decoration-style: wavy;
                }
                </style>
                </head>
                <body>
                <h1>Solid underline</h1>
                <h2>Double underline</h2>
                <h3>Dotted underline</h3>
                <p class=""ex1"">Dashed underline</p>
                <p class=""ex2"">Wavy underline</p>
                <p class=""ex3"">Red wavy underline</p>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var h1 = renderer.NodeToVeMap[doc.Body.QuerySelector("h1")];
            Assert.That(h1.style.borderBottomWidth.value, Is.GreaterThan(0f));

            var h2 = renderer.NodeToVeMap[doc.Body.QuerySelector("h2")];
            var bd2 = WebUIBridge.Runtime.Rendering.WebUICustomBorderRenderer.GetBorderData(h2);
            Assert.That(bd2.BottomStyle, Is.EqualTo("double"));

            var h3 = renderer.NodeToVeMap[doc.Body.QuerySelector("h3")];
            var bd3 = WebUIBridge.Runtime.Rendering.WebUICustomBorderRenderer.GetBorderData(h3);
            Assert.That(bd3.BottomStyle, Is.EqualTo("dotted"));

            var ex1 = renderer.NodeToVeMap[doc.Body.QuerySelector("p.ex1")];
            var bdEx1 = WebUIBridge.Runtime.Rendering.WebUICustomBorderRenderer.GetBorderData(ex1);
            Assert.That(bdEx1.BottomStyle, Is.EqualTo("dashed"));

            var ex2 = renderer.NodeToVeMap[doc.Body.QuerySelector("p.ex2")];
            var bdEx2 = WebUIBridge.Runtime.Rendering.WebUICustomBorderRenderer.GetBorderData(ex2);
            Assert.That(bdEx2.BottomStyle, Is.EqualTo("wavy"));

            var ex3 = renderer.NodeToVeMap[doc.Body.QuerySelector("p.ex3")];
            var bdEx3 = WebUIBridge.Runtime.Rendering.WebUICustomBorderRenderer.GetBorderData(ex3);
            Assert.That(bdEx3.BottomStyle, Is.EqualTo("wavy"));
            Assert.That(ex3.style.borderBottomColor.value.r, Is.GreaterThan(0.9f));
        }

        [Test]
        public void WebUIRenderer_CSS_Text_Decoration_Thickness_Auto_Pixels_Percentage()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                h1 {
                  text-decoration-line: underline;
                  text-decoration-thickness: auto;
                }
                h2 {
                  text-decoration-line: underline;
                  text-decoration-thickness: 5px;
                }
                h3 {
                  font-size: 20px;
                  text-decoration-line: underline;
                  text-decoration-thickness: 25%;
                }
                p {
                  text-decoration-line: underline;
                  text-decoration-color: red;
                  text-decoration-style: double;
                  text-decoration-thickness: 5px;
                }
                </style>
                </head>
                <body>
                <h1>Auto</h1>
                <h2>5px</h2>
                <h3>25%</h3>
                <p>Combined</p>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var h1 = renderer.NodeToVeMap[doc.Body.QuerySelector("h1")];
            Assert.That(h1.style.borderBottomWidth.value, Is.EqualTo(1f));

            var h2 = renderer.NodeToVeMap[doc.Body.QuerySelector("h2")];
            Assert.That(h2.style.borderBottomWidth.value, Is.EqualTo(5f));

            var h3 = renderer.NodeToVeMap[doc.Body.QuerySelector("h3")];
            Assert.That(h3.style.borderBottomWidth.value, Is.EqualTo(5f)); // 25% of 20px = 5px

            var p = renderer.NodeToVeMap[doc.Body.QuerySelector("p")];
            Assert.That(p.style.borderBottomWidth.value, Is.EqualTo(5f));
            Assert.That(p.style.borderBottomColor.value.r, Is.GreaterThan(0.9f));
            var bdP = WebUIBridge.Runtime.Rendering.WebUICustomBorderRenderer.GetBorderData(p);
            Assert.That(bdP.BottomStyle, Is.EqualTo("double"));
        }

        [Test]
        public void WebUIRenderer_CSS_Text_Decoration_Shorthand_And_Links()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                h1 { text-decoration: underline; }
                h2 { text-decoration: underline red; }
                h3 { text-decoration: underline red double; }
                p { text-decoration: underline red double 5px; }
                a.no-underline { text-decoration: none; }
                </style>
                </head>
                <body>
                <h1>Underline</h1>
                <h2>Underline red</h2>
                <h3>Underline red double</h3>
                <p>Underline red double 5px</p>
                <a id=""a1"" href=""#"" class=""no-underline"">No underline link</a>
                <a id=""a2"" href=""#"">Default link</a>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var h1 = renderer.NodeToVeMap[doc.Body.QuerySelector("h1")];
            Assert.That(h1.style.borderBottomWidth.value, Is.GreaterThan(0f));

            var h2 = renderer.NodeToVeMap[doc.Body.QuerySelector("h2")];
            Assert.That(h2.style.borderBottomWidth.value, Is.GreaterThan(0f));
            Assert.That(h2.style.borderBottomColor.value.r, Is.GreaterThan(0.9f));

            var h3 = renderer.NodeToVeMap[doc.Body.QuerySelector("h3")];
            Assert.That(h3.style.borderBottomWidth.value, Is.GreaterThan(0f));
            Assert.That(h3.style.borderBottomColor.value.r, Is.GreaterThan(0.9f));
            var bdH3 = WebUIBridge.Runtime.Rendering.WebUICustomBorderRenderer.GetBorderData(h3);
            Assert.That(bdH3.BottomStyle, Is.EqualTo("double"));

            var p = renderer.NodeToVeMap[doc.Body.QuerySelector("p")];
            Assert.That(p.style.borderBottomWidth.value, Is.EqualTo(5f));
            Assert.That(p.style.borderBottomColor.value.r, Is.GreaterThan(0.9f));
            var bdP = WebUIBridge.Runtime.Rendering.WebUICustomBorderRenderer.GetBorderData(p);
            Assert.That(bdP.BottomStyle, Is.EqualTo("double"));

            var a1 = renderer.NodeToVeMap[doc.GetElementById("a1")];
            Assert.That(a1.style.borderBottomWidth.value, Is.EqualTo(0f));
            if (a1 is Label lA1) Assert.That(lA1.text, Does.Not.Contain("<u>"));

            var a2 = renderer.NodeToVeMap[doc.GetElementById("a2")];
            if (a2 is Label lA2) Assert.That(lA2.text, Does.Contain("<u>"));
        }

        [Test]
        public void WebUIRenderer_CSS_Text_Transformation_Uppercase_Lowercase_Capitalize()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                p.uppercase { text-transform: uppercase; }
                p.lowercase { text-transform: lowercase; }
                p.capitalize { text-transform: capitalize; }
                </style>
                </head>
                <body>
                <p class=""uppercase"">This is some text.</p>
                <p class=""lowercase"">This is some text.</p>
                <p class=""capitalize"">This is some text.</p>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var pUpper = renderer.NodeToVeMap[doc.Body.QuerySelector("p.uppercase")];
            if (pUpper is Label lUp) Assert.That(lUp.text, Does.Contain("THIS IS SOME TEXT."));

            var pLower = renderer.NodeToVeMap[doc.Body.QuerySelector("p.lowercase")];
            if (pLower is Label lLow) Assert.That(lLow.text, Does.Contain("this is some text."));

            var pCap = renderer.NodeToVeMap[doc.Body.QuerySelector("p.capitalize")];
            if (pCap is Label lCap) Assert.That(lCap.text, Does.Contain("This Is Some Text."));
        }

        [Test]
        public void WebUIRenderer_CSS_Text_Spacing_Indent_Letter_Word_LineHeight_WhiteSpace()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                p.indent-pos { text-indent: 50px; }
                p.indent-neg { text-indent: -20px; }
                h1.ls-pos { letter-spacing: 5px; }
                h2.ls-neg { letter-spacing: -2px; }
                p.small-lh { line-height: 0.8; }
                p.big-lh { line-height: 1.8; }
                p.ws-pos { word-spacing: 10px; }
                p.ws-neg { word-spacing: -2px; }
                p.nowrap { white-space: nowrap; }
                </style>
                </head>
                <body>
                <p class=""indent-pos"">Indented positive</p>
                <p class=""indent-neg"">Indented negative</p>
                <h1 class=""ls-pos"">Letter spacing 5px</h1>
                <h2 class=""ls-neg"">Letter spacing -2px</h2>
                <p class=""small-lh"">Small line height</p>
                <p class=""big-lh"">Big line height</p>
                <p class=""ws-pos"">Word spacing 10px</p>
                <p class=""ws-neg"">Word spacing -2px</p>
                <p class=""nowrap"">No wrap paragraph text</p>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var pIndentPos = renderer.NodeToVeMap[doc.Body.QuerySelector("p.indent-pos")];
            Assert.That(pIndentPos.style.paddingLeft.value.value, Is.EqualTo(50f));

            var pIndentNeg = renderer.NodeToVeMap[doc.Body.QuerySelector("p.indent-neg")];
            Assert.That(pIndentNeg.style.marginLeft.value.value, Is.EqualTo(-20f));

            var h1Ls = renderer.NodeToVeMap[doc.Body.QuerySelector("h1.ls-pos")];
            Assert.That(h1Ls.style.letterSpacing.value.value, Is.EqualTo(5f));

            var h2Ls = renderer.NodeToVeMap[doc.Body.QuerySelector("h2.ls-neg")];
            Assert.That(h2Ls.style.letterSpacing.value.value, Is.EqualTo(-2f));

            var pSmallLh = renderer.NodeToVeMap[doc.Body.QuerySelector("p.small-lh")];
            Assert.That(pSmallLh.style.unityParagraphSpacing.value, Is.EqualTo(0.8f));

            var pBigLh = renderer.NodeToVeMap[doc.Body.QuerySelector("p.big-lh")];
            Assert.That(pBigLh.style.unityParagraphSpacing.value, Is.EqualTo(1.8f));

            var pWsPos = renderer.NodeToVeMap[doc.Body.QuerySelector("p.ws-pos")];
            Assert.That(pWsPos.style.wordSpacing.value.value, Is.EqualTo(10f));

            var pWsNeg = renderer.NodeToVeMap[doc.Body.QuerySelector("p.ws-neg")];
            Assert.That(pWsNeg.style.wordSpacing.value.value, Is.EqualTo(-2f));

            var pNowrap = renderer.NodeToVeMap[doc.Body.QuerySelector("p.nowrap")];
            Assert.That(pNowrap.style.whiteSpace.value, Is.EqualTo(WhiteSpace.NoWrap));
        }

        [Test]
        public void WebUIRenderer_CSS_Text_Shadow_Single_And_Multiple()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                h1.s1 { text-shadow: 2px 2px; }
                h1.s2 { text-shadow: 2px 2px red; }
                h1.s3 { text-shadow: 2px 2px 5px red; }
                h1.s4 { text-shadow: 0 0 3px #ff0000; }
                h1.multi1 { text-shadow: 0 0 3px #ff0000, 0 0 5px #0000ff; }
                h1.multi2 { color: white; text-shadow: 1px 1px 2px black, 0 0 25px blue, 0 0 5px red; }
                </style>
                </head>
                <body>
                <h1 class=""s1"">Shadow 1</h1>
                <h1 class=""s2"">Shadow 2</h1>
                <h1 class=""s3"">Shadow 3</h1>
                <h1 class=""s4"">Neon glow</h1>
                <h1 class=""multi1"">Multi glow</h1>
                <h1 class=""multi2"">White text with multi shadow</h1>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var s1 = WebUIBridge.Runtime.Layout.WebUILayoutEngine.ParseTextShadowList("2px 2px");
            Assert.That(s1.Count, Is.EqualTo(1));
            Assert.That(s1[0].offset.x, Is.EqualTo(2f));
            Assert.That(s1[0].offset.y, Is.EqualTo(2f));

            var s2 = WebUIBridge.Runtime.Layout.WebUILayoutEngine.ParseTextShadowList("2px 2px red");
            Assert.That(s2.Count, Is.EqualTo(1));
            Assert.That(s2[0].color.r, Is.GreaterThan(0.9f));

            var s3 = WebUIBridge.Runtime.Layout.WebUILayoutEngine.ParseTextShadowList("2px 2px 5px red");
            Assert.That(s3.Count, Is.EqualTo(1));
            Assert.That(s3[0].blurRadius, Is.EqualTo(5f));

            var sMulti1 = WebUIBridge.Runtime.Layout.WebUILayoutEngine.ParseTextShadowList("0 0 3px #ff0000, 0 0 5px #0000ff");
            Assert.That(sMulti1.Count, Is.EqualTo(2));
            Assert.That(sMulti1[0].color.r, Is.GreaterThan(0.9f));
            Assert.That(sMulti1[1].color.b, Is.GreaterThan(0.9f));

            var sMulti2 = WebUIBridge.Runtime.Layout.WebUILayoutEngine.ParseTextShadowList("1px 1px 2px black, 0 0 25px blue, 0 0 5px red");
            Assert.That(sMulti2.Count, Is.EqualTo(3));
            Assert.That(sMulti2[0].blurRadius, Is.EqualTo(2f));
            Assert.That(sMulti2[1].blurRadius, Is.EqualTo(25f));
            Assert.That(sMulti2[2].blurRadius, Is.EqualTo(5f));
        }

        [Test]
        public void WebUIRenderer_CSS_Icons_Font_Awesome_Basic()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <body>
                <i id=""ic1"" class=""fa fa-cloud""></i>
                <i id=""ic2"" class=""fa fa-heart""></i>
                <i id=""ic3"" class=""fa fa-car""></i>
                <i id=""ic4"" class=""fa fa-file""></i>
                <i id=""ic5"" class=""fa fa-bars""></i>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var ic1 = renderer.NodeToVeMap[doc.GetElementById("ic1")] as Label;
            Assert.That(ic1, Is.Not.Null);
            Assert.That(ic1.text, Is.EqualTo("☁"));

            var ic2 = renderer.NodeToVeMap[doc.GetElementById("ic2")] as Label;
            Assert.That(ic2, Is.Not.Null);
            Assert.That(ic2.text, Is.EqualTo("♥"));

            var ic3 = renderer.NodeToVeMap[doc.GetElementById("ic3")] as Label;
            Assert.That(ic3, Is.Not.Null);
            Assert.That(ic3.text, Is.EqualTo("🚗"));

            var ic4 = renderer.NodeToVeMap[doc.GetElementById("ic4")] as Label;
            Assert.That(ic4, Is.Not.Null);
            Assert.That(ic4.text, Is.EqualTo("📄"));

            var ic5 = renderer.NodeToVeMap[doc.GetElementById("ic5")] as Label;
            Assert.That(ic5, Is.Not.Null);
            Assert.That(ic5.text, Is.EqualTo("☰"));
        }

        [Test]
        public void WebUIRenderer_CSS_Icons_Font_Awesome_Styling_And_Sizing()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                .custom-red-cloud {
                  font-size: 36px;
                  color: red;
                }
                </style>
                </head>
                <body>
                <i id=""i1"" class=""fa fa-cloud custom-red-cloud""></i>
                <i id=""i2"" class=""fa fa-heart fa-2x"" style=""color: blue;""></i>
                <i id=""i3"" class=""fa fa-trash fa-lg fa-border""></i>
                <i id=""i4"" class=""fa fa-gear fa-rotate-90""></i>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var i1 = renderer.NodeToVeMap[doc.GetElementById("i1")] as Label;
            Assert.That(i1.style.fontSize.value.value, Is.EqualTo(36f));
            Assert.That(i1.style.color.value.r, Is.GreaterThan(0.9f));

            var i2 = renderer.NodeToVeMap[doc.GetElementById("i2")] as Label;
            Assert.That(i2.style.fontSize.value.value, Is.EqualTo(28f)); // fa-2x = 28px
            Assert.That(i2.style.color.value.b, Is.GreaterThan(0.9f));

            var i3 = renderer.NodeToVeMap[doc.GetElementById("i3")] as Label;
            Assert.That(i3.style.fontSize.value.value, Is.EqualTo(18f)); // fa-lg = 18px
            Assert.That(i3.style.borderTopWidth.value, Is.EqualTo(1f)); // fa-border

            var i4 = renderer.NodeToVeMap[doc.GetElementById("i4")] as Label;
            Assert.That(i4.style.rotate.value.angle.value, Is.EqualTo(90f)); // fa-rotate-90
        }

        [Test]
        public void WebUIRenderer_CSS_Icons_Font_Awesome_Inline_In_Text_And_Buttons()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <body>
                <button id=""btn""><i class=""fa fa-trash""></i> Delete Item</button>
                <p id=""fav""><i class=""fa fa-heart"" style=""color:red;""></i> Add to Favorites</p>
                <h1 id=""hdr""><i class=""fa fa-cloud"" style=""color:blue;""></i> Cloud Server</h1>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var btn = renderer.NodeToVeMap[doc.GetElementById("btn")] as Button;
            Assert.That(btn.text, Does.Contain("🗑"));
            Assert.That(btn.text, Does.Contain("Delete Item"));

            var fav = renderer.NodeToVeMap[doc.GetElementById("fav")] as Label;
            Assert.That(fav.text, Does.Contain("♥"));
            Assert.That(fav.text, Does.Contain("Add to Favorites"));

            var hdr = renderer.NodeToVeMap[doc.GetElementById("hdr")] as Label;
            Assert.That(hdr.text, Does.Contain("☁"));
            Assert.That(hdr.text, Does.Contain("Cloud Server"));
        }

        [Test]
        public void WebUIRenderer_HTML_Anchor_Element_Parsing_And_Attributes()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <body>
                    <a href=""https://example.com"" target=""_blank"" id=""homeLink"" class=""nav-item active-link"" title=""Homepage"" style=""font-weight: bold;"">
                        Visit Example
                    </a>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            Element linkElem = doc.GetElementById("homeLink");

            Assert.That(linkElem, Is.Not.Null);
            Assert.That(linkElem.TagName, Is.EqualTo("a"));
            Assert.That(linkElem.Href, Is.EqualTo("https://example.com"));
            Assert.That(linkElem.GetAttribute("target"), Is.EqualTo("_blank"));
            Assert.That(linkElem.GetAttribute("title"), Is.EqualTo("Homepage"));
            Assert.That(linkElem.ClassList.Contains("nav-item"), Is.True);
            Assert.That(linkElem.ClassList.Contains("active-link"), Is.True);
            Assert.That(linkElem.TextContent.Trim(), Is.EqualTo("Visit Example"));
            Assert.That(linkElem.InlineStyles.GetPropertyValue("font-weight"), Is.EqualTo("bold"));
        }

        [Test]
        public void WebUIRenderer_CSS_Link_Selectors_And_Specificity()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                    a { color: black; }
                    a:link { color: red; }
                    a:visited { color: green; }
                    a:hover { color: hotpink; }
                    a:active { color: blue; }
                    a.btn:hover { color: orange; }
                    a#play:active { color: purple; }
                </style>
                </head>
                <body>
                    <a id=""normalLink"" href=""#test"">Normal</a>
                    <a id=""btnLink"" class=""btn"" href=""#btn"">Button</a>
                    <a id=""play"" href=""#play"">Play</a>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            Element normalLink = doc.GetElementById("normalLink");
            Element btnLink = doc.GetElementById("btnLink");
            Element playLink = doc.GetElementById("play");

            // 1. Unvisited link matches a:link
            var compNormal = styleEngine.ResolveComputedStyle(normalLink) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(compNormal.GetPropertyValue("color"), Is.EqualTo("red"));

            // 2. Hover matches a:hover
            normalLink.IsHovered = true;
            var compHover = styleEngine.ResolveComputedStyle(normalLink) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(compHover.GetPropertyValue("color"), Is.EqualTo("hotpink"));

            // 3. Active matches a:active
            normalLink.IsActive = true;
            var compActive = styleEngine.ResolveComputedStyle(normalLink) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(compActive.GetPropertyValue("color"), Is.EqualTo("blue"));

            // 4. Compound a.btn:hover matches higher specificity
            btnLink.IsHovered = true;
            var compBtnHover = styleEngine.ResolveComputedStyle(btnLink) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(compBtnHover.GetPropertyValue("color"), Is.EqualTo("orange"));

            // 5. Compound a#play:active matches ID specificity
            playLink.IsActive = true;
            var compPlayActive = styleEngine.ResolveComputedStyle(playLink) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(compPlayActive.GetPropertyValue("color"), Is.EqualTo("purple"));
        }

        [Test]
        public void WebUIRenderer_CSS_Link_Cascade_LVHA_Ordering()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                    a:link { color: red; background-color: yellow; }
                    a:visited { color: green; background-color: cyan; }
                    a:hover { color: hotpink; background-color: lightgreen; }
                    a:active { color: blue; background-color: hotpink; }
                </style>
                </head>
                <body>
                    <a id=""lvhaLink"" href=""#test"">LVHA Link</a>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);
            Element link = doc.GetElementById("lvhaLink");

            // State 1: Unvisited (:link)
            var c1 = styleEngine.ResolveComputedStyle(link) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(c1.GetPropertyValue("color"), Is.EqualTo("red"));
            Assert.That(c1.GetPropertyValue("background-color"), Is.EqualTo("yellow"));

            // State 2: Visited (:visited)
            link.IsVisited = true;
            var c2 = styleEngine.ResolveComputedStyle(link) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(c2.GetPropertyValue("color"), Is.EqualTo("green"));
            Assert.That(c2.GetPropertyValue("background-color"), Is.EqualTo("cyan"));

            // State 3: Hovered on visited link (:hover wins over :visited due to source order)
            link.IsHovered = true;
            var c3 = styleEngine.ResolveComputedStyle(link) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(c3.GetPropertyValue("color"), Is.EqualTo("hotpink"));
            Assert.That(c3.GetPropertyValue("background-color"), Is.EqualTo("lightgreen"));

            // State 4: Active on hovered visited link (:active wins over :hover and :visited)
            link.IsActive = true;
            var c4 = styleEngine.ResolveComputedStyle(link) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(c4.GetPropertyValue("color"), Is.EqualTo("blue"));
            Assert.That(c4.GetPropertyValue("background-color"), Is.EqualTo("hotpink"));
        }

        [Test]
        public void WebUIRenderer_CSS_Link_Hover_State_Transition()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                    a:link { color: red; background-color: yellow; text-decoration: none; }
                    a:hover { color: hotpink; background-color: lightgreen; text-decoration: underline; }
                </style>
                </head>
                <body>
                    <a id=""hovLink"" href=""#test"">Hover Me</a>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);
            Element link = doc.GetElementById("hovLink");
            VisualElement linkVe = renderer.NodeToVeMap[link];

            // Initial: :link
            renderer.UpdateElementDynamicStyles(link, linkVe, styleEngine);
            Assert.That(link.IsHovered, Is.False);
            Assert.That(linkVe.style.backgroundColor.value, Is.EqualTo(Color.yellow));

            // Pointer Enter -> :hover
            link.IsHovered = true;
            renderer.UpdateElementDynamicStyles(link, linkVe, styleEngine);
            Assert.That(link.IsHovered, Is.True);
            Assert.That(linkVe.style.backgroundColor.value, Is.Not.EqualTo(Color.yellow));
            if (linkVe is Label lbl)
            {
                Assert.That(lbl.text, Does.Contain("<u>"));
            }

            // Pointer Leave -> remove :hover
            link.IsHovered = false;
            renderer.UpdateElementDynamicStyles(link, linkVe, styleEngine);
            Assert.That(link.IsHovered, Is.False);
            Assert.That(linkVe.style.backgroundColor.value, Is.EqualTo(Color.yellow));
            if (linkVe is Label lbl2)
            {
                Assert.That(lbl2.text, Does.Not.Contain("<u>"));
            }
        }

        [Test]
        public void WebUIRenderer_CSS_Link_Active_State_Transition()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                    a:link { color: red; background-color: yellow; }
                    a:active { color: blue; background-color: hotpink; }
                </style>
                </head>
                <body>
                    <a id=""actLink"" href=""#test"">Click Me</a>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);
            Element link = doc.GetElementById("actLink");
            VisualElement linkVe = renderer.NodeToVeMap[link];

            // Initial
            renderer.UpdateElementDynamicStyles(link, linkVe, styleEngine);
            Assert.That(link.IsActive, Is.False);

            // Pointer Down -> :active
            link.IsActive = true;
            renderer.UpdateElementDynamicStyles(link, linkVe, styleEngine);
            Assert.That(link.IsActive, Is.True);
            var compActive = styleEngine.ResolveComputedStyle(link) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(compActive.GetPropertyValue("color"), Is.EqualTo("blue"));
            Assert.That(compActive.GetPropertyValue("background-color"), Is.EqualTo("hotpink"));

            // Pointer Up -> clear :active
            link.IsActive = false;
            renderer.UpdateElementDynamicStyles(link, linkVe, styleEngine);
            Assert.That(link.IsActive, Is.False);
            var compLink = styleEngine.ResolveComputedStyle(link) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(compLink.GetPropertyValue("color"), Is.EqualTo("red"));
            Assert.That(compLink.GetPropertyValue("background-color"), Is.EqualTo("yellow"));
        }

        [Test]
        public void WebUIRenderer_CSS_Link_Visited_State_Activation()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                    a:link { color: red; }
                    a:visited { color: green; }
                </style>
                </head>
                <body>
                    <a id=""vLink"" href=""#test"">Visit Link</a>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);
            Element link = doc.GetElementById("vLink");
            VisualElement linkVe = renderer.NodeToVeMap[link];

            // Unvisited
            Assert.That(link.IsVisited, Is.False);
            var c1 = styleEngine.ResolveComputedStyle(link) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(c1.GetPropertyValue("color"), Is.EqualTo("red"));

            // Simulated Link Click -> Visited
            link.IsVisited = true;
            renderer.UpdateElementDynamicStyles(link, linkVe, styleEngine);

            var c2 = styleEngine.ResolveComputedStyle(link) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(c2.GetPropertyValue("color"), Is.EqualTo("green"));
        }

        [Test]
        public void WebUIRenderer_CSS_Link_TextDecoration_And_Background_Styles()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                    .no-underline {
                        text-decoration: none;
                        background-color: lightgray;
                        padding: 10px;
                        border-radius: 4px;
                    }
                    .underlined {
                        text-decoration: underline;
                        background-color: cyan;
                    }
                </style>
                </head>
                <body>
                    <a id=""a1"" class=""no-underline"" href=""#1"">Plain Link</a>
                    <a id=""a2"" class=""underlined"" href=""#2"">Underlined Link</a>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            var a1 = renderer.NodeToVeMap[doc.GetElementById("a1")] as Label;
            Assert.That(a1, Is.Not.Null);
            Assert.That(a1.text, Does.Not.Contain("<u>"));

            var a2 = renderer.NodeToVeMap[doc.GetElementById("a2")] as Label;
            Assert.That(a2, Is.Not.Null);
            Assert.That(a2.text, Does.Contain("<u>"));
        }

        [Test]
        public void WebUIRenderer_CSS_Link_JavaScript_Click_And_PreventDefault()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <body>
                    <a id=""jsLink"" href=""https://example.com"">JS Link</a>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);
            var eventSystem = new WebUIBridge.Runtime.Events.WebUIEventSystem();
            eventSystem.BindUIElements(rootVe, renderer.NodeToVeMap, styleEngine);

            Element link = doc.GetElementById("jsLink");
            bool clicked = false;
            bool defaultPrevented = false;

            eventSystem.AddEventListener(link, "click", (System.Action<WebUIBridge.Runtime.Events.DOMEvent>)(e =>
            {
                clicked = true;
                e.PreventDefault();
                defaultPrevented = e.DefaultPrevented;
            }));

            var clickEvt = new WebUIBridge.Runtime.Events.DOMEvent("click", bubbles: true, cancelable: true) { Target = link };
            eventSystem.DispatchEvent(clickEvt);

            Assert.That(clicked, Is.True);
            Assert.That(defaultPrevented, Is.True);
        }

        [Test]
        public void WebUIRenderer_CSS_Link_Hover_Inside_Paragraph()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                a:link { color: red; }
                a:visited { color: green; }
                a:hover { color: hotpink; }
                a:active { color: blue; }
                </style>
                </head>
                <body>
                <h1>Style a link depending on state</h1>
                <p><a id=""myLink"" href=""default.asp"" target=""_blank"">This is a link</a></p>
                <p><b>Note:</b> :hover must come after :link and :visited in order to be effective.</p>
                <p><b>Note:</b> :active must come after :hover in order to be effective.</p>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            Element linkElem = doc.GetElementById("myLink");
            Assert.That(linkElem, Is.Not.Null);

            Assert.That(renderer.NodeToVeMap.ContainsKey(linkElem), Is.True, "Link inside paragraph must have its own bound VisualElement");
            var aLabel = renderer.NodeToVeMap[linkElem] as Label;
            Assert.That(aLabel, Is.Not.Null);

            // Initial unvisited state -> red
            var comp1 = styleEngine.ResolveComputedStyle(linkElem) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(comp1.GetPropertyValue("color"), Is.EqualTo("red"));

            // Hover state -> hotpink
            linkElem.IsHovered = true;
            renderer.UpdateElementDynamicStyles(linkElem, aLabel, styleEngine);
            var comp2 = styleEngine.ResolveComputedStyle(linkElem) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(comp2.GetPropertyValue("color"), Is.EqualTo("hotpink"));
            Assert.That(aLabel.text, Does.Contain("#FF69B4").Or.Contain("color="));

            // Pointer leave -> restore red
            linkElem.IsHovered = false;
            renderer.UpdateElementDynamicStyles(linkElem, aLabel, styleEngine);
            var comp3 = styleEngine.ResolveComputedStyle(linkElem) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(comp3.GetPropertyValue("color"), Is.EqualTo("red"));
        }

        [Test]
        public void WebUIRenderer_CSS_Link_Hover_MultiProperty_Transitions()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <head>
                <style>
                a.one:link {color:red;}
                a.one:visited {color:blue;}
                a.one:hover {color:orange;}

                a.two:link {color:red;}
                a.two:visited {color:blue;}
                a.two:hover {font-size:150%;}

                a.three:link {color:red;}
                a.three:visited {color:blue;}
                a.three:hover {background:lightgreen;}

                a.four:link {color:red;}
                a.four:visited {color:blue;}
                a.four:hover {font-family:monospace;}

                a.five:link {color:red;text-decoration:none;}
                a.five:visited {color:blue;text-decoration:none;}
                a.five:hover {text-decoration:underline;}
                </style>
                </head>
                <body>
                <p><a id=""a1"" class=""one"" href=""default.asp"">Link One</a></p>
                <p><a id=""a2"" class=""two"" href=""default.asp"">Link Two</a></p>
                <p><a id=""a3"" class=""three"" href=""default.asp"">Link Three</a></p>
                <p><a id=""a4"" class=""four"" href=""default.asp"">Link Four</a></p>
                <p><a id=""a5"" class=""five"" href=""default.asp"">Link Five</a></p>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            Element a1 = doc.GetElementById("a1");
            Element a2 = doc.GetElementById("a2");
            Element a3 = doc.GetElementById("a3");
            Element a4 = doc.GetElementById("a4");
            Element a5 = doc.GetElementById("a5");

            var a1Ve = renderer.NodeToVeMap[a1] as Label;
            var a2Ve = renderer.NodeToVeMap[a2] as Label;
            var a3Ve = renderer.NodeToVeMap[a3] as Label;
            var a4Ve = renderer.NodeToVeMap[a4] as Label;
            var a5Ve = renderer.NodeToVeMap[a5] as Label;

            // 1. Test a.one (Color transition: red -> orange -> red)
            a1.IsHovered = true;
            renderer.UpdateElementDynamicStyles(a1, a1Ve, styleEngine);
            var c1Hover = styleEngine.ResolveComputedStyle(a1) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(c1Hover.GetPropertyValue("color"), Is.EqualTo("orange"));

            a1.IsHovered = false;
            renderer.UpdateElementDynamicStyles(a1, a1Ve, styleEngine);
            var c1Unhover = styleEngine.ResolveComputedStyle(a1) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(c1Unhover.GetPropertyValue("color"), Is.EqualTo("red"));

            // 2. Test a.two (Font-size transition: 14px -> 21px -> 14px)
            a2.IsHovered = true;
            renderer.UpdateElementDynamicStyles(a2, a2Ve, styleEngine);
            var c2Hover = styleEngine.ResolveComputedStyle(a2) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(c2Hover.GetPropertyValue("font-size"), Is.EqualTo("150%"));
            Assert.That(a2Ve.style.fontSize.value.value, Is.EqualTo(21f));

            a2.IsHovered = false;
            renderer.UpdateElementDynamicStyles(a2, a2Ve, styleEngine);
            Assert.That(a2Ve.style.fontSize.keyword, Is.EqualTo(StyleKeyword.Null).Or.EqualTo(StyleKeyword.Undefined));

            // 3. Test a.three (Background transition: clear -> lightgreen -> clear)
            a3.IsHovered = true;
            renderer.UpdateElementDynamicStyles(a3, a3Ve, styleEngine);
            var c3Hover = styleEngine.ResolveComputedStyle(a3) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(c3Hover.GetPropertyValue("background"), Is.EqualTo("lightgreen"));
            Assert.That(a3Ve.style.backgroundColor.keyword, Is.Not.EqualTo(StyleKeyword.Null));

            a3.IsHovered = false;
            renderer.UpdateElementDynamicStyles(a3, a3Ve, styleEngine);
            Assert.That(a3Ve.style.backgroundColor.keyword, Is.EqualTo(StyleKeyword.Null));

            // 4. Test a.four (Font-family transition: default -> monospace -> default)
            a4.IsHovered = true;
            renderer.UpdateElementDynamicStyles(a4, a4Ve, styleEngine);
            var c4Hover = styleEngine.ResolveComputedStyle(a4) as WebUIBridge.Runtime.Style.CSSStyleDeclaration;
            Assert.That(c4Hover.GetPropertyValue("font-family"), Is.EqualTo("monospace"));

            a4.IsHovered = false;
            renderer.UpdateElementDynamicStyles(a4, a4Ve, styleEngine);
            Assert.That(a4Ve.style.unityFont.keyword, Is.EqualTo(StyleKeyword.Null));

            // 5. Test a.five (Text-decoration transition: none -> underline -> none)
            Assert.That(a5Ve.text, Does.Not.Contain("<u>"));
            a5.IsHovered = true;
            renderer.UpdateElementDynamicStyles(a5, a5Ve, styleEngine);
            Assert.That(a5Ve.text, Does.Contain("<u>"));

            a5.IsHovered = false;
            renderer.UpdateElementDynamicStyles(a5, a5Ve, styleEngine);
            Assert.That(a5Ve.text, Does.Not.Contain("<u>"));
        }

        [Test]
        public void WebUIRenderer_CSS_Cursor_Property_All_Types()
        {
            string html = @"<!DOCTYPE html>
                <html>
                <body>
                <h2>The cursor Property</h2>
                <p>Mouse over the words to change the cursor.</p>
                <span id=""c_auto"" style=""cursor:auto"">auto</span><br>
                <span id=""c_crosshair"" style=""cursor:crosshair"">crosshair</span><br>
                <span id=""c_default"" style=""cursor:default"">default</span><br>
                <span id=""c_eresize"" style=""cursor:e-resize"">e-resize</span><br>
                <span id=""c_help"" style=""cursor:help"">help</span><br>
                <span id=""c_move"" style=""cursor:move"">move</span><br>
                <span id=""c_nresize"" style=""cursor:n-resize"">n-resize</span><br>
                <span id=""c_neresize"" style=""cursor:ne-resize"">ne-resize</span><br>
                <span id=""c_nwresize"" style=""cursor:nw-resize"">nw-resize</span><br>
                <span id=""c_pointer"" style=""cursor:pointer"">pointer</span><br>
                <span id=""c_progress"" style=""cursor:progress"">progress</span><br>
                <span id=""c_sresize"" style=""cursor:s-resize"">s-resize</span><br>
                <span id=""c_seresize"" style=""cursor:se-resize"">se-resize</span><br>
                <span id=""c_swresize"" style=""cursor:sw-resize"">sw-resize</span><br>
                <span id=""c_text"" style=""cursor:text"">text</span><br>
                <span id=""c_wresize"" style=""cursor:w-resize"">w-resize</span><br>
                <span id=""c_wait"" style=""cursor:wait"">wait</span><br>
                <span id=""c_grab"" style=""cursor:grab"">grab</span><br>
                <span id=""c_grabbing"" style=""cursor:grabbing"">grabbing</span><br>
                <span id=""c_zoomin"" style=""cursor:zoom-in"">zoom-in</span><br>
                <span id=""c_zoomout"" style=""cursor:zoom-out"">zoom-out</span><br>
                <span id=""c_notallowed"" style=""cursor:not-allowed"">not-allowed</span><br>
                </body>
                </html>";

            Document doc = HTMLParser.ParseDocument(html);
            var styleEngine = new WebUIBridge.Runtime.Style.WebUIStyleEngine();
            var renderer = new WebUIRenderer();
            VisualElement rootVe = renderer.Render(doc, styleEngine);

            string[] cursorIds = new string[]
            {
                "c_crosshair", "c_eresize", "c_help", "c_move", "c_nresize",
                "c_neresize", "c_nwresize", "c_pointer", "c_progress", "c_sresize",
                "c_seresize", "c_swresize", "c_text", "c_wresize", "c_wait",
                "c_grab", "c_grabbing", "c_zoomin", "c_zoomout", "c_notallowed"
            };

            foreach (var id in cursorIds)
            {
                Element el = doc.GetElementById(id);
                Assert.That(el, Is.Not.Null, $"Element {id} should exist");
                Assert.That(renderer.NodeToVeMap.ContainsKey(el), Is.True, $"Element {id} should have a bound VisualElement");
                var ve = renderer.NodeToVeMap[el];

                // Trigger hover
                el.IsHovered = true;
                renderer.UpdateElementDynamicStyles(el, ve, styleEngine);

                string expectedCursor = el.InlineStyles.GetPropertyValue("cursor");
                Assert.That(WebUIBridge.Runtime.Rendering.WebUICursorEngine.CurrentCursor, Is.EqualTo(expectedCursor), $"Cursor for {id} should be {expectedCursor}");

                // Trigger leave -> reset
                el.IsHovered = false;
                renderer.UpdateElementDynamicStyles(el, ve, styleEngine);
                Assert.That(WebUIBridge.Runtime.Rendering.WebUICursorEngine.CurrentCursor, Is.EqualTo("default"));
            }
        }
    }
}
