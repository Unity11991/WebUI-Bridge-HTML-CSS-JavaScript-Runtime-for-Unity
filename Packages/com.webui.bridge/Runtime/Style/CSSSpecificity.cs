using System;

namespace WebUIBridge.Runtime.Style
{
    /// <summary>
    /// Implements W3C CSS Specificity calculation tuple (Inline, ID, Class/Pseudo, Tag).
    /// </summary>
    public struct CSSSpecificity : IComparable<CSSSpecificity>
    {
        public int Inline;
        public int ID;
        public int ClassOrPseudo;
        public int Tag;

        public CSSSpecificity(int inline, int id, int classOrPseudo, int tag)
        {
            Inline = inline;
            ID = id;
            ClassOrPseudo = classOrPseudo;
            Tag = tag;
        }

        public int CompareTo(CSSSpecificity other)
        {
            if (Inline != other.Inline) return Inline.CompareTo(other.Inline);
            if (ID != other.ID) return ID.CompareTo(other.ID);
            if (ClassOrPseudo != other.ClassOrPseudo) return ClassOrPseudo.CompareTo(other.ClassOrPseudo);
            return Tag.CompareTo(other.Tag);
        }

        public override string ToString()
        {
            return $"({Inline},{ID},{ClassOrPseudo},{Tag})";
        }
    }
}
