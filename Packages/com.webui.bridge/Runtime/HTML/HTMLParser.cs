using System;
using System.Collections.Generic;
using WebUIBridge.Runtime.DOM;

namespace WebUIBridge.Runtime.HTML
{
    public class HTMLParser
    {
        public static Document ParseDocument(string htmlSource)
        {
            var parser = new HTMLParser();
            return parser.Parse(htmlSource);
        }

        public Document Parse(string htmlSource)
        {
            var doc = new Document();
            if (string.IsNullOrWhiteSpace(htmlSource)) return doc;

            var tokenizer = new HTMLTokenizer(htmlSource);
            var tokens = tokenizer.Tokenize();

            var stack = new Stack<Node>();
            stack.Push(doc.Body);

            foreach (var token in tokens)
            {
                if (token.Type == HTMLTokenType.EOF) break;

                switch (token.Type)
                {
                    case HTMLTokenType.DocType:
                        break;

                    case HTMLTokenType.StartTag:
                        if (token.TagName.Equals("body", StringComparison.OrdinalIgnoreCase))
                        {
                            foreach (var attr in token.Attributes)
                            {
                                doc.Body.SetAttribute(attr.Key, attr.Value);
                            }
                        }
                        else if (!token.TagName.Equals("html", StringComparison.OrdinalIgnoreCase))
                        {
                            var elem = doc.CreateElement(token.TagName);
                            foreach (var attr in token.Attributes)
                            {
                                elem.SetAttribute(attr.Key, attr.Value);
                            }

                            if (stack.Count > 0)
                            {
                                stack.Peek().AppendChild(elem);
                            }

                            if (!token.TagName.Equals("head", StringComparison.OrdinalIgnoreCase))
                            {
                                stack.Push(elem);
                            }
                        }
                        break;

                    case HTMLTokenType.SelfClosingTag:
                        var selfElem = doc.CreateElement(token.TagName);
                        foreach (var attr in token.Attributes)
                        {
                            selfElem.SetAttribute(attr.Key, attr.Value);
                        }
                        if (stack.Count > 0)
                        {
                            stack.Peek().AppendChild(selfElem);
                        }
                        break;

                    case HTMLTokenType.EndTag:
                        if (stack.Count > 1)
                        {
                            if (stack.Peek() is Element topElem &&
                                topElem.TagName.Equals(token.TagName, StringComparison.OrdinalIgnoreCase))
                            {
                                stack.Pop();
                            }
                        }
                        break;

                    case HTMLTokenType.Comment:
                        var commentNode = new CommentNode(token.TextValue);
                        if (stack.Count > 0)
                        {
                            stack.Peek().AppendChild(commentNode);
                        }
                        break;

                    case HTMLTokenType.Text:
                        if (!string.IsNullOrWhiteSpace(token.TextValue))
                        {
                            var textNode = doc.CreateTextNode(token.TextValue);
                            if (stack.Count > 0)
                            {
                                stack.Peek().AppendChild(textNode);
                            }
                        }
                        break;

                    case HTMLTokenType.Comment:
                        var commentNode = doc.CreateComment(token.TextValue);
                        if (stack.Count > 0)
                        {
                            stack.Peek().AppendChild(commentNode);
                        }
                        break;
                }
            }

            return doc;
        }
    }
}
