using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth
{
    // Thanh zoom doc (+ / thanh truot / - / nhan "2.0×") o mep phai man hinh.
    // Chi phong to phan hien thi cua cay (BeanModel). Animation, thoi gian, giai doan,
    // so do re/than va ket qua luu deu tinh trong toa do cuc bo nen khong thay doi.
    // Tu cai vao GrowthUICanvas khi chay, khong can sua scene.
    public class PlantZoomControl : MonoBehaviour
    {
        public const float MinZoom = 1f;
        public const float MaxZoom = 4f;
        public const float DefaultZoom = 2f;
        public const float Step = 0.5f;

        private const float PanelWidth = 104f;
        private const float PanelHeight = 420f;
        private const float ThumbSize = 48f;

        private static readonly Color32 Surface = new(248, 251, 244, 255);
        private static readonly Color32 Accent = new(29, 86, 59, 255);
        private static readonly Color32 FillColor = new(83, 153, 101, 255);
        private static readonly Color32 TrackColor = new(220, 231, 217, 255);

        private static Sprite circle;

        private BeanImageTracker tracker;
        private GameObject visibilitySource;
        private GameObject panel;
        private Slider slider;
        private Text label;
        private PlantGrowthController shownGrowth;
        private Transform model;
        private float zoom = DefaultZoom;

        public float Zoom => zoom;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (FindAnyObjectByType<PlantGrowth.UI.PlantARHudCoordinator>(FindObjectsInactive.Include) != null)
                return;
            var ui = FindAnyObjectByType<GrowthUIController>(FindObjectsInactive.Include);
            if (ui != null && ui.GetComponent<PlantZoomControl>() == null)
                ui.gameObject.AddComponent<PlantZoomControl>();
        }

        private void Start()
        {
            tracker = FindAnyObjectByType<BeanImageTracker>();
            Transform safe = transform.Find("SafeArea");
            Transform controls = safe != null ? safe.Find("ControlsPanel") : null;
            if (tracker == null || controls == null)
            {
                Debug.LogWarning("[PlantZoom] Khong tim thay BeanImageTracker hoac SafeArea/ControlsPanel.");
                enabled = false;
                return;
            }

            // Thanh zoom hien cung luc voi bang dieu khien (khi da nhan marker).
            visibilitySource = controls.gameObject;
            Text sample = controls.GetComponentInChildren<Text>(true);
            Font font = sample != null ? sample.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Build(safe, font);
            SetZoom(zoom);
            panel.SetActive(visibilitySource.activeSelf);
        }

        private void Update()
        {
            if (panel == null)
                return;

            bool show = visibilitySource.activeSelf;
            if (panel.activeSelf != show)
                panel.SetActive(show);

            PlantGrowthController growth = tracker.SelectedGrowth;
            if (growth != shownGrowth)
            {
                shownGrowth = growth;
                model = growth != null ? growth.transform.Find("BeanModel") : null;
            }

            if (model != null && !Mathf.Approximately(model.localScale.x, zoom))
                model.localScale = Vector3.one * zoom;
        }

        public void SetZoom(float value)
        {
            zoom = Mathf.Clamp(value, MinZoom, MaxZoom);
            slider.SetValueWithoutNotify(zoom);
            label.text = zoom.ToString("0.0", CultureInfo.InvariantCulture) + "×";
            if (model != null)
                model.localScale = Vector3.one * zoom;
        }

        private void ZoomIn() => SetZoom(Mathf.Floor(zoom / Step + 0.001f) * Step + Step);

        private void ZoomOut() => SetZoom(Mathf.Ceil(zoom / Step - 0.001f) * Step - Step);

        private void Build(Transform parent, Font font)
        {
            RectTransform root = Rect("ZoomControl", parent, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f), new Vector2(-28f, -40f), new Vector2(PanelWidth, PanelHeight));
            root.SetAsLastSibling();
            panel = root.gameObject;
            Pill(root, Surface, PanelWidth / 2f, raycast: true);
            var shadow = panel.AddComponent<Shadow>();
            shadow.effectColor = new Color32(12, 29, 18, 74);
            shadow.effectDistance = new Vector2(0f, -6f);

            // Nut +
            RectTransform plus = Rect("ZoomInButton", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(72f, 72f));
            Button plusButton = RoundButton(plus);
            Bar(plus, new Vector2(34f, 7f));
            Bar(plus, new Vector2(7f, 34f));
            plusButton.onClick.AddListener(ZoomIn);

            // Thanh truot doc
            RectTransform track = Rect("ZoomSlider", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            track.offsetMin = new Vector2(-34f, 138f);
            track.offsetMax = new Vector2(34f, -90f);
            slider = BuildSlider(track);

            // Nut -
            RectTransform minus = Rect("ZoomOutButton", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(72f, 72f));
            Button minusButton = RoundButton(minus);
            Bar(minus, new Vector2(34f, 7f));
            minusButton.onClick.AddListener(ZoomOut);

            // Nhan "2.0×"
            RectTransform text = Rect("ZoomLabel", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(PanelWidth, 50f));
            label = text.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = 34;
            label.fontStyle = FontStyle.Bold;
            label.color = Accent;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            label.supportRichText = false;
        }

        private Slider BuildSlider(RectTransform host)
        {
            // Vung cham trong suot de cham bat ky dau tren thanh cung keo duoc.
            var hit = host.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.canvasRenderer.cullTransparentMesh = false;

            float inset = ThumbSize / 2f;
            RectTransform background = Rect("Track", host, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            background.offsetMin = new Vector2(-8f, inset);
            background.offsetMax = new Vector2(8f, -inset);
            Pill(background, TrackColor, 8f);

            RectTransform fillArea = Rect("FillArea", host, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            fillArea.offsetMin = new Vector2(-8f, inset);
            fillArea.offsetMax = new Vector2(8f, -inset);
            RectTransform fill = Rect("Fill", fillArea, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            Pill(fill, FillColor, 8f);

            // Slider doc tu keo gian cham theo chieu ngang (anchor x = 0..1), nen vung chua cham
            // chi rong dung bang cham. Giong cham cua thanh thoi gian: vien xanh dam, loi mau kem.
            RectTransform handleArea = Rect("HandleArea", host, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            handleArea.offsetMin = new Vector2(-inset, inset);
            handleArea.offsetMax = new Vector2(inset, -inset);
            RectTransform handle = Rect("Thumb", handleArea, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            handle.offsetMin = new Vector2(0f, -inset);
            handle.offsetMax = new Vector2(0f, inset);
            Image ring = Pill(handle, Accent, inset, raycast: true);
            RectTransform center = Rect("ThumbCenter", handle, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            center.offsetMin = new Vector2(11f, 11f);
            center.offsetMax = new Vector2(-11f, -11f);
            Pill(center, Surface, inset - 11f);

            var control = host.gameObject.AddComponent<Slider>();
            control.direction = Slider.Direction.BottomToTop;
            control.minValue = MinZoom;
            control.maxValue = MaxZoom;
            control.wholeNumbers = false;
            control.fillRect = fill;
            control.handleRect = handle;
            control.targetGraphic = ring;
            Style(control);
            control.SetValueWithoutNotify(zoom);
            control.onValueChanged.AddListener(SetZoom);
            return control;
        }

        private static Button RoundButton(RectTransform rect)
        {
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = Pill(rect, Surface, rect.sizeDelta.x / 2f, raycast: true);
            Style(button);
            return button;
        }

        private static void Bar(RectTransform parent, Vector2 size)
        {
            RectTransform bar = Rect("Glyph", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, size);
            Pill(bar, Accent, Mathf.Min(size.x, size.y) / 2f);
        }

        private static void Style(Selectable selectable)
        {
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.91f, 0.98f, 0.90f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.72f, 0.87f, 0.76f);
            colors.disabledColor = new Color(0.73f, 0.78f, 0.73f, 0.74f);
            colors.fadeDuration = 0.12f;
            selectable.colors = colors;
            selectable.navigation = new Navigation { mode = Navigation.Mode.None };
        }

        private static Image Pill(RectTransform rect, Color color, float radius, bool raycast = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Circle();
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 63f / Mathf.Max(radius, 0.5f);
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        // Hinh tron 128 px, vien mem, dung kieu Sliced de ve vien bo tron va hinh vien thuoc.
        private static Sprite Circle()
        {
            if (circle != null)
                return circle;

            const int size = 128;
            float radius = size / 2f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ZoomCircle",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(radius - distance)));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            circle = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(63, 63, 63, 63));
            circle.name = "ZoomCircle";
            return circle;
        }
    }
}
