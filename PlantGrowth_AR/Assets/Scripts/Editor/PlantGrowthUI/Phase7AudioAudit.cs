using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using PlantGrowth.UI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Phase 7 automated audio audit:
/// 1) Verifies PlantGrowthUISounds.asset has all 15 UISoundCue slots sanitized and uniquely named.
/// 2) Mathematically verifies every pre-synthesized 44.1 kHz mono PCM buffer in UIAudioPlayer
///    (zero NaN/Inf, no clipping, audible RMS, plus dual-window energy on the 4-layer DSLR cameraSnap).
/// 3) Verifies custom AudioClip override & fallback toggling across all 15 UISoundCue enum values.
/// </summary>
public static class Phase7AudioAudit
{
    private const string SoundCatalogPath = "Assets/UI/PlantGrowth/PlantGrowthUISounds.asset";
    private const int ExpectedSampleRate = 44100;
    private const int ExpectedCueCount = 15;

    [MenuItem("PlantGrowth/UI/Phase 7 - Verify Audio & 15-Slot Catalog", priority = 702)]
    public static void RunAudioAuditMenu()
    {
        bool ok = RunAudioAuditInternal(out string report);
        if (ok)
            Debug.Log($"[Phase7 Audio Audit] PASS\n{report}");
        else
            Debug.LogError($"[Phase7 Audio Audit] FAIL\n{report}");
    }

    public static bool RunAudioAuditInternal(out string markdownReport)
    {
        var sb = new StringBuilder();
        var failures = new List<string>();
        int passed = 0;

        sb.AppendLine("## Audio & 15-Slot `UISoundCatalog` Audit");
        sb.AppendLine();

        // 1. Validate asset catalog & enum coverage
        UISoundCatalog catalog = AssetDatabase.LoadAssetAtPath<UISoundCatalog>(SoundCatalogPath);
        if (catalog == null)
        {
            failures.Add($"Missing UISoundCatalog asset at `{SoundCatalogPath}`.");
            sb.AppendLine($"- **FAIL:** Missing `{SoundCatalogPath}`.");
            markdownReport = sb.ToString();
            return false;
        }

        Array cues = Enum.GetValues(typeof(UISoundCue));
        if (cues.Length != ExpectedCueCount)
            failures.Add($"Expected {ExpectedCueCount} UISoundCue values, found {cues.Length}.");
        else
            passed++;

        if (catalog.masterVolume <= 0f || catalog.masterVolume > 1f)
            failures.Add($"Invalid masterVolume: {catalog.masterVolume:0.###}");
        else
            passed++;

        var seenNames = new HashSet<string>(StringComparer.Ordinal);
        int customAssignedCount = 0;
        foreach (UISoundCue cue in cues)
        {
            string resName = UISoundCatalog.GetResourceCueName(cue);
            if (string.IsNullOrWhiteSpace(resName) || !seenNames.Add(resName))
                failures.Add($"Duplicate or empty resource cue name for `{cue}`: `{resName}`.");

            SoundCueSlot slot = catalog.GetSlot(cue);
            if (slot.volumeScale <= 0f || slot.volumeScale > 2f)
                failures.Add($"Slot `{cue}` volumeScale out of range: {slot.volumeScale:0.###}");
            if (slot.pitchScale < 0.5f || slot.pitchScale > 1.5f)
                failures.Add($"Slot `{cue}` pitchScale out of range: {slot.pitchScale:0.###}");
            if (slot.customClip != null)
                customAssignedCount++;
        }
        sb.AppendLine($"- Catalog asset: `{SoundCatalogPath}` (`masterVolume = {catalog.masterVolume:0.00}`, `useCustomAudioOverrides = {catalog.useCustomAudioOverrides}`, `{customAssignedCount}/15` custom clips assigned).");

        // 2. Verify all 15 UISoundCue override & disable toggle behaviors on an isolated clone
        UISoundCatalog tempCatalog = ScriptableObject.CreateInstance<UISoundCatalog>();
        AudioClip dummyClip = AudioClip.Create("__Phase7DummyCue", 1024, 1, ExpectedSampleRate, false);
        try
        {
            int overrideChecks = 0;
            foreach (UISoundCue cue in cues)
            {
                tempCatalog.SetSlot(cue, new SoundCueSlot
                {
                    customClip = dummyClip,
                    volumeScale = 1.25f,
                    pitchScale = 1.15f
                });

                tempCatalog.useCustomAudioOverrides = true;
                if (!tempCatalog.TryGetCustomClip(cue, out AudioClip resolved, out float vol, out float pitch) ||
                    resolved != dummyClip ||
                    !Mathf.Approximately(vol, 1.25f) ||
                    !Mathf.Approximately(pitch, 1.15f))
                {
                    failures.Add($"Override lookup failed for `{cue}` when `useCustomAudioOverrides = true`.");
                    continue;
                }

                tempCatalog.useCustomAudioOverrides = false;
                if (tempCatalog.TryGetCustomClip(cue, out _, out _, out _))
                {
                    failures.Add($"Override leak for `{cue}` when `useCustomAudioOverrides = false`.");
                    continue;
                }
                overrideChecks++;
            }
            sb.AppendLine($"- Custom override toggle matrix: `{overrideChecks}/{ExpectedCueCount}` slots passed.");
            if (overrideChecks == ExpectedCueCount) passed++;
        }
        finally
        {
            Object.DestroyImmediate(dummyClip);
            Object.DestroyImmediate(tempCatalog);
        }

        // 3. Instantiate temporary UIAudioPlayer & mathematically verify all procedural PCM buffers
        var host = new GameObject("__Phase7AudioAuditHost", typeof(AudioSource), typeof(UIAudioPlayer));
        try
        {
            var src = host.GetComponent<AudioSource>();
            var player = host.GetComponent<UIAudioPlayer>();
            player.Wire(src, catalog);
            typeof(UIAudioPlayer).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(player, null);

            sb.AppendLine();
            sb.AppendLine("| Procedural Clip | Duration (s) | Peak | RMS | Result |");
            sb.AppendLine("| --- | ---: | ---: | ---: | :---: |");

            AuditSingleField(player, "snapClip", 0.20f, 0.30f, sb, failures, ref passed, verifyDslrDualWindow: true);
            AuditSingleField(player, "correctClip", 0.28f, 0.36f, sb, failures, ref passed);
            AuditSingleField(player, "wrongClip", 0.26f, 0.34f, sb, failures, ref passed);
            AuditArrayField(player, "starEarnedClips", 3, 0.26f, 0.34f, sb, failures, ref passed);
            AuditSingleField(player, "starEmptyClip", 0.10f, 0.18f, sb, failures, ref passed);
            AuditArrayField(player, "tickClips", 8, 0.05f, 0.12f, sb, failures, ref passed);
            AuditSingleField(player, "tickLandingClip", 0.20f, 0.28f, sb, failures, ref passed);
            AuditSingleField(player, "outOfLivesClip", 0.90f, 1.05f, sb, failures, ref passed);
            AuditSingleField(player, "celebrationClip", 0.62f, 0.75f, sb, failures, ref passed);
            AuditSingleField(player, "buttonPressClip", 0.03f, 0.09f, sb, failures, ref passed);
        }
        finally
        {
            typeof(UIAudioPlayer).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(host.GetComponent<UIAudioPlayer>(), null);
            Object.DestroyImmediate(host);
        }

        sb.AppendLine();
        if (failures.Count == 0)
        {
            sb.AppendLine($"**Audio Result:** PASS (`{passed}` checks passed, `0` failures).");
            markdownReport = sb.ToString();
            return true;
        }

        sb.AppendLine($"**Audio Result:** FAIL (`{failures.Count}` issue(s)):");
        foreach (string f in failures)
            sb.AppendLine($"- {f}");
        markdownReport = sb.ToString();
        return false;
    }

    private static void AuditSingleField(
        UIAudioPlayer player,
        string fieldName,
        float minDur,
        float maxDur,
        StringBuilder sb,
        List<string> failures,
        ref int passed,
        bool verifyDslrDualWindow = false)
    {
        FieldInfo fi = typeof(UIAudioPlayer).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        var clip = fi?.GetValue(player) as AudioClip;
        VerifyClip(fieldName, clip, minDur, maxDur, sb, failures, ref passed, verifyDslrDualWindow);
    }

    private static void AuditArrayField(
        UIAudioPlayer player,
        string fieldName,
        int expectedLength,
        float minDur,
        float maxDur,
        StringBuilder sb,
        List<string> failures,
        ref int passed)
    {
        FieldInfo fi = typeof(UIAudioPlayer).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        var clips = fi?.GetValue(player) as AudioClip[];
        if (clips == null || clips.Length != expectedLength)
        {
            failures.Add($"`{fieldName}` expected length {expectedLength}, got {(clips == null ? "null" : clips.Length.ToString())}.");
            sb.AppendLine($"| `{fieldName}` | — | — | — | FAIL |");
            return;
        }

        for (int i = 0; i < clips.Length; i++)
            VerifyClip($"{fieldName}[{i}]", clips[i], minDur, maxDur, sb, failures, ref passed, false);
    }

    private static void VerifyClip(
        string label,
        AudioClip clip,
        float minDur,
        float maxDur,
        StringBuilder sb,
        List<string> failures,
        ref int passed,
        bool verifyDslrDualWindow)
    {
        if (clip == null || clip.samples <= 0)
        {
            failures.Add($"`{label}` is null or empty.");
            sb.AppendLine($"| `{label}` | — | — | — | FAIL |");
            return;
        }

        bool ok = true;
        if (clip.frequency != ExpectedSampleRate || clip.channels != 1)
        {
            failures.Add($"`{label}` format mismatch: {clip.frequency} Hz, {clip.channels} ch (expected {ExpectedSampleRate} Hz mono).");
            ok = false;
        }

        float dur = clip.length;
        if (dur < minDur || dur > maxDur)
        {
            failures.Add($"`{label}` duration {dur:0.000}s outside expected [{minDur:0.00}s, {maxDur:0.00}s].");
            ok = false;
        }

        var data = new float[clip.samples];
        clip.GetData(data, 0);

        float peak = 0f;
        double sumSq = 0d;
        for (int i = 0; i < data.Length; i++)
        {
            float s = data[i];
            if (float.IsNaN(s) || float.IsInfinity(s))
            {
                failures.Add($"`{label}` contains NaN/Infinity at sample {i}.");
                ok = false;
                break;
            }
            float abs = Mathf.Abs(s);
            if (abs > peak) peak = abs;
            sumSq += s * s;
        }
        float rms = Mathf.Sqrt((float)(sumSq / data.Length));

        if (peak > 0.96f)
        {
            failures.Add($"`{label}` clips/exceeds 0.96 peak ({peak:0.000}).");
            ok = false;
        }
        if (rms < 0.002f)
        {
            failures.Add($"`{label}` is effectively silent (RMS {rms:0.0000}).");
            ok = false;
        }

        if (verifyDslrDualWindow)
        {
            float w1Rms = ComputeWindowRms(data, ExpectedSampleRate, 0.000f, 0.045f); // Curtain 1 + Sine Thump
            float w2Rms = ComputeWindowRms(data, ExpectedSampleRate, 0.055f, 0.125f); // Curtain 2 + 880 Hz Ping
            if (w1Rms < 0.005f || w2Rms < 0.003f)
            {
                failures.Add($"`snapClip` 4-layer DSLR dual-window energy too low (W1:{w1Rms:0.0000}, W2:{w2Rms:0.0000}).");
                ok = false;
            }
        }

        sb.AppendLine($"| `{label}` | {dur:0.000} | {peak:0.000} | {rms:0.0000} | {(ok ? "PASS" : "FAIL")} |");
        if (ok) passed++;
    }

    private static float ComputeWindowRms(float[] samples, int sampleRate, float startSec, float endSec)
    {
        int start = Mathf.Clamp(Mathf.RoundToInt(startSec * sampleRate), 0, samples.Length - 1);
        int end = Mathf.Clamp(Mathf.RoundToInt(endSec * sampleRate), start + 1, samples.Length);
        double sumSq = 0d;
        for (int i = start; i < end; i++)
            sumSq += samples[i] * samples[i];
        return Mathf.Sqrt((float)(sumSq / Mathf.Max(1, end - start)));
    }
}