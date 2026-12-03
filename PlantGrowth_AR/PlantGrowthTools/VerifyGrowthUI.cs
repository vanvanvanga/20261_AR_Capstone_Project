using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using PlantGrowth;
using Unity.XR.CoreUtils.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Simulation;
using Object = UnityEngine.Object;

// Editor-only checks for the scene's actual UI controls and XR Simulation provider.
public static class VerifyGrowthUI
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object SetPortrait(int width, int height)
    {
        var (window, group) = GameView();
        Type groupType = group.GetType();
        int previous = (int)window.GetType().GetProperty("selectedSizeIndex", Instance).GetValue(window);
        int count = (int)groupType.GetMethod("GetTotalCount", Instance).Invoke(group, null);
        MethodInfo get = groupType.GetMethod("GetGameViewSize", Instance);
        int index;
        for (index = 0; index < count; index++)
        {
            object size = get.Invoke(group, new object[] { index });
            Type type = size.GetType();
            if ((int)type.GetProperty("width", Instance).GetValue(size) == width &&
                (int)type.GetProperty("height", Instance).GetValue(size) == height &&
                type.GetProperty("sizeType", Instance).GetValue(size).ToString() == "FixedResolution")
                break;
        }
        if (index == count)
        {
            Assembly editor = typeof(EditorWindow).Assembly;
            Type sizeType = editor.GetType("UnityEditor.GameViewSize");
            object fixedResolution = Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
            object size = Activator.CreateInstance(sizeType, Instance, null,
                new object[] { fixedResolution, width, height, $"Plant Growth QA {width}×{height}" }, null);
            groupType.GetMethod("AddCustomSize", Instance).Invoke(group, new[] { size });
        }
        SelectGameViewSize(window, index);
        return new { width, height, previous, selected = index };
    }

    public static object RestoreGameView(int index)
    {
        var (window, _) = GameView();
        SelectGameViewSize(window, index);
        return new { restoredIndex = index };
    }

    public static async Task<object> Search()
    {
        var (ui, tracker) = Ready();
        Aim(false);
        await Until(() => !tracker.SelectedGrowthIsTracking, "The provider did not lose tracking.");
        var current = tracker.SelectedGrowth;
        if (current != null)
            Remove(tracker, current.GetComponentInParent<ARTrackedImage>(true));
        await Until(() => tracker.SelectedGrowth == null && IsPanel(ui, "scanPanel"), "The scan view did not return after removal.");
        Require(!IsPanel(ui, "growthPanel") && !IsPanel(ui, "controlsPanel"), "Model controls are visible without a selection.");
        return new { scan = true, growth = false, screenWidth = Screen.width, screenHeight = Screen.height };
    }

    public static async Task<object> TrackingPreview()
    {
        var (ui, tracker) = Ready();
        var plant = await Acquire(tracker);
        Aim(true, upright: true);
        plant.Pause();
        plant.SetProgress(0.94f);
        await Frames(3);
        return Snapshot(ui, plant);
    }

    public static async Task<object> Validate()
    {
        var (ui, tracker) = Ready();
        await Search();
        var plant = await Acquire(tracker);
        float first = plant.CurrentProgress;
        await Frames(8);
        Require(plant.IsPlaying && plant.CurrentProgress > first, "Marker acquisition did not autoplay.");
        Require(!IsPanel(ui, "scanPanel") && IsPanel(ui, "growthPanel") && IsPanel(ui, "controlsPanel"), "Tracking did not switch panels.");
        var slider = Field<Slider>(ui, "timeSlider");
        Require(slider.interactable && slider.minValue == 0f && slider.maxValue == 1f && !slider.wholeNumbers, "Slider configuration is wrong.");
        Require(Mathf.Abs(slider.value - plant.CurrentProgress) < 0.003f, "Slider did not follow the timeline.");

        var drag = Pointer(slider.GetComponent<RectTransform>());
        ExecuteEvents.Execute(slider.gameObject, drag, ExecuteEvents.pointerDownHandler);
        Require(!plant.IsPlaying, "Pointer-down did not pause playback.");
        DragSlider(slider, drag, 0.8f);
        ExecuteEvents.Execute(slider.gameObject, drag, ExecuteEvents.pointerUpHandler);
        await Frames(3);
        var late = Snapshot(ui, plant);
        Require(Mathf.Abs(plant.CurrentProgress - 0.8f) < 0.001f && !plant.IsPlaying, "Scrubbing forward did not hold its pose.");
        CheckStage(ui, "Sprout Formation", "Day 4");
        Require(Field<Text>(ui, "elapsedLabel").text.Contains("0:24"), "Elapsed time did not reflect the scrub.");
        drag = Pointer(slider.GetComponent<RectTransform>());
        ExecuteEvents.Execute(slider.gameObject, drag, ExecuteEvents.pointerDownHandler);
        DragSlider(slider, drag, 0.2f);
        ExecuteEvents.Execute(slider.gameObject, drag, ExecuteEvents.pointerUpHandler);
        await Frames(3);
        var early = Snapshot(ui, plant);
        Require(Mathf.Abs(plant.CurrentProgress - 0.2f) < 0.001f && !plant.IsPlaying, "Scrubbing backward did not hold its pose.");
        CheckStage(ui, "Radicle Emergence", "Day 1");
        slider.value = 1f;
        await Frames(2);
        CheckStage(ui, "Sprout Formation", "Day 5");

        Click(ui, "resetButton");
        Require(plant.CurrentProgress == 0f && !plant.IsPlaying, "Reset did not hold the seed pose.");
        await Frames(2);
        CheckStage(ui, "Seed Hydration", "Day 0");
        Click(ui, "playPauseButton");
        await Frames(3);
        Require(plant.IsPlaying && Field<Text>(ui, "playPauseLabel").text.Contains("Pause"), "Play button did not update playback or label.");
        Click(ui, "playPauseButton");
        await Frames(3);
        Require(!plant.IsPlaying && Field<Text>(ui, "playPauseLabel").text.Contains("Play"), "Pause button did not update playback or label.");

        slider.value = 0.45f;
        await Frames(3);
        CheckStage(ui, "Root Development", "Day 2");
        var speedRates = new List<float>();
        foreach (var (button, speed) in new[] { ("speedHalfButton", 0.5f), ("speedNormalButton", 1f), ("speedDoubleButton", 2f) })
        {
            float cursor = plant.CurrentProgress;
            Click(ui, button);
            Require(plant.PlaybackSpeed == speed && plant.CurrentProgress == cursor, "Changing speed also changed the paused pose.");
            Click(ui, "playPauseButton");
            float from = plant.CurrentProgress;
            double clock = Time.timeAsDouble;
            await Frames(20);
            float measured = (plant.CurrentProgress - from) * plant.DurationSeconds / (float)(Time.timeAsDouble - clock);
            Require(Mathf.Abs(measured - speed) < 0.16f, $"Unexpected measured playback rate {measured}.");
            speedRates.Add(measured);
            Click(ui, "playPauseButton");
        }

        Click(ui, "speedNormalButton");
        Click(ui, "replayButton");
        Require(plant.IsPlaying && plant.CurrentProgress == 0f, "Replay did not restart.");
        await Frames(4);
        Aim(false);
        await Until(() => !tracker.SelectedGrowthIsTracking, "The UI did not receive tracking loss.");
        float frozen = plant.CurrentProgress;
        await Frames(5);
        Require(ReferenceEquals(plant, tracker.SelectedGrowth) && plant.CurrentProgress == frozen &&
            !slider.interactable && !Field<Button>(ui, "replayButton").interactable, "Tracking loss did not lock the UI and hold progress.");
        Require(!IsPanel(ui, "scanPanel") && IsPanel(ui, "growthPanel"), "A retained trackable did not retain its current readout.");
        await Acquire(tracker);
        await Frames(6);
        Require(ReferenceEquals(plant, tracker.SelectedGrowth) && plant.CurrentProgress > frozen && slider.interactable, "Reacquisition did not resume the same model.");
        Click(ui, "playPauseButton");
        float paused = plant.CurrentProgress;
        Aim(false);
        await Until(() => !tracker.SelectedGrowthIsTracking, "Expected tracking loss while manually paused.");
        await Acquire(tracker);
        await Frames(5);
        Require(!plant.IsPlaying && plant.CurrentProgress == paused, "Reacquisition overrode a manual pause.");
        var tracked = plant.GetComponentInParent<ARTrackedImage>();
        int models = tracked.transform.Cast<Transform>().Count(child => child.name == "BeanAnchor_Runtime");
        Require(models == 1, "The provider created a duplicate model.");

        return new { autoPlay = true, synchronizedSlider = true, late, early, resetReplay = true, speedRates, sameTrackingModel = true, manualPauseHeld = true, models };
    }

    public static async Task<object> CheckLayout()
    {
        var (ui, tracker) = Ready();
        await Acquire(tracker);
        await Frames(3);
        Canvas.ForceUpdateCanvases();
        Require(Screen.height > Screen.width, "Select a portrait Game View resolution before measuring layout.");
        Rect info = ScreenRect(Field<GameObject>(ui, "growthPanel").GetComponent<RectTransform>());
        Rect controls = ScreenRect(Field<GameObject>(ui, "controlsPanel").GetComponent<RectTransform>());
        var timeSlider = Field<Slider>(ui, "timeSlider");
        Rect slider = ScreenRect(timeSlider.GetComponent<RectTransform>());
        Rect thumb = ScreenRect(timeSlider.handleRect);
        Rect elapsed = ScreenRect(Field<Text>(ui, "elapsedLabel").rectTransform);
        Rect duration = ScreenRect(Field<Text>(ui, "durationLabel").rectTransform);
        Rect safe = Screen.safeArea;
        Require(Contains(safe, info) && Contains(safe, controls) && Contains(safe, slider), "A panel or slider falls outside the screen safe area.");
        Require(info.yMin > Screen.height * 0.52f && controls.yMax < Screen.height * 0.48f, "Growth controls cover the middle of the AR view.");
        Require(slider.width > 0f && slider.height > 0f, "The slider has no hit area.");
        Require(Mathf.Abs(thumb.width - thumb.height) < 1f && !thumb.Overlaps(elapsed) && !thumb.Overlaps(duration),
            "The slider thumb is stretched or overlaps a time label.");
        Require(Object.FindObjectsByType<EventSystem>().Length == 1 && EventSystem.current.currentInputModule is InputSystemUIInputModule,
            "Expected one active Input System EventSystem.");
        var button = Field<Button>(ui, "replayButton");
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(Pointer(button.GetComponent<RectTransform>()), hits);
        Require(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button, "The playback button is not the foremost hit target.");
        return new { width = Screen.width, height = Screen.height, info = info.ToString(), controls = controls.ToString(), slider = slider.ToString(), thumb = thumb.ToString(), safe = safe.ToString(), raycast = true };
    }

    public static async Task<object> ValidateWater()
    {
        var (ui, tracker) = Ready();
        var plant = await Acquire(tracker);
        var slider = Field<Slider>(ui, "timeSlider");
        var timeline = plant.GetComponentInChildren<GrowthTimeline>(true);
        var axis = plant.GetComponentInChildren<GrowthAxis>(true);
        Require(plant.Condition == WaterCondition.AdequateWater && Mathf.Approximately(plant.ObservationDurationSeconds, 30f),
            "A newly tracked plant did not default to the 30-second Adequate Water experiment.");
        Click(ui, "speedNormalButton");

        Click(ui, "noWaterButton");
        RequireNewExperiment(plant, WaterCondition.NoWater);
        var drySamples = await CheckWaterPoses(ui, plant, timeline, 0f, 0f, 0f);
        Click(ui, "resetButton");
        await Frames(2);
        Require(Field<Text>(ui, "waterDescription").text == "Water is required for germination.", "No Water message is missing.");
        Click(ui, "playPauseButton");
        await Frames(12);
        Require(plant.CurrentObservationTime > 0f && plant.IsPlaying, "No Water could not be observed.");
        slider.value = 0.85f;
        await Frames(2);
        Require(plant.CurrentProgress == 0f && timeline.CurrentTime == 0f && axis.PrimaryRootLength == 0f && axis.HypocotylLength == 0f,
            "No Water grew the seed.");
        await FinishByPlayback(ui, plant);
        var noWater = WaterSnapshot(ui, plant, timeline);
        Require(plant.CurrentProgress == 0f && WaterResultVisible(ui), "No Water did not report its unchanged seed.");
        Click(ui, "resetButton");
        RequireNewExperiment(plant, WaterCondition.NoWater);

        Click(ui, "adequateWaterButton");
        RequireNewExperiment(plant, WaterCondition.AdequateWater);
        var adequateSamples = await CheckWaterPoses(ui, plant, timeline, 0f, 15f, 30f);
        slider.value = 0.5f;
        await Frames(2);
        Require(Mathf.Approximately(plant.CurrentObservationTime, 15f) && Mathf.Approximately(plant.CurrentProgress, 0.5f) &&
            Mathf.Approximately(timeline.CurrentTime, 15f) && axis.PrimaryRootLength > 0f, "Adequate Water did not preserve the Phase 04 timeline.");
        Click(ui, "replayButton");
        Require(plant.IsPlaying && plant.CurrentObservationTime == 0f && plant.Condition == WaterCondition.AdequateWater, "Replay changed the condition or cursor.");
        await FinishByPlayback(ui, plant);
        var adequate = WaterSnapshot(ui, plant, timeline);
        Require(plant.CurrentProgress == 1f && timeline.CurrentTime == 30f && WaterResultVisible(ui), "Adequate Water did not finish the animation.");

        Click(ui, "excessWaterButton");
        RequireNewExperiment(plant, WaterCondition.ExcessWater);
        Require(Mathf.Approximately(plant.ObservationDurationSeconds, 30f) && Mathf.Approximately(plant.GrowthLimit, 0.6f), "Excess Water defaults were incorrect.");
        var excessSamples = await CheckWaterPoses(ui, plant, timeline, 0f, 7.5f, 15f);
        await Frames(2);
        Require(Field<Text>(ui, "waterDescription").text == "Excess water can reduce oxygen availability and restrict germination.",
            "Excess Water message is missing.");
        slider.value = 12f / plant.ObservationDurationSeconds;
        await Frames(2);
        float expectedSample = timeline.CurrentTime;
        Vector3 expectedTip = axis.RootTipPosition;
        Require(Mathf.Approximately(plant.CurrentProgress, 0.2f) && Mathf.Approximately(expectedSample, 6f), "Excess Water did not use the slower rate.");
        slider.value = 0.85f;
        slider.value = 12f / plant.ObservationDurationSeconds;
        Require(Mathf.Approximately(timeline.CurrentTime, expectedSample) && axis.RootTipPosition == expectedTip,
            "Scrubbing backward changed the shape at the same observation time.");

        float pausedGrowth = plant.CurrentProgress;
        Click(ui, "speedDoubleButton");
        Require(plant.CurrentProgress == pausedGrowth && !plant.IsPlaying, "Changing speed altered a held pose.");
        Click(ui, "playPauseButton");
        float from = plant.CurrentObservationTime;
        double time = Time.timeAsDouble;
        await Frames(20);
        float observedSpeed = (plant.CurrentObservationTime - from) / (float)(Time.timeAsDouble - time);
        Require(Mathf.Abs(observedSpeed - 2f) < 0.16f, "Playback speed did not scale the observation clock.");
        Click(ui, "playPauseButton");

        float frozen = plant.CurrentObservationTime;
        Aim(false);
        await Until(() => !tracker.SelectedGrowthIsTracking, "Tracking loss did not reach the water controls.");
        await Frames(5);
        Require(!Field<Button>(ui, "noWaterButton").interactable && !slider.interactable && plant.CurrentObservationTime == frozen,
            "Tracking loss changed observation or left the controls enabled.");
        await Acquire(tracker);
        await Frames(3);
        Require(ReferenceEquals(plant, tracker.SelectedGrowth) && plant.Condition == WaterCondition.ExcessWater &&
            !plant.IsPlaying && plant.CurrentObservationTime == frozen, "Reacquisition reset the experiment or resumed a manual pause.");

        Click(ui, "speedNormalButton");
        Click(ui, "resetButton");
        RequireNewExperiment(plant, WaterCondition.ExcessWater);
        Click(ui, "replayButton");
        Require(plant.Condition == WaterCondition.ExcessWater && plant.IsPlaying, "Replay changed the Excess Water condition.");
        await FinishByPlayback(ui, plant);
        plant.SetObservationProgress(2f);
        await Frames(3);
        var excess = WaterSnapshot(ui, plant, timeline);
        Require(Mathf.Approximately(plant.CurrentProgress, 0.5f) && Mathf.Approximately(timeline.CurrentTime, 15f) &&
            Mathf.Approximately(plant.CurrentObservationTime, 30f) && axis.HypocotylLength == 0f && WaterResultVisible(ui),
            "Excess Water did not reach the expected pose by the end of observation.");
        Require(Field<Text>(ui, "growthProgressLabel").text.Contains("50%") && Field<Text>(ui, "durationLabel").text == "0:30" &&
            Field<Text>(ui, "waterResultLabel").text.Contains("50%"), "The UI did not show actual growth and the 30-second observation separately.");
        plant.SetProgress(1f);
        Require(plant.CurrentObservationTime == 30f && plant.CurrentProgress == 0.5f, "Direct model sampling bypassed observation limits.");

        var settings = new SerializedObject(plant);
        var cap = settings.FindProperty("excessWaterGrowthLimit");
        float originalCap = cap.floatValue;
        try
        {
            cap.floatValue = 0.4f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            slider.value = 0.9f;
            Require(plant.CurrentProgress == 0.4f && !plant.HasCompletedObservation, "The configured cap stopped the observation clock early.");
            slider.value = 1f;
            Require(plant.CurrentProgress == 0.4f && plant.HasCompletedObservation && Mathf.Approximately(timeline.CurrentTime, 12f),
                "The configured cap was not enforced by sampling.");
        }
        finally
        {
            cap.floatValue = originalCap;
            settings.ApplyModifiedPropertiesWithoutUndo();
            plant.SetObservationProgress(1f);
        }

        return new { noWater, adequate, excess, drySamples, adequateSamples, excessSamples, configuredCap = true,
            deterministicScrubbing = true, observationSpeed = observedSpeed, sameInstanceAfterTracking = true };
    }

    private static async Task<object[]> CheckWaterPoses(GrowthUIController ui, PlantGrowthController plant, GrowthTimeline timeline,
        params float[] expectedAnimationSeconds)
    {
        var slider = Field<Slider>(ui, "timeSlider");
        var axis = timeline.GetComponentInChildren<GrowthAxis>();
        var canopy = timeline.GetComponentInChildren<GrowthCanopy>();
        var seedSurfaces = timeline.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var coat = seedSurfaces.First(renderer => renderer.name == "Seed_Coat_Left");
        int hydrate = coat.sharedMesh.GetBlendShapeIndex("Hydrate");
        float fullHydrateWeight = coat.sharedMesh.GetBlendShapeFrameWeight(hydrate, 0);
        var samples = new object[3];
        for (int index = 0; index < samples.Length; index++)
        {
            slider.value = index * 0.5f;
            await Frames(2);
            float sampleTime = expectedAnimationSeconds[index];
            bool seed = sampleTime < 20f;
            bool mature = sampleTime == 30f;
            Require(plant.CurrentObservationTime == index * 15f && Mathf.Approximately(timeline.CurrentTime, sampleTime) &&
                Field<Text>(ui, "dayLabel").text == new[] { "Day 0", "Day 2", "Day 5" }[index], "Observation time, days or sampled pose was incorrect.");
            Require(coat.gameObject.activeInHierarchy == seed && (axis.PrimaryRootLength > 0f) == (sampleTime > 5f) &&
                (axis.HypocotylLength > 0f) == mature && (canopy.LeafExpansion > 0.99f) == mature &&
                (!seed || coat.GetBlendShapeWeight(hydrate) == (sampleTime == 0f ? 0f : fullHydrateWeight)),
                "Seed, root, stem or leaf pose did not match the observation.");
            float seedLengthMm = seed ? BakedSeedLengthMm(timeline.transform, seedSurfaces) : 0f;
            float expectedLengthMm = sampleTime == 0f ? 12.5f : 12.94f;
            Require(!seed || Mathf.Abs(seedLengthMm - expectedLengthMm) < 0.1f, "The rendered seed exceeded its authored dimensions.");
            samples[index] = new { observation = plant.CurrentObservationTime, sampleTime, seedLengthMm,
                rootMm = axis.PrimaryRootLength * 1000f, stemMm = axis.HypocotylLength * 1000f, leaves = canopy.LeafExpansion };
        }
        return samples;
    }

    private static float BakedSeedLengthMm(Transform origin, SkinnedMeshRenderer[] seedSurfaces)
    {
        var baked = new Mesh();
        float minimum = float.PositiveInfinity;
        float maximum = float.NegativeInfinity;
        try
        {
            foreach (var surface in seedSurfaces)
            {
                surface.BakeMesh(baked);
                Matrix4x4 matrix = origin.worldToLocalMatrix * surface.transform.localToWorldMatrix;
                foreach (Vector3 vertex in baked.vertices)
                {
                    float z = matrix.MultiplyPoint3x4(vertex).z;
                    minimum = Mathf.Min(minimum, z);
                    maximum = Mathf.Max(maximum, z);
                }
            }
        }
        finally
        {
            Object.Destroy(baked);
        }
        return (maximum - minimum) * 1000f;
    }

    public static async Task<object> CheckWaterLayout()
    {
        object baseLayout = await CheckLayout();
        var (ui, tracker) = Ready();
        var plant = tracker.SelectedGrowth;
        plant.Pause();
        Aim(true, upright: true);
        await Frames(3);
        var growth = Field<GameObject>(ui, "growthPanel").GetComponent<RectTransform>();
        Rect card = ScreenRect(growth);
        Require(Object.FindObjectsByType<GrowthUIController>().Length == 1 &&
            ui.GetComponentsInChildren<Canvas>().Length == 1 && growth.Cast<Transform>().Count(child => child.name == "WaterExperiment") == 1,
            "The existing canvas or the water panel was duplicated.");
        foreach (string field in new[] { "noWaterButton", "adequateWaterButton", "excessWaterButton", "noLightButton", "adequateLightButton" })
        {
            var button = Field<Button>(ui, field);
            var rect = button.GetComponent<RectTransform>();
            Require(Contains(card, ScreenRect(rect)), $"{field} is outside the growth card.");
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(Pointer(rect), hits);
            Require(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button, $"{field} is blocked.");
        }
        Rect controls = ScreenRect(Field<GameObject>(ui, "controlsPanel").GetComponent<RectTransform>());
        Rect specimen = SpecimenRect(plant);
        Require(specimen.height > 0f && specimen.yMin > controls.yMax && specimen.yMax < card.yMin,
            "At the test marker pose, a panel overlaps the visible specimen.");
        return new { baseLayout, fiveConditionButtons = true, singleCanvasAndPanel = true, specimen = specimen.ToString() };
    }

    public static async Task<object> ValidateLight()
    {
        var (ui, tracker) = Ready();
        var plant = await Acquire(tracker);
        Require(plant.Light == LightCondition.AdequateLight, "Adequate Light was not the default.");
        var slider = Field<Slider>(ui, "timeSlider");
        var timeline = plant.GetComponentInChildren<GrowthTimeline>(true);
        var axis = timeline.GetComponentInChildren<GrowthAxis>();
        var canopy = timeline.GetComponentInChildren<GrowthCanopy>();
        var leaf = canopy.transform.Find("Cotyledon_Left").GetComponent<Renderer>();
        Material material = leaf.sharedMaterial;
        int colorProperty = Shader.PropertyToID(material.HasProperty("baseColorFactor") ? "baseColorFactor" : "_BaseColor");
        Color authoredColor = material.GetVector(colorProperty);
        var samples = new List<object>();
        foreach (var (waterButton, growth) in new[] { ("noWaterButton", 0f), ("adequateWaterButton", 1f), ("excessWaterButton", 0.5f) })
        {
            Click(ui, waterButton);
            float ordinaryRoot = 0f;
            Vector3 ordinaryTip = default;
            float ordinaryStem = 0f;
            foreach (var (lightButton, expected) in new[] { ("adequateLightButton", LightCondition.AdequateLight), ("noLightButton", LightCondition.NoLight) })
            {
                bool changed = plant.Light != expected;
                Click(ui, lightButton);
                if (changed)
                    Require(plant.CurrentObservationTime == 0f && !plant.IsPlaying, "Changing light did not start a fresh paused experiment.");
                await Frames(2);
                string message = expected == LightCondition.NoLight
                    ? "Seeds can germinate in darkness, but seedlings become elongated and pale."
                    : "Light promotes greening and normal seedling development.";
                Require(plant.Light == expected && Field<Text>(ui, "lightDescription").text == message, "Lighting selection or message did not refresh.");

                if (growth == 1f)
                {
                    slider.value = 0.5f;
                    Require(Mathf.Abs(axis.PrimaryRootLength - 0.0180382f) < 0.00002f && axis.HypocotylLength == 0f && canopy.LeafExpansion == 0f,
                        "Light changed the appearance of the radicle or revealed a shoot too early.");
                }

                slider.value = 1f;
                await Frames(2);
                Require(Mathf.Approximately(plant.CurrentProgress, growth) && timeline.CurrentTime == 30f * growth &&
                    Field<Text>(ui, "dayLabel").text == "Day 5", "Light affected growth progress, timeline or simulated days.");

                if (expected == LightCondition.AdequateLight)
                {
                    ordinaryRoot = axis.PrimaryRootLength;
                    ordinaryTip = axis.RootTipPosition;
                    ordinaryStem = axis.HypocotylLength;
                }
                else
                    Require(axis.PrimaryRootLength == ordinaryRoot && axis.RootTipPosition == ordinaryTip,
                        "Extending the hypocotyl also moved or resized the root.");

                if (growth == 1f)
                {
                    float opening = expected == LightCondition.NoLight ? 0.4f : 1f;
                    Require(Mathf.Abs(axis.HypocotylLength - 0.0566856f * (expected == LightCondition.NoLight ? 1.3f : 1f)) < 0.00015f &&
                        Mathf.Approximately(canopy.LeafOpening, opening), "The light-dependent shoot dimensions were incorrect.");
                    if (expected == LightCondition.NoLight)
                        Require(axis.HypocotylLength > ordinaryStem, "The etiolated hypocotyl did not elongate.");
                    AssertAttached(axis, canopy);
                    Require(leaf.gameObject.activeInHierarchy && leaf.sharedMaterial == material && (Color)material.GetVector(colorProperty) == authoredColor,
                        "Leaf tint replaced or mutated the shared material.");
                }
                else
                {
                    Require(axis.HypocotylLength == 0f && canopy.LeafExpansion == 0f && !leaf.gameObject.activeInHierarchy,
                        "A limited water condition exposed stem or leaves before the shoot stage.");
                    Require((axis.PrimaryRootLength > 0f) == (growth > 0f), "Root growth disagreed with the water condition.");
                }

                Color leafColor = EffectiveColor(leaf, colorProperty);
                samples.Add(new { water = plant.Condition.ToString(), light = expected.ToString(), growth = plant.CurrentProgress,
                    rootMm = axis.PrimaryRootLength * 1000f, stemMm = axis.HypocotylLength * 1000f, opening = canopy.LeafOpening,
                    leafColor = growth == 1f ? ColorUtility.ToHtmlStringRGB(leafColor) : null });

                if (growth != 1f)
                    continue;
                Require(leafColor != authoredColor && leafColor == plant.CotyledonColor,
                    "The leaf shader did not receive the configured light tint.");
                slider.value = 0.86f;
                Vector3 crown = axis.CrownPosition;
                Quaternion leafPose = leaf.transform.localRotation;
                Color midColor = EffectiveColor(leaf, colorProperty);
                AssertAttached(axis, canopy, requireBothLeaves: false);
                slider.value = 0.3f;
                slider.value = 0.86f;
                Require(axis.CrownPosition == crown && leaf.transform.localRotation == leafPose && EffectiveColor(leaf, colorProperty) == midColor && !plant.IsPlaying,
                    "The same observation time produced a different pose or color after reversing the slider.");
                Require(midColor != leafColor, "The leaf tint did not transition as the plant grew.");
            }
        }

        Click(ui, "resetButton");
        Require(plant.Light == LightCondition.NoLight && plant.Condition == WaterCondition.ExcessWater && !plant.IsPlaying, "Reset lost the conditions.");
        Click(ui, "speedDoubleButton");
        Click(ui, "replayButton");
        await Frames(5);
        Require(plant.Light == LightCondition.NoLight && plant.Condition == WaterCondition.ExcessWater && plant.PlaybackSpeed == 2f &&
            plant.CurrentObservationTime > 0f && plant.IsPlaying, "Replay lost the conditions or playback speed.");
        Click(ui, "playPauseButton");
        float frozen = plant.CurrentObservationTime;
        Aim(false);
        await Until(() => !tracker.SelectedGrowthIsTracking, "XR Simulation did not lose tracking.");
        Require(!Field<Button>(ui, "adequateLightButton").interactable && !slider.interactable && plant.CurrentObservationTime == frozen,
            "Tracking loss did not lock the light controls or preserve observation.");
        await Acquire(tracker);
        Require(ReferenceEquals(plant, tracker.SelectedGrowth) && plant.Light == LightCondition.NoLight && !plant.IsPlaying &&
            plant.CurrentObservationTime == frozen, "Reacquisition discarded light or manual pause.");
        Click(ui, "speedNormalButton");
        Click(ui, "adequateLightButton");
        Click(ui, "adequateWaterButton");
        return new { samples, unchangedSharedMaterial = true, deterministicScrubbing = true, preservedManualPause = true, continuity = true };
    }

    public static async Task<object> LightPreview(int condition)
    {
        var (ui, tracker) = Ready();
        var plant = await Acquire(tracker);
        Aim(true, upright: true);
        Click(ui, "adequateWaterButton");
        Click(ui, condition == 0 ? "noLightButton" : "adequateLightButton");
        plant.Pause();
        plant.SetObservationProgress(1f);
        await Frames(4);
        return new { condition = plant.Light.ToString(), model = WaterSnapshot(ui, plant, plant.GetComponentInChildren<GrowthTimeline>()),
            specimen = SpecimenRect(plant).ToString() };
    }

    public static async Task<object> ValidateComparison()
    {
        var (growth, tracker) = Ready();
        var ui = ComparisonUi();
        var manager = Field<ExperimentResultManager>(ui, "resultsManager");
        var save = Field<Button>(ui, "saveResultButton");
        var compare = Field<Button>(ui, "compareButton");
        var panel = Field<GameObject>(ui, "comparisonPanel");
        var confirmation = Field<GameObject>(ui, "clearConfirmationPanel");
        var details = Field<GameObject>(ui, "comparisonDetails");

        await Search();
        Require(compare.IsActive() && compare.IsInteractable(), "Comparison is unavailable without a marker.");
        Click(ui, "compareButton");
        Require(panel.activeInHierarchy && !details.activeInHierarchy && manager.Results.Count == 0, "Empty result state is incorrect.");
        Click(ui, "closeButton");

        var plant = await Acquire(tracker);
        var slider = Field<Slider>(growth, "timeSlider");
        slider.value = 0.5f;
        await Frames(2);
        Require(!save.IsInteractable() && !manager.TrySave(plant, out _), "An unfinished experiment could be saved.");

        var axis = plant.GetComponentInChildren<GrowthAxis>();
        var canopy = plant.GetComponentInChildren<GrowthCanopy>();
        var captured = new List<ExperimentResult>();
        foreach (string water in new[] { "noWaterButton", "adequateWaterButton", "excessWaterButton" })
        {
            Click(growth, water);
            foreach (string light in new[] { "noLightButton", "adequateLightButton" })
            {
                Click(growth, light);
                slider.value = 1f;
                await Frames(2);
                Click(ui, "saveResultButton");
                ExperimentResult result = manager.Results.Single(candidate => candidate.Water == plant.Condition && candidate.Light == plant.Light);
                Require(result.ObservationSeconds == 30f && result.SimulatedDay == 5 && result.GrowthProgress == plant.CurrentProgress &&
                    Mathf.Abs(result.PrimaryRootMm - axis.PrimaryRootLength * 1000f) < 0.001f &&
                    Mathf.Abs(result.HypocotylMm - axis.HypocotylLength * 1000f) < 0.001f, "A snapshot did not match the live model.");
                if (canopy.LeafExpansion > 0.001f)
                    Require(result.CotyledonColor == canopy.LeafColor && result.CotyledonOpeningPercent.HasValue &&
                        Mathf.Abs(result.CotyledonOpeningPercent.Value - canopy.LeafOpening * 100f) < 0.001f,
                        "Developed leaf metrics did not match the renderer.");
                else
                    Require(!result.CotyledonColor.HasValue && !result.CotyledonOpeningPercent.HasValue,
                        "An undeveloped leaf was assigned a color or opening.");
                Require(Field<Text>(ui, "saveStatusLabel").text.Contains("Result Saved"), "Save confirmation is missing.");
                captured.Add(result);
                if (captured.Count == 1)
                {
                    Click(ui, "compareButton");
                    Require(!details.activeInHierarchy && !string.IsNullOrWhiteSpace(Field<Text>(ui, "statusLabel").text),
                        "The single-result state did not explain how to continue.");
                    Click(ui, "closeButton");
                }
            }
        }
        Require(manager.Results.Count == 6 && captured.Select(item => item.Id).Distinct().Count() == 6, "Result identities or combinations are duplicated.");

        var dark = captured.Single(result => result.Water == WaterCondition.AdequateWater && result.Light == LightCondition.NoLight);
        Click(growth, "adequateWaterButton");
        Click(growth, "noLightButton");
        Click(growth, "resetButton");
        Click(growth, "replayButton");
        await Frames(4);
        Click(ui, "compareButton");
        Require(panel.activeInHierarchy && !plant.IsPlaying, "Opening comparison did not pause playback.");
        Click(ui, "closeButton");
        Require(!panel.activeInHierarchy && !plant.IsPlaying, "Closing comparison resumed playback.");
        Require(captured.All(snapshot => manager.Results.Contains(snapshot)), "Changing the runtime experiment modified a saved snapshot.");

        // Temporarily modify the runtime instance to prove Save reads measurements and replaces only this pair.
        var settings = new SerializedObject(plant);
        var multiplier = settings.FindProperty("noLightHypocotylLengthMultiplier");
        float original = multiplier.floatValue;
        float measuredStem;
        try
        {
            multiplier.floatValue = 1.5f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            slider.value = 1f;
            await Frames(2);
            Click(ui, "saveResultButton");
            var updated = manager.Results.Single(result => result.Water == dark.Water && result.Light == dark.Light);
            measuredStem = updated.HypocotylMm;
            Require(manager.Results.Count == 6 && updated.Id != dark.Id && updated.HypocotylMm > dark.HypocotylMm &&
                Mathf.Abs(updated.HypocotylMm - axis.HypocotylLength * 1000f) < 0.001f, "Updating a combination did not sample its changed dimensions.");
        }
        finally
        {
            multiplier.floatValue = original;
            settings.ApplyModifiedPropertiesWithoutUndo();
            plant.SetObservationProgress(0f);
            plant.SetObservationProgress(1f);
        }
        Click(ui, "saveResultButton");

        Click(ui, "compareButton");
        CheckComparisonPair(ui, manager, WaterCondition.NoWater, LightCondition.AdequateLight,
            WaterCondition.ExcessWater, LightCondition.AdequateLight, "oxygen");
        CheckComparisonPair(ui, manager, WaterCondition.AdequateWater, LightCondition.NoLight,
            WaterCondition.AdequateWater, LightCondition.AdequateLight, "dark");
        CheckComparisonPair(ui, manager, WaterCondition.ExcessWater, LightCondition.NoLight,
            WaterCondition.ExcessWater, LightCondition.AdequateLight, "did not develop");
        CheckComparisonPair(ui, manager, WaterCondition.NoWater, LightCondition.NoLight,
            WaterCondition.AdequateWater, LightCondition.AdequateLight, "condition the same");
        CheckComparisonPair(ui, manager, WaterCondition.AdequateWater, LightCondition.NoLight,
            WaterCondition.AdequateWater, LightCondition.AdequateLight, "dark");

        Aim(false);
        await Until(() => !tracker.SelectedGrowthIsTracking, "XR Simulation did not lose the marker.");
        Require(panel.activeInHierarchy && manager.Results.Count == 6, "Tracking loss discarded saved results.");
        var image = plant.GetComponentInParent<ARTrackedImage>(true);
        Remove(tracker, image);
        await Until(() => tracker.SelectedGrowth == null, "The test trackable was not removed.");
        Require(panel.activeInHierarchy && details.activeInHierarchy && manager.Results.Count == 6, "Removing a trackable cleared the comparison.");
        var replacement = await Acquire(tracker);
        await Frames(3);
        Require(!replacement.IsPlaying && manager.Results.Count == 6, "Acquisition played a new model while comparing.");

        Click(ui, "clearButton");
        Require(confirmation.activeInHierarchy && manager.Results.Count == 6, "Clear Results lacked confirmation.");
        Click(ui, "cancelClearButton");
        Require(!confirmation.activeInHierarchy && manager.Results.Count == 6, "Cancelling Clear Results erased data.");
        Click(ui, "clearButton");
        Click(ui, "confirmClearButton");
        Require(manager.Results.Count == 0 && !details.activeInHierarchy, "Confirmed Clear Results did not reset the comparison.");
        Click(ui, "closeButton");
        return new { sixSnapshots = true, trackedModelMeasurements = true, editedStemMm = measuredStem, storedStemMm = dark.HypocotylMm,
            allConclusions = true, markerLossAndRemoval = true, pausedOnOpenAndClose = true, clearWithConfirmation = true };
    }

    public static async Task<object> ComparisonPreview()
    {
        var (growth, tracker) = Ready();
        var ui = ComparisonUi();
        var manager = Field<ExperimentResultManager>(ui, "resultsManager");
        if (!Field<GameObject>(ui, "comparisonPanel").activeInHierarchy)
        {
            await Acquire(tracker);
            Click(growth, "adequateWaterButton");
            foreach (string condition in new[] { "noLightButton", "adequateLightButton" })
            {
                Click(growth, condition);
                Field<Slider>(growth, "timeSlider").value = 1f;
                await Frames(3);
                Click(ui, "saveResultButton");
            }
            Click(ui, "compareButton");
        }
        return CheckComparisonPair(ui, manager, WaterCondition.AdequateWater, LightCondition.NoLight,
            WaterCondition.AdequateWater, LightCondition.AdequateLight, "dark");
    }

    public static async Task<object> CheckComparisonLayout()
    {
        await ComparisonPreview();
        var ui = ComparisonUi();
        var panel = (RectTransform)Field<GameObject>(ui, "comparisonPanel").transform.Find("SafeArea");
        var selectorA = Field<Dropdown>(ui, "selectorA");
        var selectorB = Field<Dropdown>(ui, "selectorB");
        selectorA.Hide();
        selectorB.Hide();
        await Until(() => selectorA.transform.Find("Dropdown List") == null &&
            selectorB.transform.Find("Dropdown List") == null, "A dropdown popup remained open after Hide().");
        await Frames(2);
        Canvas.ForceUpdateCanvases();
        Rect panelRect = ScreenRect(panel);
        Require(Screen.width < Screen.height && Contains(Screen.safeArea, panelRect), "The comparison panel is outside the portrait Safe Area.");
        Require(Object.FindObjectsByType<Canvas>().Length == 1 &&
            Object.FindObjectsByType<EventSystem>().Length == 1, "Comparison duplicated the Canvas or EventSystem.");
        foreach (var selectable in new Selectable[] { selectorA, selectorB, Field<Button>(ui, "closeButton"), Field<Button>(ui, "clearButton") })
        {
            var rect = selectable.GetComponent<RectTransform>();
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(Pointer(rect), hits);
            Require(Contains(panelRect, ScreenRect(rect)) && hits.Count != 0 && hits[0].gameObject.GetComponentInParent<Selectable>() == selectable,
                $"{selectable.name} is clipped or blocked. Panel {panelRect}; control {ScreenRect(rect)}; " +
                $"hits: {string.Join(", ", hits.Select(hit => hit.gameObject.name))}.");
        }

        foreach (var selector in new[] { selectorA, selectorB })
        {
            int original = selector.value;
            ExecuteEvents.Execute(selector.gameObject, Pointer(selector.GetComponent<RectTransform>()), ExecuteEvents.pointerClickHandler);
            await Frames(3);
            var menu = selector.transform.Find("Dropdown List");
            Require(menu != null, "The dropdown did not open.");
            var options = menu.GetComponentsInChildren<Toggle>();
            Require(options.Length == selector.options.Count, "The dropdown did not show the saved options.");
            int next = original == 0 ? 1 : 0;
            var option = options[next];
            var pointer = Pointer(option.GetComponent<RectTransform>());
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Require(hits.Count != 0 && hits[0].gameObject.GetComponentInParent<Toggle>() == option,
                $"A saved option is blocked in {selector.name}: {string.Join(", ", hits.Select(hit => hit.gameObject.name))}.");
            ExecuteEvents.Execute(option.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Require(selector.value == next, "Clicking a dropdown option did not select its result.");
            await Until(() => selector.transform.Find("Dropdown List") == null, "The dropdown did not close.");
            selector.value = original;
        }
        return new { width = Screen.width, height = Screen.height, panel = panelRect.ToString(), safeArea = Screen.safeArea.ToString(), dropdownSelection = true };
    }

    public static async Task<object> ValidateStemOnlyComparison()
    {
        var (growth, tracker) = Ready();
        var ui = ComparisonUi();
        var plant = await Acquire(tracker);
        var manager = Field<ExperimentResultManager>(ui, "resultsManager");
        var settings = new SerializedObject(plant);
        var duration = settings.FindProperty("durationSeconds");
        float original = duration.floatValue;
        try
        {
            duration.floatValue = 40f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            Click(growth, "adequateWaterButton");
            foreach (string light in new[] { "noLightButton", "adequateLightButton" })
            {
                Click(growth, light);
                plant.SetObservationProgress(1f);
                await Frames(2);
                Click(ui, "saveResultButton");
            }
            var pair = manager.Results.Where(result => result.Water == WaterCondition.AdequateWater).ToArray();
            Require(pair.Length == 2 && pair.All(result => result.HypocotylMm > 0 && !result.CotyledonColor.HasValue),
                "The shortened experiment did not produce two stem-only snapshots.");
            string conclusion = ExperimentResultManager.ComparisonConclusion(pair[0], pair[1]);
            Require(conclusion.Contains("longer stem") && conclusion.Contains("need developed cotyledons"),
                "The conclusion did not compare the stems independently of cotyledons.");
            return new { conclusion, stemMm = pair.Select(result => result.HypocotylMm).ToArray() };
        }
        finally
        {
            duration.floatValue = original;
            settings.ApplyModifiedPropertiesWithoutUndo();
            plant.ResetGrowth();
            manager.Clear();
        }
    }

    public static object CloseComparisonPreview()
    {
        var ui = ComparisonUi();
        if (Field<GameObject>(ui, "comparisonPanel").activeInHierarchy)
            Click(ui, "closeButton");
        return new { closed = !Field<GameObject>(ui, "comparisonPanel").activeInHierarchy };
    }

    private static ExperimentComparisonUI ComparisonUi() => Object.FindAnyObjectByType<ExperimentComparisonUI>() ??
        throw new InvalidOperationException("Comparison UI is missing.");

    private static object CheckComparisonPair(ExperimentComparisonUI ui, ExperimentResultManager manager,
        WaterCondition waterA, LightCondition lightA, WaterCondition waterB, LightCondition lightB, string expectedWord)
    {
        var results = manager.Results.ToList();
        var a = results.Single(result => result.Water == waterA && result.Light == lightA);
        var b = results.Single(result => result.Water == waterB && result.Light == lightB);
        var selectorA = Field<Dropdown>(ui, "selectorA");
        var selectorB = Field<Dropdown>(ui, "selectorB");
        selectorA.value = results.IndexOf(a);
        selectorB.value = results.IndexOf(b);
        var conclusion = Field<Text>(ui, "conclusionLabel").text;
        Require(selectorA.options.Count == results.Count && selectorB.options.Count == results.Count &&
            conclusion.IndexOf(expectedWord, StringComparison.OrdinalIgnoreCase) >= 0, $"Incorrect comparison conclusion: {conclusion}");
        Require(Field<GameObject>(ui, "comparisonDetails").activeInHierarchy &&
            Field<Text>(ui, "summaryA").text.Contains(a.CotyledonColorLabel) && Field<Text>(ui, "summaryB").text.Contains(b.CotyledonColorLabel),
            "Comparison did not display saved leaf colors or the undeveloped state.");
        var bars = new SerializedObject(ui).FindProperty("bars");
        CheckBar(bars.GetArrayElementAtIndex(0), a.GrowthProgress, b.GrowthProgress, Percentage(a.GrowthProgress * 100), Percentage(b.GrowthProgress * 100));
        CheckLengthBar(bars.GetArrayElementAtIndex(1), a.PrimaryRootMm, b.PrimaryRootMm);
        CheckLengthBar(bars.GetArrayElementAtIndex(2), a.HypocotylMm, b.HypocotylMm);
        CheckBar(bars.GetArrayElementAtIndex(3), a.CotyledonOpeningPercent.GetValueOrDefault() / 100,
            b.CotyledonOpeningPercent.GetValueOrDefault() / 100, Percentage(a.CotyledonOpeningPercent), Percentage(b.CotyledonOpeningPercent));
        return new { a = a.Id.ToString(), b = b.Id.ToString(), conclusion };
    }

    private static void CheckLengthBar(SerializedProperty row, float a, float b)
    {
        float maximum = Mathf.Max(a, b);
        CheckBar(row, maximum > 0 ? a / maximum : 0, maximum > 0 ? b / maximum : 0,
            a.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " mm",
            b.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " mm");
    }

    private static void CheckBar(SerializedProperty row, float a, float b, string textA, string textB)
    {
        var first = (Image)row.FindPropertyRelative("fillA").objectReferenceValue;
        var second = (Image)row.FindPropertyRelative("fillB").objectReferenceValue;
        var firstText = (Text)row.FindPropertyRelative("valueA").objectReferenceValue;
        var secondText = (Text)row.FindPropertyRelative("valueB").objectReferenceValue;
        Require(first.type == Image.Type.Filled && second.type == Image.Type.Filled && first.color != second.color &&
            Mathf.Approximately(first.fillAmount, a) && Mathf.Approximately(second.fillAmount, b) &&
            firstText.text == textA && secondText.text == textB, "The chart bars did not match their saved measurements and labels.");
    }

    private static string Percentage(float? value) => value.HasValue
        ? value.Value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%" : "Not Developed";

    private static Color EffectiveColor(Renderer renderer, int colorProperty)
    {
        var block = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(block, 0);
        if (block.isEmpty)
            renderer.GetPropertyBlock(block);
        return block.HasVector(colorProperty) ? (Color)block.GetVector(colorProperty) : (Color)renderer.sharedMaterial.GetVector(colorProperty);
    }

    private static void AssertAttached(GrowthAxis axis, GrowthCanopy canopy, bool requireBothLeaves = true)
    {
        var mesh = axis.transform.Find("Primary Root and Hypocotyl").GetComponent<MeshFilter>().sharedMesh;
        var rootVertices = new HashSet<int>(mesh.GetIndices(0));
        rootVertices.IntersectWith(mesh.GetIndices(1));
        Require(rootVertices.Count == 16, "Root and shoot no longer share their junction ring.");
        Vector3 worldCrown = axis.transform.TransformPoint(axis.CrownPosition);
        foreach (string name in new[] { "Cotyledon_Left", "Cotyledon_Right" })
        {
            Transform leaf = canopy.transform.Find(name);
            Require((!requireBothLeaves && !leaf.gameObject.activeInHierarchy) || Vector3.Distance(leaf.position, worldCrown) < 0.0008f,
                "A cotyledon's attachment pivot separated from the crown.");
        }
    }

    public static async Task<object> WaterPreview(int condition, float observationSeconds)
    {
        var (ui, tracker) = Ready();
        var plant = await Acquire(tracker);
        Aim(true, upright: true);
        Click(ui, new[] { "noWaterButton", "adequateWaterButton", "excessWaterButton" }[condition]);
        plant.Pause();
        plant.SetObservationProgress(observationSeconds / plant.ObservationDurationSeconds);
        await Frames(4);
        return WaterSnapshot(ui, plant, plant.GetComponentInChildren<GrowthTimeline>());
    }

    public static async Task<object> ObserveAdequateInRealTime()
    {
        var (ui, tracker) = Ready();
        var plant = await Acquire(tracker);
        Click(ui, "adequateWaterButton");
        Click(ui, "speedNormalButton");
        Click(ui, "replayButton");
        double start = Time.timeAsDouble;
        float deadline = Time.realtimeSinceStartup + 38f;
        while (!plant.HasCompletedObservation && Time.realtimeSinceStartup < deadline)
            await Awaitable.NextFrameAsync();
        double playedSeconds = Time.timeAsDouble - start;
        Require(plant.HasCompletedObservation && !plant.IsPlaying && plant.CurrentProgress == 1f && Math.Abs(playedSeconds - 30) < 0.1,
            "The default Adequate Water run did not complete at 30 seconds at 1x.");
        return new { playedSeconds, progress = plant.CurrentProgress, models = plant.transform.parent.childCount };
    }

    private static Rect SpecimenRect(PlantGrowthController plant)
    {
        Camera camera = Camera.main;
        Vector2 minimum = new(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 maximum = new(float.NegativeInfinity, float.NegativeInfinity);
        foreach (Renderer part in plant.GetComponentsInChildren<Renderer>())
        {
            if (!part.enabled)
                continue;
            Bounds bounds = part.bounds;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 vertex = new((corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (corner & 2) == 0 ? bounds.min.y : bounds.max.y, (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                Vector3 pixel = camera.WorldToScreenPoint(vertex);
                Require(pixel.z > 0f, "Visible specimen was behind the camera.");
                minimum = Vector2.Min(minimum, pixel);
                maximum = Vector2.Max(maximum, pixel);
            }
        }
        return Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
    }

    private static async Task FinishByPlayback(GrowthUIController ui, PlantGrowthController plant)
    {
        Field<Slider>(ui, "timeSlider").value = 0.998f;
        Click(ui, "playPauseButton");
        await Until(() => plant.HasCompletedObservation, "Playback did not stop at the experiment's maximum observation time.");
        await Frames(2);
        Require(!plant.IsPlaying, "The completed experiment is still running.");
    }

    private static void RequireNewExperiment(PlantGrowthController plant, WaterCondition condition) =>
        Require(plant.Condition == condition && plant.CurrentObservationTime == 0f && plant.CurrentProgress == 0f && !plant.IsPlaying,
            "The condition did not start at the initial seed in Pause.");

    private static bool WaterResultVisible(GrowthUIController ui)
    {
        var label = Field<Text>(ui, "waterResultLabel");
        return label.isActiveAndEnabled && !string.IsNullOrWhiteSpace(label.text);
    }

    private static object WaterSnapshot(GrowthUIController ui, PlantGrowthController plant, GrowthTimeline timeline) => new
    {
        water = plant.Condition.ToString(),
        observationSeconds = plant.CurrentObservationTime,
        modelProgress = plant.CurrentProgress,
        animationSeconds = timeline.CurrentTime,
        result = Field<Text>(ui, "waterResultLabel").text
    };

    public static async Task<object> ValidateMultiple()
    {
        var (ui, tracker) = Ready();
        var original = await Acquire(tracker);
        original.Pause();
        float originalProgress = original.CurrentProgress;
        var reference = original.GetComponentInParent<ARTrackedImage>().referenceImage;
        var fake = new GameObject("UIVerificationTrackable") { hideFlags = HideFlags.DontSave };
        var image = fake.AddComponent<ARTrackedImage>();
        bool notified = false;
        try
        {
            byte[] bytes = Guid.NewGuid().ToByteArray();
            var id = new TrackableId(BitConverter.ToUInt64(bytes, 0), BitConverter.ToUInt64(bytes, 8));
            var pose = new Pose(new Vector3(20f, 10f, 15f), Quaternion.identity);
            typeof(ARTrackedImage).GetProperty("referenceImage", Instance).GetSetMethod(true).Invoke(image, new object[] { reference });
            typeof(ARTrackable<XRTrackedImage, ARTrackedImage>).GetMethod("SetSessionRelativeData", Instance).Invoke(image,
                new object[] { new XRTrackedImage(id, reference.guid, pose, reference.size, TrackingState.Tracking, IntPtr.Zero) });
            fake.transform.SetPositionAndRotation(pose.position, pose.rotation);
            notified = true;
            typeof(BeanImageTracker).GetMethod("UpdateImage", Instance).Invoke(tracker, new object[] { image });
            await Frames(3);
            var second = fake.GetComponentInChildren<PlantGrowthController>();
            Require(second != null && ReferenceEquals(original, tracker.SelectedGrowth), "A new marker displaced a selection that was still tracking.");

            Aim(false);
            await Until(() => ReferenceEquals(second, tracker.SelectedGrowth), "The UI did not select the next tracked marker.");
            Field<Slider>(ui, "timeSlider").value = 0.23f;
            Require(second.CurrentProgress == 0.23f && original.CurrentProgress == originalProgress, "Slider changed the wrong selected instance.");
            Remove(tracker, image);
            notified = false;
            await Until(() => tracker.SelectedGrowth == null && IsPanel(ui, "scanPanel"), "Removing the last tracked model did not clear the UI.");
            await Acquire(tracker);
            Require(ReferenceEquals(original, tracker.SelectedGrowth) && !original.IsPlaying, "The original model or manual pause was lost.");
            return new { stableSelection = true, fallbackSelection = true, onlySelectedInstanceControlled = true, removeReturnsToSearch = true };
        }
        finally
        {
            if (notified)
                Remove(tracker, image);
            Object.Destroy(fake);
        }
    }

    private static void Remove(BeanImageTracker tracker, ARTrackedImage image)
    {
        // Exercise the real tracker removal path without modifying the fixture/library.
        var removed = new ReadOnlyList<KeyValuePair<TrackableId, ARTrackedImage>>(
            new List<KeyValuePair<TrackableId, ARTrackedImage>> { new(image.trackableId, image) });
        typeof(BeanImageTracker).GetMethod("OnImagesChanged", Instance).Invoke(tracker,
            new object[] { new ARTrackablesChangedEventArgs<ARTrackedImage>(null, null, removed) });
    }

    private static (GrowthUIController ui, BeanImageTracker tracker) Ready()
    {
        Require(Application.isPlaying, "Enter Play Mode in AR_BeanTracking first.");
        return (Object.FindAnyObjectByType<GrowthUIController>() ?? throw new InvalidOperationException("Growth UI missing."),
            Object.FindAnyObjectByType<BeanImageTracker>() ?? throw new InvalidOperationException("Tracker missing."));
    }

    private static T Field<T>(Component ui, string name) where T : Object =>
        new SerializedObject(ui).FindProperty(name)?.objectReferenceValue as T ?? throw new InvalidOperationException($"Missing UI binding {name}.");

    private static bool IsPanel(GrowthUIController ui, string name) => Field<GameObject>(ui, name).activeInHierarchy;

    private static void CheckStage(GrowthUIController ui, string stage, string day)
    {
        Require(Field<Text>(ui, "stageTitle").text.Contains(stage) && Field<Text>(ui, "dayLabel").text.Contains(day), $"Expected {stage} / {day}.");
    }

    private static object Snapshot(GrowthUIController ui, PlantGrowthController plant) => new
    {
        progress = plant.CurrentProgress,
        stage = Field<Text>(ui, "stageTitle").text,
        day = Field<Text>(ui, "dayLabel").text,
        time = Field<Text>(ui, "elapsedLabel").text,
        width = Screen.width,
        height = Screen.height
    };

    private static void Click(Component ui, string field)
    {
        var button = Field<Button>(ui, field);
        Require(button.IsInteractable(), $"{field} was not interactable.");
        ExecuteEvents.Execute(button.gameObject, Pointer(button.GetComponent<RectTransform>()), ExecuteEvents.pointerClickHandler);
    }

    private static PointerEventData Pointer(RectTransform rect) => new(EventSystem.current)
    {
        button = PointerEventData.InputButton.Left,
        position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
    };

    private static void DragSlider(Slider slider, PointerEventData pointer, float value)
    {
        Rect travel = ScreenRect((RectTransform)slider.handleRect.parent);
        pointer.position = new Vector2(Mathf.Lerp(travel.xMin, travel.xMax, value), travel.center.y);
        ExecuteEvents.Execute(slider.gameObject, pointer, ExecuteEvents.dragHandler);
    }

    private static async Task<PlantGrowthController> Acquire(BeanImageTracker tracker)
    {
        Aim(true, straightOn: true);
        await Until(() => tracker.SelectedGrowth != null && tracker.SelectedGrowthIsTracking, "XR Simulation did not acquire the marker.");
        return tracker.SelectedGrowth;
    }

    private static void Aim(bool atMarker, bool upright = false, bool straightOn = false)
    {
        var provider = Resources.FindObjectsOfTypeAll<SimulationCameraPoseProvider>()
            .First(candidate => candidate.gameObject.scene.IsValid() && candidate.isActiveAndEnabled);
        var fixture = Resources.FindObjectsOfTypeAll<SimulatedTrackedImage>()
            .First(candidate => candidate.gameObject.scene.IsValid() && candidate.name == "SimulatedBeanImage");
        Vector3 offset = straightOn ? fixture.transform.up * 0.25f : fixture.transform.up * 0.31f + fixture.transform.forward * 0.14f;
        var direction = atMarker ? -offset : offset;
        var up = upright ? -fixture.transform.forward : fixture.transform.forward;
        var pose = new Pose(fixture.transform.position + offset, Quaternion.LookRotation(direction, up));
        typeof(SimulationCameraPoseProvider).GetMethod("UpdatePose", Instance).Invoke(provider, new object[] { pose });
    }

    private static (EditorWindow window, object group) GameView()
    {
        Assembly editor = typeof(EditorWindow).Assembly;
        Type windowType = editor.GetType("UnityEditor.GameView");
        Type sizesType = editor.GetType("UnityEditor.GameViewSizes");
        object sizes = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
        return (EditorWindow.GetWindow(windowType), sizesType.GetProperty("currentGroup", Instance).GetValue(sizes));
    }

    private static void SelectGameViewSize(EditorWindow window, int index)
    {
        window.GetType().GetMethod("SizeSelectionCallback", Instance).Invoke(window, new object[] { index, null });
        window.Repaint();
    }

    private static Rect ScreenRect(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    private static bool Contains(Rect outer, Rect inner) => inner.xMin >= outer.xMin - 1 && inner.yMin >= outer.yMin - 1 &&
        inner.xMax <= outer.xMax + 1 && inner.yMax <= outer.yMax + 1 && inner.width > 0 && inner.height > 0;

    private static async Task Until(Func<bool> condition, string message)
    {
        float deadline = Time.realtimeSinceStartup + 4f;
        while (!condition() && Time.realtimeSinceStartup < deadline)
            await Awaitable.NextFrameAsync();
        Require(condition(), message);
    }

    private static async Task Frames(int count)
    {
        for (int frame = 0; frame < count; frame++)
            await Awaitable.NextFrameAsync();
    }

    private static void Require(bool assertion, string message)
    {
        if (!assertion)
            throw new InvalidOperationException(message);
    }
}
