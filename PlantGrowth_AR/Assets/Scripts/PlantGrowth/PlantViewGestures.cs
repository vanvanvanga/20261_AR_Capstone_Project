using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace PlantGrowth
{
    // Cu chi tren vung trong cua man hinh AR:
    // - Keo mot ngon: xoay cay. Keo ngang xoay quanh phap tuyen marker, keo doc lat nghieng toi/lui.
    // - Chum/mo hai ngon: thu nho/phong to, dong bo voi thanh zoom (PlantZoomControl).
    // - Trong Editor: keo chuot trai de xoay, cuon chuot de zoom (chuot phai van dung cho XR Simulation).
    // Cham bat dau tren nut, thanh truot, the hay bang dieu khien thi bo qua.
    // Chi doi goc nhin cua BeanModel (localRotation), khong doi animation, thoi gian hay so do.
    // Tu cai vao GrowthUICanvas khi chay, khong can sua scene.
    public class PlantViewGestures : MonoBehaviour
    {
        private const float DegreesPerScreen = 270f;
        private const float DragThresholdPixels = 20f;
        private const float ScrollZoomStep = 0.1f;

        private enum Mode { None, Pending, Rotate, Pinch, Blocked }

        private BeanImageTracker tracker;
        private PlantZoomControl zoom;
        private RectTransform safeArea;
        private GameObject controlsPanel;
        private PlantGrowthController shownGrowth;
        private Transform model;
        private Quaternion viewRotation = Quaternion.identity;

        private Mode mode;
        private int touchId;
        private Vector2 startPos;
        private Vector2 prevPos;
        private float prevPinchDistance;
        private readonly Vector2[] touchPos = new Vector2[2];
        private readonly int[] touchIds = new int[2];
        private readonly List<RaycastResult> hits = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (FindAnyObjectByType<PlantGrowth.UI.PlantARHudCoordinator>(FindObjectsInactive.Include) != null)
                return;
            var ui = FindAnyObjectByType<GrowthUIController>(FindObjectsInactive.Include);
            if (ui != null && ui.GetComponent<PlantViewGestures>() == null)
                ui.gameObject.AddComponent<PlantViewGestures>();
        }

        private void Start()
        {
            tracker = FindAnyObjectByType<BeanImageTracker>();
            safeArea = transform.Find("SafeArea") as RectTransform;
            Transform controls = safeArea != null ? safeArea.Find("ControlsPanel") : null;
            if (tracker == null || controls == null)
            {
                Debug.LogWarning("[PlantGestures] Khong tim thay BeanImageTracker hoac SafeArea/ControlsPanel.");
                enabled = false;
                return;
            }
            controlsPanel = controls.gameObject;
        }

        private void Update()
        {
            UpdateModel();
            bool active = controlsPanel.activeSelf && model != null && tracker.SelectedGrowthIsTracking;
            if (!active)
            {
                mode = Mode.None;
                return;
            }
            if (zoom == null)
                zoom = GetComponent<PlantZoomControl>();

            var screen = Touchscreen.current;
            int count = screen != null ? ReadTouches(screen) : 0;
            if (count >= 2)
                HandlePinch();
            else if (count == 1)
                HandleDrag(touchIds[0], touchPos[0]);
            else if (!HandleMouse())
                mode = Mode.None;
        }

        private void UpdateModel()
        {
            PlantGrowthController growth = tracker.SelectedGrowth;
            if (growth != shownGrowth)
            {
                shownGrowth = growth;
                model = growth != null ? growth.transform.Find("BeanModel") : null;
            }
            if (model != null && model.localRotation != viewRotation)
                model.localRotation = viewRotation;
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
            if (prevPinchDistance > 1f && zoom != null)
                zoom.SetZoom(zoom.Zoom * distance / prevPinchDistance);
            prevPinchDistance = distance;
        }

        private void HandleDrag(int id, Vector2 position)
        {
            // Vua chum hai ngon xong (hoac bat dau tren giao dien): cho nhac het tay roi moi xoay tiep.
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
            }
            Rotate(position - prevPos);
            prevPos = position;
        }

        // Chuot chi dung khi khong co cam ung (Editor/PC). Tra ve true neu dang giu chuot trai.
        private bool HandleMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null)
                return false;

            Vector2 position = mouse.position.ReadValue();
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f && zoom != null && !IsOverInterface(position))
                zoom.SetZoom(zoom.Zoom * (1f + Mathf.Sign(scroll) * ScrollZoomStep));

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

            // Keo sang phai thi mat truoc cua cay cung di sang phai.
            Quaternion rotation = Quaternion.AngleAxis(-delta.x * degreesPerPixel, up);
            // Truc lat = huong "phai" cua camera, chieu len mat marker de khong bi nghieng lech.
            Camera cam = Camera.main;
            Vector3 right = cam != null ? Vector3.ProjectOnPlane(cam.transform.right, up) : anchor.right;
            if (right.sqrMagnitude > 1e-6f)
                rotation = Quaternion.AngleAxis(delta.y * degreesPerPixel, right.normalized) * rotation;

            model.rotation = rotation * model.rotation;
            viewRotation = model.localRotation;
        }

        // Diem cham nam tren nut/thanh truot, hoac tren mot bang giao dien dang hien.
        private bool IsOverInterface(Vector2 screenPosition)
        {
            var events = EventSystem.current;
            if (events != null)
            {
                hits.Clear();
                events.RaycastAll(new PointerEventData(events) { position = screenPosition }, hits);
                if (hits.Count > 0)
                    return true;
            }

            foreach (Transform child in safeArea)
            {
                if (!child.gameObject.activeInHierarchy || child.name == "ScanPanel" || child.name == PlantHotspots.LayerName)
                    continue;
                if (child is RectTransform rect && RectTransformUtility.RectangleContainsScreenPoint(rect, screenPosition, null))
                    return true;
            }
            return false;
        }
    }
}
