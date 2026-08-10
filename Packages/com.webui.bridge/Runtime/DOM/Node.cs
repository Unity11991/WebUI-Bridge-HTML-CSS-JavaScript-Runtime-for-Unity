using System;
using System.Collections.Generic;
using System.Text;

namespace WebUIBridge.Runtime.DOM
{
    public enum NodeType
    {
        Element = 1,
        Attribute = 2,
        Text = 3,
        Comment = 8,
        Document = 9
    }

    /// <summary>
    /// Base class for all DOM nodes in WebUI Bridge.
    /// </summary>
    public abstract class Node
    {
        public NodeType NodeType { get; protected set; }
        public string NodeName { get; protected set; } = string.Empty;
        public Node? ParentNode { get; internal set; }
        public List<Node> ChildNodes { get; } = new List<Node>();

        public Document? OwnerDocument { get; internal set; }

        public virtual string TextContent
        {
            get
            {
                var sb = new StringBuilder();
                GetTextContentRecursive(sb);
                return sb.ToString();
            }
            set
            {
                ChildNodes.Clear();
                if (!string.IsNullOrEmpty(value))
                {
                    var textNode = new TextNode(value) { OwnerDocument = this.OwnerDocument };
                    AppendChild(textNode);
                }
            }
        }

        protected virtual void GetTextContentRecursive(StringBuilder sb)
        {
            foreach (var child in ChildNodes)
            {
                child.GetTextContentRecursive(sb);
            }
        }

        public Node AppendChild(Node child)
        {
            if (child == null) throw new ArgumentNullException(nameof(child));
            if (child.ParentNode != null)
            {
                child.ParentNode.RemoveChild(child);
            }
            child.ParentNode = this;
            child.OwnerDocument = this.OwnerDocument ?? (this as Document);
            ChildNodes.Add(child);
            return child;
        }

        public Node RemoveChild(Node child)
        {
            if (child == null) throw new ArgumentNullException(nameof(child));
            if (ChildNodes.Remove(child))
            {
                child.ParentNode = null;
                return child;
            }
            throw new InvalidOperationException("Child node not found in parent.");
        }

        public Node InsertBefore(Node newNode, Node? referenceNode)
        {
            if (newNode == null) throw new ArgumentNullException(nameof(newNode));
            if (referenceNode == null) return AppendChild(newNode);

            int index = ChildNodes.IndexOf(referenceNode);
            if (index == -1) throw new InvalidOperationException("Reference node not found.");

            if (newNode.ParentNode != null)
            {
                newNode.ParentNode.RemoveChild(newNode);
            }

            newNode.ParentNode = this;
            newNode.OwnerDocument = this.OwnerDocument ?? (this as Document);
            ChildNodes.Insert(index, newNode);
            return newNode;
        }

        public Node ReplaceChild(Node newNode, Node oldNode)
        {
            if (newNode == null) throw new ArgumentNullException(nameof(newNode));
            if (oldNode == null) throw new ArgumentNullException(nameof(oldNode));

            int index = ChildNodes.IndexOf(oldNode);
            if (index == -1) throw new InvalidOperationException("Old child node not found.");

            InsertBefore(newNode, oldNode);
            RemoveChild(oldNode);
            return oldNode;
        }
    }
}
