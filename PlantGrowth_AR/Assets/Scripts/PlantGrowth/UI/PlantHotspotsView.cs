using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Prefab-based AR anatomy hotspots with pulsing pins, discovery progress counter, and dismissible callout card.</summary>
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    public sealed class PlantHotspotsView : MonoBehaviour
    {
        private enum Part
        {
            SeedCoat = 0,
            Root = 1,
            LateralRoots = 2,
            Hypocotyl = 3,
            Cotyledons = 4
        }

        private sealed class SpotState
        {
            public Part Part;
            public string Name;
            public string Description;
            public Color Color;
            public UIHotspotPin Pin;
        }

        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private PlantARViewportController viewportController;
        [SerializeField] private CompactZoomPillView zoomPillView;
        [SerializeField] private GameObject pinsRoot;
        [SerializeField] private UIHotspotPin[] pins = new UIHotspotPin[5];
        [SerializeField] private GameObject toggleBarRoot;
        [SerializeField] private UIButtonVisual togglePartsButton;
        [SerializeField] private GameObject calloutCardRoot;
        [SerializeField] private Image calloutDot;
        [SerializeField] private TMP_Text calloutTitle;
        [SerializeField] private TMP_Text calloutProgressBadge;
        [SerializeField] private TMP_Text calloutBody;
        [SerializeField] private UIButtonVisual calloutCloseButton;
        [SerializeField] private RectTransform[] occludingPanels = Array.Empty<RectTransform>();

        private readonly List<SpotState> spots = new(5);
        private readonly HashSet<int> discoveredParts = new();
        private SpotState selected;
        private bool pinsEnabled = true;

        private PlantGrowthController shownGrowth;
        private GrowthTimeline timeline;
        private GrowthAxis axis;
        private GrowthCanopy canopy;
        private Renderer[] seedRenderers = Array.Empty<Renderer>();
        private Renderer[] lateralRenderers = Array.Empty<Renderer>();
        private Renderer[] leafRenderers = Array.Empty<Renderer>();
        private RectTransform pinsLayerRect;

        public event Action FirstHotspotSelected;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            PlantARViewportController viewport,
            CompactZoomPillView zoomView,
            GameObject pinsContainer,
            UIHotspotPin[] hotspotPins,
            GameObject toggleRoot,
            UIButtonVisual toggleButton,
            GameObject calloutCard,
            Image dot,
            TMP_Text title,
            TMP_Text progressBadge,
            TMP_Text body,
            UIButtonVisual closeButton,
            RectTransform[] occluders)
        {
            coordinator = hudCoordinator;
            viewportController = viewport;
            zoomPillView = zoomView;
            pinsRoot = pinsContainer;
            pins = hotspotPins;
            toggleBarRoot = toggleRoot;
            togglePartsButton = toggleButton;
            calloutCardRoot = calloutCard;
            calloutDot = dot;
            calloutTitle = title;
            calloutProgressBadge = progressBadge;
            calloutBody = body;
            calloutCloseButton = closeButton;
            occludingPanels = occluders ?? Array.Empty<RectTransform>();
        }

        private void Awake()
        {
            pinsLayerRect = pinsRoot != null ? pinsRoot.transform as RectTransform : null;
            InitializeSpots();
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                coordinator.HotspotsVisibilityChanged += OnHotspotsVisibilityChanged;
                pinsEnabled = coordinator.HotspotsVisible;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            if (viewportController != null)
                viewportController.EmptyViewportTapped += OnEmptyViewportTapped;

            togglePartsButton?.Button.onClick.AddListener(OnTogglePartsClicked);
            calloutCloseButton?.Button.onClick.AddListener(CloseCallout);

            for (int i = 0; i < spots.Count; i++)
            {
                SpotState spot = spots[i];
                if (spot.Pin != null && spot.Pin.Button != null)
                    spot.Pin.Button.onClick.AddListener(() => ToggleSelect(spot));
            }

            UpdateToggleButtonVisual();
        }

        private void OnDisable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged -= OnStateChanged;
                coordinator.HotspotsVisibilityChanged -= OnHotspotsVisibilityChanged;
            }

            if (viewportController != null)
                viewportController.EmptyViewportTapped -= OnEmptyViewportTapped;

            togglePartsButton?.Button.onClick.RemoveListener(OnTogglePartsClicked);
            calloutCloseButton?.Button.onClick.RemoveListener(CloseCallout);

            for (int i = 0; i < spots.Count; i++)
                spots[i].Pin?.Button?.onClick.RemoveAllListeners();
        }

        private void LateUpdate()
        {
            if (coordinator == null)
                return;

            PlantARHudSnapshot snapshot = coordinator.CurrentSnapshot;
            bool showLayer = snapshot.HasPlant && snapshot.IsTracking &&
                             snapshot.ActiveTab == AppTab.ARLab && snapshot.ActiveSheet == HudSheet.None && pinsEnabled;
            if (pinsRoot != null && pinsRoot.activeSelf != showLayer)
                pinsRoot.SetActive(showLayer);

            if (!showLayer)
            {
                if (calloutCardRoot != null && calloutCardRoot.activeSelf)
                    calloutCardRoot.SetActive(false);
                wasCalloutVisible = false;
                return;
            }

            BindPlant(snapshot.ActivePlant);
            Camera cam = Camera.main;
            if (cam == null || timeline == null || pinsLayerRect == null)
                return;

            UpdateDynamicRootText();

            float now = Time.unscaledTime;
            for (int i = 0; i < spots.Count; i++)
            {
                SpotState spot = spots[i];
                if (spot.Pin == null || spot.Pin.RootRect == null)
                    continue;

                bool exists = TryGetWorldPoint(spot.Part, out Vector3 world);
                bool visible = false;
                if (exists)
                {
                    Vector3 screen = cam.WorldToScreenPoint(world);
                    visible = screen.z > 0f && !IsCovered(screen);
                    if (visible && RectTransformUtility.ScreenPointToLocalPointInRectangle(pinsLayerRect, screen, null, out Vector2 local))
                    {
                        spot.Pin.RootRect.anchoredPosition = local;
                        spot.Pin.PlaceTag(local, pinsLayerRect.rect.xMax);
                    }
                }

                if (spot.Pin.RootRect.gameObject.activeSelf != visible)
                    spot.Pin.RootRect.gameObject.SetActive(visible);

                if (visible)
                    spot.Pin.UpdatePulse(now);
                else if (!exists && spot == selected)
                    Select(null);
            }

            if (calloutCardRoot != null && calloutCardRoot.activeSelf != (selected != null))
            {
                calloutCardRoot.SetActive(selected != null);
                wasCalloutVisible = selected != null;
            }
        }

        private static string GetPartId(Part part) => part switch
        {
            Part.SeedCoat => "SeedCoat",
            Part.Root => "Root",
            Part.LateralRoots => "LateralRoots",
            Part.Hypocotyl => "Hypocotyl",
            Part.Cotyledons => "Cotyledons",
            _ => "SeedCoat"
        };

        private void InitializeSpots()
        {
            spots.Clear();
            UITheme theme = coordinator != null ? coordinator.Theme : null;
            UITextCatalog text = coordinator != null ? coordinator.Text : null;

            Color seedColor = theme != null ? (Color)theme.honeyGold : new Color32(229, 160, 0, 255);
            Color rootColor = theme != null ? (Color)theme.sienna : new Color32(184, 83, 30, 255);
            Color lateralColor = theme != null ? (Color)theme.chestnut : new Color32(143, 79, 32, 255);
            Color hypoColor = theme != null ? (Color)theme.slateBlue : new Color32(43, 122, 158, 255);
            Color cotyColor = theme != null ? (Color)theme.moss : new Color32(74, 124, 56, 255);

            AddSpot(Part.SeedCoat,
                text != null ? text.GetPartName("SeedCoat") : "Seed coat",
                text != null ? text.GetPartDescription("SeedCoat") : "The protective outer layer of the seed.",
                seedColor);
            AddSpot(Part.Root,
                text != null ? text.GetPartName("Root", earlyStage: true) : "Radicle",
                text != null ? text.GetPartDescription("Root") : "The embryonic root, the first organ to emerge.",
                rootColor);
            AddSpot(Part.LateralRoots,
                text != null ? text.GetPartName("LateralRoots") : "Lateral roots",
                text != null ? text.GetPartDescription("LateralRoots") : "Side roots that branch from the primary root.",
                lateralColor);
            AddSpot(Part.Hypocotyl,
                text != null ? text.GetPartName("Hypocotyl") : "Hypocotyl",
                text != null ? text.GetPartDescription("Hypocotyl") : "The stem section below the cotyledons.",
                hypoColor);
            AddSpot(Part.Cotyledons,
                text != null ? text.GetPartName("Cotyledons") : "Cotyledons",
                text != null ? text.GetPartDescription("Cotyledons") : "The seed leaves that store nutrients.",
                cotyColor);
        }

        private void AddSpot(Part part, string partName, string description, Color color)
        {
            int idx = (int)part;
            UIHotspotPin pin = pins != null && idx < pins.Length ? pins[idx] : null;
            var spot = new SpotState
            {
                Part = part,
                Name = partName,
                Description = description,
                Color = color,
                Pin = pin
            };

            if (pin != null)
            {
                pin.Configure(partName, color);
                pin.SetSelected(false);
                pin.SetDiscovered(discoveredParts.Contains(idx));
            }

            spots.Add(spot);
        }

        private void OnHotspotsVisibilityChanged(bool visible)
        {
            pinsEnabled = visible;
            if (!pinsEnabled)
                Select(null);
            UpdateToggleButtonVisual();
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool showBar = snapshot.HasPlant && snapshot.ActiveTab == AppTab.ARLab && snapshot.ActiveSheet == HudSheet.None;
            if (toggleBarRoot != null)
                toggleBarRoot.SetActive(showBar);

            if (!showBar)
                Select(null);

            togglePartsButton?.SetInteractable(snapshot.IsTracking);
        }

        private void OnTogglePartsClicked()
        {
            if (coordinator != null)
                coordinator.ToggleHotspotsVisible();
            else
            {
                pinsEnabled = !pinsEnabled;
                if (!pinsEnabled)
                    Select(null);
                UpdateToggleButtonVisual();
            }
        }

        private void OnEmptyViewportTapped()
        {
            bool hadSelection = selected != null;
            Select(null);
            if (hadSelection)
                coordinator?.FlushPendingPartsCelebration();
        }

        private void CloseCallout()
        {
            Select(null);
            coordinator?.FlushPendingPartsCelebration();
        }

        private void ToggleSelect(SpotState spot)
        {
            bool closingSame = selected == spot;
            Select(closingSame ? null : spot);
            if (closingSame)
                coordinator?.FlushPendingPartsCelebration();
        }

        private void Select(SpotState spot)
        {
            selected = spot;
            if (spot != null)
            {
                zoomPillView?.Collapse();
                bool isFirst = discoveredParts.Count == 0;
                discoveredParts.Add((int)spot.Part);
                coordinator?.ExplorePart(GetPartId(spot.Part));
                if (isFirst)
                    FirstHotspotSelected?.Invoke();
            }

            for (int i = 0; i < spots.Count; i++)
            {
                SpotState item = spots[i];
                if (item.Pin == null)
                    continue;
                item.Pin.SetSelected(item == spot);
                item.Pin.SetDiscovered(discoveredParts.Contains((int)item.Part));
            }

            UpdateToggleButtonVisual();

            if (spot != null)
                FillCalloutCard(spot);

            if (calloutCardRoot != null)
            {
                bool showCallout = spot != null && pinsEnabled && pinsRoot != null && pinsRoot.activeSelf;
                if (showCallout && !wasCalloutVisible)
                {
                    if (calloutPopCoroutine != null)
                        StopCoroutine(calloutPopCoroutine);
                    calloutPopCoroutine = UITransitionHelper.PopIn(
                        this, calloutCardRoot.transform as RectTransform, UITransitionHelper.EnsureCanvasGroup(calloutCardRoot), 0.96f, 0.16f);
                }
                else if (!showCallout)
                {
                    if (calloutPopCoroutine != null)
                    {
                        StopCoroutine(calloutPopCoroutine);
                        calloutPopCoroutine = null;
                    }
                    calloutCardRoot.SetActive(false);
                }
                wasCalloutVisible = showCallout;
            }
        }

        private bool wasCalloutVisible;
        private Coroutine calloutPopCoroutine;

        private void FillCalloutCard(SpotState spot)
        {
            UITextCatalog text = coordinator != null ? coordinator.Text : null;
            int totalCount = coordinator?.Progress != null
                ? Mathf.Max(discoveredParts.Count, coordinator.Progress.ExploredPartCount)
                : discoveredParts.Count;

            if (calloutDot != null)
                calloutDot.color = spot.Color;
            if (calloutTitle != null)
                calloutTitle.text = spot.Name;
            if (calloutProgressBadge != null)
            {
                calloutProgressBadge.text = text != null
                    ? UITextCatalog.SafeFormat(text.arHud.partsTitleFormat, totalCount)
                    : $"Parts ({totalCount}/5)";
            }
            if (calloutBody != null)
                calloutBody.text = spot.Description;
        }

        private void UpdateToggleButtonVisual()
        {
            if (togglePartsButton == null)
                return;

            UITextCatalog text = coordinator != null ? coordinator.Text : null;
            int count = discoveredParts.Count;
            togglePartsButton.SetLabel(text != null
                ? UITextCatalog.SafeFormat(text.arHud.partsTitleFormat, count)
                : $"Parts ({count}/5)");
            togglePartsButton.SetSelected(pinsEnabled && count == spots.Count);

            UITheme theme = coordinator != null ? coordinator.Theme : null;
            if (theme != null)
                togglePartsButton.SetIcon(count == spots.Count ? theme.iconCheck : theme.iconHotspot);
        }

        private void BindPlant(PlantGrowthController growth)
        {
            if (growth == shownGrowth)
            {
                if (lateralRenderers.Length == 0 && axis != null)
                    lateralRenderers = FindLateralRenderers();
                return;
            }

            shownGrowth = growth;
            Select(null);
            if (growth == null)
            {
                timeline = null;
                axis = null;
                canopy = null;
                return;
            }

            timeline = growth.GetComponentInChildren<GrowthTimeline>(true);
            axis = timeline != null ? timeline.GetComponentInChildren<GrowthAxis>(true) : null;
            canopy = timeline != null ? timeline.GetComponentInChildren<GrowthCanopy>(true) : null;
            if (timeline == null || axis == null || canopy == null)
            {
                timeline = null;
                return;
            }

            Transform seed = timeline.transform.Find("Seed attachment");
            seedRenderers = seed != null
                ? seed.GetComponentsInChildren<Renderer>(true)
                : timeline.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            lateralRenderers = FindLateralRenderers();

            var leaves = new List<Renderer>();
            foreach (string leafName in new[] { "Cotyledon_Left", "Cotyledon_Right" })
            {
                Transform leaf = canopy.transform.Find(leafName);
                if (leaf != null)
                    leaves.AddRange(leaf.GetComponentsInChildren<Renderer>(true));
            }
            leafRenderers = leaves.ToArray();
        }

        private Renderer[] FindLateralRenderers()
        {
            if (axis == null)
                return Array.Empty<Renderer>();

            var found = new List<Renderer>();
            foreach (Transform child in axis.transform)
            {
                if (child.name.StartsWith("Lateral Root") && child.TryGetComponent(out Renderer r))
                    found.Add(r);
            }
            return found.ToArray();
        }

        private bool TryGetWorldPoint(Part part, out Vector3 world)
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

        private static bool TryCenter(Renderer[] renderers, bool firstOnly, out Vector3 center)
        {
            center = default;
            bool found = false;
            Bounds bounds = default;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy)
                    continue;
                if (!found)
                {
                    bounds = r.bounds;
                    found = true;
                    if (firstOnly)
                        break;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }
            if (found)
                center = bounds.center;
            return found;
        }

        private void UpdateDynamicRootText()
        {
            SpotState rootSpot = spots[(int)Part.Root];
            bool early = timeline.CurrentTime < 10f;
            UITextCatalog text = coordinator != null ? coordinator.Text : null;
            string targetName = text != null
                ? text.GetPartName("Root", early)
                : (early ? "Radicle" : "Primary root");
            if (rootSpot.Name == targetName)
                return;

            rootSpot.Name = targetName;
            rootSpot.Description = text != null
                ? text.GetPartDescription("Root")
                : rootSpot.Description;
            rootSpot.Pin?.SetName(targetName);
            if (selected == rootSpot)
                FillCalloutCard(rootSpot);
        }

        private bool IsCovered(Vector2 screenPoint)
        {
            if (screenPoint.x < 0f || screenPoint.y < 0f || screenPoint.x > Screen.width || screenPoint.y > Screen.height)
                return true;

            for (int i = 0; i < occludingPanels.Length; i++)
            {
                RectTransform panel = occludingPanels[i];
                if (panel == null || !panel.gameObject.activeInHierarchy)
                    continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(panel, screenPoint, null))
                    return true;
            }
            return false;
        }
    }
}
