using System;
using UnityEngine;

namespace PlantGrowth
{
    public sealed class GrowthTimeline : MonoBehaviour
    {
        public const float Duration = 30f;

        [SerializeField] private GrowthAxis axis;
        [SerializeField] private GrowthCanopy canopy;
        [SerializeField] private Transform seed;
        [SerializeField] private SkinnedMeshRenderer[] seedSurfaces;
        [SerializeField] private bool playOnStart = true;

        private SeedSurface[] surfaces;

        public float CurrentTime { get; private set; }
        public bool IsPlaying { get; private set; }

        private void Awake()
        {
            if (axis == null || canopy == null || seed == null || seedSurfaces == null || seedSurfaces.Length == 0)
                throw new InvalidOperationException("GrowthTimeline needs its axis, canopy and seed references.");

            surfaces = new SeedSurface[seedSurfaces.Length];
            for (int index = 0; index < surfaces.Length; index++)
                surfaces[index] = new SeedSurface(seedSurfaces[index]);

            Sample(0f);
            IsPlaying = playOnStart;
        }

        private void Update()
        {
            if (IsPlaying)
                Sample(CurrentTime + Time.deltaTime);
        }

        public void Play()
        {
            if (CurrentTime >= Duration)
                Sample(0f);
            IsPlaying = true;
        }

        public void Pause() => IsPlaying = false;

        /// <summary>Returns the live world-space center of the bean seed while it is active.</summary>
        public bool TryGetSeedWorldPosition(out Vector3 worldPosition)
        {
            worldPosition = default;
            if (seed == null || !seed.gameObject.activeInHierarchy)
                return false;

            if (seedSurfaces != null && seedSurfaces.Length > 0)
            {
                Vector3 sum = Vector3.zero;
                int count = 0;
                for (int i = 0; i < seedSurfaces.Length; i++)
                {
                    SkinnedMeshRenderer r = seedSurfaces[i];
                    if (r == null || !r.enabled || !r.gameObject.activeInHierarchy)
                        continue;
                    Bounds b = r.bounds;
                    if (b.size.sqrMagnitude <= 1e-10f)
                        continue;
                    sum += b.center;
                    count++;
                }

                if (count > 0)
                {
                    worldPosition = sum / count;
                    return true;
                }
            }

            worldPosition = seed.position;
            return true;
        }

        /// <summary>Applies the pose at a time in seconds, regardless of previously sampled times.</summary>
        public void Sample(float seconds) => SamplePose(seconds, 1f, 1f, null);

        /// <summary>Applies the same growth phase with light-dependent stem and leaf morphology.</summary>
        public void Sample(float seconds, float hypocotylLengthMultiplier, float cotyledonOpeningMultiplier, Color cotyledonColor) =>
            SamplePose(seconds, hypocotylLengthMultiplier, cotyledonOpeningMultiplier, cotyledonColor);

        private void SamplePose(float seconds, float hypocotylLengthMultiplier, float cotyledonOpeningMultiplier, Color? cotyledonColor)
        {
            if (float.IsNaN(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));

            CurrentTime = Mathf.Clamp(seconds, 0f, Duration);
            axis.Sample(CurrentTime, hypocotylLengthMultiplier);
            PositionSeed(CurrentTime, axis.CrownPosition);
            if (cotyledonColor.HasValue)
                canopy.Sample(CurrentTime, axis.CrownPosition, cotyledonOpeningMultiplier, cotyledonColor.Value);
            else
                canopy.Sample(CurrentTime, axis.CrownPosition);

            if (CurrentTime >= Duration)
                IsPlaying = false;
        }

        private void PositionSeed(float time, Vector3 crown)
        {
            // The measured Phase 02 radicle exit is the attachment point inside the split seed.
            Vector3 attachment = new Vector3(0.00144f, 0.00610f, 0.00329f);
            float rise = Ease(20f, 26f, time);
            float retreat = Ease(23.2f, 27.9f, time);
            float scale = 1f - retreat;
            Quaternion tilt = Quaternion.Euler(55f * rise, 18f * rise, -12f * rise);
            seed.localRotation = tilt;
            seed.localScale = Vector3.one * Mathf.Max(scale, 0.0001f);
            seed.localPosition = crown - tilt * (attachment * scale);
            seed.gameObject.SetActive(scale > 0.0001f);

            float hydration = Ease(0f, 2.5f, time);
            float crack = Ease(2f, 5f, time);
            foreach (SeedSurface surface in surfaces)
                surface.Sample(hydration, crack, retreat);
        }

        private static float Ease(float start, float end, float time)
        {
            float u = Mathf.InverseLerp(start, end, time);
            return u * u * (3f - 2f * u);
        }

        private readonly struct SeedSurface
        {
            private readonly SkinnedMeshRenderer renderer;
            private readonly int hydrate;
            private readonly int crack;
            private readonly float hydrateWeight;
            private readonly float crackWeight;
            private readonly Quaternion initialRotation;
            private readonly int peelSide;

            public SeedSurface(SkinnedMeshRenderer renderer)
            {
                this.renderer = renderer;
                Mesh mesh = renderer.sharedMesh;
                hydrate = mesh.GetBlendShapeIndex("Hydrate");
                crack = mesh.GetBlendShapeIndex("Crack");
                hydrateWeight = FullShapeWeight(mesh, hydrate);
                crackWeight = FullShapeWeight(mesh, crack);
                initialRotation = renderer.transform.localRotation;
                peelSide = renderer.name == "Seed_Coat_Left" ? -1 : renderer.name == "Seed_Coat_Right" ? 1 : 0;
            }

            public void Sample(float hydration, float opening, float retreat)
            {
                if (hydrate >= 0)
                    renderer.SetBlendShapeWeight(hydrate, hydration * hydrateWeight);
                if (crack >= 0)
                    renderer.SetBlendShapeWeight(crack, opening * crackWeight);

                renderer.transform.localRotation = initialRotation * Quaternion.Euler(-24f * retreat * Mathf.Abs(peelSide),
                    42f * retreat * peelSide, -24f * retreat * peelSide);
            }

            // glTFast authors the final morph frame at weight 1. Other importers can use 100.
            private static float FullShapeWeight(Mesh mesh, int shape) => shape < 0 ? 0f :
                mesh.GetBlendShapeFrameWeight(shape, mesh.GetBlendShapeFrameCount(shape) - 1);
        }
    }
}
