using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PlantGrowth.UI
{
    public enum ProgressPillar
    {
        Conditions,
        Parts,
        Quiz,
        All
    }

    /// <summary>
    /// Persistent progression store saved to JSON in persistentDataPath.
    /// Tracks explored anatomical parts, saved Gallery experiments, and Quiz scores/attempt history.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerProgressStore : MonoBehaviour
    {
        private const string FileName = "plantgrowth_progress.json";
        public const int TotalConditionSlots = 6;
        public const int TotalPlantParts = 5;

        [Serializable]
        public sealed class SavedResultRecord
        {
            public string id;
            public int water;
            public int light;
            public float observationSeconds;
            public int simulatedDay;
            public float growthProgress;
            public int growthStage;
            public string growthStageName;
            public float primaryRootMm;
            public float hypocotylMm;
            public bool hasLeafData;
            public float cotyledonOpeningPercent;
            public Color32 cotyledonColor;
            public string conclusion;
        }

        [Serializable]
        private sealed class SaveData
        {
            public List<string> exploredParts = new();
            public List<string> completedConditions = new();
            public List<SavedResultRecord> savedResults = new();
            public bool quizConfirmedOnce;
            public int quizLastScore;
            public int quizLastCorrect;
            public int quizLastTotal;
            public int quizLastSeconds;
            public int quizLastStars;
            public int quizBestScore;
            public int quizBestCorrect;
            public bool quizBadgeEarned;
            public int successfulScanCount;
            public bool isDevSave;
        }

        [SerializeField] private bool loadOnAwake = true;

        private readonly HashSet<string> exploredParts = new();
        private readonly HashSet<string> completedConditions = new();
        private SaveData data = new();
        private bool loaded;

        public IReadOnlyCollection<string> ExploredParts => exploredParts;
        public int ExploredPartCount => exploredParts.Count;
        public bool QuizConfirmedOnce => data.quizConfirmedOnce;
        public int QuizLastScore => data.quizLastScore;
        public int QuizLastCorrect => data.quizLastCorrect;
        public int QuizLastTotal => data.quizLastTotal;
        public int QuizLastSeconds => data.quizLastSeconds;
        public int QuizLastStars => data.quizLastStars;
        public int QuizBestScore => data.quizBestScore;
        public int QuizBestCorrect => data.quizBestCorrect;
        public bool QuizBadgeEarned => data.quizBadgeEarned;
        public int SuccessfulScanCount => data.successfulScanCount;

        public int RecordSuccessfulScan()
        {
            data.successfulScanCount++;
            Save();
            Changed?.Invoke();
            return data.successfulScanCount;
        }
        public event Action Changed;

        private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        private void Awake()
        {
            if (loadOnAwake && !loaded)
                Load();
        }

        public bool IsPartExplored(string partId) => !string.IsNullOrEmpty(partId) && exploredParts.Contains(partId);

        public bool MarkPartExplored(string partId, out bool isNew, out bool allFiveNow)
        {
            isNew = false;
            allFiveNow = false;
            if (string.IsNullOrEmpty(partId))
                return false;

            if (!exploredParts.Add(partId))
                return false;

            isNew = true;
            allFiveNow = exploredParts.Count >= TotalPlantParts;
            SyncListFromSet();
            Save();
            Changed?.Invoke();
            return true;
        }
        public static string GetConditionKey(WaterCondition water, LightCondition light) => $"{(int)water}_{(int)light}";

        public bool HasPlayedConditionManually(WaterCondition water, LightCondition light) =>
            completedConditions.Contains(GetConditionKey(water, light));

        public bool MarkConditionPlayedThrough(WaterCondition water, LightCondition light)
        {
            if (!completedConditions.Add(GetConditionKey(water, light)))
                return false;

            SyncListFromSet();
            Save();
            Changed?.Invoke();
            return true;
        }

        public void SyncSavedResults(IReadOnlyList<ExperimentResult> results)
        {
            data.savedResults ??= new List<SavedResultRecord>();
            data.savedResults.Clear();
            if (results != null)
            {
                for (int i = 0; i < results.Count; i++)
                {
                    ExperimentResult r = results[i];
                    if (r == null)
                        continue;

                    data.savedResults.Add(new SavedResultRecord
                    {
                        id = r.Id.ToString(),
                        water = (int)r.Water,
                        light = (int)r.Light,
                        observationSeconds = r.ObservationSeconds,
                        simulatedDay = r.SimulatedDay,
                        growthProgress = r.GrowthProgress,
                        growthStage = r.GrowthStage,
                        growthStageName = r.GrowthStageName,
                        primaryRootMm = r.PrimaryRootMm,
                        hypocotylMm = r.HypocotylMm,
                        hasLeafData = r.CotyledonOpeningPercent.HasValue && r.CotyledonColor.HasValue,
                        cotyledonOpeningPercent = r.CotyledonOpeningPercent ?? 0f,
                        cotyledonColor = r.CotyledonColor.HasValue ? (Color32)r.CotyledonColor.Value : new Color32(0, 0, 0, 0),
                        conclusion = r.Conclusion
                    });
                }
            }

            Save();
            Changed?.Invoke();
        }

        public List<ExperimentResult> BuildRestoredResults()
        {
            var list = new List<ExperimentResult>();
            if (data.savedResults == null)
                return list;

            for (int i = 0; i < data.savedResults.Count; i++)
            {
                SavedResultRecord rec = data.savedResults[i];
                if (rec == null)
                    continue;
                Guid guid = Guid.TryParse(rec.id, out Guid parsed) ? parsed : Guid.NewGuid();
                float? opening = rec.hasLeafData ? rec.cotyledonOpeningPercent : (float?)null;
                Color? leafColor = rec.hasLeafData ? (Color)rec.cotyledonColor : (Color?)null;
                list.Add(ExperimentResult.FromSaved(
                    guid,
                    (WaterCondition)rec.water,
                    (LightCondition)rec.light,
                    rec.observationSeconds,
                    rec.simulatedDay,
                    rec.growthProgress,
                    rec.growthStage,
                    rec.growthStageName,
                    rec.primaryRootMm,
                    rec.hypocotylMm,
                    opening,
                    leafColor,
                    rec.conclusion));
            }
            return list;
        }

        public void SetQuizConfirmedOnce(bool value)
        {
            if (data.quizConfirmedOnce == value)
                return;
            data.quizConfirmedOnce = value;
            Save();
            Changed?.Invoke();
        }

        public void RecordQuizCompletion(int score, int correct, int total, int seconds, int stars, bool fullMastery)
        {
            data.quizConfirmedOnce = true;
            data.quizLastScore = score;
            data.quizLastCorrect = correct;
            data.quizLastTotal = total;
            data.quizLastSeconds = seconds;
            data.quizLastStars = stars;
            if (score > data.quizBestScore)
                data.quizBestScore = score;
            if (correct > data.quizBestCorrect)
                data.quizBestCorrect = correct;
            if (fullMastery)
                data.quizBadgeEarned = true;

            Save();
            Changed?.Invoke();
        }

        public void RecordQuizOutOfLives(int correctThisRun)
        {
            data.quizConfirmedOnce = true;
            if (correctThisRun > data.quizBestCorrect)
                data.quizBestCorrect = correctThisRun;
            Save();
            Changed?.Invoke();
        }

        public void ResetPillar(ProgressPillar pillar, ExperimentResultManager resultManager = null)
        {
            if (pillar == ProgressPillar.Conditions || pillar == ProgressPillar.All)
            {
                data.savedResults?.Clear();
                completedConditions.Clear();
                data.completedConditions?.Clear();
                if (resultManager != null)
                    resultManager.Clear();
            }

            if (pillar == ProgressPillar.Parts || pillar == ProgressPillar.All)
            {
                exploredParts.Clear();
                data.exploredParts?.Clear();
            }

            if (pillar == ProgressPillar.Quiz || pillar == ProgressPillar.All)
            {
                data.quizConfirmedOnce = false;
                data.quizLastScore = 0;
                data.quizLastCorrect = 0;
                data.quizLastTotal = 0;
                data.quizLastSeconds = 0;
                data.quizLastStars = 0;
                data.quizBestScore = 0;
                data.quizBestCorrect = 0;
                data.quizBadgeEarned = false;
            }

            if (pillar == ProgressPillar.All)
                data.successfulScanCount = 0;

            Save();
            Changed?.Invoke();
        }

        private static bool IsReleaseInstalledBuild => !Application.isEditor && !Debug.isDebugBuild;

        public void Save()
        {
            if (!Application.isPlaying)
                return;

            SyncListFromSet();
            data.isDevSave = !IsReleaseInstalledBuild;
            try
            {
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(FilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PlayerProgressStore] Save failed: {ex.Message}");
            }
        }

        public void Load()
        {
            loaded = true;
            exploredParts.Clear();
            data = new SaveData();

            if (!Application.isPlaying)
                return;

            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath);
                    if (!string.IsNullOrWhiteSpace(json))
                        JsonUtility.FromJsonOverwrite(json, data);

                    // Wipe leftover development/QA test progress automatically on first launch of a Release install.
                    if (IsReleaseInstalledBuild && data.isDevSave)
                    {
                        data = new SaveData();
                        Save();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PlayerProgressStore] Load failed, starting fresh: {ex.Message}");
                data = new SaveData();
            }

            if (data.completedConditions != null)
            {
                for (int i = 0; i < data.completedConditions.Count; i++)
                {
                    if (!string.IsNullOrEmpty(data.completedConditions[i]))
                        completedConditions.Add(data.completedConditions[i]);
                }
            }
            Changed?.Invoke();
        }

        private void SyncListFromSet()
        {
            data.exploredParts ??= new List<string>();
            data.exploredParts.Clear();
            foreach (string part in exploredParts)
                data.exploredParts.Add(part);

            data.completedConditions ??= new List<string>();
            data.completedConditions.Clear();
            foreach (string key in completedConditions)
                data.completedConditions.Add(key);
        }
    }
}
