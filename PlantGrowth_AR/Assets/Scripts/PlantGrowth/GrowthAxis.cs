using System;
using UnityEngine;

namespace PlantGrowth
{
    /// <summary>Samples a connected growing axis and lateral roots in local meters.</summary>
    public sealed class GrowthAxis : MonoBehaviour
    {
        [SerializeField] private Material rootMaterial;
        [SerializeField] private Material hypocotylMaterial;

        private const float Millimeter = 0.001f;
        private const int RootSegments = 48;
        private const int ShootSegments = 48;
        private const int BranchSegments = 16;
        private const float FinalJunction = 5f / 12f;

        // Phase 01 tube control points in Blender millimeters, converted to Unity on evaluation.
        private static readonly Vector3 EarlyJunction = new Vector3(-1.43544f, -3.29422f, 6.09931f);
        private static readonly Vector3 Emergence = new Vector3(-1.75090f, -3.61897f, 7.33871f);

        private static readonly Vector3[] RadiclePath =
        {
            EarlyJunction, Emergence, new Vector3(-1.36f, -6.15f, 6.59f),
            new Vector3(-0.66f, -7.9f, 4.33f), new Vector3(0.18f, -9.3f, 2.73f)
        };

        private static readonly Vector3[] SeedlingRootPath =
        {
            EarlyJunction, Emergence, new Vector3(-1.36f, -6.15f, 6.59f),
            new Vector3(-0.66f, -7.9f, 4.33f), new Vector3(0.85f, -11.8f, 1.68f),
            new Vector3(3.47f, -16.3f, 1.08f), new Vector3(4.13f, -21f, 0.83f),
            new Vector3(1.9f, -27.2f, 0.51f)
        };

        // Stage 04 uses one source curve, from the primary tip through the junction to the leaf fork.
        private static readonly Vector3[] SproutAxisPath =
        {
            new Vector3(-2.4f, -31.4f, 0.62f), new Vector3(1.4f, -22.4f, 0.77f),
            new Vector3(-2.5f, -15.9f, 1.2f), new Vector3(-6.8f, -10.2f, 3.2f),
            new Vector3(-7.6f, -6.8f, 6.3f), new Vector3(-4.7f, -4.5f, 10.1f),
            new Vector3(-2.8f, -1.73f, 16.7f), new Vector3(1.9f, 1.3f, 26.7f),
            new Vector3(3.4f, 2.4f, 40.1f), new Vector3(1.1f, 2.67f, 51.3f),
            new Vector3(1.6f, 2.95f, 58.15f), new Vector3(3.8f, 2.94f, 61.8f),
            new Vector3(5.2f, 2.8f, 62f)
        };

        private static readonly float[] RadicleRadii = { 0.46f, 0.47f, 0.36f, 0.19f, 0.037f };
        private static readonly float[] SeedlingRadii = { 0.53f, 0.52f, 0.48f, 0.37f, 0.18f, 0.042f };
        private static readonly float[] SproutRadii =
            { 0.036f, 0.19f, 0.4f, 0.58f, 0.75f, 0.98f, 1.35f, 1.58f, 1.55f, 1.35f, 1.04f, 0.8f, 0.6f };

        private readonly struct BranchShape
        {
            public readonly float Attachment;
            public readonly float Radius;
            public readonly Vector3[] Offsets;

            public BranchShape(float attachment, float radius, Vector3 first, Vector3 middle, Vector3 tip)
            {
                Attachment = attachment;
                Radius = radius;
                Offsets = new[] { Vector3.zero, first, middle, tip };
            }
        }

        private static readonly BranchShape[] SeedlingBranches =
        {
            new BranchShape(0.57f, 0.15f, new Vector3(0.35f, -0.84f, 0.15f), new Vector3(1.6f, -1.34f, 0.02f), new Vector3(3.23f, -2.93f, -0.57f)),
            new BranchShape(0.73f, 0.14f, new Vector3(-0.42f, -0.69f, 0.04f), new Vector3(-1.62f, -1.26f, 0.23f), new Vector3(-2.29f, -3.81f, -0.53f))
        };

        private static readonly BranchShape[] SproutBranches =
        {
            new BranchShape(0.35f, 0.25f, new Vector3(0.9f, -0.4f, -0.3f), new Vector3(3.8f, -1.8f, -1.52f), new Vector3(5.65f, -4.45f, -2.32f)),
            new BranchShape(0.47f, 0.21f, new Vector3(-0.9f, -0.47f, -0.12f), new Vector3(-3.3f, -0.98f, -0.59f), new Vector3(-6.1f, -4.7f, -1.44f)),
            new BranchShape(0.62f, 0.18f, new Vector3(0.82f, -0.39f, 0.15f), new Vector3(3.59f, -2.23f, 0.25f), new Vector3(6.14f, -6.85f, -0.57f)),
            new BranchShape(0.77f, 0.145f, new Vector3(-0.67f, -0.72f, -0.12f), new Vector3(-2.87f, -2.16f, 0.12f), new Vector3(-4.1f, -5.65f, -0.25f))
        };

        private static readonly Vector2[] BranchWindows =
        {
            new Vector2(12.25f, 17f), new Vector2(15.5f, 20f),
            new Vector2(22f, 27.5f), new Vector2(24.5f, 29.8f)
        };

        private Tube axis;
        private Tube[] laterals;
        private float sampleTime = -1f;
        private float sampleHypocotylLengthMultiplier = 1f;

        public Vector3 CrownPosition { get; private set; } = ToUnity(EarlyJunction);
        public Vector3 JunctionPosition { get; private set; } = ToUnity(EarlyJunction);
        // Diem nam tren tam than (giua tru duoi la mam), dung cho hotspot Hypocotyl.
        public Vector3 HypocotylMidPosition { get; private set; } = ToUnity(EarlyJunction);
        public Vector3 PrimaryRootMidPosition { get; private set; } = ToUnity(EarlyJunction);
        public Vector3 LateralRootMidPosition { get; private set; } = ToUnity(EarlyJunction);
        public Vector3 RootTipPosition { get; private set; } = ToUnity(EarlyJunction);
        public float PrimaryRootLength { get; private set; }
        public float HypocotylLength { get; private set; }
        public int VisibleLateralRoots { get; private set; }

        public void Sample(float seconds) => Sample(seconds, 1f);

        public void Sample(float seconds, float hypocotylLengthMultiplier)
        {
            seconds = float.IsFinite(seconds) ? Mathf.Clamp(seconds, 0f, 30f) : 0f;
            hypocotylLengthMultiplier = float.IsFinite(hypocotylLengthMultiplier) && hypocotylLengthMultiplier > 0f
                ? hypocotylLengthMultiplier : 1f;
            if (sampleTime == seconds && sampleHypocotylLengthMultiplier == hypocotylLengthMultiplier)
                return;

            Initialize();
            sampleTime = seconds;
            sampleHypocotylLengthMultiplier = hypocotylLengthMultiplier;
            float emerge = Progress(seconds, 5f, 10f);
            float elongate = Progress(seconds, 10f, 20f);
            float rise = Progress(seconds, 20f, 30f);
            JunctionPosition = ToUnity(RootPoint(0f, emerge, elongate, rise));
            CrownPosition = ShootPoint(1f, rise, hypocotylLengthMultiplier);
            HypocotylMidPosition = JunctionPosition;
            PrimaryRootMidPosition = JunctionPosition;
            LateralRootMidPosition = JunctionPosition;
            RootTipPosition = ToUnity(RootPoint(1f, emerge, elongate, rise));
            PrimaryRootLength = 0f;
            HypocotylLength = 0f;
            VisibleLateralRoots = 0;
            if (emerge <= 0f)
            {
                axis.Visible = false;
                foreach (Tube lateral in laterals)
                    lateral.Visible = false;
                return;
            }

            DrawAxis(emerge, elongate, rise, hypocotylLengthMultiplier);
            for (int index = 0; index < laterals.Length; index++)
                DrawBranch(index, seconds, emerge, elongate, rise);
        }

        private void Initialize()
        {
            if (axis != null)
                return;
            if (rootMaterial == null || hypocotylMaterial == null)
                throw new InvalidOperationException($"{nameof(GrowthAxis)} requires the Phase 01 root and hypocotyl materials.");

            axis = new Tube("Primary Root and Hypocotyl", transform, RootSegments + ShootSegments + 1,
                16, RootSegments, rootMaterial, hypocotylMaterial);
            laterals = new Tube[SproutBranches.Length];
            for (int index = 0; index < laterals.Length; index++)
                laterals[index] = new Tube($"Lateral Root {index + 1}", transform, BranchSegments + 1,
                    8, BranchSegments, rootMaterial);
        }

        private void DrawAxis(float emerge, float elongate, float rise, float hypocotylLengthMultiplier)
        {
            Vector3 previous = RootTipPosition;
            int primaryRootAnchorRing = RootSegments * 3 / 10;
            for (int ring = 0; ring <= RootSegments; ring++)
            {
                float u = 1f - (float)ring / RootSegments;
                Vector3 center = ToUnity(RootPoint(u, emerge, elongate, rise));
                float earlyRadius = Mathf.Lerp(ShapeAt(RadicleRadii, u) * Mathf.Sqrt(emerge),
                    ShapeAt(SeedlingRadii, u), elongate);
                float radius = Mathf.Lerp(earlyRadius, ShapeAt(SproutRadii, FinalJunction * (1f - u)), rise);
                axis.SetRing(ring, center, radius * Millimeter);
                if (ring == primaryRootAnchorRing)
                    PrimaryRootMidPosition = center;
                PrimaryRootLength += Vector3.Distance(previous, center);
                previous = center;
            }

            bool hasShoot = rise > 0f;
            if (hasShoot)
            {
                for (int ring = 1; ring <= ShootSegments; ring++)
                {
                    float u = (float)ring / ShootSegments;
                    float pathT = Mathf.Lerp(FinalJunction, 1f, u);
                    Vector3 center = ShootPoint(pathT, rise, hypocotylLengthMultiplier);
                    float earlyRadius = Mathf.Lerp(SeedlingRadii[0], 0.14f, u);
                    float radius = Mathf.Lerp(earlyRadius, ShapeAt(SproutRadii, pathT), rise);
                    // At emergence the stem body is tiny, but the first ring stays shared with the root.
                    radius *= Mathf.Lerp(1f, Mathf.Sqrt(rise), u);
                    axis.SetRing(RootSegments + ring, center, radius * Millimeter);
                    HypocotylLength += Vector3.Distance(previous, center);
                    if (ring == ShootSegments / 2)
                        HypocotylMidPosition = center;
                    previous = center;
                }
            }
            axis.Render(hasShoot ? RootSegments + ShootSegments + 1 : RootSegments + 1, hasShoot,
                hypocotylLengthMultiplier);
        }

        private Vector3 ShootPoint(float pathT, float rise, float lengthMultiplier)
        {
            Vector3 center = ToUnity(Vector3.Lerp(EarlyJunction, PointAt(SproutAxisPath, pathT), rise));
            return JunctionPosition + (center - JunctionPosition) * lengthMultiplier;
        }

        private void DrawBranch(int index, float seconds, float emerge, float elongate, float rise)
        {
            float growth = Progress(seconds, BranchWindows[index].x, BranchWindows[index].y);
            Tube branch = laterals[index];
            if (growth <= 0f)
            {
                branch.Visible = false;
                return;
            }

            VisibleLateralRoots++;
            bool captureAnchor = VisibleLateralRoots == 1;
            int lateralAnchorRing = BranchSegments * 2 / 3;
            BranchShape end = SproutBranches[index];
            BranchShape start = index < SeedlingBranches.Length ? SeedlingBranches[index] : end;
            float attachment = Mathf.Lerp(start.Attachment, end.Attachment, rise);
            Vector3 origin = RootPoint(attachment, emerge, elongate, rise);
            float baseRadius = Mathf.Lerp(start.Radius, end.Radius, rise) * Mathf.Sqrt(growth);
            for (int ring = 0; ring <= BranchSegments; ring++)
            {
                float u = (float)ring / BranchSegments;
                float t = u * growth;
                Vector3 offset = Vector3.Lerp(PointAt(start.Offsets, t), PointAt(end.Offsets, t), rise);
                float radius = ShapeAtBranch(baseRadius, u);
                Vector3 ringCenter = ToUnity(origin + offset);
                branch.SetRing(ring, ringCenter, radius * Millimeter);
                if (captureAnchor && ring == lateralAnchorRing)
                    LateralRootMidPosition = ringCenter;
            }
            branch.Render(BranchSegments + 1, false);
        }

        private static Vector3 RootPoint(float u, float emerge, float elongate, float rise)
        {
            Vector3 early = Vector3.Lerp(PointAt(RadiclePath, u * emerge), PointAt(SeedlingRootPath, u), elongate);
            return Vector3.Lerp(early, PointAt(SproutAxisPath, FinalJunction * (1f - u)), rise);
        }

        private static Vector3 ToUnity(Vector3 point) => new Vector3(-point.x, point.z, -point.y) * Millimeter;

        private static float Progress(float value, float start, float end)
        {
            float t = Mathf.InverseLerp(start, end, value);
            return t * t * (3f - 2f * t);
        }

        private static Vector3 PointAt(Vector3[] knots, float t)
        {
            float scaled = t * (knots.Length - 1);
            int i = Mathf.Min((int)scaled, knots.Length - 2);
            return new Vector3(
                Catmull(knots[Mathf.Max(i - 1, 0)].x, knots[i].x, knots[i + 1].x, knots[Mathf.Min(i + 2, knots.Length - 1)].x, scaled - i),
                Catmull(knots[Mathf.Max(i - 1, 0)].y, knots[i].y, knots[i + 1].y, knots[Mathf.Min(i + 2, knots.Length - 1)].y, scaled - i),
                Catmull(knots[Mathf.Max(i - 1, 0)].z, knots[i].z, knots[i + 1].z, knots[Mathf.Min(i + 2, knots.Length - 1)].z, scaled - i));
        }

        private static float ShapeAt(float[] knots, float t)
        {
            float scaled = t * (knots.Length - 1);
            int i = Mathf.Min((int)scaled, knots.Length - 2);
            return Mathf.Max(0.024f, Catmull(knots[Mathf.Max(i - 1, 0)], knots[i],
                knots[i + 1], knots[Mathf.Min(i + 2, knots.Length - 1)], scaled - i));
        }

        private static float ShapeAtBranch(float radius, float t)
        {
            float u = t * 3f;
            float tip = radius * Mathf.Min(0.3f, 0.028f / Mathf.Max(0.028f, radius));
            if (u < 1f)
                return Catmull(radius, radius, 0.72f * radius, 0.4f * radius, u);
            if (u < 2f)
                return Catmull(radius, 0.72f * radius, 0.4f * radius, tip, u - 1f);
            return Catmull(0.72f * radius, 0.4f * radius, tip, tip, u - 2f);
        }

        private static float Catmull(float a, float b, float c, float d, float t) =>
            b + 0.5f * t * ((c - a) + t * ((2f * a - 5f * b + 4f * c - d) + t * (3f * (b - c) + d - a)));

        private void OnDestroy()
        {
            axis?.Dispose();
            if (laterals == null)
                return;
            foreach (Tube lateral in laterals)
                lateral.Dispose();
        }

        /// <summary>Fixed-size tapered sweep with an optional shared ring between its two submeshes.</summary>
        private sealed class Tube
        {
            private readonly Mesh mesh;
            private readonly MeshRenderer renderer;
            private readonly int sides;
            private readonly int junction;
            private readonly Vector3[] centers;
            private readonly float[] radii;
            private readonly Vector3[] vertices;
            private readonly Vector3[] normals;
            private readonly float[] angles;
            private readonly int[] axisOnlyIndices;
            private readonly int[] axisIndices;
            private readonly int[] shootIndices;
            private readonly int firstCap;
            private readonly int lastCap;
            private bool topologyReady;
            private bool hasShootSubmesh;

            public bool Visible
            {
                set => renderer.enabled = value;
            }

            public Tube(string name, Transform parent, int rings, int sides, int junction, Material surface, Material shootSurface = null)
            {
                this.sides = sides;
                this.junction = junction;
                centers = new Vector3[rings];
                radii = new float[rings];
                vertices = new Vector3[rings * sides + 2];
                normals = new Vector3[vertices.Length];
                firstCap = vertices.Length - 2;
                lastCap = vertices.Length - 1;
                angles = new float[sides];
                var uv = new Vector2[vertices.Length];
                for (int side = 0; side < sides; side++)
                {
                    angles[side] = 2f * Mathf.PI * side / sides;
                    for (int ring = 0; ring < rings; ring++)
                        uv[ring * sides + side] = new Vector2((float)side / sides, (float)ring / (rings - 1));
                }

                mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic();
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                axisOnlyIndices = BuildIndices(0, junction, true, true);
                if (shootSurface != null)
                {
                    axisIndices = BuildIndices(0, junction, true, false);
                    shootIndices = BuildIndices(junction, rings - 1, false, true);
                }
                var node = new GameObject(name);
                node.transform.SetParent(parent, false);
                node.AddComponent<MeshFilter>().sharedMesh = mesh;
                renderer = node.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = shootSurface == null ? new[] { surface } : new[] { surface, shootSurface };
                renderer.enabled = false;
            }

            public void SetRing(int ring, Vector3 position, float radius)
            {
                centers[ring] = position;
                radii[ring] = radius;
            }

            public void Render(int rows, bool hasShoot, float hypocotylLengthMultiplier = 1f)
            {
                Vector3 sideAxis = Vector3.right;
                Vector3 tangent = Vector3.up;
                int last = rows - 1;
                for (int ring = 0; ring < rows; ring++)
                {
                    Vector3 next = centers[Mathf.Min(ring + 1, last)];
                    if (hasShoot && ring == junction)
                    {
                        // Keep the shared ring in its authored frame as the hypocotyl intervals stretch.
                        next = centers[ring] + (next - centers[ring]) / hypocotylLengthMultiplier;
                    }
                    Vector3 difference = next - centers[Mathf.Max(ring - 1, 0)];
                    if (difference.sqrMagnitude > 0f)
                        tangent = difference / Mathf.Sqrt(difference.sqrMagnitude);
                    sideAxis = Vector3.ProjectOnPlane(sideAxis, tangent);
                    if (sideAxis.sqrMagnitude < 0.0001f)
                    {
                        Vector3 guide = Mathf.Abs(tangent.y) < 0.95f ? Vector3.up : Vector3.forward;
                        sideAxis = Vector3.ProjectOnPlane(guide, tangent);
                    }
                    sideAxis.Normalize();
                    Vector3 binormal = Vector3.Cross(tangent, sideAxis);
                    if (ring == 0)
                        normals[firstCap] = -tangent;

                    float u = (float)ring / (centers.Length - 1);
                    for (int side = 0; side < sides; side++)
                    {
                        float angle = angles[side];
                        float cos = Mathf.Cos(angle);
                        float sin = Mathf.Sin(angle);
                        float variation = 1f + 0.045f * Mathf.Cos(3f * angle + 6.2f * u)
                            + 0.02f * Mathf.Sin(5f * angle - 12f * u);
                        int index = ring * sides + side;
                        vertices[index] = centers[ring] + radii[ring] * variation * (sideAxis * cos + binormal * (0.94f * sin));
                        normals[index] = (sideAxis * cos + binormal * (sin / 0.94f)).normalized;
                    }
                }
                for (int index = rows * sides; index < firstCap; index++)
                {
                    vertices[index] = centers[last];
                    normals[index] = tangent;
                }
                vertices[firstCap] = centers[0];
                vertices[lastCap] = centers[last];
                normals[lastCap] = tangent;
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                if (!topologyReady || hasShootSubmesh != hasShoot)
                {
                    mesh.subMeshCount = hasShoot ? 2 : 1;
                    mesh.SetTriangles(hasShoot ? axisIndices : axisOnlyIndices, 0, false);
                    if (hasShoot)
                        mesh.SetTriangles(shootIndices, 1, false);
                    hasShootSubmesh = hasShoot;
                    topologyReady = true;
                }
                mesh.RecalculateBounds();
                renderer.enabled = true;
            }

            private int[] BuildIndices(int start, int end, bool capStart, bool capEnd)
            {
                var indices = new int[6 * sides * (end - start) + 3 * sides * ((capStart ? 1 : 0) + (capEnd ? 1 : 0))];
                int index = 0;
                for (int ring = start; ring < end; ring++)
                {
                    for (int side = 0; side < sides; side++)
                    {
                        int a = ring * sides + side;
                        int b = ring * sides + (side + 1) % sides;
                        indices[index++] = a;
                        indices[index++] = b;
                        indices[index++] = b + sides;
                        indices[index++] = a;
                        indices[index++] = b + sides;
                        indices[index++] = a + sides;
                    }
                }
                for (int side = 0; side < sides; side++)
                {
                    int next = (side + 1) % sides;
                    if (capStart)
                    {
                        indices[index++] = firstCap;
                        indices[index++] = start * sides + next;
                        indices[index++] = start * sides + side;
                    }
                    if (capEnd)
                    {
                        indices[index++] = lastCap;
                        indices[index++] = end * sides + side;
                        indices[index++] = end * sides + next;
                    }
                }
                return indices;
            }

            public void Dispose()
            {
                if (Application.isPlaying)
                    Destroy(mesh);
                else
                    DestroyImmediate(mesh);
            }
        }
    }
}
