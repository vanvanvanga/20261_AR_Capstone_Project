using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth
{
    // Hotspot 2D cho cay gia: cham mau bam theo tung bo phan dang moc, chi hien khi bo phan da xuat hien.
    // Cham vao cham: cham to len, hien ten canh cham va the mo ta 1-2 cau phia tren bang dieu khien.
    // Cham lai cham do hoac nut x thi an. Moi lan chi chon mot hotspot.
    // Chi doc vi tri cua mo hinh, khong doi animation, thoi gian hay so do.
    // Tu cai vao GrowthUICanvas khi chay, khong can sua scene.
    // Chay sau cac script dat vi tri/bo cuc (vd PlantRunLayout, thu tu 50) de cham dung vi tri trong cung khung hinh.
    [DefaultExecutionOrder(200)]
    public class PlantHotspots : MonoBehaviour
    {
        public const string LayerName = "HotspotLayer";
        private const string CardName = "HotspotCard";

        private const float HitSize = 88f;
        private const float RingSize = 40f;
        private const float FillSize = 28f;
        private const float SelectedScale = 1.3f;
        private const float CardHeight = 220f;

        private static readonly Color32 Surface = new(248, 251, 244, 255);
        private static readonly Color32 Ink = new(27, 52, 38, 255);
        private static readonly Color32 Muted = new(67, 91, 73, 255);

        private enum Part { SeedCoat, Root, LateralRoots, Hypocotyl, Cotyledons }

        private sealed class Spot
        {
            public Part Part;
            public string Name;
            public string Description;
            public Color Color;
            public RectTransform Root;
            public RectTransform Marker;
            public RectTransform Tag;
            public Text TagText;
        }

        private static Sprite circle;

        private BeanImageTracker tracker;
        private RectTransform safeArea;
        private GameObject controlsPanel;
        private RectTransform controlsRect;
        private float cardBottom = -1f;
        private RectTransform layer;
        private GameObject card;
        private Image cardMarker;
        private Text cardTitle;
        private Text cardBody;
        private Font font;
        private readonly List<Spot> spots = new();
        private Spot selected;

        private PlantGrowthController shownGrowth;
        private GrowthTimeline timeline;
        private GrowthAxis axis;
        private GrowthCanopy canopy;
        private Renderer[] seedRenderers = new Renderer[0];
        private Renderer[] lateralRenderers = new Renderer[0];
        private Renderer[] leafRenderers = new Renderer[0];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (FindAnyObjectByType<PlantGrowth.UI.PlantARHudCoordinator>(FindObjectsInactive.Include) != null)
                return;
            var ui = FindAnyObjectByType<GrowthUIController>(FindObjectsInactive.Include);
            if (ui != null && ui.GetComponent<PlantHotspots>() == null)
                ui.gameObject.AddComponent<PlantHotspots>();
        }

        private void Start()
        {
            tracker = FindAnyObjectByType<BeanImageTracker>();
            safeArea = transform.Find("SafeArea") as RectTransform;
            var controls = safeArea != null ? safeArea.Find("ControlsPanel") as RectTransform : null;
            if (tracker == null || controls == null)
            {
                Debug.LogWarning("[PlantHotspots] Khong tim thay BeanImageTracker hoac SafeArea/ControlsPanel.");
                enabled = false;
                return;
            }

            controlsPanel = controls.gameObject;
            controlsRect = controls;
            Text sample = controls.GetComponentInChildren<Text>(true);
            font = sample != null ? sample.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Lop cham nam duoi moi bang dieu khien. Cham bi bang che thi tu an.
            layer = Rect(LayerName, safeArea, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            layer.SetSiblingIndex(0);

            AddSpot(Part.SeedCoat, "Seed coat",
                "The protective outer layer of the seed. It absorbs water, swells and splits open so the embryo can grow out.",
                new Color32(183, 121, 31, 255));
            AddSpot(Part.Root, "Radicle", "", new Color32(192, 86, 33, 255));
            AddSpot(Part.LateralRoots, "Lateral roots",
                "Side roots that branch from the primary root. They spread out to absorb more water and minerals.",
                new Color32(128, 90, 213, 255));
            AddSpot(Part.Hypocotyl, "Hypocotyl",
                "The stem section below the cotyledons. It elongates to lift the cotyledons up; in darkness it grows longer and paler.",
                new Color32(43, 108, 176, 255));
            AddSpot(Part.Cotyledons, "Cotyledons",
                "The seed leaves that store food for the young seedling. In light they turn green and start photosynthesis.",
                new Color32(47, 133, 90, 255));

            BuildCard();
            layer.gameObject.SetActive(false);
            Select(null);
        }

        private void LateUpdate()
        {
            PlantGrowthController growth = tracker.SelectedGrowth;
            bool show = controlsPanel.activeSelf && growth != null && tracker.SelectedGrowthIsTracking;
            if (layer.gameObject.activeSelf != show)
                layer.gameObject.SetActive(show);
            if (!show)
            {
                card.SetActive(false);
                return;
            }

            PlaceCard();
            Bind(growth);
            Camera cam = Camera.main;
            if (cam == null || timeline == null)
                return;

            UpdateRootText();
            foreach (Spot spot in spots)
            {
                bool exists = TryGetPoint(spot.Part, out Vector3 world);
                bool onScreen = false;
                if (exists)
                {
                    Vector3 screen = cam.WorldToScreenPoint(world);
                    onScreen = screen.z > 0f && !IsCovered(screen);
                    if (onScreen && RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out Vector2 local))
                    {
                        spot.Root.anchoredPosition = local;
                        PlaceTag(spot, local);
                    }
                }
                if (spot.Root.gameObject.activeSelf != onScreen)
                    spot.Root.gameObject.SetActive(onScreen);
                if (!exists && spot == selected)
                    Select(null);
            }

            bool cardVisible = selected != null;
            if (card.activeSelf != cardVisible)
                card.SetActive(cardVisible);
        }

        private void Bind(PlantGrowthController growth)
        {
            if (growth == shownGrowth)
            {
                if (lateralRenderers.Length == 0 && axis != null)
                    lateralRenderers = FindLateralRenderers();
                return;
            }

            shownGrowth = growth;
            Select(null);
            timeline = growth.GetComponentInChildren<GrowthTimeline>(true);
            axis = timeline != null ? timeline.GetComponentInChildren<GrowthAxis>(true) : null;
            canopy = timeline != null ? timeline.GetComponentInChildren<GrowthCanopy>(true) : null;
            if (timeline == null || axis == null || canopy == null)
            {
                timeline = null;
                return;
            }

            Transform seed = timeline.transform.Find("Seed attachment");
            seedRenderers = seed != null ? seed.GetComponentsInChildren<Renderer>(true)
                : timeline.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            lateralRenderers = FindLateralRenderers();
            var leaves = new List<Renderer>();
            foreach (string name in new[] { "Cotyledon_Left", "Cotyledon_Right" })
            {
                Transform leaf = canopy.transform.Find(name);
                if (leaf != null)
                    leaves.AddRange(leaf.GetComponentsInChildren<Renderer>(true));
            }
            leafRenderers = leaves.ToArray();
        }

        private Renderer[] FindLateralRenderers()
        {
            var found = new List<Renderer>();
            foreach (Transform child in axis.transform)
                if (child.name.StartsWith("Lateral Root") && child.TryGetComponent(out Renderer renderer))
                    found.Add(renderer);
            return found.ToArray();
        }

        private bool TryGetPoint(Part part, out Vector3 world)
        {
            world = default;
            switch (part)
            {
                case Part.SeedCoat:
                    return TryCenter(seedRenderers, false, out world);
                case Part.Root:
                    if (axis.PrimaryRootLength < 0.002f)
                        return false;
                    world = axis.transform.TransformPoint(axis.RootTipPosition);
                    return true;
                case Part.LateralRoots:
                    return axis.VisibleLateralRoots > 0 && TryCenter(lateralRenderers, true, out world);
                case Part.Hypocotyl:
                    if (axis.HypocotylLength < 0.008f)
                        return false;
                    world = axis.transform.TransformPoint(axis.HypocotylMidPosition);
                    return true;
                case Part.Cotyledons:
                    return canopy.LeafExpansion > 0.2f && TryCenter(leafRenderers, false, out world);
                default:
                    return false;
            }
        }

        // Tam khung bao cua cac renderer dang hien (firstOnly: chi lay renderer dau tien dang hien).
        private static bool TryCenter(Renderer[] renderers, bool firstOnly, out Vector3 center)
        {
            center = default;
            bool found = false;
            Bounds bounds = default;
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                    continue;
                if (!found)
                {
                    bounds = renderer.bounds;
                    found = true;
                    if (firstOnly)
                        break;
                }
                else
                    bounds.Encapsulate(renderer.bounds);
            }
            if (found)
                center = bounds.center;
            return found;
        }

        private void UpdateRootText()
        {
            Spot root = spots[(int)Part.Root];
            bool early = timeline.CurrentTime < 10f;
            string name = early ? "Radicle" : "Primary root";
            if (root.Name == name)
                return;

            root.Name = name;
            root.Description = early
                ? "The embryonic root, the first organ to emerge from the seed. It grows downward to anchor the seedling."
                : "The radicle develops into the primary root, which anchors the seedling and absorbs water and minerals.";
            SetTagText(root);
            if (selected == root)
                FillCard(root);
        }

        // Cham bi bang dieu khien, the mo ta hoac thanh zoom che thi an.
        private bool IsCovered(Vector2 screen)
        {
            if (screen.x < 0f || screen.y < 0f || screen.x > Screen.width || screen.y > Screen.height)
                return true;
            foreach (Transform child in safeArea)
            {
                if (child == layer || !child.gameObject.activeInHierarchy || child.name == "ScanPanel")
                    continue;
                if (child is RectTransform rect && RectTransformUtility.RectangleContainsScreenPoint(rect, screen, null))
                    return true;
            }
            return false;
        }

        private void Select(Spot spot)
        {
            selected = spot;
            foreach (Spot item in spots)
            {
                bool isSelected = item == spot;
                item.Marker.localScale = Vector3.one * (isSelected ? SelectedScale : 1f);
                item.Tag.gameObject.SetActive(isSelected);
                if (isSelected)
                    item.Root.SetAsLastSibling();
            }
            if (spot != null)
                FillCard(spot);
            if (card != null)
                card.SetActive(spot != null && layer.gameObject.activeSelf);
        }

        // The mo ta nam ngay tren bang dieu khien; bang co the thu gon khi dang chay (PlantRunLayout).
        private void PlaceCard()
        {
            float bottom = controlsRect.offsetMax.y + 16f;
            if (Mathf.Approximately(bottom, cardBottom))
                return;
            cardBottom = bottom;
            var rect = (RectTransform)card.transform;
            rect.offsetMin = new Vector2(32f, bottom);
            rect.offsetMax = new Vector2(-148f, bottom + CardHeight);
        }

        private void FillCard(Spot spot)
        {
            cardMarker.color = spot.Color;
            cardTitle.text = spot.Name;
            cardBody.text = spot.Description;
        }

        private void AddSpot(Part part, string name, string description, Color color)
        {
            var spot = new Spot { Part = part, Name = name, Description = description, Color = color };
            spot.Root = Rect($"Hotspot_{part}", layer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(HitSize, HitSize));
            var hit = spot.Root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.canvasRenderer.cullTransparentMesh = false;

            spot.Marker = Rect("Marker", spot.Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RingSize, RingSize));
            Circle(spot.Marker, Color.white);
            var shadow = spot.Marker.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(12, 29, 18, 90);
            shadow.effectDistance = new Vector2(0f, -3f);
            RectTransform fill = Rect("Fill", spot.Marker, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(FillSize, FillSize));
            Circle(fill, color);

            spot.Tag = Rect("NameTag", spot.Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 0.5f), new Vector2(RingSize, 0f), new Vector2(160f, 52f));
            Circle(spot.Tag, Surface);
            spot.TagText = Label(Rect("Text", spot.Tag, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero),
                30, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetTagText(spot);
            spot.Tag.gameObject.SetActive(false);

            var button = spot.Root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => Select(selected == spot ? null : spot));
            spots.Add(spot);
        }

        private void SetTagText(Spot spot)
        {
            spot.TagText.text = spot.Name;
            spot.Tag.sizeDelta = new Vector2(spot.TagText.preferredWidth + 36f, 52f);
        }

        // Nhan ten nam ben phai cham; gan mep phai thi chuyen sang ben trai.
        private void PlaceTag(Spot spot, Vector2 local)
        {
            float width = spot.Tag.sizeDelta.x;
            bool left = local.x + RingSize + width > layer.rect.xMax - 12f;
            spot.Tag.pivot = new Vector2(left ? 1f : 0f, 0.5f);
            spot.Tag.anchoredPosition = new Vector2(left ? -RingSize : RingSize, 0f);
        }

        private void BuildCard()
        {
            RectTransform rect = Rect(CardName, safeArea, Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, Vector2.zero);
            rect.SetAsLastSibling();
            card = rect.gameObject;
            Image background = Circle(rect, Surface, 36f);
            background.raycastTarget = true;
            var shadow = card.AddComponent<Shadow>();
            shadow.effectColor = new Color32(12, 29, 18, 74);
            shadow.effectDistance = new Vector2(0f, -8f);

            RectTransform marker = Rect("Marker", rect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(48f, -52f), new Vector2(26f, 26f));
            cardMarker = Circle(marker, Color.white);

            RectTransform title = Rect("Title", rect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero);
            title.offsetMin = new Vector2(76f, -84f);
            title.offsetMax = new Vector2(-88f, -20f);
            cardTitle = Label(title, 40, Ink, FontStyle.Bold, TextAnchor.MiddleLeft);

            RectTransform body = Rect("Description", rect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            body.offsetMin = new Vector2(34f, 18f);
            body.offsetMax = new Vector2(-30f, -90f);
            cardBody = Label(body, 31, Muted, FontStyle.Normal, TextAnchor.UpperLeft);
            cardBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            cardBody.resizeTextForBestFit = true;
            cardBody.resizeTextMinSize = 24;
            cardBody.resizeTextMaxSize = 31;

            RectTransform close = Rect("CloseButton", rect, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-12f, -12f), new Vector2(72f, 72f));
            Image closeBackground = Circle(close, Surface);
            closeBackground.raycastTarget = true;
            RectTransform closeGlyph = Rect("Glyph", close, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            Label(closeGlyph, 48, Muted, FontStyle.Normal, TextAnchor.MiddleCenter).text = "×";
            var closeButton = close.gameObject.AddComponent<Button>();
            closeButton.targetGraphic = closeBackground;
            closeButton.navigation = new Navigation { mode = Navigation.Mode.None };
            closeButton.onClick.AddListener(() => Select(null));
            card.SetActive(false);
        }

        private Text Label(RectTransform rect, int size, Color color, FontStyle style, TextAnchor alignment)
        {
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            text.supportRichText = false;
            return text;
        }

        private static Image Circle(RectTransform rect, Color color, float radius = 0f)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = CircleSprite();
            image.type = Image.Type.Sliced;
            float r = radius > 0f ? radius : Mathf.Min(rect.sizeDelta.x, rect.sizeDelta.y) / 2f;
            image.pixelsPerUnitMultiplier = 63f / Mathf.Max(r, 0.5f);
            image.color = color;
            image.raycastTarget = false;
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

        private static Sprite CircleSprite()
        {
            if (circle != null)
                return circle;

            const int size = 128;
            float radius = size / 2f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "HotspotCircle",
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
            circle.name = "HotspotCircle";
            return circle;
        }
    }
}
