using System.Collections.Generic;
using UnityEngine;

namespace WebUIBridge.Runtime.Style
{
    public class FontPaletteDefinition
    {
        public string Name { get; set; } = string.Empty;
        public string FontFamily { get; set; } = string.Empty;
        public int BasePalette { get; set; } = 0;
        public Dictionary<int, Color> OverrideColors { get; } = new Dictionary<int, Color>();

        public void GetPaletteColors(out Color primaryColor, out Color sideColor, out Color shadowColor)
        {
            if (Name.Equals("--blue-nabla", System.StringComparison.OrdinalIgnoreCase) || BasePalette == 2)
            {
                primaryColor = new Color(0.38f, 0.65f, 0.98f, 1f); // #60a5fa 3D face
                sideColor = new Color(0.15f, 0.39f, 0.92f, 1f);    // #2563eb 3D bevel
                shadowColor = new Color(0.11f, 0.23f, 0.54f, 1f);  // #1e3a8a 3D shadow
            }
            else if (Name.Equals("--grey-nabla", System.StringComparison.OrdinalIgnoreCase) || BasePalette == 3)
            {
                primaryColor = new Color(0.58f, 0.64f, 0.72f, 1f); // #94a3b8 3D face
                sideColor = new Color(0.28f, 0.33f, 0.41f, 1f);    // #475569 3D bevel
                shadowColor = new Color(0.12f, 0.16f, 0.23f, 1f);  // #1e293b 3D shadow
            }
            else
            {
                primaryColor = new Color(0.95f, 0.6f, 0.2f, 1f);  // default warm orange
                sideColor = new Color(0.85f, 0.4f, 0.1f, 1f);
                shadowColor = new Color(0.5f, 0.2f, 0.05f, 1f);
            }

            if (OverrideColors.TryGetValue(0, out Color ovr0)) primaryColor = ovr0;
            if (OverrideColors.TryGetValue(1, out Color ovr1)) sideColor = ovr1;
            if (OverrideColors.TryGetValue(2, out Color ovr2)) shadowColor = ovr2;
        }
    }
}
