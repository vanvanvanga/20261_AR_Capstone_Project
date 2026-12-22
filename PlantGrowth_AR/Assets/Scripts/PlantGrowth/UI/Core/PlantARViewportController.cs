using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace PlantGrowth.UI
{
    /// <summary>Handles 1-finger orbit rotation, 2-finger pinch zoom, mouse drag/scroll, View Reset, and empty-tap detection.</summary>
    [DisallowMultipleComponent]
    public sealed class PlantARViewportController : MonoBehaviour
    {
        public const float MinZoom = 1f;
        public const float MaxZoom = 3f;
        public const float DefaultZoom = 1.5f;
        public const float ZoomStep = 0.5f;

        private const float DegreesPerScreen = 270f;
        private const float DragThresholdPixels = 20f;
        private const float ScrollZoomStep = 0.1f;

        private enum Mode { None, Pending, Rotate, Pinch, Blocked }

        [SerializeField] private PlantARHudCoordinator coordinator;

        private PlantGrowthController shownGrowth;
        private Transform model;
        private Quaternion viewRotation = Quaternion.identity;
        private float zoom = DefaultZoom;
        private bool gesturePerformedFired;
        private bool suppressCoordinatorSync;

        private Mode mode;
        private int touchId;
        private Vector2 startPos;
        private Vector2 prevPos;
        private float prevPinchDistance;
        private readonly Vector2[] touchPos = new Vector2[2];
        private readonly int[] touchIds = new int[2];
        private readonly List<RaycastResult> hits = new();

        public float Zoom => zoom;

        public event Action<float> ZoomChanged;
        public event Action FirstGesturePerformed;
        public event Action EmptyViewportTapped;

        public void Wire(PlantARHudCoordinator hudCoordinator)
        {
            coordinator = hudCoordinator;
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.ZoomScaleChanged += OnCoordinatorZoomScaleChanged;
                coordinator.ViewResetRequested += ResetView;
                OnCoordinatorZoomScaleChanged(coordinator.ZoomScale);
            }
        }

        private void OnDisable()
        {
            if (coordinator != null)
            {
                coordinator.ZoomScaleChanged -= OnCoordinatorZoomScaleChanged;
                coordinator.ViewResetRequested -= ResetView;
            }
        }

        private void OnCoordinatorZoomScaleChanged(float scale)
        {
            if (Mathf.Approximately(scale, zoom))
                return;

            suppressCoordinatorSync = true;
            try
            {
                SetZoom(scale);
            }
            finally
            {
                suppressCoordinatorSync = false;
            }
        }

        public void SetZoom(float value)
        {
            float clamped = Mathf.Clamp(value, MinZoom, MaxZoom);
            if (!Mathf.Approximately(clamped, zoom))
            {
                zoom = clamped;
                ZoomChanged?.Invoke(zoom);
            }
            else
            {
                zoom = clamped;
            }

            if (model != null)
                model.localScale = Vector3.one * zoom;

            if (!suppressCoordinatorSync && coordinator != null)
                coordinator.SetZoomScale(zoom);
        }

        public void ZoomIn() => SetZoom(Mathf.Floor(zoom / ZoomStep + 0.001f) * ZoomStep + ZoomStep);

        public void ZoomOut() => SetZoom(Mathf.Ceil(zoom / ZoomStep - 0.001f) * ZoomStep - ZoomStep);

        public void ResetView()
        {
            viewRotation = Quaternion.identity;
            if (model != null)
                model.localRotation = viewRotation;
            SetZoom(DefaultZoom);
            if (coordinator != null)
                coordinator.SetViewRotated(false);
        }

        private void Update()
        {
            UpdateModel();

            if (coordinator == null)
            {
                mode = Mode.None;
                return;
            }

            PlantARHudSnapshot snapshot = coordinator.CurrentSnapshot;
            bool canInteract = snapshot.HasPlant && snapshot.IsTracking &&
                               snapshot.ActiveTab == AppTab.ARLab && snapshot.ActiveSheet == HudSheet.None &&
                               model != null;
            if (!canInteract)
            {
                mode = Mode.None;
                return;
            }

            var screen = Touchscreen.current;
            int count = screen != null ? ReadTouches(screen) : 0;
            if (count >= 2)
            {
                HandlePinch();
            }
            else if (count == 1)
            {
                HandleDrag(touchIds[0], touchPos[0]);
            }
            else if (!HandleMouse())
            {
                if (mode == Mode.Pending)
                    EmptyViewportTapped?.Invoke();
                mode = Mode.None;
            }
        }

        private void UpdateModel()
        {
            PlantGrowthController growth = coordinator != null ? coordinator.CurrentSnapshot.ActivePlant : null;
            if (growth != shownGrowth)
            {
                shownGrowth = growth;
                model = growth != null ? growth.transform.Find("BeanModel") : null;
            }

            if (model != null)
            {
                if (model.localRotation != viewRotation)
                    model.localRotation = viewRotation;
                Vector3 targetScale = Vector3.one * zoom;
                if (model.localScale != targetScale)
                    model.localScale = targetScale;
            }
        }

        private int ReadTouches(Touchscreen screen)
        {
            int count = 0;
            var touches = screen.touches;
            for (int index = 0; index < touches.Count; index++)
            {
                TouchControl touch = touches[index];
                if (!touch.isInProgress)
                    continue;
                if (count < 2)
                {
                    touchIds[count] = touch.touchId.ReadValue();
                    touchPos[count] = touch.position.ReadValue();
                }
                count++;
            }
            return count;
        }

        private void HandlePinch()
        {
            if (mode == Mode.Blocked)
                return;

            if (mode == Mode.None && (IsOverInterface(touchPos[0]) || IsOverInterface(touchPos[1])))
            {
                mode = Mode.Blocked;
                return;
            }

            float distance = Vector2.Distance(touchPos[0], touchPos[1]);
            if (mode != Mode.Pinch)
            {
                mode = Mode.Pinch;
                prevPinchDistance = distance;
                return;
            }

            if (prevPinchDistance > 1f)
            {
                SetZoom(zoom * distance / prevPinchDistance);
                MarkGesturePerformed();
            }
            prevPinchDistance = distance;
        }

        private void HandleDrag(int id, Vector2 position)
        {
            if (mode == Mode.Pinch || mode == Mode.Blocked)
            {
                mode = Mode.Blocked;
                return;
            }

            if (mode == Mode.None || id != touchId)
            {
                touchId = id;
                if (IsOverInterface(position))
                {
                    mode = Mode.Blocked;
                    return;
                }
                mode = Mode.Pending;
                startPos = prevPos = position;
                return;
            }

            if (mode == Mode.Pending)
            {
                if ((position - startPos).sqrMagnitude < DragThresholdPixels * DragThresholdPixels)
                    return;
                mode = Mode.Rotate;
                MarkGesturePerformed();
            }

            Rotate(position - prevPos);
            prevPos = position;
        }

        private bool HandleMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null)
                return false;

            Vector2 position = mouse.position.ReadValue();
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f && !IsOverInterface(position))
            {
                SetZoom(zoom * (1f + Mathf.Sign(scroll) * ScrollZoomStep));
                MarkGesturePerformed();
            }

            if (!mouse.leftButton.isPressed)
                return false;

            HandleDrag(-1, position);
            return true;
        }

        private void Rotate(Vector2 delta)
        {
            Transform anchor = model.parent != null ? model.parent : model;
            Vector3 up = anchor.up;
            float degreesPerPixel = DegreesPerScreen / Mathf.Max(1, Screen.width);

            Quaternion rotation = Quaternion.AngleAxis(-delta.x * degreesPerPixel, up);
            Camera cam = Camera.main;
            Vector3 right = cam != null ? Vector3.ProjectOnPlane(cam.transform.right, up) : anchor.right;
            if (right.sqrMagnitude > 1e-6f)
                rotation = Quaternion.AngleAxis(delta.y * degreesPerPixel, right.normalized) * rotation;

            model.rotation = rotation * model.rotation;
            viewRotation = model.localRotation;
            coordinator.SetViewRotated(Quaternion.Angle(viewRotation, Quaternion.identity) > 0.5f);
        }

        private void MarkGesturePerformed()
        {
            if (gesturePerformedFired)
                return;

            gesturePerformedFired = true;
            FirstGesturePerformed?.Invoke();
        }

        private bool IsOverInterface(Vector2 screenPosition)
        {
            var events = EventSystem.current;
            if (events == null)
                return false;

            hits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = screenPosition }, hits);
            return hits.Count > 0;
        }
    }
}
