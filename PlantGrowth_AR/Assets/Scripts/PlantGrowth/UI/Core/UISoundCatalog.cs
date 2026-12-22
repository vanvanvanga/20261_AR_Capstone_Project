using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlantGrowth.UI
{
    public enum UISoundCue
    {
        CameraSnap,
        QuizCorrect,
        QuizIncorrect,
        QuizStarEarned1,
        QuizStarEarned2,
        QuizStarEarned3,
        QuizStarEmpty,
        ScoreTick,
        ScoreLanding,
        OutOfLives,
        CelebrationFanfare,
        ButtonPress,
        ModalOpen,
        AccordionToggle,
        ToastShow
    }

    [Serializable]
    public struct SoundCueSlot
    {
        public AudioClip customClip;
        [Range(0f, 2f)] public float volumeScale;
        [Range(0.5f, 1.5f)] public float pitchScale;

        public static SoundCueSlot Default() => new()
        {
            customClip = null,
            volumeScale = 1f,
            pitchScale = 1f
        };
    }

    /// <summary>
    /// Inspector-editable catalog allowing any procedural UI SFX or optional tactile micro-cue to be
    /// overridden with custom .wav/.ogg/.mp3 AudioClips without modifying runtime scripts.
    /// </summary>
    [CreateAssetMenu(menuName = "PlantGrowth/UI Sound Catalog", fileName = "PlantGrowthUISounds")]
    public sealed class UISoundCatalog : ScriptableObject
    {
        [Header("Override & Mix Controls")]
        public bool useCustomAudioOverrides = true;
        [Range(0f, 1f)] public float masterVolume = 0.9f;
        [Tooltip("Subfolder inside Assets/Resources/ scanned for custom .wav/.mp3/.ogg clips named after each cue (e.g. Assets/Resources/Audio/buttonPress.wav).")]
        public string customAudioResourcesFolder = "Audio";

        [NonSerialized] private Dictionary<UISoundCue, AudioClip> resourceCache;

        [Header("Core Simulation & Quiz Audio Cues")]
        public SoundCueSlot cameraSnap = SoundCueSlot.Default();
        public SoundCueSlot quizCorrect = SoundCueSlot.Default();
        public SoundCueSlot quizIncorrect = SoundCueSlot.Default();
        public SoundCueSlot quizStarEarned1 = SoundCueSlot.Default();
        public SoundCueSlot quizStarEarned2 = SoundCueSlot.Default();
        public SoundCueSlot quizStarEarned3 = SoundCueSlot.Default();
        public SoundCueSlot quizStarEmpty = SoundCueSlot.Default();
        public SoundCueSlot scoreTick = SoundCueSlot.Default();
        public SoundCueSlot scoreLanding = SoundCueSlot.Default();
        public SoundCueSlot outOfLives = SoundCueSlot.Default();
        public SoundCueSlot celebrationFanfare = SoundCueSlot.Default();

        [Header("Optional Tactile Polish Cues (Silent Unless Assigned)")]
        public SoundCueSlot buttonPress = SoundCueSlot.Default();
        public SoundCueSlot modalOpen = SoundCueSlot.Default();
        public SoundCueSlot accordionToggle = SoundCueSlot.Default();
        public SoundCueSlot toastShow = SoundCueSlot.Default();

        private void OnEnable() => ClearResourceCache();

        private void Reset()
        {
            ClearResourceCache();
            EnsureDefaultScales();
        }

        private void OnValidate()
        {
            masterVolume = Mathf.Clamp01(masterVolume);
            ClearResourceCache();
            EnsureDefaultScales();
        }

        public void ClearResourceCache() => resourceCache?.Clear();

        public void EnsureDefaultScales()
        {
            SanitizeSlot(ref cameraSnap);
            SanitizeSlot(ref quizCorrect);
            SanitizeSlot(ref quizIncorrect);
            SanitizeSlot(ref quizStarEarned1);
            SanitizeSlot(ref quizStarEarned2);
            SanitizeSlot(ref quizStarEarned3);
            SanitizeSlot(ref quizStarEmpty);
            SanitizeSlot(ref scoreTick);
            SanitizeSlot(ref scoreLanding);
            SanitizeSlot(ref outOfLives);
            SanitizeSlot(ref celebrationFanfare);
            SanitizeSlot(ref buttonPress);
            SanitizeSlot(ref modalOpen);
            SanitizeSlot(ref accordionToggle);
            SanitizeSlot(ref toastShow);
        }

        public bool TryGetCustomClip(UISoundCue cue, out AudioClip clip, out float volume, out float pitch)
        {
            clip = null;
            volume = 1f;
            pitch = 1f;

            if (!useCustomAudioOverrides)
                return false;

            SoundCueSlot slot = GetSlot(cue);
            AudioClip resolved = slot.customClip != null ? slot.customClip : LoadFromResourcesFolder(cue);

            if (resolved == null)
                return false;

            clip = resolved;
            volume = slot.volumeScale > 0f ? Mathf.Clamp(slot.volumeScale, 0f, 2f) : 1f;
            pitch = slot.pitchScale >= 0.5f ? Mathf.Clamp(slot.pitchScale, 0.5f, 1.5f) : 1f;
            return true;
        }

        private AudioClip LoadFromResourcesFolder(UISoundCue cue)
        {
            resourceCache ??= new Dictionary<UISoundCue, AudioClip>(15);
            if (resourceCache.TryGetValue(cue, out AudioClip cached))
                return cached;

            string folder = string.IsNullOrWhiteSpace(customAudioResourcesFolder)
                ? "Audio"
                : customAudioResourcesFolder.Trim().Trim('/', '\\');

            AudioClip loaded = Resources.Load<AudioClip>($"{folder}/{GetResourceCueName(cue)}")
                ?? Resources.Load<AudioClip>($"{folder}/{cue}");

            resourceCache[cue] = loaded;
            return loaded;
        }
        public SoundCueSlot GetSlot(UISoundCue cue) => cue switch
        {
            UISoundCue.CameraSnap => cameraSnap,
            UISoundCue.QuizCorrect => quizCorrect,
            UISoundCue.QuizIncorrect => quizIncorrect,
            UISoundCue.QuizStarEarned1 => quizStarEarned1,
            UISoundCue.QuizStarEarned2 => quizStarEarned2,
            UISoundCue.QuizStarEarned3 => quizStarEarned3,
            UISoundCue.QuizStarEmpty => quizStarEmpty,
            UISoundCue.ScoreTick => scoreTick,
            UISoundCue.ScoreLanding => scoreLanding,
            UISoundCue.OutOfLives => outOfLives,
            UISoundCue.CelebrationFanfare => celebrationFanfare,
            UISoundCue.ButtonPress => buttonPress,
            UISoundCue.ModalOpen => modalOpen,
            UISoundCue.AccordionToggle => accordionToggle,
            UISoundCue.ToastShow => toastShow,
            _ => SoundCueSlot.Default()
        };

        public void SetSlot(UISoundCue cue, SoundCueSlot slot)
        {
            SanitizeSlot(ref slot);
            switch (cue)
            {
                case UISoundCue.CameraSnap: cameraSnap = slot; break;
                case UISoundCue.QuizCorrect: quizCorrect = slot; break;
                case UISoundCue.QuizIncorrect: quizIncorrect = slot; break;
                case UISoundCue.QuizStarEarned1: quizStarEarned1 = slot; break;
                case UISoundCue.QuizStarEarned2: quizStarEarned2 = slot; break;
                case UISoundCue.QuizStarEarned3: quizStarEarned3 = slot; break;
                case UISoundCue.QuizStarEmpty: quizStarEmpty = slot; break;
                case UISoundCue.ScoreTick: scoreTick = slot; break;
                case UISoundCue.ScoreLanding: scoreLanding = slot; break;
                case UISoundCue.OutOfLives: outOfLives = slot; break;
                case UISoundCue.CelebrationFanfare: celebrationFanfare = slot; break;
                case UISoundCue.ButtonPress: buttonPress = slot; break;
                case UISoundCue.ModalOpen: modalOpen = slot; break;
                case UISoundCue.AccordionToggle: accordionToggle = slot; break;
                case UISoundCue.ToastShow: toastShow = slot; break;
            }
        }

        public static string GetResourceCueName(UISoundCue cue) => cue switch
        {
            UISoundCue.CameraSnap => "cameraSnap",
            UISoundCue.QuizCorrect => "quizCorrect",
            UISoundCue.QuizIncorrect => "quizIncorrect",
            UISoundCue.QuizStarEarned1 => "quizStarEarned1",
            UISoundCue.QuizStarEarned2 => "quizStarEarned2",
            UISoundCue.QuizStarEarned3 => "quizStarEarned3",
            UISoundCue.QuizStarEmpty => "quizStarEmpty",
            UISoundCue.ScoreTick => "scoreTick",
            UISoundCue.ScoreLanding => "scoreLanding",
            UISoundCue.OutOfLives => "outOfLives",
            UISoundCue.CelebrationFanfare => "celebrationFanfare",
            UISoundCue.ButtonPress => "buttonPress",
            UISoundCue.ModalOpen => "modalOpen",
            UISoundCue.AccordionToggle => "accordionToggle",
            UISoundCue.ToastShow => "toastShow",
            _ => cue.ToString()
        };

        private static void SanitizeSlot(ref SoundCueSlot slot)
        {
            if (slot.volumeScale <= 0f)
                slot.volumeScale = 1f;
            else
                slot.volumeScale = Mathf.Clamp(slot.volumeScale, 0f, 2f);

            if (slot.pitchScale <= 0f)
                slot.pitchScale = 1f;
            else
                slot.pitchScale = Mathf.Clamp(slot.pitchScale, 0.5f, 1.5f);
        }
    }
}
