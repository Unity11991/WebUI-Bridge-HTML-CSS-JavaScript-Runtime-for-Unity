using System;
using System.Collections.Generic;
using System.Net;
using System.Text.RegularExpressions;

namespace WebUIBridge.Runtime.HTML
{
    public static class HTMLEntityDecoder
    {
        private static readonly Dictionary<string, string> NamedEntities = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "&nbsp;", "\u00A0" },
            { "&iexcl;", "¡" },
            { "&cent;", "¢" },
            { "&pound;", "£" },
            { "&curren;", "¤" },
            { "&yen;", "¥" },
            { "&brvbar;", "¦" },
            { "&sect;", "§" },
            { "&uml;", "¨" },
            { "&copy;", "©" },
            { "&ordf;", "ª" },
            { "&laquo;", "«" },
            { "&not;", "¬" },
            { "&shy;", "\u00AD" },
            { "&reg;", "®" },
            { "&macr;", "¯" },
            { "&deg;", "°" },
            { "&plusmn;", "±" },
            { "&sup2;", "²" },
            { "&sup3;", "³" },
            { "&acute;", "´" },
            { "&micro;", "µ" },
            { "&para;", "¶" },
            { "&middot;", "·" },
            { "&cedil;", "¸" },
            { "&sup1;", "¹" },
            { "&ordm;", "º" },
            { "&raquo;", "»" },
            { "&frac14;", "¼" },
            { "&frac12;", "½" },
            { "&frac34;", "¾" },
            { "&iquest;", "¿" },
            { "&times;", "×" },
            { "&divide;", "÷" },
            { "&trade;", "™" },
            { "&euro;", "€" },
            { "&fnof;", "ƒ" },
            { "&Alpha;", "Α" },
            { "&Beta;", "Β" },
            { "&Gamma;", "Γ" },
            { "&Delta;", "Δ" },
            { "&Epsilon;", "Ε" },
            { "&Zeta;", "Ζ" },
            { "&Eta;", "Η" },
            { "&Theta;", "Θ" },
            { "&Iota;", "Ι" },
            { "&Kappa;", "Κ" },
            { "&Lambda;", "Λ" },
            { "&Mu;", "Μ" },
            { "&Nu;", "Ν" },
            { "&Xi;", "Ξ" },
            { "&Omicron;", "Ο" },
            { "&Pi;", "Π" },
            { "&Rho;", "Ρ" },
            { "&Sigma;", "Σ" },
            { "&Tau;", "Τ" },
            { "&Upsilon;", "Υ" },
            { "&Phi;", "Φ" },
            { "&Chi;", "Χ" },
            { "&Psi;", "Ψ" },
            { "&Omega;", "Ω" },
            { "&alpha;", "α" },
            { "&beta;", "β" },
            { "&gamma;", "γ" },
            { "&delta;", "δ" },
            { "&epsilon;", "ε" },
            { "&zeta;", "ζ" },
            { "&eta;", "η" },
            { "&theta;", "θ" },
            { "&iota;", "ι" },
            { "&kappa;", "κ" },
            { "&lambda;", "λ" },
            { "&mu;", "μ" },
            { "&nu;", "ν" },
            { "&xi;", "ξ" },
            { "&omicron;", "ο" },
            { "&pi;", "π" },
            { "&rho;", "ρ" },
            { "&sigmaf;", "ς" },
            { "&sigma;", "σ" },
            { "&tau;", "τ" },
            { "&upsilon;", "υ" },
            { "&phi;", "φ" },
            { "&chi;", "χ" },
            { "&psi;", "ψ" },
            { "&omega;", "ω" },
            { "&larr;", "←" },
            { "&uarr;", "↑" },
            { "&rarr;", "→" },
            { "&darr;", "↓" },
            { "&harr;", "↔" },
            { "&crarr;", "↵" },
            { "&forall;", "∀" },
            { "&part;", "∂" },
            { "&exist;", "∃" },
            { "&empty;", "∅" },
            { "&nabla;", "∇" },
            { "&isin;", "∈" },
            { "&notin;", "∉" },
            { "&ni;", "∋" },
            { "&prod;", "∏" },
            { "&sum;", "∑" },
            { "&minus;", "−" },
            { "&lowast;", "∗" },
            { "&radic;", "√" },
            { "&prop;", "∝" },
            { "&infin;", "∞" },
            { "&ang;", "∠" },
            { "&and;", "∧" },
            { "&or;", "∨" },
            { "&cap;", "∩" },
            { "&cup;", "∪" },
            { "&int;", "∫" },
            { "&there4;", "∴" },
            { "&sim;", "∼" },
            { "&cong;", "≅" },
            { "&asymp;", "≈" },
            { "&ne;", "≠" },
            { "&equiv;", "≡" },
            { "&le;", "≤" },
            { "&ge;", "≥" },
            { "&sub;", "⊂" },
            { "&sup;", "⊃" },
            { "&nsub;", "⊄" },
            { "&sube;", "⊆" },
            { "&supe;", "⊇" },
            { "&oplus;", "⊕" },
            { "&otimes;", "⊗" },
            { "&perp;", "⊥" },
            { "&sdot;", "⋅" },
            { "&spades;", "♠" },
            { "&clubs;", "♣" },
            { "&hearts;", "♥" },
            { "&diams;", "♦" },
            { "&loz;", "◊" },
            { "&bull;", "•" },
            { "&hellip;", "…" },
            { "&prime;", "′" },
            { "&Prime;", "″" },
            { "&oline;", "‾" },
            { "&frasl;", "⁄" },
            { "&weierp;", "℘" },
            { "&image;", "ℑ" },
            { "&real;", "ℜ" },
            { "&alefsym;", "ℵ" },
            { "&dagger;", "†" },
            { "&Dagger;", "‡" },
            { "&permil;", "‰" },
            { "&lsaquo;", "‹" },
            { "&rsaquo;", "›" }
        };

        public static string Decode(string input)
        {
            if (string.IsNullOrEmpty(input) || !input.Contains("&")) return input ?? string.Empty;

            // 1. Standard WebUtility decoding for basic and numeric entities
            string result = WebUtility.HtmlDecode(input);

            // 2. Decode any remaining named entities
            if (result.Contains("&"))
            {
                foreach (var kvp in NamedEntities)
                {
                    if (result.Contains(kvp.Key))
                    {
                        result = result.Replace(kvp.Key, kvp.Value);
                    }
                }
            }

            // 3. Fallback Regex for numeric entities (decimal &#123; and hex &#x1F600;)
            if (result.Contains("&#"))
            {
                result = Regex.Replace(result, @"&#([0-9]+);", m =>
                {
                    if (int.TryParse(m.Groups[1].Value, out int code))
                    {
                        return char.ConvertFromUtf32(code);
                    }
                    return m.Value;
                });

                result = Regex.Replace(result, @"&#[xX]([0-9a-fA-F]+);", m =>
                {
                    if (int.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out int code))
                    {
                        return char.ConvertFromUtf32(code);
                    }
                    return m.Value;
                });
            }

            return result;
        }
    }
}
