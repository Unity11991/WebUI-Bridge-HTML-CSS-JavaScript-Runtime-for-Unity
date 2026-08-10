using System.Text;

namespace WebUIBridge.Runtime.DOM
{
    public class TextNode : Node
    {
        public string Data { get; set; }

        public TextNode(string text)
        {
            NodeType = NodeType.Text;
            NodeName = "#text";
            Data = text ?? string.Empty;
        }

        public override string TextContent
        {
            get => Data;
            set => Data = value ?? string.Empty;
        }

        protected override void GetTextContentRecursive(StringBuilder sb)
        {
            if (!string.IsNullOrEmpty(Data))
            {
                sb.Append(Data);
            }
        }
    }
}
