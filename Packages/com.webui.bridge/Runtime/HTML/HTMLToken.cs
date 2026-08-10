using System.Collections.Generic;

namespace WebUIBridge.Runtime.HTML
{
    public enum HTMLTokenType
    {
        DocType,
        StartTag,
        EndTag,
        SelfClosingTag,
        Text,
        Comment,
        EOF
    }

    public class HTMLToken
    {
        public HTMLTokenType Type { get; set; }
        public string TagName { get; set; } = string.Empty;
        public string TextValue { get; set; } = string.Empty;
        public Dictionary<string, string> Attributes { get; } = new Dictionary<string, string>();
    }
}
