using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Full-screen Overall Progress dashboard (View 13): Sand Wash hero card with dual counter-scrolling
    /// UILiquidTrophy, 3 mastery pillar cards (Conditions X/6, Parts X/5, Quiz best/total), SoftLocked-at-0
    /// reset links, Celebrate preview CTA, and Reset All Progress confirmation flow.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ProgressScreenView : MonoBehaviour
    {
        public const int PillarCount = 3;

        [Serializable]
        public sealed class PillarRefs
        {
            public ProgressPillar pillar;
            public string resetId;
            public Image iconBadgeBg;
            public Image iconBadgeBorder;
            public Image iconGlyph;
            public TMP_Text titleLabel;
            public GameObject completeCheckBadge;
            public TMP_Text ratioLabel;
            public UIMaskedFillBar fillBar;
            public UIButtonVisual resetButton;
        }

        [Header("Core & Top Bar")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private TMP_Text titleLabel;

        [Header("Hero Liquid Trophy Card")]
        [SerializeField] private UILiquidTrophy liquidTrophy;
        [SerializeField] private TMP_Text overallLabel;
        [SerializeField] private TMP_Text overallPercentLabel;
        [SerializeField] private TMP_Text overallSubtitleLabel;

        [Header("3 Mastery Pillars & Reset All")]
        [SerializeField] private PillarRefs[] pillars = new PillarRefs[PillarCount];
        [SerializeField] private UIButtonVisual resetAllButton;

        private readonly Coroutine[] barCoroutines = new Coroutine[PillarCount];
        private readonly float[] currentBarValues = new float[PillarCount];
        private bool wasOpen;
        private int overallPercent;
        private int completedMilestones;
        private bool allMilestonesCelebrated;
        public int OverallPercent => overallPercent;
        public int CompletedMilestones => completedMilestones;
        public string HeroSubtitleText => overallSubtitleLabel != null ? overallSubtitleLabel.text : string.Empty;
        public Button ResetAllButton => resetAllButton != null ? resetAllButton.Button : null;

        public Button GetPillarResetButton(int index) =>
            pillars != null && index >= 0 && index < pillars.Length && pillars[index]?.resetButton != null
                ? pillars[index].resetButton.Button
                : null;

        public void WireCore(
    PlantARHudCoordinator hudCoordinator,
    GameObject visualRoot,
    ScrollRect bodyScroll,
    TMP_Text headerTitle)
        {
            coordinator = hudCoordinator;
            root = visualRoot;
            scrollRect = bodyScroll;
            titleLabel = headerTitle;
        }

        public void WireHero(UILiquidTrophy trophy, TMP_Text overallLbl, TMP_Text pctLbl, TMP_Text subLbl)
        {
            liquidTrophy = trophy;
            overallLabel = overallLbl;
            overallPercentLabel = pctLbl;
            overallSubtitleLabel = subLbl;
        }

        public void WirePillars(PillarRefs[] pillarRefs, UIButtonVisual resetAllBtn)
        {
            pillars = pillarRefs ?? new PillarRefs[PillarCount];
            resetAllButton = resetAllBtn;
        }

        public void BindRuntimeCoordinator(PlantARHudCoordinator hudCoordinator) => coordinator = hudCoordinator;

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            resetAllButton?.Button?.onClick.AddListener(OnResetAllClicked);

            if (pillars != null)
            {
                for (int i = 0; i < pillars.Length; i++)
                {
                    Button btn = pillars[i]?.resetButton?.Button;
                    if (btn == null) continue;
                    btn.onClick.RemoveAllListeners();
                    int idx = i;
                    btn.onClick.AddListener(() => OnResetPillarClicked(idx));
                }
            }

            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            resetAllButton?.Button?.onClick.RemoveListener(OnResetAllClicked);
            StopBarCoroutines();
            liquidTrophy?.CancelAnimation();
            wasOpen = false;
        }

        private void Update()
        {
            if (!Application.isPlaying || coordinator == null)
                return;

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.f9Key.wasPressedThisFrame)
                TriggerDebugAllMilestonesAchieved();
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveTab == AppTab.Progress &&
                        snapshot.ActiveSheet == HudSheet.None &&
                        !snapshot.ShowBlockingSystemScrim;

            UIScreenRouter.SetVisible(this, root, open, open ? ScreenTransition.Crossfade : ScreenTransition.Instant);

            if (!open)
            {
                StopBarCoroutines();
                liquidTrophy?.CancelAnimation();
                wasOpen = false;
                return;
            }

            bool justOpened = !wasOpen;
            wasOpen = true;
            RefreshView(animate: justOpened);
        }

        public void RefreshView(bool animate)
        {
            if (coordinator == null) return;
            UITextCatalog.ProgressText p = coordinator.Text.progress;
            UITheme theme = coordinator.Theme;

            int savedCount = coordinator.ResultsManager != null ? coordinator.ResultsManager.Results.Count : 0;
            int partsCount = coordinator.Progress != null ? coordinator.Progress.ExploredPartCount : 0;
            int totalQ = Mathf.Max(1, QuizScreenView.GetTotalQuestionCount());
            int bestCorrect = coordinator.Progress != null ? Mathf.Min(totalQ, coordinator.Progress.QuizBestCorrect) : 0;

            float[] ratios =
            {
                Mathf.Clamp01(savedCount / (float)PlayerProgressStore.TotalConditionSlots),
                Mathf.Clamp01(partsCount / (float)PlayerProgressStore.TotalPlantParts),
                Mathf.Clamp01(bestCorrect / (float)totalQ)
            };
            int[] nums = { savedCount, partsCount, bestCorrect };
            int[] dens = { PlayerProgressStore.TotalConditionSlots, PlayerProgressStore.TotalPlantParts, totalQ };
            string[] titles = { p.pillarConditionsTitle, p.pillarPartsTitle, p.pillarQuizTitle };
            string[] resetLabels = { p.resetConditions, p.resetParts, p.resetQuiz };

            completedMilestones = 0;
            float sum = 0f;
            for (int i = 0; i < PillarCount; i++)
            {
                sum += ratios[i];
                if (nums[i] >= dens[i])
                    completedMilestones++;
            }

            overallPercent = Mathf.RoundToInt((sum / PillarCount) * 100f);

            bool allAchieved = overallPercent >= 100 && completedMilestones >= PillarCount;
            if (!allAchieved)
            {
                allMilestonesCelebrated = false;
            }
            else if (!allMilestonesCelebrated)
            {
                allMilestonesCelebrated = true;
                FireAllMilestonesCelebration(p, theme);
            }

            if (titleLabel != null) titleLabel.text = p.title;
            if (overallLabel != null) overallLabel.text = p.overallLabel.ToUpperInvariant();
            if (overallPercentLabel != null) overallPercentLabel.text = $"{overallPercent}%";
            if (overallSubtitleLabel != null)
            {
                overallSubtitleLabel.text = overallPercent >= 100
                    ? p.allMastered
                    : UITextCatalog.SafeFormat(p.milestonesCountFormat, completedMilestones);
            }

            liquidTrophy?.SetProgress(overallPercent / 100f, animateRise: animate && Application.isPlaying && isActiveAndEnabled);

            if (pillars != null && theme != null)
            {
                Color[] accents = { theme.chestnut, theme.moss, theme.honeyGold };
                Color[] tints = { theme.sandWash, theme.mossWash, theme.honeyTint };
                Color[] inks = { theme.walnut, theme.mossDark, theme.honeyDark };

                for (int i = 0; i < Mathf.Min(pillars.Length, PillarCount); i++)
                {
                    PillarRefs pr = pillars[i];
                    if (pr == null) continue;

                    if (pr.iconBadgeBg != null) pr.iconBadgeBg.color = tints[i];
                    if (pr.iconBadgeBorder != null) pr.iconBadgeBorder.color = accents[i];
                    if (pr.iconGlyph != null) pr.iconGlyph.color = inks[i];
                    if (pr.titleLabel != null) pr.titleLabel.text = titles[i];
                    if (pr.completeCheckBadge != null) pr.completeCheckBadge.SetActive(nums[i] >= dens[i]);
                    if (pr.ratioLabel != null)
                    {
                        pr.ratioLabel.text = UITextCatalog.SafeFormat(p.ratioFormat, nums[i], dens[i]);
                        pr.ratioLabel.color = inks[i];
                    }
                    if (pr.fillBar != null)
                    {
                        pr.fillBar.SetColors(theme.sandstone, accents[i]);
                        AnimateBar(i, pr.fillBar, ratios[i], animate);
                    }
                    if (pr.resetButton != null)
                    {
                        pr.resetButton.SetLabel(resetLabels[i]);
                        bool canReset = ratios[i] > 0.001f;
                        pr.resetButton.ConfigureColors(Color.clear, theme.brickDark, Color.clear, theme.brickDark, Color.clear);
                        pr.resetButton.ConfigureDisabledColors(Color.clear, theme.disabledInk);
                        pr.resetButton.SetState(canReset
                            ? UIButtonVisual.InteractionState.Enabled
                            : UIButtonVisual.InteractionState.SoftLocked);
                    }
                }
            }

            if (resetAllButton != null && theme != null)
            {
                resetAllButton.SetLabel(p.resetAll.ToUpperInvariant());
                bool canResetAll = overallPercent > 0 || savedCount > 0 || partsCount > 0 || bestCorrect > 0;
                resetAllButton.ConfigureColors(theme.brickRed, Color.white, theme.brickRed, Color.white, theme.brickRed, theme.brickDark);
                resetAllButton.ConfigureDisabledColors(theme.disabledBg, theme.disabledInk);
                resetAllButton.SetState(canResetAll
                    ? UIButtonVisual.InteractionState.Enabled
                    : UIButtonVisual.InteractionState.SoftLocked);
            }

            if (animate && scrollRect != null && scrollRect.content != null)
            {
                scrollRect.StopMovement();
                Vector2 pos = scrollRect.content.anchoredPosition;
                pos.y = 0f;
                scrollRect.content.anchoredPosition = pos;
            }
        }

        private void AnimateBar(int index, UIMaskedFillBar bar, float target, bool animate)
        {
            if (barCoroutines[index] != null)
            {
                StopCoroutine(barCoroutines[index]);
                barCoroutines[index] = null;
            }

            if (!animate || !Application.isPlaying || !isActiveAndEnabled)
            {
                currentBarValues[index] = target;
                bar.SetProgress(target);
                return;
            }

            barCoroutines[index] = StartCoroutine(BarLerpRoutine(index, bar, currentBarValues[index], target, 0.30f));
        }

        private IEnumerator BarLerpRoutine(int index, UIMaskedFillBar bar, float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float v = Mathf.Lerp(from, to, 1f - Mathf.Pow(1f - u, 3f));
                currentBarValues[index] = v;
                bar.SetProgress(v);
                yield return null;
            }
            currentBarValues[index] = to;
            bar.SetProgress(to);
            barCoroutines[index] = null;
        }

        private void StopBarCoroutines()
        {
            for (int i = 0; i < barCoroutines.Length; i++)
            {
                if (barCoroutines[i] != null)
                {
                    StopCoroutine(barCoroutines[i]);
                    barCoroutines[i] = null;
                }
            }
        }

        private void FireAllMilestonesCelebration(UITextCatalog.ProgressText p, UITheme theme)
        {
            if (coordinator == null) return;
            string title = p != null ? p.allMastered : "All milestones mastered!";
            string subtitle = "You collected all 6 conditions, explored all 5 parts, and mastered the quiz!";
            string btn = coordinator.Text.celebrations.awesomeBtn;

            if (coordinator.HasCelebrationListener)
                coordinator.TriggerCelebration(title, subtitle, btn, theme != null ? theme.iconTrophyHero : null);
            else
            {
                coordinator.Audio?.PlayCelebrationFanfare();
                coordinator.ShowToast(title);
            }
        }

        /// <summary>Play-Mode debug helper (F9): fills all 3 mastery pillars to 100% and triggers Celebration.</summary>
        public void TriggerDebugAllMilestonesAchieved()
        {
            if (coordinator == null) return;
            UITheme theme = coordinator.Theme;
            Color32 moss = theme != null ? theme.moss : new Color32(74, 124, 56, 255);
            Color32 pale = theme != null ? theme.leafPale : new Color32(244, 232, 171, 255);

            if (coordinator.ResultsManager != null)
            {
                coordinator.ResultsManager.RestoreResults(new List<ExperimentResult>
                {
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1f, 4, "Sprout Formation", 35.2f, 56.7f, 100f, moss, "Thriving sprout."),
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.NoLight, 10f, 5, 1f, 4, "Sprout Formation", 35.2f, 73.7f, 40f, pale, "Etiolated shoot."),
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.AdequateLight, 10f, 5, 0.6f, 2, "Radicle Emergence", 18f, 0f, null, null, "Stunted root."),
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.NoLight, 10f, 5, 0.6f, 2, "Radicle Emergence", 18f, 0f, null, null, "Stunted root."),
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.AdequateLight, 10f, 5, 0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant seed."),
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.NoLight, 10f, 5, 0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant seed.")
                });
                coordinator.Progress?.SyncSavedResults(coordinator.ResultsManager.Results);
            }

            if (coordinator.Progress != null)
            {
                string[] partIds = { "SeedCoat", "Root", "LateralRoots", "Hypocotyl", "Cotyledons" };
                foreach (string id in partIds)
                    coordinator.Progress.MarkPartExplored(id, out _, out _);

                int totalQ = QuizScreenView.GetTotalQuestionCount();
                coordinator.Progress.RecordQuizCompletion(2270, totalQ, totalQ, 18, 3, true);
            }

            allMilestonesCelebrated = false;
            coordinator.SetActiveTab(AppTab.Progress);
            RefreshView(animate: true);
        }

        private void OnResetPillarClicked(int index)
        {
            if (coordinator == null || pillars == null || index < 0 || index >= pillars.Length)
                return;
            PillarRefs pr = pillars[index];
            if (pr?.resetButton != null && pr.resetButton.CurrentState == UIButtonVisual.InteractionState.SoftLocked)
            {
                coordinator.ShowToast("Already at 0");
                return;
            }

            UITextCatalog.DialogsText d = coordinator.Text.dialogs;
            string pillarLabel = pr.titleLabel != null ? pr.titleLabel.text : pr.pillar.ToString();
            RequestConfirmOrExecute(new ConfirmDialogRequest
            {
                Title = UITextCatalog.SafeFormat(d.resetPillarTitleFormat, pillarLabel),
                Body = d.resetBody,
                ConfirmLabel = d.resetConfirm,
                CancelLabel = d.cancel,
                IsDestructive = true,
                OnConfirm = () =>
                {
                    coordinator.ResetProgressPillar(pr.pillar);
                    RefreshView(animate: false);
                }
            });
        }

        private void OnResetAllClicked()
        {
            if (coordinator == null) return;
            if (resetAllButton != null && resetAllButton.CurrentState == UIButtonVisual.InteractionState.SoftLocked)
            {
                coordinator.ShowToast("No progress to reset");
                return;
            }

            UITextCatalog.DialogsText d = coordinator.Text.dialogs;
            RequestConfirmOrExecute(new ConfirmDialogRequest
            {
                Title = UITextCatalog.SafeFormat(d.resetPillarTitleFormat, d.resetAllLabel),
                Body = d.resetBody,
                ConfirmLabel = d.resetConfirm,
                CancelLabel = d.cancel,
                IsDestructive = true,
                OnConfirm = () =>
                {
                    coordinator.ResetProgressPillar(ProgressPillar.All);
                    RefreshView(animate: false);
                }
            });
        }

        private void RequestConfirmOrExecute(ConfirmDialogRequest request)
        {
            if (coordinator == null || request == null) return;
            if (coordinator.HasConfirmDialogListener)
                coordinator.RequestConfirmation(request);
            else
                request.OnConfirm?.Invoke();
        }
    }
}