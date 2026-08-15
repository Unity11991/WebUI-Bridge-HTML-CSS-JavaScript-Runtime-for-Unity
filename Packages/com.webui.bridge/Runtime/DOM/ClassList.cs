using System;
using System.Collections;
using System.Collections.Generic;

namespace WebUIBridge.Runtime.DOM
{
    public class ClassList : IEnumerable<string>
    {
        private readonly Element _ownerElement;
        private readonly HashSet<string> _classes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public ClassList(Element ownerElement)
        {
            _ownerElement = ownerElement;
        }

        public int Count => _classes.Count;
        public int Length => _classes.Count;

        public void Add(string className)
        {
            if (string.IsNullOrWhiteSpace(className)) return;
            string[] tokens = className.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            bool changed = false;
            foreach (var token in tokens)
            {
                if (_classes.Add(token))
                {
                    changed = true;
                }
            }
            if (changed) UpdateElementClassName();
        }

        public void Remove(string className)
        {
            if (string.IsNullOrWhiteSpace(className)) return;
            string[] tokens = className.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            bool changed = false;
            foreach (var token in tokens)
            {
                if (_classes.Remove(token))
                {
                    changed = true;
                }
            }
            if (changed) UpdateElementClassName();
        }

        public bool Toggle(string className)
        {
            if (Contains(className))
            {
                Remove(className);
                return false;
            }
            else
            {
                Add(className);
                return true;
            }
        }

        public bool Contains(string className)
        {
            if (string.IsNullOrWhiteSpace(className)) return false;
            return _classes.Contains(className.Trim());
        }

        public void Clear()
        {
            _classes.Clear();
            UpdateElementClassName();
        }

        public void SetFromClassName(string classAttr)
        {
            _classes.Clear();
            if (!string.IsNullOrWhiteSpace(classAttr))
            {
                string[] tokens = classAttr.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var token in tokens)
                {
                    _classes.Add(token);
                }
            }
        }

        private void UpdateElementClassName()
        {
            _ownerElement?.SetAttributeInternal("class", string.Join(" ", _classes));
            _ownerElement?.UpdateBoundVisualElementClassList();
        }

        public override string ToString()
        {
            return string.Join(" ", _classes);
        }

        public IEnumerator<string> GetEnumerator()
        {
            return _classes.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
