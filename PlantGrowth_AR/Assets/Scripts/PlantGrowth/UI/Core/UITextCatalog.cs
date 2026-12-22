using System;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace PlantGrowth.UI
{
    /// <summary>
    /// Centralized, editor-editable catalog of all non-quiz UI text across PlantGrowth AR.
    /// Editable directly in the Inspector on PlantGrowthUIText.asset or synced with Assets/Resources/PlantUIText.json.
    /// </summary>
    [CreateAssetMenu(menuName = "PlantGrowth/UI Text Catalog", fileName = "PlantGrowthUIText")]
    public sealed class UITextCatalog : ScriptableObject
    {
        public const string DefaultResourcePath = "PlantUIText";
        public const string DefaultJsonAssetPath = "Assets/Resources/PlantUIText.json";

        [Serializable]
        public sealed class TabsText
        {
            public string arLab = "AR Lab";
            public string quiz = "Quiz";
            public string progress = "Progress";
        }

        [Serializable]
        public sealed class ScanText
        {
            public string detecting = "Detecting mung bean marker...";
            public string idlePrompt = "Point camera at mung bean marker card";
            public string markerDetected = "Marker detected";
            public string markerLost = "Marker not detected";
            public string trackingLostBanner = "Marker lost — align card to resume";
        }

        [Serializable]
        public sealed class ArHudText
        {
            public string dayLabel = "Day";
            public string daySummaryFormat = "Day {0}";
            public string dayStageFormat = "Day {0} · {1}";
            public string saveReadyPrefix = "New observation ready! Tap";
            public string saveReadySuffix = "to collect.";
            public string partsTitleFormat = "Parts ({0}/5)";
            public string undiscoveredPart = "Undiscovered Part";
            public string speedFormat = "{0}×";
            public string zoomReadoutFormat = "{0:0.0}×";
            public string zoomMinLabel = "1.0×";
            public string zoomMaxLabel = "3.0×";
            public string helpTooltip = "Help";
            public string partsTooltip = "Parts Collection";
            public string partsLockedTooltip = "Pause playback to view Parts";
            public string zoomTooltip = "Zoom";
            public string conditionsTooltip = "Environment Conditions";
            public string conditionsLockedTooltip = "Pause playback to change Conditions";
            public string restartTooltip = "Restart";
            public string restartDisabledTooltip = "Already at Day 0";
            public string galleryTooltip = "Gallery";
            public string galleryLockedTooltip = "Record 1 observation first";
            public string galleryPlayingTooltip = "Pause playback to view Gallery";
            public string saveTooltip = "Save (Snap) Observation";
            public string hideHotspotsTooltip = "Hide Hotspots";
            public string showHotspotsTooltip = "Show Hotspots";
        }

        [Serializable]
        public sealed class StagesText
        {
            public string dormantTitle = "Seed at Rest";
            [TextArea(2, 4)] public string dormantDesc = "Without water, the dry seed stays dormant and cannot begin germination.";
            public string seedHydrationTitle = "Seed Hydration";
            [TextArea(2, 4)] public string seedHydrationDesc = "The seed absorbs water, swells, and softens its protective seed coat.";
            public string radicleEmergenceTitle = "Radicle Emergence";
            [TextArea(2, 4)] public string radicleEmergenceDesc = "The embryonic root (radicle) breaks through the seed coat and grows downward.";
            public string rootDevelopmentTitle = "Root Development";
            [TextArea(2, 4)] public string rootDevelopmentDesc = "The primary root lengthens and lateral roots branch out to absorb water and minerals.";
            public string sproutFormationTitle = "Sprout Formation";
            [TextArea(2, 4)] public string sproutFormationLitDesc = "The hypocotyl lifts upward and the cotyledons open into green young seed leaves.";
            [TextArea(2, 4)] public string sproutFormationDarkDesc = "In darkness, the hypocotyl stretches taller while cotyledons stay pale yellow and partially closed.";
        }

        [Serializable]
        public sealed class PartsText
        {
            public string seedCoatName = "Seed coat";
            [TextArea(2, 4)] public string seedCoatDesc = "The protective outer layer of the seed. It absorbs water, swells, and splits open so the embryo can grow out. In dry conditions it remains intact and dormant.";
            public string rootName = "Primary root";
            public string rootEarlyName = "Radicle";
            [TextArea(2, 4)] public string rootDesc = "The radicle emerges first from the seed coat and elongates into the primary root, anchoring the seedling and absorbing water.";
            public string lateralRootsName = "Lateral roots";
            [TextArea(2, 4)] public string lateralRootsDesc = "Side roots that branch from the primary root to increase surface area for absorbing water and dissolved minerals.";
            public string hypocotylName = "Hypocotyl";
            [TextArea(2, 4)] public string hypocotylDesc = "The stem section below the cotyledons. It elongates upward; in darkness it grows 1.3× longer and paler while searching for light.";
            public string cotyledonsName = "Cotyledons";
            [TextArea(2, 4)] public string cotyledonsDesc = "The seed leaves storing early nutrients. Exposed to light they synthesize chlorophyll, turn green, and open fully.";
        }

        [Serializable]
        public sealed class ConditionsText
        {
            public string modalTitle = "Conditions";
            [TextArea(2, 3)] public string resetNotice = "Changing conditions resets the timeline to Day 0";
            public string waterPrefix = "Water:";
            public string lightPrefix = "Light:";
            public string waterNoWater = "No Water";
            public string waterAdequate = "Adequate";
            public string waterExcess = "Excess";
            public string lightNoLight = "No Light";
            public string lightAdequate = "Adequate";
            public string cancel = "Cancel";
            public string done = "Done";
        }

        [Serializable]
        public sealed class GalleryText
        {
            public string title = "Gallery";
            public string deleteTitle = "Delete Observations";
            public string edit = "Manage...";
            public string cancel = "Cancel";
            public string all = "All";
            public string none = "None";
            public string deleteCountFormat = "Delete ({0})";
            public string emptyTitle = "No Observations Collected Yet";
            [TextArea(2, 4)] public string emptyBody = "Finish growing a mung bean in AR and tap the camera Save button to collect your first observation.";
            public string backToAr = "Back to AR Lab";
            public string progressHintFormat = "{0}/6 collected · Pick 2 to compare";
            public string selectedToDeleteFormat = "{0} selected to delete";
            public string compare = "Compare";
            public string lockedSlot = "Locked Slot";
            public string healthHealthy = "Thriving Sprout";
            public string healthEtiolated = "Etiolated (Pale & Tall)";
            public string healthStunted = "Stunted Root Only";
            public string healthDormant = "Dormant Seed";
        }

        [Serializable]
        public sealed class ComparisonText
        {
            public string title = "Comparison";
            public string metricsTitle = "Metrics Comparison";
            public string waterNoWater = "No water";
            public string waterAdequate = "Adequate";
            public string waterExcess = "Excess";
            public string lightNoLight = "No light";
            public string lightAdequate = "Adequate";
            public string metricGrowth = "Growth";
            public string metricGrowthUnit = "(%)";
            public string metricRoot = "Root";
            public string metricRootUnit = "(mm)";
            public string metricStem = "Stem";
            public string metricStemUnit = "(mm)";
            public string metricOpen = "Open";
            public string metricOpenUnit = "(%)";
            public string takeawayTitle = "Takeaway Conclusion";
            public string hide = "Hide";
            public string tapToReveal = "Tap to reveal takeaway";
            [TextArea(2, 4)] public string takeawayBodyFormat = "Comparing {0} ({1}) against {2} ({3}) highlights how water triggers germination while light drives chlorophyll greening and compact stems.";
        }

        [Serializable]
        public sealed class QuizText
        {
            public string title = "Mung Bean Quiz";
            public string confirmTitle = "Ready for the Quiz?";
            [TextArea(2, 3)] public string confirmSubtitle = "Test what you observed in your mung bean experiments.";
            public string livesChipFormat = "{0} Lives";
            public string questionsChipFormat = "{0} Qs";
            public string timedChip = "Timed";
            public string startQuiz = "Start Quiz";
            public string notNow = "Not Now";
            public string reviewTitle = "Welcome Back!";
            [TextArea(2, 3)] public string reviewSubtitle = "Review your recent attempt. Want to beat your best score?";
            public string lastAttempt = "Last Attempt";
            public string bestScore = "Best Score";
            public string personalBest = "Personal Best";
            public string tryAgain = "Try Again";
            public string backToAr = "Back to AR";
            public string exitTitle = "Leave Quiz Session?";
            [TextArea(2, 3)] public string exitBody = "Your current quiz progress will be lost.";
            public string exitConfirm = "Exit Quiz";
            public string outOfLivesTitle = "Out of Lives";
            [TextArea(2, 3)] public string outOfLivesBodyFormat = "You reached question {0} of {1}. Review your notes and try again!";
            public string accuracyFormat = "{0}/{1}";
            public string secondsFormat = "{0}s";
            public string livesLeftFormat = "{0} left";
            public string correctTitle = "Correct!";
            public string incorrectMinusLifeFormat = "Not quite · −1";
            public string incorrectOutOfLives = "Not quite · Out of lives";
            public string continueBtn = "Continue";
            public string finishBtn = "Finish Quiz";
            public string seeResultBtn = "See Result";
        }

        [Serializable]
        public sealed class ProgressText
        {
            public string title = "Overall Progress";
            public string celebrateBtn = "Celebrate";
            public string overallLabel = "Overall Completion";
            public string allMastered = "All milestones cleared!";
            public string milestonesCountFormat = "{0}/3 milestones completed";
            public string pillarConditionsTitle = "Conditions Collected";
            public string pillarPartsTitle = "Plant Parts Explored";
            public string pillarQuizTitle = "Quiz Mastery";
            public string ratioFormat = "{0} / {1}";
            public string resetConditions = "Reset observations";
            public string resetParts = "Reset parts";
            public string resetQuiz = "Reset quiz";
            public string resetAll = "Reset All Progress";
        }

        [Serializable]
        public sealed class HelpStepText
        {
            public string title;
            [TextArea(2, 4)] public string body;
            public string imageLabel;
        }

        [Serializable]
        public sealed class HelpText
        {
            public string title = "AR Guide & Help";
            public string markerCardTitle = "Reference Marker Card";
            public string markerCardSubtitle = "Keep flat & well lit for instant tracking.";
            public string placeholderCaption = "Image Placeholder (16:9)";
            public HelpStepText[] steps =
            {
                new HelpStepText
                {
                    title = "1. Scan the Marker Card",
                    body = "Point your camera at the mung bean marker card inside the 4-corner framing guide until the 3D seedling appears.",
                    imageLabel = "Marker Card Scanning Guide"
                },
                new HelpStepText
                {
                    title = "2. Explore 3D Parts & Zoom",
                    body = "Drag to rotate, pinch or drag the Zoom FAB (1.0×–3.0×), and tap hotspot pins to discover all 5 plant parts.",
                    imageLabel = "3D Parts & Zoom Controls"
                },
                new HelpStepText
                {
                    title = "3. Test Conditions & Save (Snap)",
                    body = "Adjust Water and Light sliders, let the bean finish growing, then tap the center Save shutter button to collect.",
                    imageLabel = "Condition Sliders & Camera Snap"
                },
                new HelpStepText
                {
                    title = "4. Compare & Take Quiz",
                    body = "Select any 2 recorded observations in Gallery to compare growth metrics, then test your knowledge in Quiz.",
                    imageLabel = "Side-by-Side Compare & Quiz"
                }
            };
        }

        [Serializable]
        public sealed class SystemText
        {
            public string permTitle = "Camera Permission Required";
            [TextArea(2, 4)] public string permBody = "PlantGrowth AR needs camera access to detect the mung bean marker card and project the 3D seedling.";
            public string allow = "Allow";
            public string dontAllow = "Don't Allow";
            public string deniedTitle = "Camera Access Denied";
            [TextArea(2, 4)] public string deniedBody = "To use AR, open Settings → Apps → PlantGrowth AR → Permissions → Camera → Allow while using the app.";
            public string unsupportedTitle = "AR Not Supported";
            [TextArea(2, 4)] public string unsupportedBody = "This device does not support ARCore camera tracking required for PlantGrowth AR.";
            public string understandBtn = "I understand";
            public string appClosedTitle = "App Closed";
            [TextArea(2, 3)] public string appClosedBody = "Camera permission is required to run PlantGrowth AR.";
            public string reopenBtn = "Reopen";
        }

        [Serializable]
        public sealed class DialogsText
        {
            public string cancel = "Cancel";
            public string deleteSingleTitle = "Delete Recorded Observation?";
            [TextArea(2, 3)] public string deleteSingleBody = "Remove this recorded observation from your Gallery?";
            public string deleteSingleConfirm = "Delete";
            public string deleteMultiTitleFormat = "Delete {0} Observation{1}?";
            [TextArea(2, 3)] public string deleteMultiBodyFormat = "Remove {0} selected experiment{1} from your Gallery?";
            public string resetPillarTitleFormat = "Reset {0}?";
            public string resetAllLabel = "All Progress";
            [TextArea(2, 3)] public string resetBody = "This clears your saved milestones and cannot be undone.";
            public string resetConfirm = "Reset";
        }

        [Serializable]
        public sealed class ToastsText
        {
            public string pauseFirst = "Pause playback first";
            public string saveOneToUnlockQuiz = "Record 1 observation first to unlock Quiz";
            public string saveOneFirst = "Record 1 observation first";
            public string hotspotsVisible = "Hotspots Visible";
            public string hotspotsHidden = "Hotspots Hidden";
            public string alreadyDay0 = "Already at Day 0";
            public string restartedDay0 = "Restarted to Day 0";
            public string viewReset = "View reset";
            public string speedFormat = "Speed {0}×";
            public string growToDay5 = "Grow to Day 5 before saving";
            public string alreadyCollected = "Already Collected";
            public string conditionSavedFormat = "Observation Recorded ({0}/6)";
            public string partDiscoveredFormat = "Part Discovered ({0}/5)";
            public string conditionDeleted = "Condition Deleted";
            public string multiDeletedFormat = "Deleted {0} Observation{1}";
            public string progressReset = "Progress Reset";
            public string playThroughToSeek = "Play through this observation once to seek";
        }

        [Serializable]
        public sealed class CelebrationsText
        {
            public string awesomeBtn = "Awesome!";
            public string allPartsTitle = "All 5 Parts Explored!";
            [TextArea(2, 3)] public string allPartsSubtitle = "You discovered every anatomical part of the mung bean seedling.";
            public string galleryCompleteTitle = "Gallery Complete (6/6)!";
            [TextArea(2, 3)] public string galleryCompleteSubtitle = "You explored every Water × Light combination.";
            public string quizMasteryTitle = "Quiz Mastery Badge!";
            [TextArea(2, 3)] public string quizMasterySubtitleFormat = "Perfect {0}/{1} score ({2}).";
            public string previewTitle = "Milestone Unlocked!";
            [TextArea(2, 3)] public string previewSubtitle = "Badge Celebration dialog triggers at Quiz mastery, 5/5 Parts, or 6/6 Observations.";
        }

        public TabsText tabs = new();
        public ScanText scan = new();
        public ArHudText arHud = new();
        public StagesText stages = new();
        public PartsText parts = new();
        public ConditionsText conditions = new();
        public GalleryText gallery = new();
        public ComparisonText comparison = new();
        public QuizText quiz = new();
        public ProgressText progress = new();
        public HelpText help = new();
        public SystemText system = new();
        public DialogsText dialogs = new();
        public ToastsText toasts = new();
        public CelebrationsText celebrations = new();

        public static string SafeFormat(string template, params object[] args)
        {
            if (string.IsNullOrEmpty(template))
                return string.Empty;
            if (args == null || args.Length == 0)
                return template;
            try
            {
                return string.Format(template, args);
            }
            catch (FormatException)
            {
                return template;
            }
        }

        public string GetPartName(string partId, bool earlyStage = false)
        {
            return partId switch
            {
                "SeedCoat" => parts.seedCoatName,
                "Root" => earlyStage ? parts.rootEarlyName : parts.rootName,
                "LateralRoots" => parts.lateralRootsName,
                "Hypocotyl" => parts.hypocotylName,
                "Cotyledons" => parts.cotyledonsName,
                _ => partId ?? string.Empty
            };
        }

        public string GetPartDescription(string partId)
        {
            return partId switch
            {
                "SeedCoat" => parts.seedCoatDesc,
                "Root" => parts.rootDesc,
                "LateralRoots" => parts.lateralRootsDesc,
                "Hypocotyl" => parts.hypocotylDesc,
                "Cotyledons" => parts.cotyledonsDesc,
                _ => string.Empty
            };
        }

        public void LoadFromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return;
            JsonUtility.FromJsonOverwrite(json, this);
        }

        public string ExportJson() => JsonUtility.ToJson(this, true);

        public bool HasValidCoreStrings(out string missingKey)
        {
            var checks = new (string key, string value)[]
            {
                ("tabs.arLab", tabs?.arLab),
                ("tabs.quiz", tabs?.quiz),
                ("tabs.progress", tabs?.progress),
                ("scan.markerDetected", scan?.markerDetected),
                ("arHud.dayLabel", arHud?.dayLabel),
                ("stages.seedHydrationTitle", stages?.seedHydrationTitle),
                ("parts.cotyledonsName", parts?.cotyledonsName),
                ("conditions.modalTitle", conditions?.modalTitle),
                ("gallery.title", gallery?.title),
                ("comparison.title", comparison?.title),
                ("quiz.title", quiz?.title),
                ("progress.title", progress?.title),
                ("help.title", help?.title),
                ("system.permTitle", system?.permTitle),
                ("dialogs.resetConfirm", dialogs?.resetConfirm),
                ("toasts.pauseFirst", toasts?.pauseFirst),
                ("celebrations.awesomeBtn", celebrations?.awesomeBtn)
            };

            foreach (var (key, value) in checks)
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    missingKey = key;
                    return false;
                }
            }

            if (help?.steps == null || help.steps.Length < 4)
            {
                missingKey = "help.steps";
                return false;
            }

            missingKey = string.Empty;
            return true;
        }

        public static UITextCatalog CreateRuntimeFallback()
        {
            var catalog = CreateInstance<UITextCatalog>();
            catalog.hideFlags = HideFlags.DontSave;
            TextAsset jsonAsset = Resources.Load<TextAsset>(DefaultResourcePath);
            if (jsonAsset != null && !string.IsNullOrWhiteSpace(jsonAsset.text))
                catalog.LoadFromJson(jsonAsset.text);
            return catalog;
        }

#if UNITY_EDITOR
        [ContextMenu("Import from PlantUIText.json")]
        public void ImportFromJsonAsset()
        {
            if (!File.Exists(DefaultJsonAssetPath))
            {
                Debug.LogWarning($"[UITextCatalog] Missing JSON at {DefaultJsonAssetPath}");
                return;
            }

            LoadFromJson(File.ReadAllText(DefaultJsonAssetPath));
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
        }

        [ContextMenu("Export to PlantUIText.json")]
        public void ExportToJsonAsset()
        {
            string dir = Path.GetDirectoryName(DefaultJsonAssetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(DefaultJsonAssetPath, ExportJson());
            AssetDatabase.ImportAsset(DefaultJsonAssetPath, ImportAssetOptions.ForceSynchronousImport);
        }
#endif
    }
}
