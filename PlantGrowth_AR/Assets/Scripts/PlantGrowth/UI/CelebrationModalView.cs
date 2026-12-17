using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Fanciful milestone celebration dialog: radial sun rays, pulsing Halo ring, confetti burst,
    /// overshooting central badge medallion, and sparkle accents.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CelebrationModalView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private Button backdropButton;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private CanvasGroup cardGroup;

        [Header("Badge FX")]
        [SerializeField] private RectTransform raysRect;
        [SerializeField] private RectTransform pulseRingRect;
        [SerializeField] private CanvasGroup pulseRingGroup;
        [SerializeField] private RectTransform medallionRect;
        [SerializeField] private CanvasGroup medallionGroup;
        [SerializeField] private Image badgeIconImage;
        [SerializeField] private RectTransform[] sparkles = new RectTransform[0];
        [SerializeField] private RectTransform[] confettiPieces = new RectTransform[0];

        [Header("Copy & Action")]
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text subtitleLabel;
        [SerializeField] private UIButtonVisual awesomeButton;

        private Coroutine fxCoroutine;
        private Vector2[] confettiOrigins;
        private Vector2[] confettiVelocities;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject modalRoot,
            Button backdrop,
            RectTransform card,
            CanvasGroup group,
            RectTransform rays,
            RectTransform pulseRing,
            CanvasGroup ringGroup,
            RectTransform medallion,
            CanvasGroup medGroup,
            Image badgeImage,
            RectTransform[] sparkleRects,
            RectTransform[] confettiRects,
            TMP_Text title,
            TMP_Text subtitle,
            UIButtonVisual awesome)
        {
            coordinator = hudCoordinator;
            root = modalRoot;
            backdropButton = backdrop;
            cardRect = card;
            cardGroup = group;
            raysRect = rays;
            pulseRingRect = pulseRing;
            pulseRingGroup = ringGroup;
            medallionRect = medallion;
            medallionGroup = medGroup;
            badgeIconImage = badgeImage;
            sparkles = sparkleRects ?? new RectTransform[0];
            confettiPieces = confettiRects ?? new RectTransform[0];
            titleLabel = title;
            subtitleLabel = subtitle;
            awesomeButton = awesome;
        }

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            if (coordinator != null)
                coordinator.CelebrationRequested += OnCelebrationRequested;

            backdropButton?.onClick.AddListener(Close);
            awesomeButton?.Button?.onClick.AddListener(Close);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.CelebrationRequested -= OnCelebrationRequested;

            backdropButton?.onClick.RemoveListener(Close);
            awesomeButton?.Button?.onClick.RemoveListener(Close);
            if (fxCoroutine != null)
            {
                StopCoroutine(fxCoroutine);
                fxCoroutine = null;
            }
        }

        private void OnCelebrationRequested(CelebrationRequest request)
        {
            if (request == null || root == null)
                return;

            if (titleLabel != null)
                titleLabel.text = request.Title ?? string.Empty;
            if (subtitleLabel != null)
                subtitleLabel.text = request.Subtitle ?? string.Empty;

            UITextCatalog text = coordinator != null ? coordinator.Text : null;
            awesomeButton?.SetLabel(string.IsNullOrEmpty(request.ButtonLabel)
                ? (text != null ? text.celebrations.awesomeBtn : "Awesome!")
                : request.ButtonLabel);

            if (badgeIconImage != null)
            {
                Sprite chosen = request.BadgeIcon != null
                    ? request.BadgeIcon
                    : (coordinator != null && coordinator.Theme != null ? coordinator.Theme.iconTrophyHero : null);
                badgeIconImage.sprite = chosen;
            }

            if (fxCoroutine != null)
                StopCoroutine(fxCoroutine);

            root.SetActive(true);
            UITransitionHelper.PopIn(this, cardRect, cardGroup, 0.88f, 0.28f);
            UITransitionHelper.PopOvershoot(this, medallionRect, medallionGroup, 0.35f, 1.18f, 0.55f, 0.06f, -14f);

            if (Application.isPlaying && isActiveAndEnabled)
                fxCoroutine = StartCoroutine(RunCelebrationFx());
        }

        private void Close()
        {
            if (fxCoroutine != null)
            {
                StopCoroutine(fxCoroutine);
                fxCoroutine = null;
            }

            if (root == null || !root.activeSelf)
                return;

            if (!Application.isPlaying || !isActiveAndEnabled)
            {
                root.SetActive(false);
                return;
            }

            StartCoroutine(CloseRoutine());
        }

        private IEnumerator CloseRoutine()
        {
            yield return UITransitionHelper.PopOut(this, cardRect, cardGroup, 0.90f, 0.18f, deactivate: false);
            root.SetActive(false);
        }

        private IEnumerator RunCelebrationFx()
        {
            InitConfettiKinematics();
            float elapsed = 0f;
            while (root != null && root.activeSelf)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;

                if (raysRect != null)
                    raysRect.localRotation = Quaternion.Euler(0f, 0f, elapsed * 24f);

                if (pulseRingRect != null)
                {
                    float cycle = Mathf.Repeat(elapsed / 1.4f, 1f);
                    float s = Mathf.Lerp(0.75f, 1.55f, cycle);
                    pulseRingRect.localScale = new Vector3(s, s, 1f);
                    if (pulseRingGroup != null)
                        pulseRingGroup.alpha = (1f - cycle) * 0.7f;
                }

                for (int i = 0; i < sparkles.Length; i++)
                {
                    RectTransform sp = sparkles[i];
                    if (sp == null)
                        continue;
                    float wave = 0.75f + 0.35f * Mathf.Sin(elapsed * 4.5f + i * 1.4f);
                    sp.localScale = new Vector3(wave, wave, 1f);
                }

                for (int i = 0; i < confettiPieces.Length; i++)
                {
                    RectTransform c = confettiPieces[i];
                    if (c == null)
                        continue;
                    float loopT = Mathf.Repeat(elapsed + i * 0.08f, 2.2f);
                    Vector2 origin = confettiOrigins[i];
                    Vector2 vel = confettiVelocities[i];
                    Vector2 pos = origin + vel * loopT + new Vector2(0f, -140f * loopT * loopT);
                    c.anchoredPosition = pos;
                    c.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 180f : -180f) * loopT);
                }

                yield return null;
            }
            fxCoroutine = null;
        }

        private void InitConfettiKinematics()
        {
            if (confettiPieces == null)
                return;

            if (confettiOrigins != null && confettiOrigins.Length == confettiPieces.Length)
                return;

            confettiOrigins = new Vector2[confettiPieces.Length];
            confettiVelocities = new Vector2[confettiPieces.Length];
            for (int i = 0; i < confettiPieces.Length; i++)
            {
                float angle = (i / (float)Mathf.Max(1, confettiPieces.Length)) * Mathf.PI * 2f;
                float speed = 90f + (i % 3) * 45f;
                confettiOrigins[i] = new Vector2(Mathf.Cos(angle) * 28f, Mathf.Sin(angle) * 18f);
                confettiVelocities[i] = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed + 90f);
            }
        }
    }
}
