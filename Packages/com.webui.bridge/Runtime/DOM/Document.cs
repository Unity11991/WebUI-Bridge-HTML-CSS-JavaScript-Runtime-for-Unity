using System;
using System.Collections.Generic;

namespace WebUIBridge.Runtime.DOM
{
    public class Document : Node
    {
        public Element DocumentElement { get; private set; }
        public Element Head { get; private set; }
        public Element Body { get; private set; }

        public Document()
        {
            NodeType = NodeType.Document;
            NodeName = "#document";
            OwnerDocument = this;

            DocumentElement = CreateElement("html");
            AppendChild(DocumentElement);

            Head = CreateElement("head");
            DocumentElement.AppendChild(Head);

            Body = CreateElement("body");
            DocumentElement.AppendChild(Body);
        }

        public Element CreateElement(string tagName)
        {
            if (string.IsNullOrWhiteSpace(tagName)) throw new ArgumentException("TagName cannot be empty.", nameof(tagName));
            return new Element(tagName) { OwnerDocument = this };
        }

        public TextNode CreateTextNode(string text)
        {
            return new TextNode(text) { OwnerDocument = this };
        }

        public CommentNode CreateComment(string commentText)
        {
            return new CommentNode(commentText) { OwnerDocument = this };
        }

        public Element? GetElementById(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            return QuerySelector("#" + id.Trim());
        }

        public Element? QuerySelector(string selector)
        {
            return SelectorEngine.QuerySelector(this, selector);
        }

        public List<Element> QuerySelectorAll(string selector)
        {
            return SelectorEngine.QuerySelectorAll(this, selector);
        }

        public List<Element> GetElementsByTagName(string tagName)
        {
            return QuerySelectorAll(tagName);
        }

        public List<Element> GetElementsByClassName(string className)
        {
            if (Body == null) return new List<Element>();
            var result = Body.GetElementsByClassName(className);
            if (Body.ClassList.Contains(className))
            {
                result.Insert(0, Body);
            }
            return result;
        }

        public List<Element> GetElementsByName(string name)
        {
            return QuerySelectorAll($"[name=\"{name}\"]");
        }
    }
}
