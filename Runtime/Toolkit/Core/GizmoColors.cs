using UnityEngine;

namespace ECDA.VRTutorialKit
{
    // The colours KitGizmos draws with, so a colour means the same thing on every component.
    public static class GizmoColors
    {
        // Where things go: stacks, spawn spread, the spot something moves to.
        public static readonly Color Placement = new Color(0.3f, 0.8f, 1f, 0.9f);
        // The fill of a placement area.
        public static readonly Color Area = new Color(0.3f, 0.8f, 1f, 0.15f);
        // Turning: turn axes and the range something can turn through.
        public static readonly Color Rotation = new Color(1f, 0.7f, 0.2f, 0.9f);
        // A place guidance leads the player to.
        public static readonly Color Target = Color.cyan;
        // The exact spot something shows up at, e.g. where a guidance arrow appears.
        public static readonly Color TargetPoint = Color.red;

        public static readonly Color AxisX = Color.red;
        public static readonly Color AxisY = Color.green;
        public static readonly Color AxisZ = Color.blue;

        // The same colour, fainter: for secondary lines such as a reference direction.
        public static Color Faint(Color color, float alpha = 0.35f) => new Color(color.r, color.g, color.b, alpha);
    }
}
