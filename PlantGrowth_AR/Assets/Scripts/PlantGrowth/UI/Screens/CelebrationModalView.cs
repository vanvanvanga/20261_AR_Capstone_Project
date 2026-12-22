using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Global milestone celebration modal (View 16b) subscribing to PlantARHudCoordinator.CelebrationRequested.
    /// Implements UI_ANIMATIONS.md §4.1: elastic card pop (0.46s), procedural 8-ray rotating sunburst (14s),
    /// shockwave ring burst (0.72s @ 0.14s), 12 deterministic Earth/Botanical confetti chips (0.95s),
    /// twisting gold medallion (0.56s @ 0.12s), 2 twinkling corner sparkles (1.6s), and staggered copy/CTA.
    /// NOTE: Audio fanfare is already played by PlantARHudCoordinator.TriggerCelebration() — do NOT double-play here.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class CelebrationModalView : MonoBehaviour
    {
        public const int ConfettiCount = 12;
        private const int SunburstTexSize = 256;
        private const float RaysSpinDegPerSec = 360f / 14f;

        private static readonly Vector2[] ConfettiTargets =
        {
            new(-210f,  155f),
            new(-155f,  230f),
            new( -55f,  255f),
            new(  55f,  255f),
            new( 155f,  230f),
            new( 210f,  155f),
            new(-235f,   40f),
            new( 235f,   40f),
            new(-195f,  -85f),
            new( 195f,  -85f),
            new(-110f, -155f),
            new( 110f, -155f)
        };

        private static readonly float[] ConfettiRotations =
        {
            -28f, 34f, -18f, 22f, -36f, 30f, -45f, 40f, 26f, -24f, 18f, -32f
        };

        private static readonly float[] ConfettiDelays =
        {
            0.15f, 0.17f, 0.19f, 0.16f, 0.21f, 0.18f, 0.23f, 0.20f, 0.24f, 0.22f, 0.25f, 0.17f
        };

        [Header("Core & Scrim")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup scrimGroup;
        [SerializeField] private Image scrimImage;

        [Header("Elastic Card")]
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private CanvasGroup cardGroup;

        [Header("Celebration FX Stage")]
        [SerializeField] private RawImage sunburstImage;
        [SerializeField] private RectTransform sunburstRect;
        [SerializeField] private RectTransform ringBurstRect;
        [SerializeField] private Image ringBurstImage;
        [SerializeField] private RectTransform medallionRect;
        [SerializeField] private CanvasGroup medallionGroup;
        [SerializeField] private Image badgeIconImage;
        [SerializeField] private RectTransform[] sparkleRects = new RectTransform[2];
        [SerializeField] private CanvasGroup[] sparkleGroups = new CanvasGroup[2];
        [SerializeField] private RectTransform[] confettiRects = new RectTransform[ConfettiCount];
        [SerializeField] private CanvasGroup[] confettiGroups = new CanvasGroup[ConfettiCount];

        [Header("Copy & Dismiss CTA")]
        [SerializeField] private RectTransform copyWrapRect;
        [SerializeField] private CanvasGroup copyWrapGroup;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text subtitleLabel;
        [SerializeField] private RectTransform ctaWrapRect;
        [SerializeField] private CanvasGroup ctaWrapGroup;
        [SerializeField] private UIButtonVisual awesomeButton;

        private readonly List<Coroutine> anims = new(24);
        private Texture2D sunburstTex;
        private Vector2 copyRestPos;
        private Vector2 ctaRestPos;
        private bool restPosCaptured;

        public GameObject Root => root;
        public bool IsOpen => root != null && root.activeSelf;
        public Button AwesomeButton => awesomeButton != null ? awesomeButton.Button : null;
        public string CurrentTitle => titleLabel != null ? titleLabel.text : string.Empty;

        public void WireCore(
            PlantARHudCoordinator hudCoordinator,
            GameObject modalRoot,
            CanvasGroup scrimCg,
            Image scrimImg,
            RectTransform elasticCardRect,
            CanvasGroup elasticCardGroup)
        {
            coordinator = hudCoordinator;
            root = modalRoot;
            scrimGroup = scrimCg;
            scrimImage = scrimImg;
            cardRect = elasticCardRect;
            cardGroup = elasticCardGroup;
        }

        public void WireFxStage(
            RawImage raysRaw,
            RectTransform raysRect,
            RectTransform ringRect,
            Image ringImg,
            RectTransform medRect,
            CanvasGroup medGroup,
            Image badgeIcon,
            RectTransform[] sparkles,
            CanvasGroup[] sparkleCgs,
            RectTransform[] confetti,
            CanvasGroup[] confettiCgs)
        {
            sunburstImage = raysRaw;
            sunburstRect = raysRect;
            ringBurstRect = ringRect;
            ringBurstImage = ringImg;
            medallionRect = medRect;
            medallionGroup = medGroup;
            badgeIconImage = badgeIcon;
            sparkleRects = sparkles ?? new RectTransform[2];
            sparkleGroups = sparkleCgs ?? new CanvasGroup[2];
            confettiRects = confetti ?? new RectTransform[ConfettiCount];
            confettiGroups = confettiCgs ?? new CanvasGroup[ConfettiCount];

            EnsureSunburstTexture();
        }

        public void WireCopyAndCta(
            RectTransform copyRect,
            CanvasGroup copyGroup,
            TMP_Text title,
            TMP_Text subtitle,
            RectTransform ctaRect,
            CanvasGroup ctaGroup,
            UIButtonVisual button)
        {
            copyWrapRect = copyRect;
            copyWrapGroup = copyGroup;
            titleLabel = title;
            subtitleLabel = subtitle;
            ctaWrapRect = ctaRect;
            ctaWrapGroup = ctaGroup;
            awesomeButton = button;
        }

        public void BindRuntimeCoordinator(PlantARHudCoordinator hudCoordinator) => coordinator = hudCoordinator;

        private void Awake()
        {
            EnsureSunburstTexture();
            if (Application.isPlaying && root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            EnsureSunburstTexture();
            if (coordinator != null && Application.isPlaying)
                coordinator.CelebrationRequested += Show;

            if (awesomeButton?.Button != null && Application.isPlaying)
                awesomeButton.Button.onClick.AddListener(OnAwesomeClicked);
        }

        private void OnDisable()
        {
            if (coordinator != null && Application.isPlaying)
                coordinator.CelebrationRequested -= Show;

            if (awesomeButton?.Button != null && Application.isPlaying)
                awesomeButton.Button.onClick.RemoveListener(OnAwesomeClicked);

            StopAllAnims();
        }

        private void OnDestroy()
        {
            if (sunburstTex != null)
            {
                if (Application.isPlaying) Destroy(sunburstTex);
                else DestroyImmediate(sunburstTex);
                sunburstTex = null;
            }
        }

        private void Update()
        {
            if (!IsOpen)
                return;

            EnsureSunburstTexture();

            if (!Application.isPlaying)
                return;

            // Continuous 14s rotating 8-ray sunburst
            if (sunburstRect != null)
                sunburstRect.Rotate(0f, 0f, -RaysSpinDegPerSec * Time.unscaledDeltaTime);

            // Continuous 1.6s corner sparkle twinkle loop
            float t = Time.unscaledTime;
            for (int i = 0; i < sparkleRects.Length; i++)
            {
                float wave = 0.5f - 0.5f * Mathf.Cos(((t + i * 0.45f) / 1.6f) * Mathf.PI * 2f);
                float s = Mathf.Lerp(0.75f, 1.15f, wave);
                if (sparkleRects[i] != null)
                    sparkleRects[i].localScale = new Vector3(s, s, 1f);
                if (i < sparkleGroups.Length && sparkleGroups[i] != null)
                    sparkleGroups[i].alpha = Mathf.Lerp(0.55f, 1f, wave);
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                OnAwesomeClicked();
        }

        public void Show(CelebrationRequest request)
        {
            if (request == null || root == null)
                return;

            EnsureSunburstTexture();
            UITheme theme = coordinator != null ? coordinator.Theme : null;

            // View 16b uses #26180F @ 72% (alpha 184)
            if (scrimImage != null)
                scrimImage.color = new Color32(38, 24, 15, 184);

            if (titleLabel != null)
                titleLabel.text = request.Title ?? string.Empty;
            if (subtitleLabel != null)
                subtitleLabel.text = request.Subtitle ?? string.Empty;
            if (awesomeButton != null)
            {
                string btnText = !string.IsNullOrWhiteSpace(request.ButtonLabel)
                    ? request.ButtonLabel
                    : (coordinator != null ? coordinator.Text.celebrations.awesomeBtn : "Awesome!");
                awesomeButton.SetLabel(btnText.ToUpperInvariant());
            }

            if (badgeIconImage != null)
            {
                Sprite icon = request.BadgeIcon != null
                    ? request.BadgeIcon
                    : (theme != null ? theme.iconTrophyHero : null);
                badgeIconImage.sprite = icon;
                // Keep Color.white for baked multi-color iconTrophyHero!
                badgeIconImage.color = Color.white;
            }

            root.SetActive(true);
            RebuildLayout();
            CaptureRestPositions();
            StopAllAnims();

            if (Application.isPlaying && isActiveAndEnabled)
                PlayEntranceChoreography();
            else
                ApplyStaticFestivePose();
        }

        public void HideImmediate()
        {
            StopAllAnims();
            if (root != null)
                root.SetActive(false);
        }

        private void OnAwesomeClicked()
        {
            coordinator?.Audio?.PlayButtonPress();
            HideImmediate();
        }

        private void PlayEntranceChoreography()
        {
            // 1. Scrim fade (0.18s)
            if (scrimGroup != null)
                AddAnim(UITransitionHelper.Fade(this, scrimGroup, 0f, 1f, 0.18f));

            // 2. Elastic card pop (0.46s)
            if (cardRect != null && cardGroup != null)
                AddAnim(StartCoroutine(ElasticCardPopRoutine(cardRect, cardGroup, 0.46f)));

            // 3. Shockwave ring burst (0.72s @ 0.14s delay)
            if (ringBurstRect != null && ringBurstImage != null)
                AddAnim(StartCoroutine(RingBurstRoutine(ringBurstRect, ringBurstImage, 0.14f, 0.72f)));

            // 4. Twisting golden medallion (0.56s @ 0.12s delay)
            if (medallionRect != null && medallionGroup != null)
                AddAnim(StartCoroutine(MedallionPopRoutine(medallionRect, medallionGroup, 0.12f, 0.56f)));

            // 5. 12 deterministic flat-vector confetti bursts (0.95s staggered 0.15s–0.25s)
            for (int i = 0; i < Mathf.Min(confettiRects.Length, ConfettiTargets.Length); i++)
            {
                if (confettiRects[i] == null || i >= confettiGroups.Length || confettiGroups[i] == null)
                    continue;
                AddAnim(StartCoroutine(ConfettiBurstRoutine(
                    confettiRects[i],
                    confettiGroups[i],
                    ConfettiTargets[i],
                    ConfettiRotations[i],
                    ConfettiDelays[i],
                    0.95f)));
            }

            // 6. Staggered copy (0.24s) & CTA (0.38s)
            if (copyWrapRect != null && copyWrapGroup != null)
            {
                copyWrapRect.anchoredPosition = copyRestPos;
                AddAnim(UITransitionHelper.FadeSlideUp(this, copyWrapRect, copyWrapGroup, 30f, 1f, 0.34f, 0.24f));
            }
            if (ctaWrapRect != null && ctaWrapGroup != null)
            {
                ctaWrapRect.anchoredPosition = ctaRestPos;
                AddAnim(UITransitionHelper.FadeSlideUp(this, ctaWrapRect, ctaWrapGroup, 30f, 1f, 0.34f, 0.38f));
            }
        }

        private void ApplyStaticFestivePose()
        {
            if (scrimGroup != null) scrimGroup.alpha = 1f;
            if (cardGroup != null) cardGroup.alpha = 1f;
            if (cardRect != null)
            {
                cardRect.localScale = Vector3.one;
                cardRect.localRotation = Quaternion.identity;
            }
            if (medallionGroup != null) medallionGroup.alpha = 1f;
            if (medallionRect != null)
            {
                medallionRect.localScale = Vector3.one;
                medallionRect.localRotation = Quaternion.identity;
            }
            if (ringBurstRect != null && ringBurstImage != null)
            {
                ringBurstRect.localScale = new Vector3(1.18f, 1.18f, 1f);
                Color c = ringBurstImage.color;
                c.a = 0.42f;
                ringBurstImage.color = c;
            }
            for (int i = 0; i < Mathf.Min(confettiRects.Length, ConfettiTargets.Length); i++)
            {
                if (confettiRects[i] != null)
                {
                    confettiRects[i].anchoredPosition = ConfettiTargets[i] * 0.78f;
                    confettiRects[i].localScale = Vector3.one;
                    confettiRects[i].localRotation = Quaternion.Euler(0f, 0f, ConfettiRotations[i]);
                }
                if (i < confettiGroups.Length && confettiGroups[i] != null)
                    confettiGroups[i].alpha = 0.95f;
            }
            for (int i = 0; i < sparkleRects.Length; i++)
            {
                if (sparkleRects[i] != null) sparkleRects[i].localScale = Vector3.one;
                if (i < sparkleGroups.Length && sparkleGroups[i] != null) sparkleGroups[i].alpha = 1f;
            }
            if (copyWrapGroup != null) copyWrapGroup.alpha = 1f;
            if (ctaWrapGroup != null) ctaWrapGroup.alpha = 1f;
        }

        private static IEnumerator ElasticCardPopRoutine(RectTransform rect, CanvasGroup group, float duration)
        {
            group.alpha = 0f;
            rect.localScale = new Vector3(0.72f, 0.72f, 1f);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                group.alpha = Mathf.Clamp01(u * 2.5f);

                float s;
                if (u < 0.62f)
                    s = Mathf.Lerp(0.72f, 1.05f, EaseOutCubic(u / 0.62f));
                else if (u < 0.82f)
                    s = Mathf.Lerp(1.05f, 0.98f, EaseOutCubic((u - 0.62f) / 0.20f));
                else
                    s = Mathf.Lerp(0.98f, 1.0f, EaseOutCubic((u - 0.82f) / 0.18f));

                rect.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            group.alpha = 1f;
            rect.localScale = Vector3.one;
        }

        private static IEnumerator MedallionPopRoutine(RectTransform rect, CanvasGroup group, float delay, float duration)
        {
            group.alpha = 0f;
            rect.localScale = new Vector3(0.2f, 0.2f, 1f);
            rect.localRotation = Quaternion.Euler(0f, 0f, 24f);

            yield return WaitUnscaled(delay);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                group.alpha = Mathf.Clamp01(u * 2.6f);

                float s, rot;
                if (u < 0.58f)
                {
                    float e = EaseOutCubic(u / 0.58f);
                    s = Mathf.Lerp(0.2f, 1.18f, e);
                    rot = Mathf.Lerp(24f, -8f, e);
                }
                else if (u < 0.80f)
                {
                    float e = EaseOutCubic((u - 0.58f) / 0.22f);
                    s = Mathf.Lerp(1.18f, 0.95f, e);
                    rot = Mathf.Lerp(-8f, 4f, e);
                }
                else
                {
                    float e = EaseOutCubic((u - 0.80f) / 0.20f);
                    s = Mathf.Lerp(0.95f, 1.0f, e);
                    rot = Mathf.Lerp(4f, 0f, e);
                }

                rect.localScale = new Vector3(s, s, 1f);
                rect.localRotation = Quaternion.Euler(0f, 0f, rot);
                yield return null;
            }
            group.alpha = 1f;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }

        private static IEnumerator RingBurstRoutine(RectTransform rect, Image img, float delay, float duration)
        {
            Color c = img.color;
            c.a = 0f;
            img.color = c;
            rect.localScale = new Vector3(0.45f, 0.45f, 1f);

            yield return WaitUnscaled(delay);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float e = EaseOutCubic(Mathf.Clamp01(elapsed / duration));
                float s = Mathf.Lerp(0.45f, 1.55f, e);
                rect.localScale = new Vector3(s, s, 1f);
                c.a = Mathf.Lerp(0.9f, 0f, e);
                img.color = c;
                yield return null;
            }
            c.a = 0f;
            img.color = c;
        }

        private static IEnumerator ConfettiBurstRoutine(
            RectTransform rect, CanvasGroup group, Vector2 targetOffset, float targetRot, float delay, float duration)
        {
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = new Vector3(0.3f, 0.3f, 1f);
            rect.localRotation = Quaternion.identity;
            group.alpha = 0f;

            yield return WaitUnscaled(delay);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                if (u < 0.52f)
                {
                    float e = 1f - Mathf.Pow(1f - u / 0.52f, 4f);
                    rect.anchoredPosition = Vector2.Lerp(Vector2.zero, targetOffset, e);
                    float s = Mathf.Lerp(0.3f, 1.05f, e);
                    rect.localScale = new Vector3(s, s, 1f);
                    rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, targetRot, e));
                    group.alpha = Mathf.Clamp01(u / 0.14f);
                }
                else
                {
                    float e = (u - 0.52f) / 0.48f;
                    Vector2 settled = targetOffset + new Vector2(0f, -52f);
                    rect.anchoredPosition = Vector2.Lerp(targetOffset, settled, e * e);
                    float s = Mathf.Lerp(1.05f, 0.7f, e);
                    rect.localScale = new Vector3(s, s, 1f);
                    rect.localRotation = Quaternion.Euler(0f, 0f, targetRot + 45f * e);
                    group.alpha = 1f - e;
                }
                yield return null;
            }
            group.alpha = 0f;
        }

        private static IEnumerator WaitUnscaled(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private static float EaseOutCubic(float t)
        {
            float inv = 1f - Mathf.Clamp01(t);
            return 1f - inv * inv * inv;
        }

        private void EnsureSunburstTexture()
        {
            if (sunburstImage == null)
                return;

            if (sunburstTex == null)
                sunburstTex = BuildSunburstTexture();

            sunburstImage.texture = sunburstTex;
            sunburstImage.color = Color.white;
        }

        private static Texture2D BuildSunburstTexture()
        {
            var tex = new Texture2D(SunburstTexSize, SunburstTexSize, TextureFormat.RGBA32, false)
            {
                name = "CelebrationSunburst8Ray",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };

            var pixels = new Color32[SunburstTexSize * SunburstTexSize];
            float half = SunburstTexSize * 0.5f;
            Color32 rayA = new(255, 224, 130, 178); // #FFE082 soft gold
            Color32 rayB = new(243, 226, 206, 128); // #F3E2CE sand wash
            const int rays = 8;
            float sector = (Mathf.PI * 2f) / rays;

            for (int y = 0; y < SunburstTexSize; y++)
            {
                for (int x = 0; x < SunburstTexSize; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist >= 1f)
                    {
                        pixels[y * SunburstTexSize + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float angle = Mathf.Atan2(dy, dx);
                    if (angle < 0f) angle += Mathf.PI * 2f;
                    int idx = Mathf.FloorToInt(angle / sector);
                    float local = (angle - idx * sector) / sector; // 0..1 inside sector

                    // Flat tapered wedge (38% width per ray) with subtle outer fade so circle stays crisp
                    float wedge = 1f - Mathf.SmoothStep(0.32f, 0.36f, Mathf.Abs(local - 0.5f) * 2f);
                    float radialFade = 1f - Mathf.SmoothStep(0.72f, 0.99f, dist);
                    Color32 baseCol = (idx % 2 == 0) ? rayA : rayB;
                    byte a = (byte)Mathf.RoundToInt(baseCol.a * wedge * radialFade);
                    pixels[y * SunburstTexSize + x] = new Color32(baseCol.r, baseCol.g, baseCol.b, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private void CaptureRestPositions()
        {
            if (restPosCaptured)
                return;
            if (copyWrapRect != null) copyRestPos = copyWrapRect.anchoredPosition;
            if (ctaWrapRect != null) ctaRestPos = ctaWrapRect.anchoredPosition;
            restPosCaptured = true;
        }

        private void RebuildLayout()
        {
            if (root == null || !root.activeInHierarchy) return;
            Canvas.ForceUpdateCanvases();
            if (root.transform is RectTransform rt)
                LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            if (cardRect != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(cardRect);
        }

        private void AddAnim(Coroutine c)
        {
            if (c != null) anims.Add(c);
        }

        private void StopAllAnims()
        {
            for (int i = 0; i < anims.Count; i++)
            {
                if (anims[i] != null)
                    StopCoroutine(anims[i]);
            }
            anims.Clear();
        }
    }
}