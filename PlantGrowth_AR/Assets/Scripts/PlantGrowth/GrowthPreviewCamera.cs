using UnityEngine;

namespace PlantGrowth
{
    [RequireComponent(typeof(Camera))]
    public sealed class GrowthPreviewCamera : MonoBehaviour
    {
        [SerializeField] private GrowthTimeline specimen;

        private static readonly Vector3 ViewingDirection = new Vector3(0.65f, 0.64f, 1f).normalized;

        private Camera previewCamera;
        private Renderer[] surfaces;

        private void Start()
        {
            previewCamera = GetComponent<Camera>();
            surfaces = specimen.GetComponentsInChildren<Renderer>(true);
            FrameSpecimen();
        }

        private void LateUpdate() => FrameSpecimen();

        public void FrameSpecimen()
        {
            if (surfaces == null)
                return;

            Bounds bounds = default;
            bool hasBounds = false;
            foreach (Renderer surface in surfaces)
            {
                if (!surface.enabled || !surface.gameObject.activeInHierarchy)
                    continue;

                if (hasBounds)
                    bounds.Encapsulate(surface.bounds);
                else
                {
                    bounds = surface.bounds;
                    hasBounds = true;
                }
            }

            if (!hasBounds)
                return;

            transform.position = bounds.center + ViewingDirection * 0.24f;
            transform.LookAt(bounds.center);
            Vector3 e = bounds.extents;
            float halfHeight = ProjectedExtent(e, transform.up);
            float halfWidth = ProjectedExtent(e, transform.right);
            previewCamera.orthographicSize = Mathf.Max(0.009f,
                Mathf.Max(halfHeight, halfWidth / previewCamera.aspect) * 1.28f);
        }

        private static float ProjectedExtent(Vector3 extents, Vector3 axis) =>
            Mathf.Abs(axis.x) * extents.x + Mathf.Abs(axis.y) * extents.y + Mathf.Abs(axis.z) * extents.z;
    }
}
