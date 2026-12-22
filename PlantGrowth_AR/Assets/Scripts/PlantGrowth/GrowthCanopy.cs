using System.Collections.Generic;
using UnityEngine;

namespace PlantGrowth
{
    [DisallowMultipleComponent]
    public sealed class GrowthCanopy : MonoBehaviour
    {
        // Measured junction at the end of the Phase 01 Stage 04 hypocotyl.
        private static readonly Vector3 AuthoredCrown = new(-0.0052f, 0.062f, -0.0028f);
        private static readonly int GltfBaseColor = Shader.PropertyToID("baseColorFactor");
        private static readonly int UrpBaseColor = Shader.PropertyToID("_BaseColor");
        private const float HiddenScale = 0.001f;

        [SerializeField] private Transform leftLeaf = null;
        [SerializeField] private Transform rightLeaf = null;
        [SerializeField] private Transform leftPeel = null;
        [SerializeField] private Transform rightPeel = null;

        private Cotyledon left;
        private Cotyledon right;
        private bool initialized;
        private bool invalidSetup;
        private Renderer[] leftLeafRenderers;
        private Renderer[] rightLeafRenderers;
        private Renderer[] leftPeelRenderers;
        private Renderer[] rightPeelRenderers;

        public float LeafExpansion { get; private set; }
        public float LeafOpening { get; private set; }
        public Color LeafColor => left?.AppliedColor ?? Color.clear;

        /// <summary>Samples the cotyledons at a time in seconds and a crown in the parent's coordinates.</summary>
        public void Sample(float seconds, Vector3 crownPosition) =>
            SamplePose(seconds, crownPosition, 1f, null);

        public void Sample(float seconds, Vector3 crownPosition, float openingMultiplier, Color cotyledonColor) =>
            SamplePose(seconds, crownPosition, openingMultiplier, cotyledonColor);

        /// <summary>Returns the live world-space center of an active cotyledon leaf mesh.</summary>
        public bool TryGetCotyledonsWorldPosition(out Vector3 worldPosition)
        {
            if (TryGetRenderersWorldCenter(rightLeafRenderers, out worldPosition) ||
                TryGetRenderersWorldCenter(leftLeafRenderers, out worldPosition))
                return true;

            worldPosition = transform.TransformPoint(AuthoredCrown);
            return true;
        }

        /// <summary>Returns the live world-space center of an active seed coat peel clinging to a cotyledon.</summary>
        public bool TryGetSeedCoatPeelWorldPosition(out Vector3 worldPosition)
        {
            return TryGetRenderersWorldCenter(leftPeelRenderers, out worldPosition) ||
                   TryGetRenderersWorldCenter(rightPeelRenderers, out worldPosition);
        }

        private static bool TryGetRenderersWorldCenter(Renderer[] renderers, out Vector3 worldCenter)
        {
            worldCenter = default;
            if (renderers == null || renderers.Length == 0)
                return false;

            Vector3 sum = Vector3.zero;
            int count = 0;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy)
                    continue;
                Bounds b = r.bounds;
                if (b.size.sqrMagnitude <= 1e-10f)
                    continue;
                sum += b.center;
                count++;
            }

            if (count == 0)
                return false;

            worldCenter = sum / count;
            return true;
        }

        private void SamplePose(float seconds, Vector3 crownPosition, float openingMultiplier, Color? cotyledonColor)
        {
            if (!initialized && !Initialize())
                return;

            Vector3 crownOffset = transform.localRotation * Vector3.Scale(transform.localScale, AuthoredCrown);
            transform.localPosition = crownPosition - crownOffset;
            openingMultiplier = float.IsFinite(openingMultiplier) ? Mathf.Clamp01(openingMultiplier) : 1f;
            LeafExpansion = Ease(23.2f, 29.9f, seconds);
            LeafOpening = Ease(24.3f, 29.95f, seconds) * openingMultiplier;
            left.Sample(LeafExpansion, LeafOpening, Ease(24.9f, 28.0f, seconds), cotyledonColor);
            right.Sample(Ease(23.45f, 30.0f, seconds), Ease(24.55f, 30.0f, seconds) * openingMultiplier,
                Ease(25.2f, 28.3f, seconds), cotyledonColor);
        }

        private bool Initialize()
        {
            if (invalidSetup)
                return false;

            if (!IsPairValid(leftLeaf, leftPeel) || !IsPairValid(rightLeaf, rightPeel))
            {
                Debug.LogError("GrowthCanopy requires each Phase 01 cotyledon and peel as siblings inside its hierarchy.", this);
                invalidSetup = true;
                return false;
            }

            left = new Cotyledon(leftLeaf, leftPeel, transform, 1f);
            right = new Cotyledon(rightLeaf, rightPeel, transform, -1f);
            leftLeafRenderers = leftLeaf.GetComponentsInChildren<Renderer>(true);
            rightLeafRenderers = rightLeaf.GetComponentsInChildren<Renderer>(true);
            leftPeelRenderers = leftPeel.GetComponentsInChildren<Renderer>(true);
            rightPeelRenderers = rightPeel.GetComponentsInChildren<Renderer>(true);
            initialized = true;

            return true;
        }

        private bool IsPairValid(Transform leaf, Transform peel)
        {
            return leaf != null && peel != null && leaf != peel && leaf.parent != null &&
                   leaf.parent == peel.parent && leaf.IsChildOf(transform);
        }

        private static float Ease(float from, float to, float seconds)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, seconds));
        }

        private sealed class Cotyledon
        {
            private readonly Transform leaf;
            private readonly Transform peel;
            private readonly Vector3 leafPosition;
            private readonly Vector3 peelOffset;
            private readonly Vector3 crown;
            private readonly Quaternion leafRotation;
            private readonly Quaternion peelRotation;
            private readonly Quaternion foldedRotation;
            private readonly Vector3 leafScale;
            private readonly Vector3 peelScale;
            private readonly ColorSlot[] leafMaterials;
            private readonly MaterialPropertyBlock tintBlock;

            public Color AppliedColor => leafMaterials.Length != 0 ? leafMaterials[0].AppliedColor : Color.clear;

            public Cotyledon(Transform leaf, Transform peel, Transform canopy, float foldSide)
            {
                this.leaf = leaf;
                this.peel = peel;
                leafPosition = leaf.localPosition;
                leafRotation = leaf.localRotation;
                leafScale = leaf.localScale;
                peelOffset = peel.localPosition - leafPosition;
                peelRotation = peel.localRotation;
                peelScale = peel.localScale;
                leafMaterials = FindLeafMaterials(leaf);
                tintBlock = new MaterialPropertyBlock();

                Transform frame = leaf.parent;
                crown = frame.InverseTransformPoint(canopy.TransformPoint(AuthoredCrown));
                Vector3 up = frame.InverseTransformDirection(canopy.up);
                Vector3 front = frame.InverseTransformDirection(canopy.forward);
                Vector3 matureAxis = peelOffset.normalized;
                Vector3 lateral = Vector3.ProjectOnPlane(matureAxis, up).normalized;
                Vector3 foldedAxis = (up + 0.24f * lateral + 0.13f * foldSide * front).normalized;
                foldedRotation = Quaternion.FromToRotation(matureAxis, foldedAxis);
            }

            public void Sample(float growth, float opening, float peelReveal, Color? cotyledonColor)
            {
                float scale = Mathf.Max(HiddenScale, growth);
                Quaternion rotation = Quaternion.Slerp(foldedRotation, Quaternion.identity, opening);
                // Early bases are slightly closer to one another, with their hinge at the rising crown.
                Vector3 pivot = Vector3.Lerp(crown, leafPosition, Mathf.Lerp(0.4f, 1f, growth));
                leaf.SetLocalPositionAndRotation(pivot, rotation * leafRotation);
                leaf.localScale = leafScale * scale;
                SetVisible(leaf, growth > HiddenScale);

                // The source peel pivot lies within its cotyledon. Use the exact same hinge and growth transform
                // so that the remaining coat moves with the leaf and does not slide off as the leaf unfolds.
                peel.SetLocalPositionAndRotation(pivot + rotation * (peelOffset * scale), rotation * peelRotation);
                peel.localScale = peelScale * (scale * Mathf.Max(HiddenScale, peelReveal));
                SetVisible(peel, growth * peelReveal > HiddenScale);

                foreach (ColorSlot material in leafMaterials)
                    material.Sample(tintBlock, growth, cotyledonColor);
            }

            private static ColorSlot[] FindLeafMaterials(Transform leaf)
            {
                var slots = new List<ColorSlot>();
                foreach (Renderer renderer in leaf.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] materials = renderer.sharedMaterials;
                    for (int index = 0; index < materials.Length; index++)
                    {
                        Material material = materials[index];
                        if (material == null)
                            continue;

                        if (material.HasProperty(GltfBaseColor))
                            slots.Add(new ColorSlot(renderer, index, GltfBaseColor, material.GetVector(GltfBaseColor)));
                        else if (material.HasProperty(UrpBaseColor))
                            slots.Add(new ColorSlot(renderer, index, UrpBaseColor, material.GetColor(UrpBaseColor)));
                    }
                }
                return slots.ToArray();
            }

            private static void SetVisible(Transform part, bool visible)
            {
                if (part.gameObject.activeSelf != visible)
                    part.gameObject.SetActive(visible);
            }
        }

        private sealed class ColorSlot
        {
            private readonly Renderer renderer;
            private readonly int materialIndex;
            private readonly int property;
            private readonly Color sourceColor;

            public Color AppliedColor { get; private set; }

            public ColorSlot(Renderer renderer, int materialIndex, int property, Color sourceColor)
            {
                this.renderer = renderer;
                this.materialIndex = materialIndex;
                this.property = property;
                this.sourceColor = sourceColor;
                AppliedColor = sourceColor;
            }

            public void Sample(MaterialPropertyBlock block, float growth, Color? target)
            {
                Color sample = Color.Lerp(sourceColor, target ?? sourceColor, growth);
                sample.a = sourceColor.a;
                if (sample.Equals(AppliedColor))
                    return;

                renderer.GetPropertyBlock(block, materialIndex);
                // glTFast's shader expects the gamma-space factor stored as a raw vector.
                if (property == GltfBaseColor)
                    block.SetVector(property, sample);
                else
                    block.SetColor(property, sample);
                renderer.SetPropertyBlock(block, materialIndex);
                AppliedColor = sample;
            }
        }
    }
}
