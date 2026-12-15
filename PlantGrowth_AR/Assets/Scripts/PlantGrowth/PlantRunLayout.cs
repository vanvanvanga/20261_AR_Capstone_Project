using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth
{
    // Bo cuc theo trang thai thi nghiem, chi bat/tat va doi kich thuoc cac phan UI co san:
    // - Chuan bi (Day 0, chua chay hoac vua Reset): hien day du nhu cu.
    // - Dang chay: an dieu kien nuoc/anh sang, toc do, Reset/Replay, Save/Compare.
    //   Con lai: ten giai doan, Day, mo ta, thanh thoi gian, nut Pause (keo rong ca hang).
    // - Tam dung / chay xong: thanh thoi gian, Play, Reset, Replay, Save/Compare. Dieu kien chi hien lai khi Reset.
    // Khi khong o che do chuan bi, the tren thu gon con 2 dong:
    //   dong 1: dieu kien dang dung (vd "Adequate Water · No Light"), rong ca hang;
    //   dong 2: dong ket qua ben trai (khi chay xong) va "Growth Progress · X%" ben phai.
    // Zoom, xoay va hotspot luon dung duoc. Tu cai vao GrowthUICanvas khi chay, khong can sua scene.
    [DefaultExecutionOrder(50)]
    public class PlantRunLayout : MonoBehaviour
    {
        private enum Mode { Setup, Running, Paused }

        private const float ConditionsTop = 215f;
        private const float CardBottomPadding = 23f;
        private const float CompactControlsHeight = 325f;
        private const float CompactConditionsHeight = 106f;
        private const float ResultAnchorMax = 0.55f;
        private const string SetupTitle = "Experiment Conditions";

        private static readonly string[] ConditionRows =
        {
            "WaterConditionTitle", "NoWaterButton", "AdequateWaterButton", "ExcessWaterButton", "WaterDescription",
            "LightConditionTitle", "NoLightButton", "AdequateLightButton", "LightDescription"
        };

        private static readonly string[] SpeedRow = { "SpeedLabel", "SpeedHalfButton", "SpeedNormalButton", "SpeedDoubleButton" };

        private BeanImageTracker tracker;
        private RectTransform growth;
        private RectTransform conditions;
        private RectTransform controls;
        private RectTransform playPause;
        private RectTransform result;
        private RectTransform title;
        private RectTransform progress;
        private Text conditionsTitle;
        private GameObject actions;
        private GameObject[] conditionRows;
        private GameObject[] speedRow;
        private GameObject[] pausedButtons;

        private Vector2 growthOffsetMin;
        private Vector2 conditionsOffsetMin;
        private Vector2 controlsOffsetMax;
        private Vector2 playAnchorMax;
        private Vector2 playOffsetMax;
        private Vector2 resultOffsetMin;
        private Vector2 resultOffsetMax;
        private Vector2 resultAnchorMax;
        private Vector2 titleOffsetMax;
        private Vector2 progressOffsetMin;
        private Vector2 progressOffsetMax;
        private Mode? mode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (FindAnyObjectByType<PlantGrowth.UI.PlantARHudCoordinator>(FindObjectsInactive.Include) != null)
                return;
            var ui = FindAnyObjectByType<GrowthUIController>(FindObjectsInactive.Include);
            if (ui != null && ui.GetComponent<PlantRunLayout>() == null)
                ui.gameObject.AddComponent<PlantRunLayout>();
        }

        private void Start()
        {
            tracker = FindAnyObjectByType<BeanImageTracker>();
            Transform safe = transform.Find("SafeArea");
            growth = safe != null ? safe.Find("GrowthPanel") as RectTransform : null;
            conditions = growth != null ? growth.Find("WaterExperiment") as RectTransform : null;
            controls = safe != null ? safe.Find("ControlsPanel") as RectTransform : null;
            playPause = controls != null ? controls.Find("PlayPauseButton") as RectTransform : null;
            result = conditions != null ? conditions.Find("WaterResultLabel") as RectTransform : null;
            title = conditions != null ? conditions.Find("WaterExperimentTitle") as RectTransform : null;
            progress = conditions != null ? conditions.Find("GrowthProgressLabel") as RectTransform : null;
            conditionsTitle = title != null ? title.GetComponent<Text>() : null;
            actions = safe != null ? safe.Find("ExperimentActions")?.gameObject : null;
            conditionRows = FindAll(conditions, ConditionRows);
            speedRow = FindAll(controls, SpeedRow);
            pausedButtons = FindAll(controls, new[] { "ResetButton", "ReplayButton" });

            if (tracker == null || growth == null || conditions == null || controls == null || playPause == null ||
                result == null || progress == null || conditionsTitle == null || conditionRows == null || speedRow == null || pausedButtons == null)
            {
                Debug.LogWarning("[PlantRunLayout] Khong tim thay du cac phan UI, giu nguyen bo cuc cu.");
                enabled = false;
                return;
            }

            growthOffsetMin = growth.offsetMin;
            conditionsOffsetMin = conditions.offsetMin;
            controlsOffsetMax = controls.offsetMax;
            playAnchorMax = playPause.anchorMax;
            playOffsetMax = playPause.offsetMax;
            resultOffsetMin = result.offsetMin;
            resultOffsetMax = result.offsetMax;
            resultAnchorMax = result.anchorMax;
            titleOffsetMax = title.offsetMax;
            progressOffsetMin = progress.offsetMin;
            progressOffsetMax = progress.offsetMax;
        }

        private void LateUpdate()
        {
            PlantGrowthController plant = tracker.SelectedGrowth;
            Mode next = Mode.Setup;
            if (plant != null)
            {
                // Mat marker thi giu bo cuc hien tai de khong nhay qua lai.
                if (!tracker.SelectedGrowthIsTracking && mode.HasValue)
                    next = mode.Value;
                else if (plant.IsPlaying)
                    next = Mode.Running;
                else
                    next = plant.CurrentObservationTime <= 0.0001f ? Mode.Setup : Mode.Paused;
            }

            if (mode != next)
                Apply(next);
            if (next != Mode.Setup && plant != null)
                UpdateCompactCard(plant);
        }

        private void Apply(Mode next)
        {
            mode = next;
            bool setup = next == Mode.Setup;
            bool running = next == Mode.Running;

            SetActive(conditionRows, setup);
            SetActive(speedRow, setup);
            SetActive(pausedButtons, !running);
            if (actions != null)
                actions.SetActive(!running);

            // Dang chay chi con nut Pause nen keo rong ca hang.
            playPause.anchorMax = running ? new Vector2(1f, playAnchorMax.y) : playAnchorMax;
            playPause.offsetMax = running ? new Vector2(-36f, playOffsetMax.y) : playOffsetMax;

            controls.offsetMax = setup
                ? controlsOffsetMax
                : new Vector2(controlsOffsetMax.x, controls.offsetMin.y + CompactControlsHeight);

            if (setup)
            {
                growth.offsetMin = growthOffsetMin;
                conditions.offsetMin = conditionsOffsetMin;
                result.anchorMax = resultAnchorMax;
                result.offsetMin = resultOffsetMin;
                result.offsetMax = resultOffsetMax;
                title.offsetMax = titleOffsetMax;
                progress.offsetMin = progressOffsetMin;
                progress.offsetMax = progressOffsetMax;
                conditionsTitle.text = SetupTitle;
            }
            else
            {
                // Dong 1: dieu kien rong ca hang. Dong 2: ket qua (trai) + % sinh truong (phai).
                title.offsetMax = new Vector2(-25f, titleOffsetMax.y);
                progress.offsetMin = new Vector2(progressOffsetMin.x, -98f);
                progress.offsetMax = new Vector2(progressOffsetMax.x, -58f);
                result.anchorMax = new Vector2(ResultAnchorMax, resultAnchorMax.y);
                result.offsetMin = new Vector2(resultOffsetMin.x, -98f);
                result.offsetMax = new Vector2(0f, -58f);
            }
        }

        private void UpdateCompactCard(PlantGrowthController plant)
        {
            float height = CompactConditionsHeight;
            conditions.offsetMin = new Vector2(conditionsOffsetMin.x, conditions.offsetMax.y - height);
            growth.offsetMin = new Vector2(growthOffsetMin.x,
                growth.offsetMax.y - (ConditionsTop + height + CardBottomPadding));

            string summary = $"{WaterName(plant.Condition)} · {(plant.Light == LightCondition.NoLight ? "No Light" : "Adequate Light")}";
            if (conditionsTitle.text != summary)
                conditionsTitle.text = summary;
        }

        private static string WaterName(WaterCondition condition) => condition switch
        {
            WaterCondition.NoWater => "No Water",
            WaterCondition.ExcessWater => "Excess Water",
            _ => "Adequate Water"
        };

        private static GameObject[] FindAll(Transform parent, string[] names)
        {
            if (parent == null)
                return null;
            var found = new GameObject[names.Length];
            for (int index = 0; index < names.Length; index++)
            {
                Transform child = parent.Find(names[index]);
                if (child == null)
                    return null;
                found[index] = child.gameObject;
            }
            return found;
        }

        private static void SetActive(GameObject[] objects, bool active)
        {
            foreach (GameObject item in objects)
                if (item.activeSelf != active)
                    item.SetActive(active);
        }
    }
}
