using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Animated non-blocking Rotate & Zoom onboarding tooltip shown over the Active AR framing guide area:
    /// - Scan #1: appears immediately upon successful marker detection.
    /// - Scans #2 & #3: appears after 5 seconds of inactivity.
    /// - Scan #4+: no longer appears automatically.
    /// Dismisses when the user taps inside the framing guide area (or performs a rotate/pinch gesture).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ARGestureHintView : MonoBehaviour
    {
        private const int MaxHintScanCount = 3;
        private const float InactivityDelaySeconds = 5f;
        private const float RescanTrackingLostThresholdSec = 3f;
        private const string SwipeVideoResourcePath = "Videos/swipe";
        private const string SpreadVideoResourcePath = "Videos/spread";
        private const int VideoTextureSize = 256;
        private const float HintOpacity = 0.65f; // Adjust 0.4f–0.85f to taste

        private PlantARHudCoordinator coordinator;
        private PlantARViewportController viewportController;
        private Transform parentVisualRoot;

        private RectTransform framingZoneRect;
        private GameObject cardRoot;
        private RectTransform cardRect;
        private CanvasGroup cardGroup;
        private TMP_Text dismissHintLabel;

        private VideoPlayer swipePlayer;
        private VideoPlayer spreadPlayer;
        private RenderTexture swipeTexture;
        private RenderTexture spreadTexture;

        private bool built;
        private bool hintVisible;
        private bool videosStarted;
        private bool waitingForInactivity;
        private bool dismissedForCurrentScan;
        private bool hadPlant;
        private bool wasActivelyTracking;
        private float trackingLostElapsed;
        private float inactivityElapsed;
        private float animTime;
        private Coroutine visibilityAnim;
        private Camera cachedUiCamera;


        public void Bind(PlantARHudCoordinator hudCoordinator, Transform activeHudVisualRoot)
        {
            coordinator = hudCoordinator;
            parentVisualRoot = activeHudVisualRoot;
        }

        private void OnEnable()
        {
            if (coordinator == null)
                coordinator = GetComponentInParent<PlantARHudCoordinator>();
            if (viewportController == null)
                viewportController = GetComponentInParent<PlantARViewportController>();

            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }
            if (viewportController != null)
            {
                viewportController.FirstGesturePerformed += OnViewportGesture;
                viewportController.ZoomChanged += OnViewportZoomChanged;
            }
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;
            if (viewportController != null)
            {
                viewportController.FirstGesturePerformed -= OnViewportGesture;
                viewportController.ZoomChanged -= OnViewportZoomChanged;
            }

            HideImmediate();
        }

        private void OnDestroy()
        {
            StopVideos();
            ReleaseRenderTexture(ref swipeTexture);
            ReleaseRenderTexture(ref spreadTexture);
        }

        private void OnViewportGesture()
        {
            dismissedForCurrentScan = true;
            waitingForInactivity = false;
            if (hintVisible)
                DismissHint(animate: true);
        }

        private void OnViewportZoomChanged(float _)
        {
            if (hintVisible)
                DismissHint(animate: true);
            else if (waitingForInactivity)
                inactivityElapsed = 0f;
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            if (!Application.isPlaying)
                return;

            bool onActiveArClean = snapshot.ActiveTab == AppTab.ARLab &&
                                   snapshot.HasPlant &&
                                   snapshot.IsTracking &&
                                   snapshot.SystemState != SystemSubState.TrackingLost &&
                                   !snapshot.ShowBlockingSystemScrim &&
                                   snapshot.ActiveSheet == HudSheet.None;

            bool isActivelyTracking = snapshot.HasPlant &&
                                      snapshot.IsTracking &&
                                      snapshot.SystemState != SystemSubState.TrackingLost;

            // Detect a new successful marker scan (fresh Scan->AR transition OR re-acquired after >= 3s tracking lost).
            if (isActivelyTracking && (!wasActivelyTracking && (!hadPlant || trackingLostElapsed >= RescanTrackingLostThresholdSec)))
            {
                OnSuccessfulMarkerScan();
            }

            hadPlant = snapshot.HasPlant;
            wasActivelyTracking = isActivelyTracking;
            if (isActivelyTracking)
                trackingLostElapsed = 0f;

            // Hide tooltip immediately if user opens a sheet, switches tabs, or tracking is lost.
            if (!onActiveArClean)
            {
                inactivityElapsed = 0f;
                if (hintVisible)
                    HideImmediate();
            }
        }

        private void OnSuccessfulMarkerScan()
        {
            if (coordinator == null || coordinator.Progress == null)
                return;

            int scanNumber = coordinator.Progress.RecordSuccessfulScan();
            dismissedForCurrentScan = false;
            inactivityElapsed = 0f;

            if (scanNumber == 1)
            {
                waitingForInactivity = false;
                ShowHint();
            }
            else if (scanNumber <= MaxHintScanCount)
            {
                waitingForInactivity = true;
                HideImmediate();
            }
            else
            {
                waitingForInactivity = false;
                dismissedForCurrentScan = true;
                HideImmediate();
            }
        }

        private void Update()
        {
            if (!Application.isPlaying || coordinator == null)
                return;

            PlantARHudSnapshot s = coordinator.CurrentSnapshot;

            // Accumulate time spent without tracking so brief wobbles (< 3s) don't count as a new scan.
            if (s.HasPlant && (!s.IsTracking || s.SystemState == SystemSubState.TrackingLost))
            {
                trackingLostElapsed += Time.unscaledDeltaTime;
                return;
            }

            bool onActiveArClean = s.ActiveTab == AppTab.ARLab &&
                                   s.HasPlant &&
                                   s.IsTracking &&
                                   s.SystemState != SystemSubState.TrackingLost &&
                                   !s.ShowBlockingSystemScrim &&
                                   s.ActiveSheet == HudSheet.None;
            if (!onActiveArClean)
                return;

            Pointer pointer = Pointer.current;
            bool pressedThisFrame = pointer != null && pointer.press.wasPressedThisFrame;
            bool anyPointerActive = (pointer != null && pointer.press.isPressed) || HasActiveTouch();

            // 1. If tooltip is visible: animate continuously & dismiss on tap inside the framing guide area.
            if (hintVisible)
            {
                PlayVideos();
                AnimateIcons();

                if (pressedThisFrame && framingZoneRect != null)
                {
                    Vector2 pos = pointer.position.ReadValue();
                    if (RectTransformUtility.RectangleContainsScreenPoint(framingZoneRect, pos, ResolveEventCamera()))
                        DismissHint(animate: true);
                }
                return;
            }

            // 2. On 2nd & 3rd scan: count 5s of inactivity before showing tooltip.
            if (waitingForInactivity && !dismissedForCurrentScan)
            {
                if (anyPointerActive)
                {
                    inactivityElapsed = 0f;
                }
                else
                {
                    inactivityElapsed += Time.unscaledDeltaTime;
                    if (inactivityElapsed >= InactivityDelaySeconds)
                    {
                        waitingForInactivity = false;
                        ShowHint();
                    }
                }
            }
        }

        private void ShowHint()
        {
            EnsureBuilt();
            if (cardRoot == null)
                return;

            hintVisible = true;
            animTime = 0f;

            if (visibilityAnim != null)
                StopCoroutine(visibilityAnim);

            framingZoneRect.gameObject.SetActive(true);
            cardRoot.SetActive(true);
            PlayVideos();
            visibilityAnim = UITransitionHelper.PopIn(this, cardRect, cardGroup, 0.92f, 0.24f);
        }

        private void DismissHint(bool animate)
        {
            dismissedForCurrentScan = true;
            waitingForInactivity = false;
            hintVisible = false;

            if (visibilityAnim != null)
            {
                StopCoroutine(visibilityAnim);
                visibilityAnim = null;
            }

            StopVideos();

            if (cardRoot == null || !cardRoot.activeSelf)
                return;

            if (animate && isActiveAndEnabled)
                visibilityAnim = UITransitionHelper.PopOut(this, cardRect, cardGroup, 0.92f, 0.18f, deactivate: true);
            else
                cardRoot.SetActive(false);
        }

        private void HideImmediate()
        {
            hintVisible = false;
            if (visibilityAnim != null)
            {
                StopCoroutine(visibilityAnim);
                visibilityAnim = null;
            }
            StopVideos();
            if (cardRoot != null)
                cardRoot.SetActive(false);
        }

        private void PlayVideos()
        {
            if (videosStarted)
                return;

            bool startedAny = false;
            if (swipePlayer != null && swipePlayer.clip != null && swipePlayer.isActiveAndEnabled)
            {
                swipePlayer.Play();
                startedAny = true;
            }
            if (spreadPlayer != null && spreadPlayer.clip != null && spreadPlayer.isActiveAndEnabled)
            {
                spreadPlayer.Play();
                startedAny = true;
            }

            if (startedAny)
                videosStarted = true;
        }

        private void StopVideos()
        {
            videosStarted = false;
            if (swipePlayer != null && swipePlayer.isPlaying) swipePlayer.Stop();
            if (spreadPlayer != null && spreadPlayer.isPlaying) spreadPlayer.Stop();
            ClearRenderTextureTransparent(swipeTexture);
            ClearRenderTextureTransparent(spreadTexture);
        }

        private static void ClearRenderTextureTransparent(RenderTexture rt)
        {
            if (rt == null) return;
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = prev;
        }

        private void AnimateIcons()
        {
            animTime += Time.unscaledDeltaTime;
            if (dismissHintLabel != null)
            {
                Color c = dismissHintLabel.color;
                c.a = 0.72f + 0.28f * (0.5f + 0.5f * Mathf.Sin(animTime * 2.2f));
                dismissHintLabel.color = c;
            }
        }

        private void EnsureBuilt()
        {
            if (built || parentVisualRoot == null || coordinator == null || coordinator.Theme == null)
                return;

            UITheme theme = coordinator.Theme;
            UIScaleConfig scale = coordinator.ScaleConfig;
            built = true;

            // Matches ScanOverlay's FramingReticle / TrackingLostReticleBanner framing guide area (560x560 @ 0.5, 0.56).
            var zoneObj = new GameObject("GestureHintFramingZone", typeof(RectTransform), typeof(CanvasGroup));
            zoneObj.transform.SetParent(parentVisualRoot, false);
            framingZoneRect = zoneObj.GetComponent<RectTransform>();
            framingZoneRect.anchorMin = framingZoneRect.anchorMax = new Vector2(0.5f, 0.56f);
            framingZoneRect.pivot = new Vector2(0.5f, 0.5f);
            framingZoneRect.sizeDelta = new Vector2(560f, 560f);

            var zoneGroup = zoneObj.GetComponent<CanvasGroup>();
            zoneGroup.alpha = HintOpacity;
            zoneGroup.blocksRaycasts = false;
            zoneGroup.interactable = false;

            // Transparent, borderless container (no box background) centered in the framing guide area.
            cardRoot = new GameObject("GestureHintContent", typeof(RectTransform), typeof(CanvasGroup), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            cardRoot.transform.SetParent(framingZoneRect, false);
            cardRect = cardRoot.GetComponent<RectTransform>();
            cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(720f, 0f);
            cardGroup = cardRoot.GetComponent<CanvasGroup>();
            cardGroup.blocksRaycasts = false;
            cardGroup.interactable = false;

            var cardFit = cardRoot.GetComponent<ContentSizeFitter>();
            cardFit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            cardFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var rootVlg = cardRoot.GetComponent<VerticalLayoutGroup>();
            rootVlg.spacing = 18f;
            rootVlg.childAlignment = TextAnchor.MiddleCenter;
            rootVlg.childControlWidth = true;
            rootVlg.childControlHeight = true;
            rootVlg.childForceExpandWidth = true;
            rootVlg.childForceExpandHeight = false;

            // Two-column row: Drag to Rotate (swipe.mp4) | Pinch to Zoom (spread.mp4)
            var rowObj = new GameObject("CuesRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rowObj.transform.SetParent(cardRoot.transform, false);
            var rowHlg = rowObj.GetComponent<HorizontalLayoutGroup>();
            rowHlg.spacing = 48f;
            rowHlg.childAlignment = TextAnchor.MiddleCenter;
            rowHlg.childControlWidth = true;
            rowHlg.childControlHeight = true;
            rowHlg.childForceExpandWidth = false;
            rowHlg.childForceExpandHeight = false;

            CreateVideoCueColumn(rowObj.transform, "RotateCue", theme, scale,
                SwipeVideoResourcePath, "Drag to rotate", out swipePlayer, out swipeTexture);
            CreateVideoCueColumn(rowObj.transform, "PinchCue", theme, scale,
                SpreadVideoResourcePath, "Pinch to zoom", out spreadPlayer, out spreadTexture);

            dismissHintLabel = CreateLabel("DismissHint", cardRoot.transform, theme.fontBold, theme.microSize,
                theme.ivory, "Tap here to dismiss", scale, UIScaleRole.Micro);

            cardRoot.SetActive(false);
        }

        private void CreateVideoCueColumn(
            Transform parent, string name, UITheme theme, UIScaleConfig scale,
            string videoResourcePath, string caption,
            out VideoPlayer player, out RenderTexture targetTexture)
        {
            var col = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            col.transform.SetParent(parent, false);
            var colLe = col.GetComponent<LayoutElement>();
            colLe.minWidth = 0f;
            colLe.preferredWidth = 0f;
            colLe.flexibleWidth = 1f;

            var vlg = col.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            targetTexture = new RenderTexture(VideoTextureSize, VideoTextureSize, 0, RenderTextureFormat.ARGB32)
            {
                name = $"{name}_RT"
            };
            targetTexture.Create();
            ClearRenderTextureTransparent(targetTexture);

            var videoObj = new GameObject("VideoGraphic", typeof(RectTransform), typeof(RawImage), typeof(LayoutElement), typeof(VideoPlayer));
            videoObj.transform.SetParent(col.transform, false);
            var vLe = videoObj.GetComponent<LayoutElement>();
            vLe.minWidth = vLe.preferredWidth = 220f;
            vLe.minHeight = vLe.preferredHeight = 220f;

            var rawImg = videoObj.GetComponent<RawImage>();
            rawImg.texture = targetTexture;
            rawImg.color = Color.white;
            rawImg.raycastTarget = false;

            player = videoObj.GetComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = true;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = targetTexture;
            player.aspectRatio = VideoAspectRatio.FitInside;
            player.skipOnDrop = true;
            player.source = VideoSource.VideoClip;

            VideoClip clip = Resources.Load<VideoClip>(videoResourcePath);
            if (clip != null)
                player.clip = clip;
            else
                Debug.LogWarning($"[ARGestureHintView] Missing VideoClip at Assets/Resources/{videoResourcePath}.mp4.");

            CreateLabel("Label", col.transform, theme.fontBold, theme.captionSize, theme.ivory, caption, scale, UIScaleRole.Caption);
        }

        private static void ClearRenderTextureWhite(RenderTexture rt)
        {
            if (rt == null) return;
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            GL.Clear(false, true, Color.white);
            RenderTexture.active = prev;
        }

        private static void ReleaseRenderTexture(ref RenderTexture rt)
        {
            if (rt == null) return;
            rt.Release();
            Destroy(rt);
            rt = null;
        }

        private static TMP_Text CreateLabel(
            string name, Transform parent, TMP_FontAsset font, float size, Color color,
            string text, UIScaleConfig scale, UIScaleRole role)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(Shadow));
            obj.transform.SetParent(parent, false);
            var tmp = obj.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.text = text;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;

            var shadow = obj.GetComponent<Shadow>();
            shadow.effectColor = new Color(0.15f, 0.09f, 0.06f, 0.85f);
            shadow.effectDistance = new Vector2(3f, -3f);

            if (scale != null)
                obj.AddComponent<UIScaledElement>().Configure(scale, role);
            return tmp;
        }

        private static bool HasActiveTouch()
        {
            Touchscreen ts = Touchscreen.current;
            if (ts == null) return false;
            var touches = ts.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                if (touches[i].isInProgress)
                    return true;
            }
            return false;
        }

        private Camera ResolveEventCamera()
        {
            if (cachedUiCamera != null)
                return cachedUiCamera;
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                return null;
            cachedUiCamera = canvas.worldCamera;
            return cachedUiCamera;
        }
    }
}