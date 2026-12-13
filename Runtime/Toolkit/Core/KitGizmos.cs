using System.Collections.Generic;
using UnityEngine;
using Conditional = System.Diagnostics.ConditionalAttribute;

namespace ECDA.VRTutorialKit
{
    // Scene-view drawing for OnDrawGizmos and OnDrawGizmosSelected: pose axes, arcs and wedges, ticks, boxes, lines,
    // arrows, cones, spheres, discs and labels. Pick colours from GizmoColors so they mean the same on every component.
    // Methods that take a Pose space read positions and directions in that pose's local space (its position and
    // rotation; scale is ignored). The others take world values.
    // Drawn with Gizmos, so it works in any render pipeline and clicking a drawing selects its object.
    // Editor only: in player builds every call is left out, arguments included.
    public static class KitGizmos
    {
        // Most ticks Ticks draws, so a tiny step doesn't flood the view.
        public const int MaxTicks = 200;

        private const float FillAlpha = 0.25f;         // share of the colour's alpha for wedge, cone and disc fills
        private const float ArrowHeadFraction = 0.25f; // share of an arrow's length taken by its head
        private const float DegreesPerSegment = 5f;    // how finely arcs and circles are drawn
        private const int CircleSegments = 72;

        // Scratch space for line strips and lists: enough for MaxTicks + 1 ticks or a full circle.
        private static readonly Vector3[] Points = new Vector3[(MaxTicks + 1) * 2];
        // Filled sectors of a unit circle in the XY plane, from +X turning around +Z, by whole degrees of sweep.
        private static readonly Dictionary<int, Mesh> SectorMeshes = new Dictionary<int, Mesh>();
        private static Mesh coneMesh;

        // Red, green and blue lines along the pose's X, Y and Z axes.
        [Conditional("UNITY_EDITOR")]
        public static void AxisTriad(Pose pose, float length)
        {
            Line(pose, Vector3.zero, Vector3.right * length, GizmoColors.AxisX);
            Line(pose, Vector3.zero, Vector3.up * length, GizmoColors.AxisY);
            Line(pose, Vector3.zero, Vector3.forward * length, GizmoColors.AxisZ);
        }

        [Conditional("UNITY_EDITOR")]
        public static void Line(Vector3 from, Vector3 to, Color color) => Line(Pose.identity, from, to, color);

        [Conditional("UNITY_EDITOR")]
        public static void Line(Pose space, Vector3 from, Vector3 to, Color color)
        {
            using (new Scope(space, color))
                Gizmos.DrawLine(from, to);
        }

        [Conditional("UNITY_EDITOR")]
        public static void Arrow(Vector3 from, Vector3 to, Color color) => Arrow(Pose.identity, from, to, color);

        // A line from 'from' with a solid cone head ending at 'to'.
        [Conditional("UNITY_EDITOR")]
        public static void Arrow(Pose space, Vector3 from, Vector3 to, Color color)
        {
            Vector3 along = to - from;
            float length = along.magnitude;
            if (length < Mathf.Epsilon) return;

            Vector3 direction = along / length;
            float head = length * ArrowHeadFraction;
            Vector3 headBase = to - direction * head;
            using (new Scope(space, color))
            {
                Gizmos.DrawLine(from, headBase);
                Gizmos.DrawMesh(ConeMesh(), headBase, Quaternion.LookRotation(direction), new Vector3(head * 0.4f, head * 0.4f, head));
            }
        }

        [Conditional("UNITY_EDITOR")]
        public static void Ticks(Vector3 from, Vector3 to, float step, float size, Color color) =>
            Ticks(Pose.identity, from, to, step, size, color);

        // Short lines across the line from 'from' to 'to': one at 'from', then one every 'step', each 'size' long.
        // At most MaxTicks + 1. They lie along whichever of X or Y is further from the line's direction.
        [Conditional("UNITY_EDITOR")]
        public static void Ticks(Pose space, Vector3 from, Vector3 to, float step, float size, Color color)
        {
            Vector3 along = to - from;
            float length = along.magnitude;
            if (step <= 0f || length < Mathf.Epsilon) return;

            Vector3 direction = along / length;
            Vector3 across = Mathf.Abs(direction.x) < 0.9f ? Vector3.right : Vector3.up;
            Vector3 side = Vector3.ProjectOnPlane(across, direction).normalized * (size * 0.5f);
            int count = Mathf.Min(Mathf.FloorToInt(length / step), MaxTicks) + 1;
            for (int i = 0; i < count; i++)
            {
                Vector3 point = from + direction * (i * step);
                Points[i * 2] = point - side;
                Points[i * 2 + 1] = point + side;
            }
            using (new Scope(space, color))
                Gizmos.DrawLineList(new System.ReadOnlySpan<Vector3>(Points, 0, count * 2));
        }

        [Conditional("UNITY_EDITOR")]
        public static void Box(Vector3 center, Vector3 size, Color outline, Color fill = default) =>
            Box(Pose.identity, center, size, outline, fill);

        // A box's edges, and a translucent fill if fill has any alpha.
        [Conditional("UNITY_EDITOR")]
        public static void Box(Pose space, Vector3 center, Vector3 size, Color outline, Color fill = default)
        {
            using (new Scope(space, outline))
                Gizmos.DrawWireCube(center, size);
            if (fill.a > 0f)
                using (new Scope(space, fill))
                    Gizmos.DrawCube(center, size);
        }

        // An arc around the axis, centred on the pose's origin, from fromAngle to toAngle in degrees. Angles count from
        // the first of the axis's Perpendiculars and turn as Quaternion.AngleAxis does. 360 degrees or more is a full circle.
        [Conditional("UNITY_EDITOR")]
        public static void Arc(Pose space, Axis axis, float fromAngle, float toAngle, float radius, Color color)
        {
            ArcFrame(axis, fromAngle, toAngle, out Vector3 normal, out Vector3 start, out float sweep);
            using (new Scope(space, color))
                ArcOutline(Vector3.zero, normal, start, sweep, radius, false);
        }

        // A translucent filled wedge with an outlined edge and spokes to both ends, around the axis, centred on the
        // pose's origin. Angles as for Arc. 360 degrees or more is a full disc, without spokes.
        [Conditional("UNITY_EDITOR")]
        public static void Wedge(Pose space, Axis axis, float fromAngle, float toAngle, float radius, Color color)
        {
            ArcFrame(axis, fromAngle, toAngle, out Vector3 normal, out Vector3 start, out float sweep);
            using (new Scope(space, Faded(color, FillAlpha)))
                Sector(Vector3.zero, normal, start, sweep, radius);
            using (new Scope(space, color))
                ArcOutline(Vector3.zero, normal, start, sweep, radius, true);
        }

        [Conditional("UNITY_EDITOR")]
        public static void Cone(Vector3 apex, Vector3 direction, float halfAngle, float length, Color color) =>
            Cone(Pose.identity, apex, direction, halfAngle, length, color);

        // A cone from the apex along direction, e.g. for an angle tolerance. halfAngle is the angle between its side and
        // its centre line, in degrees, up to 89; length is the distance from apex to base. Drawn as the base ring, four
        // side lines and a faint base fill. At 0 degrees it's just the centre line.
        [Conditional("UNITY_EDITOR")]
        public static void Cone(Pose space, Vector3 apex, Vector3 direction, float halfAngle, float length, Color color)
        {
            if (direction.sqrMagnitude < Mathf.Epsilon) return;
            direction.Normalize();
            Vector3 baseCenter = apex + direction * length;
            float radius = Mathf.Tan(Mathf.Clamp(halfAngle, 0f, 89f) * Mathf.Deg2Rad) * length;
            if (radius <= 0f)
            {
                Line(space, apex, baseCenter, color);
                return;
            }

            Vector3 tangent = Vector3.Cross(direction, Vector3.up);
            if (tangent.sqrMagnitude < 0.0001f) tangent = Vector3.Cross(direction, Vector3.right);
            tangent.Normalize();
            Vector3 bitangent = Vector3.Cross(direction, tangent) * radius;
            tangent *= radius;

            using (new Scope(space, Faded(color, FillAlpha)))
                Sector(baseCenter, direction, tangent.normalized, 360f, radius);
            using (new Scope(space, color))
            {
                Circle(baseCenter, direction, radius);
                Gizmos.DrawLine(apex, baseCenter + tangent);
                Gizmos.DrawLine(apex, baseCenter - tangent);
                Gizmos.DrawLine(apex, baseCenter + bitangent);
                Gizmos.DrawLine(apex, baseCenter - bitangent);
            }
        }

        [Conditional("UNITY_EDITOR")]
        public static void Sphere(Vector3 center, float radius, Color color, bool solid = false) =>
            Sphere(Pose.identity, center, radius, color, solid);

        // A sphere marker, wire or solid.
        [Conditional("UNITY_EDITOR")]
        public static void Sphere(Pose space, Vector3 center, float radius, Color color, bool solid = false)
        {
            using (new Scope(space, color))
            {
                if (solid) Gizmos.DrawSphere(center, radius);
                else Gizmos.DrawWireSphere(center, radius);
            }
        }

        [Conditional("UNITY_EDITOR")]
        public static void Disc(Vector3 center, Vector3 normal, float radius, Color color, bool solid = false) =>
            Disc(Pose.identity, center, normal, radius, color, solid);

        // A flat circle marker facing along normal: a ring, or a translucent fill inside the ring if solid.
        [Conditional("UNITY_EDITOR")]
        public static void Disc(Pose space, Vector3 center, Vector3 normal, float radius, Color color, bool solid = false)
        {
            if (normal.sqrMagnitude < Mathf.Epsilon) return;
            normal.Normalize();
            if (solid)
                using (new Scope(space, Faded(color, FillAlpha)))
                    Sector(center, normal, AnyPerpendicular(normal), 360f, radius);
            using (new Scope(space, color))
                Circle(center, normal, radius);
        }

        [Conditional("UNITY_EDITOR")]
        public static void Label(Vector3 position, string text, Color color) => Label(Pose.identity, position, text, color);

        // Text at a point, in the Scene view only. Gizmos can't draw text, so labels are collected here and drawn
        // once the Scene view has finished rendering.
        [Conditional("UNITY_EDITOR")]
        public static void Label(Pose space, Vector3 position, string text, Color color)
        {
#if UNITY_EDITOR
            Camera camera = Camera.current;
            if (camera == null || camera.cameraType != CameraType.SceneView) return;
            if (Event.current == null || Event.current.type != EventType.Repaint) return; // not during click picking
            Labels.Add(new QueuedLabel { position = space.position + space.rotation * position, text = text, color = color });
#endif
        }

        private static void ArcFrame(Axis axis, float fromAngle, float toAngle, out Vector3 normal, out Vector3 start, out float sweep)
        {
            normal = axis.ToVector();
            start = Quaternion.AngleAxis(fromAngle, normal) * axis.Perpendiculars().Item1;
            sweep = Mathf.Min(toAngle - fromAngle, 360f);
        }

        // Draws with the current Gizmos matrix and colour.
        private static void ArcOutline(Vector3 center, Vector3 normal, Vector3 start, float sweep, float radius, bool spokes)
        {
            if (sweep >= 360f)
            {
                Circle(center, normal, radius);
                return;
            }
            if (sweep <= 0f)
            {
                if (spokes) Gizmos.DrawLine(center, center + start * radius);
                return;
            }

            int segments = Mathf.Max(2, Mathf.CeilToInt(sweep / DegreesPerSegment));
            for (int i = 0; i <= segments; i++)
                Points[i] = center + Quaternion.AngleAxis(sweep * i / segments, normal) * start * radius;
            Gizmos.DrawLineStrip(new System.ReadOnlySpan<Vector3>(Points, 0, segments + 1), false);

            if (!spokes) return;
            Gizmos.DrawLine(center, Points[0]);
            Gizmos.DrawLine(center, Points[segments]);
        }

        private static void Circle(Vector3 center, Vector3 normal, float radius)
        {
            Vector3 start = AnyPerpendicular(normal);
            for (int i = 0; i < CircleSegments; i++)
                Points[i] = center + Quaternion.AngleAxis(360f * i / CircleSegments, normal) * start * radius;
            Gizmos.DrawLineStrip(new System.ReadOnlySpan<Vector3>(Points, 0, CircleSegments), true);
        }

        // A filled sector from start, turning sweep degrees around normal. Draws with the current Gizmos matrix and colour.
        private static void Sector(Vector3 center, Vector3 normal, Vector3 start, float sweep, float radius)
        {
            int degrees = Mathf.Clamp(Mathf.RoundToInt(sweep), 0, 360);
            if (degrees == 0 || radius <= 0f) return;
            // The mesh's +Z becomes normal and its +X becomes start.
            Quaternion rotation = Quaternion.LookRotation(normal, Vector3.Cross(normal, start));
            Gizmos.DrawMesh(SectorMesh(degrees), center, rotation, new Vector3(radius, radius, 1f));
        }

        private static Vector3 AnyPerpendicular(Vector3 normal)
        {
            Vector3 perpendicular = Vector3.Cross(normal, Vector3.up);
            if (perpendicular.sqrMagnitude < 0.0001f) perpendicular = Vector3.Cross(normal, Vector3.right);
            return perpendicular.normalized;
        }

        private static Color Faded(Color color, float share) => new Color(color.r, color.g, color.b, color.a * share);

        // Both faces, so it shows from either side.
        private static Mesh SectorMesh(int degrees)
        {
            if (SectorMeshes.TryGetValue(degrees, out Mesh cached) && cached != null) return cached;

            int segments = Mathf.Max(1, Mathf.CeilToInt(degrees / DegreesPerSegment));
            int ring = segments + 1;
            var vertices = new Vector3[(ring + 1) * 2];
            var normals = new Vector3[vertices.Length];
            var triangles = new int[segments * 6];
            for (int side = 0; side < 2; side++)
            {
                int offset = side * (ring + 1);
                normals[offset] = side == 0 ? Vector3.back : Vector3.forward;
                for (int i = 0; i < ring; i++)
                {
                    vertices[offset + 1 + i] = Quaternion.AngleAxis(degrees * (float)i / segments, Vector3.forward) * Vector3.right;
                    normals[offset + 1 + i] = normals[offset];
                }
                for (int i = 0; i < segments; i++)
                {
                    int t = (side * segments + i) * 3;
                    triangles[t] = offset;
                    triangles[t + 1] = offset + 1 + (side == 0 ? i + 1 : i);
                    triangles[t + 2] = offset + 1 + (side == 0 ? i : i + 1);
                }
            }

            var mesh = new Mesh { name = $"KitGizmos sector {degrees}", hideFlags = HideFlags.HideAndDontSave };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = triangles;
            SectorMeshes[degrees] = mesh;
            return mesh;
        }

        // A cone of radius 1 and height 1, base at the origin, pointing along +Z.
        private static Mesh ConeMesh()
        {
            if (coneMesh != null) return coneMesh;

            const int segments = 16;
            var vertices = new Vector3[segments + 2];
            var triangles = new int[segments * 6];
            int tip = segments, baseCenter = segments + 1;
            for (int i = 0; i < segments; i++)
                vertices[i] = Quaternion.AngleAxis(360f * i / segments, Vector3.forward) * Vector3.right;
            vertices[tip] = Vector3.forward;
            vertices[baseCenter] = Vector3.zero;
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments, t = i * 6;
                triangles[t] = i; triangles[t + 1] = next; triangles[t + 2] = tip;
                triangles[t + 3] = next; triangles[t + 4] = i; triangles[t + 5] = baseCenter;
            }

            coneMesh = new Mesh { name = "KitGizmos cone", hideFlags = HideFlags.HideAndDontSave, vertices = vertices, triangles = triangles };
            coneMesh.RecalculateNormals();
            return coneMesh;
        }

        // Sets Gizmos' matrix and colour for a block, and puts them back after.
        private readonly struct Scope : System.IDisposable
        {
            private readonly Matrix4x4 previousMatrix;
            private readonly Color previousColor;

            public Scope(Pose space, Color color)
            {
                previousMatrix = Gizmos.matrix;
                previousColor = Gizmos.color;
                Gizmos.matrix = Matrix4x4.TRS(space.position, space.rotation, Vector3.one);
                Gizmos.color = color;
            }

            public void Dispose()
            {
                Gizmos.matrix = previousMatrix;
                Gizmos.color = previousColor;
            }
        }

#if UNITY_EDITOR
        private struct QueuedLabel
        {
            public Vector3 position;
            public string text;
            public Color color;
        }

        private static readonly List<QueuedLabel> Labels = new List<QueuedLabel>();
        private static GUIStyle labelStyle;

        [UnityEditor.InitializeOnLoadMethod]
        private static void HookLabels() => UnityEditor.SceneView.duringSceneGui += DrawLabels;

        // Runs after the Scene view has rendered its gizmos for this repaint.
        private static void DrawLabels(UnityEditor.SceneView view)
        {
            if (Event.current.type != EventType.Repaint || Labels.Count == 0) return;
            labelStyle ??= new GUIStyle(UnityEditor.EditorStyles.label);
            foreach (QueuedLabel label in Labels)
            {
                labelStyle.normal.textColor = label.color;
                UnityEditor.Handles.Label(label.position, label.text, labelStyle);
            }
            Labels.Clear();
        }
#endif
    }
}
