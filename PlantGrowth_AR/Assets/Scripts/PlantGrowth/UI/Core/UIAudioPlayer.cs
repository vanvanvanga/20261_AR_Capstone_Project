using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Procedural PCM Web-Audio-equivalent SFX engine for PlantGrowth AR UI.
    /// Pre-synthesizes crisp triangle, sine, and shutter noise cues at Awake with zero external asset dependencies.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class UIAudioPlayer : MonoBehaviour
    {
        private const int SampleRate = 44100;

        [SerializeField] private AudioSource audioSource;
        [SerializeField] private UISoundCatalog soundCatalog;
        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.9f;

        public UISoundCatalog SoundCatalog => soundCatalog;
        public void SetSoundCatalog(UISoundCatalog catalog) => soundCatalog = catalog;
        public void Wire(AudioSource source, UISoundCatalog catalog)
        {
            audioSource = source;
            soundCatalog = catalog;
        }

        private AudioClip snapClip;
        private AudioClip correctClip;
        private AudioClip wrongClip;
        private AudioClip[] starEarnedClips;
        private AudioClip starEmptyClip;
        private AudioClip[] tickClips;
        private AudioClip tickLandingClip;
        private AudioClip outOfLivesClip;
        private AudioClip celebrationClip;
        private AudioClip buttonPressClip;

        private float lastTickTime = -10f;
        private float lastButtonPressTime = -10f;
        private readonly System.Collections.Generic.List<Coroutine> scheduled = new();
        private void Awake()
        {
            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();
            if (audioSource != null)
            {
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }

            BuildAllClips();
            AttachClickSoundRelays();
        }

        private void OnDestroy()
        {
            DestroyClip(ref snapClip);
            DestroyClip(ref correctClip);
            DestroyClip(ref wrongClip);
            DestroyClip(ref starEmptyClip);
            DestroyClip(ref tickLandingClip);
            DestroyClip(ref outOfLivesClip);
            DestroyClip(ref celebrationClip);
            DestroyClip(ref buttonPressClip);
            if (starEarnedClips != null)
            {
                for (int i = 0; i < starEarnedClips.Length; i++)
                    DestroyClip(ref starEarnedClips[i]);
            }
            if (tickClips != null)
            {
                for (int i = 0; i < tickClips.Length; i++)
                    DestroyClip(ref tickClips[i]);
            }
        }

        public void StopScheduledSequences()
        {
            for (int i = 0; i < scheduled.Count; i++)
            {
                if (scheduled[i] != null)
                    StopCoroutine(scheduled[i]);
            }
            scheduled.Clear();
        }

        public void PlayCameraSnap() => PlayCue(UISoundCue.CameraSnap, snapClip, 1f);

        public void PlayQuizFeedback(bool isCorrect) =>
            PlayCue(isCorrect ? UISoundCue.QuizCorrect : UISoundCue.QuizIncorrect, isCorrect ? correctClip : wrongClip, 1f);

        public void PlayQuizStarSequence(int earnedStars)
        {
            StopScheduledSequences();
            if (!isActiveAndEnabled)
                return;

            float[] delays = new[] { 0.12f, 0.38f, 0.64f };
            for (int i = 0; i < 3; i++)
            {
                int starIdx = i;
                bool earned = (i + 1) <= earnedStars;
                scheduled.Add(StartCoroutine(DelayedPlay(delays[i], () => PlayQuizStar(starIdx, earned))));
            }
        }

        public void PlayQuizStar(int index, bool earned)
        {
            if (earned && starEarnedClips != null && starEarnedClips.Length > 0)
            {
                int clamped = Mathf.Clamp(index, 0, starEarnedClips.Length - 1);
                UISoundCue cue = clamped switch
                {
                    0 => UISoundCue.QuizStarEarned1,
                    1 => UISoundCue.QuizStarEarned2,
                    _ => UISoundCue.QuizStarEarned3
                };
                PlayCue(cue, starEarnedClips[clamped], 1f);
            }
            else
            {
                PlayCue(UISoundCue.QuizStarEmpty, starEmptyClip, 0.7f);
            }
        }

        public void PlayScoreTick(float progress01)
        {
            float now = Time.unscaledTime;
            if (now - lastTickTime < 0.048f)
                return;
            lastTickTime = now;

            if (tickClips == null || tickClips.Length == 0)
                return;

            int idx = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(progress01) * (tickClips.Length - 1)), 0, tickClips.Length - 1);
            PlayCue(UISoundCue.ScoreTick, tickClips[idx], 0.85f);
        }

        public void PlayScoreLanding() => PlayCue(UISoundCue.ScoreLanding, tickLandingClip, 1f);

        public void PlayOutOfLivesSequence() => PlayCue(UISoundCue.OutOfLives, outOfLivesClip, 1f);

        public void PlayCelebrationFanfare() => PlayCue(UISoundCue.CelebrationFanfare, celebrationClip, 1f);

        public bool HasCustomClip(UISoundCue cue) =>
            soundCatalog != null && soundCatalog.TryGetCustomClip(cue, out _, out _, out _);

        public void PlayButtonPress()
        {
            float now = Time.unscaledTime;
            if (Application.isPlaying && now - lastButtonPressTime < 0.03f)
                return;
            lastButtonPressTime = now;
            PlayCue(UISoundCue.ButtonPress, buttonPressClip, 0.75f);
        }

        public void PlayModalOpen() => PlayCue(UISoundCue.ModalOpen, null, 1f);

        public void PlayAccordionToggle() => PlayCue(UISoundCue.AccordionToggle, null, 1f);

        public void PlayToastShow() => PlayCue(UISoundCue.ToastShow, null, 1f);

        [ContextMenu("Audition/Button Press")]
        private void AuditionButtonPress() { EnsureClipsBuilt(); PlayButtonPress(); }

        [ContextMenu("Audition/Camera Snap")]
        private void AuditionCameraSnap() { EnsureClipsBuilt(); PlayCameraSnap(); }

        [ContextMenu("Audition/Quiz Correct")]
        private void AuditionQuizCorrect() { EnsureClipsBuilt(); PlayQuizFeedback(true); }

        [ContextMenu("Audition/Quiz Incorrect")]
        private void AuditionQuizIncorrect() { EnsureClipsBuilt(); PlayQuizFeedback(false); }

        [ContextMenu("Audition/Out Of Lives")]
        private void AuditionOutOfLives() { EnsureClipsBuilt(); PlayOutOfLivesSequence(); }

        [ContextMenu("Audition/Celebration Fanfare")]
        private void AuditionCelebrationFanfare() { EnsureClipsBuilt(); PlayCelebrationFanfare(); }

        private void EnsureClipsBuilt()
        {
            if (snapClip == null)
                BuildAllClips();
        }

        private void PlayCue(UISoundCue cue, AudioClip proceduralFallback, float fallbackScale)
        {
            if (audioSource == null || !isActiveAndEnabled)
                return;

            float effectiveMaster = soundCatalog != null ? soundCatalog.masterVolume : masterVolume;
            if (soundCatalog != null && soundCatalog.TryGetCustomClip(cue, out AudioClip custom, out float volScale, out float pitchScale))
            {
                audioSource.pitch = pitchScale;
                audioSource.PlayOneShot(custom, Mathf.Clamp01(effectiveMaster * volScale));
                return;
            }

            if (proceduralFallback == null)
                return;

            audioSource.pitch = 1f;
            audioSource.PlayOneShot(proceduralFallback, Mathf.Clamp01(effectiveMaster * fallbackScale));
        }

        private IEnumerator DelayedPlay(float delaySeconds, System.Action callback)
        {
            float elapsed = 0f;
            while (elapsed < delaySeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            callback?.Invoke();
        }

        private void BuildAllClips()
        {
            snapClip = BuildCameraSnapClip();
            correctClip = BuildSequenceClip(0.32f, new[]
            {
                new ToneSpec(523.25f, 0.00f, 0.14f, 0.16f, true),
                new ToneSpec(659.25f, 0.07f, 0.14f, 0.16f, true),
                new ToneSpec(783.99f, 0.14f, 0.18f, 0.18f, true)
            });
            wrongClip = BuildSequenceClip(0.30f, new[]
            {
                new ToneSpec(311.13f, 0.00f, 0.12f, 0.15f, true),
                new ToneSpec(233.08f, 0.11f, 0.18f, 0.16f, true)
            });

            float[] starFreqs = new[] { 523.25f, 659.25f, 783.99f };
            float[] shimmerFreqs = new[] { 1046.50f, 1318.51f, 1567.98f };
            starEarnedClips = new AudioClip[3];
            for (int i = 0; i < 3; i++)
            {
                starEarnedClips[i] = BuildSequenceClip(0.30f, new[]
                {
                    new ToneSpec(starFreqs[i], 0f, 0.24f, 0.16f, true),
                    new ToneSpec(shimmerFreqs[i], 0.02f, 0.24f, 0.08f, false)
                });
            }

            starEmptyClip = BuildSequenceClip(0.14f, new[]
            {
                new ToneSpec(220f, 0f, 0.11f, 0.07f, false)
            });

            tickClips = new AudioClip[8];
            for (int i = 0; i < tickClips.Length; i++)
            {
                float f = 680f + (i / (float)(tickClips.Length - 1)) * 360f;
                tickClips[i] = BuildSequenceClip(0.08f, new[]
                {
                    new ToneSpec(f, 0f, 0.065f, 0.11f, true)
                });
            }

            tickLandingClip = BuildSequenceClip(0.24f, new[]
            {
                new ToneSpec(1174.66f, 0f, 0.20f, 0.15f, true)
            });

            outOfLivesClip = BuildSequenceClip(0.96f, new[]
            {
                new ToneSpec(392.00f, 0.12f, 0.22f, 0.16f, true),
                new ToneSpec(329.63f, 0.36f, 0.22f, 0.16f, true),
                new ToneSpec(261.63f, 0.60f, 0.32f, 0.18f, true)
            });

            celebrationClip = BuildSequenceClip(0.68f, new[]
            {
                new ToneSpec(523.25f, 0.00f, 0.12f, 0.14f, true),
                new ToneSpec(659.25f, 0.08f, 0.12f, 0.14f, true),
                new ToneSpec(783.99f, 0.16f, 0.14f, 0.15f, true),
                new ToneSpec(392.00f, 0.25f, 0.38f, 0.11f, true),
                new ToneSpec(1046.50f, 0.25f, 0.38f, 0.11f, true),
                new ToneSpec(1318.51f, 0.25f, 0.38f, 0.10f, true),
                new ToneSpec(1567.98f, 0.32f, 0.30f, 0.08f, false)
                        });

            buttonPressClip = BuildButtonPressClip();
        }

        private void AttachClickSoundRelays()
        {
            if (!Application.isPlaying)
                return;

            Button[] buttons = GetComponentsInChildren<Button>(includeInactive: true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button btn = buttons[i];
                if (btn == null) continue;
                if (!btn.TryGetComponent(out UIClickSoundRelay relay))
                    relay = btn.gameObject.AddComponent<UIClickSoundRelay>();
                relay.Bind(this, btn);
            }

            UIDiscreteNotchSlider[] sliders = GetComponentsInChildren<UIDiscreteNotchSlider>(includeInactive: true);
            for (int i = 0; i < sliders.Length; i++)
                sliders[i]?.SetAudioPlayer(this);
        }

        private static AudioClip BuildButtonPressClip()
        {
            const float totalDuration = 0.055f;
            int count = Mathf.Max(256, Mathf.CeilToInt(totalDuration * SampleRate));
            var samples = new float[count];

            float phase = 0f;
            int attackSamples = Mathf.Max(8, Mathf.RoundToInt(0.0025f * SampleRate));
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)count;

                // Warm tactile wood-pop pitch drop (560 Hz -> 240 Hz)
                float freq = 560f * Mathf.Pow(240f / 560f, Mathf.Clamp01(t / 0.026f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = i < attackSamples
                    ? (i / (float)attackSamples)
                    : Mathf.Exp(-7.5f * u);
                float body = Mathf.Sin(phase) * env * 0.16f;

                // Crisp 12 ms top-end tap transient (1350 Hz triangle)
                float tap = t < 0.014f
                    ? TriangleWave(1350f * t) * Mathf.Exp(-t / 0.0045f) * 0.07f
                    : 0f;

                samples[i] = Mathf.Clamp(body + tap, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create("UI_ButtonPress", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
        private readonly struct ToneSpec
        {
            public readonly float Freq;
            public readonly float Delay;
            public readonly float Duration;
            public readonly float Gain;
            public readonly bool Triangle;

            public ToneSpec(float freq, float delay, float duration, float gain, bool triangle)
            {
                Freq = freq;
                Delay = delay;
                Duration = duration;
                Gain = gain;
                Triangle = triangle;
            }
        }

        private static AudioClip BuildSequenceClip(float totalDuration, ToneSpec[] tones)
        {
            int count = Mathf.Max(256, Mathf.CeilToInt(totalDuration * SampleRate));
            var samples = new float[count];

            foreach (ToneSpec tone in tones)
            {
                int startSample = Mathf.Clamp(Mathf.RoundToInt(tone.Delay * SampleRate), 0, count - 1);
                int lenSamples = Mathf.Min(count - startSample, Mathf.Max(32, Mathf.RoundToInt(tone.Duration * SampleRate)));
                int attackSamples = Mathf.Max(16, Mathf.RoundToInt(0.012f * SampleRate));

                for (int i = 0; i < lenSamples; i++)
                {
                    float t = i / (float)SampleRate;
                    float u = i / (float)lenSamples;
                    float env = i < attackSamples
                        ? (i / (float)attackSamples)
                        : Mathf.Exp(-4.5f * (i - attackSamples) / Mathf.Max(1f, lenSamples - attackSamples));

                    float osc = tone.Triangle
                        ? TriangleWave(tone.Freq * t)
                        : Mathf.Sin(2f * Mathf.PI * tone.Freq * t);

                    samples[startSample + i] = Mathf.Clamp(samples[startSample + i] + osc * env * tone.Gain, -0.95f, 0.95f);
                }
            }

            var clip = AudioClip.Create("UI_SFX", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildCameraSnapClip()
        {
            float totalDuration = 0.24f;
            int count = Mathf.CeilToInt(totalDuration * SampleRate);
            var samples = new float[count];

            // Shared 45ms exponential-decay white-noise shutter burst
            int noiseLen = Mathf.Max(1, Mathf.FloorToInt(SampleRate * 0.045f));
            var noiseBuf = new float[noiseLen];
            uint seed = 0x1234567u;
            for (int i = 0; i < noiseLen; i++)
            {
                seed = seed * 1664525u + 1013904223u;
                float white = ((seed >> 16) & 0xFFFF) / 32768f - 1f;
                noiseBuf[i] = white * Mathf.Exp(-i / (noiseLen * 0.28f));
            }

            // Layers 1 & 2: Two RBJ bandpass noise shutter curtains (2200 Hz @ 0.00s, 3200 Hz @ +0.055s, Q=1.4)
            AddBandpassBurst(samples, count, noiseBuf, 0.00f, 2200f, 1.4f, 0.24f, 0.042f);
            AddBandpassBurst(samples, count, noiseBuf, 0.055f, 3200f, 1.4f, 0.18f, 0.042f);

            // Layer 3: Sine body thump (180 -> 70 Hz over 30ms, 32ms exponential gain decay, peak 0.15)
            int thumpLen = Mathf.Min(count, Mathf.CeilToInt(0.040f * SampleRate));
            float thumpPhase = 0f;
            for (int i = 0; i < thumpLen; i++)
            {
                float t = i / (float)SampleRate;
                float freq = 180f * Mathf.Pow(70f / 180f, Mathf.Clamp01(t / 0.030f));
                thumpPhase += 2f * Mathf.PI * freq / SampleRate;
                float env = 0.15f * Mathf.Pow(0.0001f / 0.15f, Mathf.Clamp01(t / 0.032f));
                samples[i] = Mathf.Clamp(samples[i] + Mathf.Sin(thumpPhase) * env, -0.95f, 0.95f);
            }

            // Layer 4: 880 Hz (A5) triangle shutter confirmation ping (+0.060s, 8ms attack, 55ms exponential decay, peak 0.07)
            int pingStart = Mathf.RoundToInt(0.060f * SampleRate);
            int pingLen = Mathf.Min(count - pingStart, Mathf.CeilToInt(0.070f * SampleRate));
            for (int i = 0; i < pingLen; i++)
            {
                float t = i / (float)SampleRate;
                float env = t <= 0.008f
                    ? Mathf.Lerp(0.0001f, 0.07f, t / 0.008f)
                    : 0.07f * Mathf.Pow(0.0001f / 0.07f, Mathf.Clamp01((t - 0.008f) / 0.047f));
                samples[pingStart + i] = Mathf.Clamp(samples[pingStart + i] + TriangleWave(880f * t) * env, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create("UI_CameraSnap", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static void AddBandpassBurst(
            float[] dest,
            int destCount,
            float[] noiseBuf,
            float delaySeconds,
            float centerHz,
            float q,
            float peakGain,
            float decaySeconds)
        {
            float w0 = 2f * Mathf.PI * centerHz / SampleRate;
            float sinW0 = Mathf.Sin(w0);
            float cosW0 = Mathf.Cos(w0);
            float alpha = sinW0 / (2f * q);
            float a0 = 1f + alpha;

            // Constant 0 dB peak gain RBJ bandpass filter
            float b0 = alpha / a0;
            float b1 = 0f;
            float b2 = -alpha / a0;
            float a1 = (-2f * cosW0) / a0;
            float a2 = (1f - alpha) / a0;

            float x1 = 0f, x2 = 0f, y1 = 0f, y2 = 0f;
            int start = Mathf.RoundToInt(delaySeconds * SampleRate);
            int len = Mathf.Min(destCount - start, noiseBuf.Length);
            float expRatio = 0.0001f / Mathf.Max(0.0002f, peakGain);

            for (int i = 0; i < len; i++)
            {
                float x0 = noiseBuf[i];
                float y0 = b0 * x0 + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1;
                x1 = x0;
                y2 = y1;
                y1 = y0;

                float t = i / (float)SampleRate;
                float gain = peakGain * Mathf.Pow(expRatio, Mathf.Clamp01(t / decaySeconds));
                dest[start + i] = Mathf.Clamp(dest[start + i] + y0 * gain, -0.95f, 0.95f);
            }
        }

        private static float TriangleWave(float cycles)
        {
            float frac = cycles - Mathf.Floor(cycles);
            return 2f * Mathf.Abs(2f * frac - 1f) - 1f;
        }

        private static void DestroyClip(ref AudioClip clip)
        {
            if (clip != null)
            {
                if (Application.isPlaying)
                    Destroy(clip);
                else
                    DestroyImmediate(clip);
                clip = null;
            }
        }
    }
}
