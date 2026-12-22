using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using PlantGrowth.UI;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Watches Assets/Resources/Audio/ so dropping .wav/.mp3/.ogg/.aiff files named after any UISoundCue
/// automatically overrides the corresponding slot on PlantGrowthUISounds.asset (and removing them falls
/// back to procedural SFX). Also detects .mp4 files and offers ffmpeg conversion to 44.1 kHz mono .wav.
/// </summary>
public sealed class UISoundFolderSync : AssetPostprocessor
{
    public const string CustomAudioFolder = "Assets/Resources/Audio";
    private const string SoundCatalogPath = "Assets/UI/PlantGrowth/PlantGrowthUISounds.asset";

    private static void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        if (TouchesAudioFolder(importedAssets) ||
            TouchesAudioFolder(deletedAssets) ||
            TouchesAudioFolder(movedAssets) ||
            TouchesAudioFolder(movedFromAssetPaths))
        {
            EditorApplication.delayCall += () => SyncFromFolder(logSummary: false);
        }
    }

    private static bool TouchesAudioFolder(string[] paths)
    {
        if (paths == null) return false;
        for (int i = 0; i < paths.Length; i++)
        {
            if (paths[i].StartsWith(CustomAudioFolder + "/", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    [MenuItem("PlantGrowth/UI/Audio - Open Custom Sounds Folder", priority = 710)]
    public static void OpenCustomSoundsFolder()
    {
        EnsureFolderExists();
        AssetDatabase.Refresh();
        UnityEngine.Object folderObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(CustomAudioFolder);
        if (folderObj != null)
            EditorGUIUtility.PingObject(folderObj);
        EditorUtility.RevealInFinder(Path.GetFullPath(CustomAudioFolder));
    }

    [MenuItem("PlantGrowth/UI/Audio - Sync Custom Sounds From Folder", priority = 711)]
    public static void SyncFromFolderMenu() => SyncFromFolder(logSummary: true);

    [MenuItem("PlantGrowth/UI/Audio - Convert .mp4 Files to .wav (ffmpeg)", priority = 712)]
    public static void ConvertMp4ToWavMenu()
    {
        EnsureFolderExists();
        string fullDir = Path.GetFullPath(CustomAudioFolder);
        string[] mp4Files = Directory.GetFiles(fullDir, "*.mp4", SearchOption.TopDirectoryOnly);
        if (mp4Files.Length == 0)
        {
            Debug.Log($"[UISoundFolderSync] No .mp4 files found in '{CustomAudioFolder}'.");
            return;
        }

        int converted = 0;
        foreach (string mp4 in mp4Files)
        {
            string wav = Path.ChangeExtension(mp4, ".wav");
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "ffmpeg",
                    Arguments = $"-y -i \"{mp4}\" -vn -acodec pcm_s16le -ar 44100 -ac 1 \"{wav}\"",
                    UseShellExecute = false,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using Process proc = Process.Start(psi);
                if (proc == null) continue;
                string stderr = proc.StandardError.ReadToEnd();
                proc.WaitForExit();
                if (proc.ExitCode == 0)
                    converted++;
                else
                    Debug.LogError($"[UISoundFolderSync] ffmpeg failed for '{Path.GetFileName(mp4)}':\n{stderr}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[UISoundFolderSync] Could not run 'ffmpeg' (ensure ffmpeg is installed on PATH): {ex.Message}");
                return;
            }
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        SyncFromFolder(logSummary: true);
        Debug.Log($"[UISoundFolderSync] Converted {converted}/{mp4Files.Length} .mp4 file(s) to .wav in '{CustomAudioFolder}'.");
    }

    public static void SyncFromFolder(bool logSummary)
    {
        UISoundCatalog catalog = AssetDatabase.LoadAssetAtPath<UISoundCatalog>(SoundCatalogPath);
        if (catalog == null)
            return;

        EnsureFolderExists();
        string fullDir = Path.GetFullPath(CustomAudioFolder);

        // Warn clearly if .mp4 files are present (Unity imports .mp4 as VideoClip, not AudioClip).
        string[] mp4Files = Directory.GetFiles(fullDir, "*.mp4", SearchOption.TopDirectoryOnly);
        if (mp4Files.Length > 0)
        {
            Debug.LogWarning(
                $"[UISoundFolderSync] Found {mp4Files.Length} .mp4 file(s) in '{CustomAudioFolder}'. " +
                "Unity imports .mp4 as VideoClip (not AudioClip). Convert them to .wav/.mp3 or run " +
                "'PlantGrowth -> UI -> Audio - Convert .mp4 Files to .wav (ffmpeg)'.");
        }

        // Map normalized cue names -> UISoundCue
        var cueLookup = new Dictionary<string, UISoundCue>(StringComparer.OrdinalIgnoreCase);
        foreach (UISoundCue cue in Enum.GetValues(typeof(UISoundCue)))
        {
            cueLookup[NormalizeName(UISoundCatalog.GetResourceCueName(cue))] = cue;
            cueLookup[NormalizeName(cue.ToString())] = cue;
        }

        // Discover all AudioClips inside CustomAudioFolder
        var foundClips = new Dictionary<UISoundCue, AudioClip>();
        string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { CustomAudioFolder });
        for (int i = 0; i < guids.Length; i++)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
            string fileStem = NormalizeName(Path.GetFileNameWithoutExtension(assetPath));
            if (!cueLookup.TryGetValue(fileStem, out UISoundCue matchedCue))
                continue;

            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (clip != null)
                foundClips[matchedCue] = clip;
        }

        bool dirty = false;
        var sb = new StringBuilder();
        sb.AppendLine($"[UISoundFolderSync] Synced '{CustomAudioFolder}' -> '{SoundCatalogPath}':");

        foreach (UISoundCue cue in Enum.GetValues(typeof(UISoundCue)))
        {
            SoundCueSlot slot = catalog.GetSlot(cue);
            if (foundClips.TryGetValue(cue, out AudioClip clip))
            {
                if (slot.customClip != clip)
                {
                    slot.customClip = clip;
                    catalog.SetSlot(cue, slot);
                    dirty = true;
                }
                sb.AppendLine($"  - {UISoundCatalog.GetResourceCueName(cue)}: CUSTOM ({AssetDatabase.GetAssetPath(clip)})");
            }
            else
            {
                // Clear slot only if it previously referenced a deleted clip inside CustomAudioFolder.
                string existingPath = slot.customClip != null ? AssetDatabase.GetAssetPath(slot.customClip) : string.Empty;
                bool wasFromFolder = existingPath.StartsWith(CustomAudioFolder + "/", StringComparison.OrdinalIgnoreCase);
                if (slot.customClip != null && wasFromFolder)
                {
                    slot.customClip = null;
                    catalog.SetSlot(cue, slot);
                    dirty = true;
                }
                sb.AppendLine($"  - {UISoundCatalog.GetResourceCueName(cue)}: {(slot.customClip != null ? "MANUAL" : "procedural fallback")}");
            }
        }

        if (dirty)
        {
            catalog.ClearResourceCache();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        if (logSummary)
            Debug.Log(sb.ToString());
    }

    private static void EnsureFolderExists()
    {
        if (!Directory.Exists(CustomAudioFolder))
            Directory.CreateDirectory(CustomAudioFolder);
    }

    private static string NormalizeName(string name)
    {
        if (string.IsNullOrEmpty(name)) return string.Empty;
        var sb = new StringBuilder(name.Length);
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (char.IsLetterOrDigit(c))
                sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }
}