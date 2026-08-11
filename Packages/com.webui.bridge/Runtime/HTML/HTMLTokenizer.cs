using System;
using System.Collections.Generic;
using System.Text;

namespace WebUIBridge.Runtime.HTML
{
    public class HTMLTokenizer
    {
        private readonly string _source;
        private int _pos;
        private readonly int _length;

        private static readonly HashSet<string> SelfClosingTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "img", "input", "br", "hr", "meta", "link", "base", "area", "col", "embed", "param", "source", "track", "wbr"
        };

        public HTMLTokenizer(string source)
        {
            _source = source ?? string.Empty;
            _pos = 0;
            _length = _source.Length;
        }

        public List<HTMLToken> Tokenize()
        {
            var tokens = new List<HTMLToken>();
            while (_pos < _length)
            {
                if (_source[_pos] == '<')
                {
                    if (Match("<!--"))
                    {
                        tokens.Add(ReadCommentToken());
                    }
                    else if (Match("<!DOCTYPE") || Match("<!doctype"))
                    {
                        tokens.Add(ReadDocTypeToken());
                    }
                    else
                    {
                        var tagToken = ReadTagToken();
                        tokens.Add(tagToken);

                        if (tagToken.Type == HTMLTokenType.StartTag)
                        {
                            string tagName = tagToken.TagName.ToLowerInvariant();
                            if (tagName == "script" || tagName == "style")
                            {
                                string closeTag = "</" + tagName;
                                int start = _pos;
                                int end = FindCaseInsensitive(closeTag, _pos);
                                if (end >= 0)
                                {
                                    string rawText = _source.Substring(start, end - start);
                                    tokens.Add(new HTMLToken { Type = HTMLTokenType.Text, TextValue = rawText });
                                    _pos = end;
                                }
                            }
                        }
                    }
                }
                else
                {
                    var textToken = ReadTextToken();
                    if (!string.IsNullOrEmpty(textToken.TextValue))
                    {
                        tokens.Add(textToken);
                    }
                }
            }

            tokens.Add(new HTMLToken { Type = HTMLTokenType.EOF });
            return tokens;
        }

        private int FindCaseInsensitive(string needle, int startIndex)
        {
            if (startIndex < 0 || startIndex >= _length) return -1;
            for (int i = startIndex; i <= _length - needle.Length; i++)
            {
                if (string.Compare(_source, i, needle, 0, needle.Length, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    return i;
                }
            }
            return -1;
        }

        private bool Match(string prefix)
        {
            if (_pos + prefix.Length > _length) return false;
            return string.Compare(_source, _pos, prefix, 0, prefix.Length, StringComparison.OrdinalIgnoreCase) == 0;
        }

        private HTMLToken ReadCommentToken()
        {
            _pos += 4; // Skip "<!--"
            int start = _pos;
            int end = _source.IndexOf("-->", _pos, StringComparison.Ordinal);
            if (end == -1)
            {
                end = _length;
                _pos = _length;
            }
            else
            {
                _pos = end + 3;
            }
            string text = _source.Substring(start, end - start);
            return new HTMLToken { Type = HTMLTokenType.Comment, TextValue = text };
        }

        private HTMLToken ReadDocTypeToken()
        {
            int end = _source.IndexOf('>', _pos);
            if (end == -1) _pos = _length;
            else _pos = end + 1;
            return new HTMLToken { Type = HTMLTokenType.DocType };
        }

        private HTMLToken ReadTextToken()
        {
            int start = _pos;
            while (_pos < _length && _source[_pos] != '<')
            {
                _pos++;
            }
            string text = DecodeHtmlEntities(_source.Substring(start, _pos - start));
            return new HTMLToken { Type = HTMLTokenType.Text, TextValue = text };
        }

        private HTMLToken ReadTagToken()
        {
            _pos++; // Skip '<'
            bool isEndTag = false;
            if (_pos < _length && _source[_pos] == '/')
            {
                isEndTag = true;
                _pos++;
            }

            SkipWhitespace();
            int nameStart = _pos;
            while (_pos < _length && !char.IsWhiteSpace(_source[_pos]) && _source[_pos] != '>' && _source[_pos] != '/')
            {
                _pos++;
            }

            string tagName = _source.Substring(nameStart, _pos - nameStart);
            var token = new HTMLToken
            {
                Type = isEndTag ? HTMLTokenType.EndTag : HTMLTokenType.StartTag,
                TagName = tagName
            };

            SkipWhitespace();

            // Read Attributes
            while (_pos < _length && _source[_pos] != '>' && _source[_pos] != '/')
            {
                int attrNameStart = _pos;
                while (_pos < _length && !char.IsWhiteSpace(_source[_pos]) && _source[_pos] != '=' && _source[_pos] != '>' && _source[_pos] != '/')
                {
                    _pos++;
                }

                string attrName = _source.Substring(attrNameStart, _pos - attrNameStart);
                string attrVal = string.Empty;

                SkipWhitespace();
                if (_pos < _length && _source[_pos] == '=')
                {
                    _pos++; // Skip '='
                    SkipWhitespace();

                    if (_pos < _length && (_source[_pos] == '"' || _source[_pos] == '\''))
                    {
                        char quote = _source[_pos];
                        _pos++;
                        int valStart = _pos;
                        while (_pos < _length && _source[_pos] != quote)
                        {
                            _pos++;
                        }
                        attrVal = _source.Substring(valStart, _pos - valStart);
                        if (_pos < _length) _pos++; // Skip quote
                    }
                    else
                    {
                        int valStart = _pos;
                        while (_pos < _length && !char.IsWhiteSpace(_source[_pos]) && _source[_pos] != '>')
                        {
                            _pos++;
                        }
                        attrVal = _source.Substring(valStart, _pos - valStart);
                    }
                }

                if (!string.IsNullOrEmpty(attrName))
                {
                    token.Attributes[attrName.ToLowerInvariant()] = string.IsNullOrEmpty(attrVal) ? attrName.ToLowerInvariant() : DecodeHtmlEntities(attrVal);
                }

                SkipWhitespace();
            }

            bool selfClosing = false;
            if (_pos < _length && _source[_pos] == '/')
            {
                selfClosing = true;
                _pos++;
            }

            if (_pos < _length && _source[_pos] == '>')
            {
                _pos++;
            }

            if (!isEndTag && (selfClosing || SelfClosingTags.Contains(tagName)))
            {
                token.Type = HTMLTokenType.SelfClosingTag;
            }

            return token;
        }

        private void SkipWhitespace()
        {
            while (_pos < _length && char.IsWhiteSpace(_source[_pos]))
            {
                _pos++;
            }
        }

        private string DecodeHtmlEntities(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            return input
                .Replace("&amp;", "&")
                .Replace("&lt;", "<")
                .Replace("&gt;", ">")
                .Replace("&quot;", "\"")
                .Replace("&#39;", "'");
        }
    }
}
