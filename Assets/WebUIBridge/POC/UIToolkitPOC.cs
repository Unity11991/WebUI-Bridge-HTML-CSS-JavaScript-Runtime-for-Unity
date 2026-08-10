using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WebUIBridge.POC
{
    /// <summary>
    /// Technical Validation POC 0.4: Minimal UI Toolkit Runtime Adapter.
    /// Demonstrates converting a lightweight DOM representation into Unity UI Toolkit VisualElement hierarchy.
    /// </summary>
    public class UIToolkitPOC
    {
        public class POCElement
        {
            public string Tag { get; set; }
            public string Id { get; set; }
            public string TextContent { get; set; }
            public Dictionary<string, string> Styles { get; set; } = new Dictionary<string, string>();
            public List<POCElement> Children { get; set; } = new List<POCElement>();
            public Action OnClick { get; set; }
        }

        public VisualElement BuildVisualTree(POCElement domRoot)
        {
            if (domRoot == null) return null;

            VisualElement rootVE;

            switch (domRoot.Tag.ToLower())
            {
                case "button":
                    var btn = new Button();
                    btn.text = domRoot.TextContent ?? string.Empty;
                    btn.style.color = Color.white;
                    btn.style.backgroundColor = new Color(0.2f, 0.5f, 0.8f);
                    btn.style.fontSize = 14;
                    btn.style.height = 36;
                    btn.style.marginTop = 6;
                    btn.style.marginBottom = 6;
                    if (domRoot.OnClick != null)
                    {
                        btn.clicked += domRoot.OnClick;
                    }
                    rootVE = btn;
                    break;

                case "h1":
                case "h2":
                case "h3":
                case "p":
                case "span":
                    var label = new Label();
                    label.text = domRoot.TextContent ?? string.Empty;
                    label.style.fontSize = 14;
                    label.style.color = new Color(0.9f, 0.95f, 1.0f);
                    label.style.marginBottom = 6;

                    if (domRoot.Tag.ToLower() == "h1")
                    {
                        label.style.fontSize = 20;
                        label.style.unityFontStyleAndWeight = FontStyle.Bold;
                        label.style.color = new Color(0.4f, 0.9f, 1.0f);
                    }
                    rootVE = label;
                    break;

                case "div":
                default:
                    rootVE = new VisualElement();
                    break;
            }

            if (!string.IsNullOrEmpty(domRoot.Id))
            {
                rootVE.name = domRoot.Id;
            }

            // Apply basic CSS properties to UI Toolkit styles
            if (domRoot.Styles.TryGetValue("flex-direction", out string flexDir))
            {
                if (flexDir == "column") rootVE.style.flexDirection = FlexDirection.Column;
                else if (flexDir == "row") rootVE.style.flexDirection = FlexDirection.Row;
            }

            if (domRoot.Styles.TryGetValue("align-items", out string align))
            {
                if (align == "center") rootVE.style.alignItems = Align.Center;
            }

            if (domRoot.Styles.TryGetValue("width", out string widthStr))
            {
                if (float.TryParse(widthStr.Replace("px", ""), out float w))
                {
                    rootVE.style.width = w;
                }
            }

            if (domRoot.Styles.TryGetValue("height", out string heightStr))
            {
                if (float.TryParse(heightStr.Replace("px", ""), out float h))
                {
                    rootVE.style.height = h;
                }
            }

            // Recursively add children
            foreach (var child in domRoot.Children)
            {
                VisualElement childVE = BuildVisualTree(child);
                if (childVE != null)
                {
                    rootVE.Add(childVE);
                }
            }

            return rootVE;
        }

        public POCElement CreateSampleDOMTree(string playerName = "Sawan")
        {
            return new POCElement
            {
                Tag = "div",
                Id = "app",
                Styles = new Dictionary<string, string>
                {
                    { "flex-direction", "column" },
                    { "align-items", "center" }
                },
                Children = new List<POCElement>
                {
                    new POCElement
                    {
                        Tag = "h1",
                        Id = "title",
                        TextContent = "Hello Unity WebUI"
                    },
                    new POCElement
                    {
                        Tag = "p",
                        Id = "playerText",
                        TextContent = $"Player Name: {playerName} (Live DOM State)"
                    },
                    new POCElement
                    {
                        Tag = "button",
                        Id = "play",
                        TextContent = "Play Game (Click Triggers JS -> C#)"
                    }
                }
            };
        }

        public bool VerifyPOCTree()
        {
            bool buttonClicked = false;

            // Construct DOM representation of:
            // <div id="app" style="flex-direction: column; align-items: center;">
            //    <h1 id="title">Hello Unity</h1>
            //    <button id="play" style="width: 220px; height: 60px;">Play</button>
            // </div>
            var domTree = new POCElement
            {
                Tag = "div",
                Id = "app",
                Styles = new Dictionary<string, string>
                {
                    { "flex-direction", "column" },
                    { "align-items", "center" }
                },
                Children = new List<POCElement>
                {
                    new POCElement
                    {
                        Tag = "h1",
                        Id = "title",
                        TextContent = "Hello Unity"
                    },
                    new POCElement
                    {
                        Tag = "button",
                        Id = "play",
                        TextContent = "Play",
                        Styles = new Dictionary<string, string>
                        {
                            { "width", "220px" },
                            { "height", "60px" }
                        },
                        OnClick = () => { buttonClicked = true; }
                    }
                }
            };

            VisualElement rootVE = BuildVisualTree(domTree);

            // Assertions
            if (rootVE == null) return false;
            if (rootVE.name != "app") return false;
            if (rootVE.childCount != 2) return false;

            var titleLabel = rootVE.Q<Label>("title");
            if (titleLabel == null || titleLabel.text != "Hello Unity") return false;

            var playBtn = rootVE.Q<Button>("play");
            if (playBtn == null || playBtn.text != "Play") return false;

            // Simulate click event
            using (var clickEvt = ClickEvent.GetPooled())
            {
                clickEvt.target = playBtn;
                playBtn.SendEvent(clickEvt);
            }

            // Test destruction/cleanup
            rootVE.Clear();
            if (rootVE.childCount != 0) return false;

            return buttonClicked;
        }
    }
}
