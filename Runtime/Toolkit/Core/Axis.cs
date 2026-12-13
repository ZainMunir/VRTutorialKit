using UnityEngine;

namespace ECDA.VRTutorialKit
{
    // One of a transform's local axes, for picking which way something stacks or turns in the Inspector.
    public enum Axis { X, Y, Z }

    public static class AxisExtensions
    {
        public static Vector3 ToVector(this Axis axis) => axis switch
        {
            Axis.X => Vector3.right,
            Axis.Y => Vector3.up,
            _ => Vector3.forward,
        };

        // The two axes at right angles to this one.
        public static (Vector3, Vector3) Perpendiculars(this Axis axis) => axis switch
        {
            Axis.X => (Vector3.up, Vector3.forward),
            Axis.Y => (Vector3.right, Vector3.forward),
            _ => (Vector3.right, Vector3.up),
        };
    }
}
