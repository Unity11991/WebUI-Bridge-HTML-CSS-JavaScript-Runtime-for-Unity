namespace WebUIBridge.Runtime.DOM
{
    public class CommentNode : Node
    {
        public string Data { get; set; }

        public CommentNode(string commentText)
        {
            NodeType = NodeType.Comment;
            NodeName = "#comment";
            Data = commentText ?? string.Empty;
        }

        public override string TextContent
        {
            get => Data;
            set => Data = value ?? string.Empty;
        }
    }
}
