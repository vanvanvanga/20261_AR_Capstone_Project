using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Detects pointer-down anywhere outside registered open popover RectTransforms using the Unity Input System
    /// and invokes dismissal without intercepting UGUI raycasts — allowing sibling HUD buttons to click through in one tap.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OutsideTapDismissController : MonoBehaviour
    {
        private readonly List<(RectTransform rect, Func<bool> isOpen, Action dismiss)> tracked = new();
        private Camera uiCamera;

        public void SetCamera(Camera cameraOverride) => uiCamera = cameraOverride;

        public void Register(RectTransform popoverRect, Func<bool> isOpenCheck, Action onDismiss)
        {
            if (popoverRect == null || isOpenCheck == null || onDismiss == null)
                return;

            for (int i = 0; i < tracked.Count; i++)
            {
                if (tracked[i].rect == popoverRect)
                {
                    tracked[i] = (popoverRect, isOpenCheck, onDismiss);
                    return;
                }
            }
            tracked.Add((popoverRect, isOpenCheck, onDismiss));
        }

        public void Unregister(RectTransform popoverRect)
        {
            for (int i = tracked.Count - 1; i >= 0; i--)
            {
                if (tracked[i].rect == popoverRect)
                    tracked.RemoveAt(i);
            }
        }

        private void Update()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame)
                return;

            Vector2 screenPos = pointer.position.ReadValue();
            Camera cam = ResolveEventCamera();

            for (int i = 0; i < tracked.Count; i++)
            {
                (RectTransform rect, Func<bool> isOpen, Action dismiss) entry = tracked[i];
                if (entry.rect == null || !entry.rect.gameObject.activeInHierarchy || !entry.isOpen())
                    continue;

                if (!RectTransformUtility.RectangleContainsScreenPoint(entry.rect, screenPos, cam))
                    entry.dismiss();
            }
        }

        private Camera ResolveEventCamera()
        {
            if (uiCamera != null)
                return uiCamera;

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                return null;
            return canvas.worldCamera;
        }
    }
}