using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Unity.XR.CoreUtils.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;
using UnityEngine.XR.Simulation;
using Object = UnityEngine.Object;

// Run with Unity Pipeline's script run command while AR_BeanTracking is in Play Mode.
public static class VerifyPlantGrowthAR
{
    private const string SceneName = "AR_BeanTracking";
    private const string MarkerName = "MungBean_Target";
    private const float TimelineSeconds = 30f;
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    public static async Task<object> Run()
    {
        Require(Application.isPlaying, "Enter Play Mode before the synthetic trackable test.");
        Require(SceneManager.GetActiveScene().name == SceneName, "Open AR_BeanTracking before running the test.");

        var manager = Object.FindAnyObjectByType<ARTrackedImageManager>();
        Require(manager != null, "ARTrackedImageManager missing.");
        var tracker = manager.GetComponent("BeanImageTracker");
        Require(tracker != null, "BeanImageTracker missing.");
        var trackerType = tracker.GetType();
        var update = trackerType.GetMethod("UpdateImage", PrivateInstance);
        var changed = trackerType.GetMethod("OnImagesChanged", PrivateInstance);
        var spawned = (IDictionary)trackerType.GetField("spawned", PrivateInstance).GetValue(tracker);
        var lastStates = (IDictionary)trackerType.GetField("lastStates", PrivateInstance).GetValue(tracker);

        var source = FindReferenceImage(manager);
        var bytes = Guid.NewGuid().ToByteArray();
        var id = new TrackableId(BitConverter.ToUInt64(bytes, 0), BitConverter.ToUInt64(bytes, 8));
        var marker = new GameObject("SyntheticPlantGrowthVerificationMarker") { hideFlags = HideFlags.DontSave };
        var image = marker.AddComponent<ARTrackedImage>();
        var initialPose = new Pose(new Vector3(19f, 10f, 13f), Quaternion.Euler(9f, 31f, -8f));
        var movedPose = new Pose(new Vector3(19.2f, 10.4f, 13.3f), Quaternion.Euler(-4f, 18f, 13f));
        var samples = new List<object>();

        try
        {
            var referenceSetter = typeof(ARTrackedImage).GetProperty("referenceImage").GetSetMethod(true);
            referenceSetter.Invoke(image, new object[] { source });
            var dataSetter = typeof(ARTrackable<XRTrackedImage, ARTrackedImage>)
                .GetMethod("SetSessionRelativeData", PrivateInstance);

            void Send(TrackingState state, Pose pose)
            {
                var data = new XRTrackedImage(id, source.guid, pose, source.size, state, IntPtr.Zero);
                dataSetter.Invoke(image, new object[] { data });
                image.transform.SetPositionAndRotation(pose.position, pose.rotation);
                update.Invoke(tracker, new object[] { image });
            }

            Send(TrackingState.Limited, initialPose);
            await WaitFrames(3);
            Require(spawned.Contains(id), "The first trackable update did not create an instance.");
            var anchor = spawned[id] as GameObject;
            Require(anchor != null && !anchor.activeSelf, "A newly Limited trackable displayed the model.");
            Require(anchor.transform.parent == marker.transform, "Model did not use the tracked image parent.");
            AssertPose(anchor.transform, initialPose);
            var controller = anchor.GetComponentsInChildren<MonoBehaviour>(true)
                .SingleOrDefault(component => component != null && component.GetType().Name == "PlantGrowthController");
            Require(controller != null, "PlantGrowthController missing in the spawned model.");
            var controllerType = controller.GetType();

            void Invoke(string method, params object[] arguments) =>
                controllerType.GetMethod(method).Invoke(controller, arguments);
            T Read<T>(string property) => (T)controllerType.GetProperty(property).GetValue(controller);
            bool Playing() => Read<bool>("IsPlaying");
            float Progress() => Read<float>("CurrentProgress");

            Require(!Playing() && Progress() == 0f, "A newly Limited trackable started growth.");
            Send(TrackingState.Tracking, initialPose);
            await WaitFrames(3);
            Require(anchor.activeInHierarchy && ReferenceEquals(spawned[id], anchor), "Tracking did not show the same model.");
            Require(Playing(), "Stable tracking did not start the growth clock.");
            var startingProgress = Progress();
            await WaitFrames(3);
            Require(Progress() > startingProgress, "Growth clock did not advance in tracking.");
            Invoke("Pause");

            var checkpoints = new[]
            {
                (seconds: 0f, stage: 1, stageName: "Seed"),
                (seconds: 2f, stage: 1, stageName: "Seed"),
                (seconds: 4.8f, stage: 1, stageName: "Seed"),
                (seconds: 5f, stage: 2, stageName: "Radicle"),
                (seconds: 7f, stage: 2, stageName: "Radicle"),
                (seconds: 10f, stage: 3, stageName: "Root Development"),
                (seconds: 15f, stage: 3, stageName: "Root Development"),
                (seconds: 20f, stage: 4, stageName: "Sprout"),
                (seconds: 25f, stage: 4, stageName: "Sprout"),
                (seconds: 30f, stage: 4, stageName: "Sprout")
            };
            foreach (var checkpoint in checkpoints)
            {
                Invoke("SetProgress", checkpoint.seconds / TimelineSeconds);
                var stage = Read<int>("CurrentStage");
                var stageName = Read<string>("CurrentStageName");
                Require(stage == checkpoint.stage && stageName == checkpoint.stageName,
                    $"Incorrect stage at {checkpoint.seconds} seconds: {stageName} ({stage}).");
                Require(Mathf.Abs(Progress() * TimelineSeconds - checkpoint.seconds) < 0.001f,
                    "Sampling did not set the requested time.");
                AssertPose(anchor.transform, initialPose);
                CheckPauseState(Playing());
                var rendererCount = anchor.GetComponentsInChildren<Renderer>(false).Count(renderer => renderer.enabled);
                Require(rendererCount > 0, $"No model was visible at {checkpoint.seconds} seconds.");
                samples.Add(new
                {
                    checkpoint.seconds,
                    stage,
                    stageName,
                    renderers = rendererCount
                });
            }

            Invoke("SetProgress", 0.4f);
            var manualPauseProgress = Progress();
            Send(TrackingState.Limited, initialPose);
            await WaitFrames(3);
            Require(!anchor.activeSelf, "Limited tracking did not hide the model.");
            Require(Mathf.Approximately(Progress(), manualPauseProgress), "Limited tracking changed the paused progress.");
            Send(TrackingState.None, initialPose);
            await WaitFrames(3);
            Require(!anchor.activeSelf, "TrackingState.None did not hide the model.");

            Send(TrackingState.Tracking, movedPose);
            Send(TrackingState.Tracking, movedPose);
            await WaitFrames(3);
            Require(anchor.activeInHierarchy && ReferenceEquals(spawned[id], anchor) && marker.transform.childCount == 1,
                "Reacquisition failed to reuse exactly one model.");
            Require(Mathf.Approximately(Progress(), manualPauseProgress), "Manual pause did not survive reacquisition.");
            CheckPauseState(Playing());
            AssertPose(anchor.transform, movedPose);

            Invoke("Play");
            await WaitFrames(3);
            Require(Playing() && Progress() > manualPauseProgress, "Play did not resume after a manual pause.");
            Send(TrackingState.Limited, movedPose);
            var lostProgress = Progress();
            await WaitFrames(3);
            Require(Mathf.Approximately(Progress(), lostProgress) && !Playing(),
                "Time advanced while the active session lost tracking.");
            Send(TrackingState.Tracking, movedPose);
            await WaitFrames(3);
            Require(Playing() && Progress() > lostProgress, "An actively playing session failed to resume after reacquiring.");

            Invoke("ResetGrowth");
            Require(Mathf.Approximately(Progress(), 0f), "Reset did not rewind growth.");
            CheckPauseState(Playing());
            Invoke("SetProgress", 1f);
            Invoke("Replay");
            Require(Mathf.Approximately(Progress(), 0f) && Playing(), "Replay did not rewind and play.");

            var removed = new ReadOnlyList<KeyValuePair<TrackableId, ARTrackedImage>>(
                new List<KeyValuePair<TrackableId, ARTrackedImage>> { new KeyValuePair<TrackableId, ARTrackedImage>(id, image) });
            changed.Invoke(tracker, new object[] { new ARTrackablesChangedEventArgs<ARTrackedImage>(null, null, removed) });
            await WaitFrames(3);
            Require(!spawned.Contains(id) && !lastStates.Contains(id) && anchor == null && marker.transform.childCount == 0,
                "Removal left model state or a model instance alive.");

            id = new TrackableId(id.subId1 ^ 1UL, id.subId2);
            Send(TrackingState.Tracking, initialPose);
            var fresh = (spawned[id] as GameObject).GetComponent<PlantGrowthController>();
            Require(fresh.CurrentProgress == 0f && fresh.CurrentStage == 1, "A new trackable did not start at the seed.");

            return new
            {
                mode = "Synthetic ARTrackedImage through the live tracker in Editor Play Mode",
                sourceImage = source.name,
                samples,
                limitedBeforeFirstTrackingStaysAtZero = true,
                sameInstanceAfterReacquire = true,
                trackingPoseAndLocalIdentityPreserved = true,
                manualPausePersists = true,
                activePlaybackPausesAndResumesWithTracking = true,
                resetReplay = true,
                removedInstanceAndState = true,
                newTrackableStartsAtSeed = true,
                registeredWithProvider = false
            };
        }
        finally
        {
            spawned.Remove(id);
            lastStates.Remove(id);
            if (marker != null)
            {
                Object.Destroy(marker);
                await WaitFrames(1);
            }
        }
    }

    public static object PollProvider()
    {
        var loader = XRGeneralSettings.Instance?.Manager?.activeLoader;
        var manager = Object.FindAnyObjectByType<ARTrackedImageManager>();
        var trackables = new List<object>();
        if (manager != null)
        {
            foreach (var image in manager.trackables)
            {
                var controller = image.transform.Find("BeanAnchor_Runtime")?.GetComponent<PlantGrowthController>();
                trackables.Add(new
                {
                    id = image.trackableId.ToString(),
                    reference = image.referenceImage.name,
                    state = image.trackingState.ToString(),
                    models = image.transform.Cast<Transform>().Count(child => child.name == "BeanAnchor_Runtime"),
                    progress = controller?.CurrentProgress,
                    playing = controller?.IsPlaying
                });
            }
        }

        return new
        {
            playMode = Application.isPlaying,
            scene = SceneManager.GetActiveScene().name,
            buildTarget = EditorUserBuildSettings.activeBuildTarget.ToString(),
            session = ARSession.state.ToString(),
            loader = loader?.GetType().Name,
            provider = manager?.subsystem?.GetType().Name,
            providerRunning = manager?.subsystem?.running ?? false,
            fixtureCount = Resources.FindObjectsOfTypeAll<SimulatedTrackedImage>().Count(image => image.gameObject.scene.IsValid()),
            trackables
        };
    }

    public static async Task<object> ProbeSimulation()
    {
        Require(Application.isPlaying && SceneManager.GetActiveScene().name == SceneName,
            "Run this probe only in AR_BeanTracking Play Mode.");
        Require(XRGeneralSettings.Instance?.Manager?.activeLoader?.GetType().Name == "SimulationLoader",
            "XR Simulation is not the active loader.");

        var poseProvider = Resources.FindObjectsOfTypeAll<SimulationCameraPoseProvider>()
            .FirstOrDefault(candidate => candidate.gameObject.scene.IsValid() && candidate.isActiveAndEnabled);
        var fixture = Resources.FindObjectsOfTypeAll<SimulatedTrackedImage>()
            .FirstOrDefault(candidate => candidate.name == "SimulatedBeanImage" && candidate.gameObject.scene.IsValid());
        Require(poseProvider != null && fixture != null, "Simulation camera or marker fixture is unavailable.");

        var original = new Pose(poseProvider.transform.position, poseProvider.transform.rotation);
        var updatePose = typeof(SimulationCameraPoseProvider).GetMethod("UpdatePose", PrivateInstance);
        var normal = fixture.transform.up;
        var markerUp = fixture.transform.forward;
        var aimedAtFixture = new Pose(
            fixture.transform.position + normal * 0.25f,
            Quaternion.LookRotation(-normal, markerUp)
        );
        try
        {
            updatePose.Invoke(poseProvider, new object[] { aimedAtFixture });
            var acquired = await WaitForProviderState(TrackingState.Tracking, 2f);
            var trackable = acquired.image;
            var model = trackable.transform.Find("BeanAnchor_Runtime");
            var controller = model.GetComponent<PlantGrowthController>();
            float initialProgress = controller.CurrentProgress;
            controller.Replay();
            await WaitFrames(5);
            Require(controller.IsPlaying && controller.CurrentProgress > 0f, "The tracked growth did not advance.");
            updatePose.Invoke(poseProvider, new object[]
            {
                new Pose(aimedAtFixture.position, Quaternion.LookRotation(normal, markerUp))
            });
            var limited = await WaitForProviderState(TrackingState.Limited, 2f);
            float frozenProgress = controller.CurrentProgress;
            await WaitFrames(5);
            Require(!controller.IsPlaying && controller.CurrentProgress == frozenProgress, "Limited tracking advanced the growth clock.");
            updatePose.Invoke(poseProvider, new object[] { aimedAtFixture });
            var reacquired = await WaitForProviderState(TrackingState.Tracking, 2f);
            await WaitFrames(5);
            Require(controller.IsPlaying && controller.CurrentProgress > frozenProgress, "Reacquisition did not resume growth.");
            AssertPose(model, new Pose(trackable.transform.position, trackable.transform.rotation));
            Require(acquired.active && !limited.active && reacquired.active,
                "Model visibility did not follow the simulation provider tracking states.");
            Require(acquired.id == reacquired.id && acquired.instance == reacquired.instance,
                "Reacquiring the simulated image did not preserve its model instance.");

            return new
            {
                mode = "Actual XR Simulation provider, temporary simulation camera poses",
                acquired = DescribeProviderState(acquired),
                limited = DescribeProviderState(limited),
                reacquired = DescribeProviderState(reacquired),
                sameTrackableId = acquired.id == reacquired.id,
                sameModelInstance = acquired.instance == reacquired.instance,
                initialProgress,
                frozenProgress,
                resumedProgress = controller.CurrentProgress,
                provider = PollProvider()
            };
        }
        finally
        {
            if (poseProvider != null)
                updatePose.Invoke(poseProvider, new object[] { original });
        }
    }

    private static XRReferenceImage FindReferenceImage(ARTrackedImageManager manager)
    {
        foreach (var trackable in manager.trackables)
        {
            if (trackable.referenceImage.name == MarkerName)
                return trackable.referenceImage;
        }

        var library = AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>("Assets/Markers/BeanImageLibrary.asset");
        Require(library != null, "The project has no saved BeanImageLibrary.");
        for (var index = 0; index < library.count; index++)
        {
            if (library[index].name == MarkerName)
                return library[index];
        }
        throw new InvalidOperationException("The expected marker was not found in the current XRReferenceImageLibrary.");
    }

    private static async Task<(string id, ulong instance, bool active, string state, ARTrackedImage image)> WaitForProviderState(
        TrackingState expected, float timeout)
    {
        var manager = Object.FindAnyObjectByType<ARTrackedImageManager>();
        var deadline = Time.realtimeSinceStartup + timeout;
        while (Time.realtimeSinceStartup < deadline)
        {
            foreach (var image in manager.trackables)
            {
                if (image.referenceImage.name != MarkerName || image.trackingState != expected)
                    continue;
                var anchor = image.transform.Find("BeanAnchor_Runtime");
                if (anchor != null)
                {
                    var modelCount = image.transform.Cast<Transform>().Count(child => child.name == "BeanAnchor_Runtime");
                    Require(modelCount == 1, "The simulation provider trackable had duplicate models.");
                    return (image.trackableId.ToString(), EntityId.ToULong(anchor.gameObject.GetEntityId()), anchor.gameObject.activeSelf,
                        image.trackingState.ToString(), image);
                }
            }
            await Awaitable.NextFrameAsync();
        }
        throw new InvalidOperationException($"Simulation provider did not reach {expected} for {MarkerName}.");
    }

    private static object DescribeProviderState((string id, ulong instance, bool active, string state, ARTrackedImage image) sample) =>
        new { sample.id, sample.instance, sample.active, sample.state };

    private static void AssertPose(Transform model, Pose expected)
    {
        Require(model.localPosition.sqrMagnitude < 1e-10f, "Model local position changed.");
        Require(Quaternion.Angle(model.localRotation, Quaternion.identity) < 0.01f, "Model local rotation changed.");
        Require((model.localScale - Vector3.one).sqrMagnitude < 1e-10f, "Model local scale changed.");
        Require((model.position - expected.position).sqrMagnitude < 1e-8f, "Model world position diverged from marker.");
        Require(Quaternion.Angle(model.rotation, expected.rotation) < 0.01f, "Model world rotation diverged from marker.");
    }

    private static async Task WaitFrames(int count)
    {
        for (var index = 0; index < count; index++)
            await Awaitable.NextFrameAsync();
    }

    private static void CheckPauseState(bool isPlaying) =>
        Require(!isPlaying, "Manual pause did not persist.");

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
