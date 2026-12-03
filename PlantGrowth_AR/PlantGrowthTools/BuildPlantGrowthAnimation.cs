using System;
using System.Collections.Generic;
using System.Linq;
using PlantGrowth;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Run on demand through the Unity Agent Plugin. It is not part of the player assembly.
public static class BuildPlantGrowthAnimation
{
    private const string StagePrefabs = "Assets/Prefabs/PlantGrowth";
    private const string Materials = "Assets/Materials/PlantGrowth";
    private const string SeedPath = "Assets/Models/PlantGrowth/Animation/SeedGrowth.glb";
    private const string PrefabPath = StagePrefabs + "/PlantGrowth_Animation.prefab";
    private const string ScenePath = "Assets/Scenes/Main/PlantGrowth_Animation_Preview.unity";

    public static object Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Build the animation assets in Edit Mode.");

        AssetDatabase.ImportAsset(SeedPath, ImportAssetOptions.ForceSynchronousImport);
        var seedAsset = RequireAsset<GameObject>(SeedPath);
        var sprout = RequireAsset<GameObject>(StagePrefabs + "/Stage_04_Sprout.prefab");
        var prefab = BuildPrefab(seedAsset, sprout);
        BuildScene(prefab);

        if (EditorBuildSettings.scenes.Any(scene => scene.path == ScenePath))
            throw new InvalidOperationException("The animation preview must stay out of Build Settings.");

        return new
        {
            prefab = PrefabPath,
            scene = ScenePath,
            duration = GrowthTimeline.Duration,
            morphs = seedAsset.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(surface => new
            {
                surface.name,
                keys = BlendShapes(surface.sharedMesh)
            }).ToArray()
        };
    }

    private static GameObject BuildPrefab(GameObject seedAsset, GameObject sprout)
    {
        Scene scratch = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("PlantGrowth_Animation");
            SceneManager.MoveGameObjectToScene(root, scratch);
            var timeline = root.AddComponent<GrowthTimeline>();

            var seedAnchor = NewChild(root.transform, "Seed attachment");
            var seed = (GameObject)PrefabUtility.InstantiatePrefab(seedAsset, seedAnchor.transform);
            var surfaces = seed.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (string coat in new[] { "Seed_Coat_Left", "Seed_Coat_Right" })
            {
                Mesh mesh = surfaces.Single(surface => surface.name == coat).sharedMesh;
                if (!BlendShapes(mesh).Contains("Hydrate") || !BlendShapes(mesh).Contains("Crack"))
                    throw new InvalidOperationException($"The imported {coat} is missing a morph target.");
            }
            foreach (SkinnedMeshRenderer surface in surfaces)
            {
                // Retain the same named PBR materials as the compatible Phase 01 shell.
                var materials = surface.sharedMaterials.Select(material =>
                    AssetDatabase.LoadAssetAtPath<Material>($"{Materials}/Stage_02/{material.name}.mat") ?? material).ToArray();
                surface.sharedMaterials = materials;
                PrefabUtility.RecordPrefabInstancePropertyModifications(surface);
            }

            var axis = NewChild(root.transform, "Growth axis").AddComponent<GrowthAxis>();
            SetReferences(axis,
                ("rootMaterial", RequireAsset<Material>($"{Materials}/Stage_04/Mung_Root_Ivory.mat")),
                ("hypocotylMaterial", RequireAsset<Material>($"{Materials}/Stage_04/Mung_Hypocotyl_Cream.mat")));

            var canopy = NewChild(root.transform, "Canopy").AddComponent<GrowthCanopy>();
            Transform leftLeaf = ReusePart(sprout, canopy.transform, "Cotyledon_Left");
            Transform rightLeaf = ReusePart(sprout, canopy.transform, "Cotyledon_Right");
            Transform leftPeel = ReusePart(sprout, canopy.transform, "Seed_Coat_Left");
            Transform rightPeel = ReusePart(sprout, canopy.transform, "Seed_Coat_Right");
            SetReferences(canopy, ("leftLeaf", leftLeaf), ("rightLeaf", rightLeaf), ("leftPeel", leftPeel), ("rightPeel", rightPeel));

            SetReferences(timeline, ("axis", axis), ("canopy", canopy), ("seed", seedAnchor.transform));
            var settings = new SerializedObject(timeline);
            SerializedProperty seedSurfaces = settings.FindProperty("seedSurfaces");
            seedSurfaces.arraySize = surfaces.Length;
            for (int index = 0; index < surfaces.Length; index++)
                seedSurfaces.GetArrayElementAtIndex(index).objectReferenceValue = surfaces[index];
            settings.ApplyModifiedPropertiesWithoutUndo();

            var result = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            return result != null ? result : throw new InvalidOperationException("Could not save the animation prefab.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scratch);
        }
    }

    private static Transform ReusePart(GameObject sprout, Transform parent, string name)
    {
        var source = sprout.GetComponentsInChildren<MeshFilter>(true).Single(part => part.name == name);
        var copy = NewChild(parent, name);
        copy.transform.localPosition = sprout.transform.InverseTransformPoint(source.transform.position);
        copy.transform.localRotation = Quaternion.Inverse(sprout.transform.rotation) * source.transform.rotation;
        copy.transform.localScale = source.transform.lossyScale;
        copy.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
        copy.AddComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
        copy.SetActive(false);
        return copy.transform;
    }

    private static void BuildScene(GameObject prefab)
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            return;

        Scene old = SceneManager.GetActiveScene();
        scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.48f, 0.52f, 0.50f);
            var specimen = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)).GetComponent<GrowthTimeline>();
            var cameraObject = new GameObject("Animation Preview Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 0.010f;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 2f;
            camera.allowHDR = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.092f, 0.122f, 0.117f);
            var focus = new Vector3(0f, 0.0035f, 0f);
            cameraObject.transform.position = focus + new Vector3(0.65f, 0.64f, 1f).normalized * 0.24f;
            cameraObject.transform.LookAt(focus);
            SetReferences(cameraObject.AddComponent<GrowthPreviewCamera>(), ("specimen", specimen));

            StudioLight("Key", new Vector3(37f, 153f, 0f), new Color(1f, 0.94f, 0.86f), 1.25f);
            StudioLight("Fill", new Vector3(24f, -119f, 0f), new Color(0.83f, 0.93f, 1f), 0.55f);
            StudioLight("Rim", new Vector3(42f, -12f, 0f), new Color(1f, 0.98f, 0.90f), 0.66f);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save the animation preview scene.");
        }
        finally
        {
            SceneManager.SetActiveScene(old);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void StudioLight(string name, Vector3 angles, Color tint, float intensity)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(angles);
        light.color = tint;
        light.intensity = intensity;
    }

    private static GameObject NewChild(Transform parent, string name)
    {
        var child = new GameObject(name);
        child.transform.SetParent(parent, false);
        return child;
    }

    private static T RequireAsset<T>(string path) where T : Object =>
        AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"Missing asset at {path}");

    private static string[] BlendShapes(Mesh mesh) =>
        Enumerable.Range(0, mesh.blendShapeCount).Select(mesh.GetBlendShapeName).ToArray();

    private static void SetReferences(Object target, params (string property, Object value)[] references)
    {
        var serialized = new SerializedObject(target);
        foreach (var entry in references)
        {
            SerializedProperty property = serialized.FindProperty(entry.property);
            if (property == null)
                throw new InvalidOperationException($"{target.GetType().Name} has no serialized property {entry.property}.");
            property.objectReferenceValue = entry.value;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static object PlaybackState()
    {
        GrowthTimeline timeline = RuntimeTimeline();
        return new { seconds = timeline.CurrentTime, playing = timeline.IsPlaying, editorPlaying = Application.isPlaying };
    }

    public static object FrameAt(float seconds)
    {
        GrowthTimeline timeline = RuntimeTimeline();
        timeline.Pause();
        timeline.Sample(seconds);
        Object.FindAnyObjectByType<GrowthPreviewCamera>()?.FrameSpecimen();
        return PlaybackState();
    }

    public static object ValidatePlayback()
    {
        GrowthTimeline timeline = RuntimeTimeline();
        timeline.Pause();
        GrowthAxis axis = timeline.GetComponentInChildren<GrowthAxis>();
        GrowthCanopy canopy = timeline.GetComponentInChildren<GrowthCanopy>();
        var coat = timeline.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(surface => surface.name == "Seed_Coat_Left");
        var milestones = new List<object>();
        foreach (float time in new[] { 0f, 3f, 5f, 7.5f, 10f, 15f, 20f, 25f, 30f })
        {
            timeline.Sample(time);
            milestones.Add(new
            {
                time,
                primaryMm = axis.PrimaryRootLength * 1000f,
                hypocotylMm = axis.HypocotylLength * 1000f,
                lateral = axis.VisibleLateralRoots,
                opening = canopy.LeafExpansion,
                hydrated = coat.GetBlendShapeWeight(coat.sharedMesh.GetBlendShapeIndex("Hydrate")),
                crack = coat.GetBlendShapeWeight(coat.sharedMesh.GetBlendShapeIndex("Crack"))
            });
        }

        timeline.Sample(5f);
        Require(axis.PrimaryRootLength < 0.0001f, "The radicle appears before its start time.");
        timeline.Sample(10f);
        float radicle = axis.PrimaryRootLength;
        Require(radicle > 0.002f, "The radicle did not emerge.");
        timeline.Sample(20f);
        Require(axis.PrimaryRootLength > radicle + 0.008f && axis.VisibleLateralRoots >= 2, "The primary root or lateral roots did not develop.");
        timeline.Sample(30f);
        Require(axis.HypocotylLength > 0.04f && axis.VisibleLateralRoots == 4 && canopy.LeafExpansion > 0.99f,
            "The full sprout did not reach its final pose.");
        Require(!coat.gameObject.activeInHierarchy, "The early seed remains visible in the final sprout.");

        timeline.Sample(17.625f);
        Vector3 expectedTip = axis.RootTipPosition;
        Vector3 expectedCrown = axis.CrownPosition;
        timeline.Sample(30f);
        timeline.Sample(0f);
        timeline.Sample(17.625f);
        Require(expectedTip == axis.RootTipPosition && expectedCrown == axis.CrownPosition && coat.gameObject.activeInHierarchy,
            "Out-of-order sampling produced a different pose.");

        float largestTipStep = 0f;
        float largestCrownStep = 0f;
        timeline.Sample(0f);
        Vector3 tip = axis.RootTipPosition;
        Vector3 crown = axis.CrownPosition;
        for (int index = 1; index <= 300; index++)
        {
            timeline.Sample(index * 0.1f);
            float tipStep = Vector3.Distance(tip, axis.RootTipPosition);
            float crownStep = Vector3.Distance(crown, axis.CrownPosition);
            Require(float.IsFinite(tipStep) && float.IsFinite(crownStep), "An animation sample was non-finite.");
            largestTipStep = Mathf.Max(largestTipStep, tipStep);
            largestCrownStep = Mathf.Max(largestCrownStep, crownStep);
            tip = axis.RootTipPosition;
            crown = axis.CrownPosition;
        }
        Require(largestTipStep < 0.006f && largestCrownStep < 0.006f, "A discontinuity exceeded 6 mm per tenth of a second.");
        return new { milestones, randomAccess = true, samples = 301, largestTipStepMm = 1000f * largestTipStep, largestCrownStepMm = 1000f * largestCrownStep };
    }

    private static GrowthTimeline RuntimeTimeline() => Application.isPlaying
        ? Object.FindAnyObjectByType<GrowthTimeline>() ?? throw new InvalidOperationException("The animation prefab is missing from the loaded scene.")
        : throw new InvalidOperationException("Start Play Mode in the animation preview before sampling runtime.");

    private static void Require(bool result, string message)
    {
        if (!result)
            throw new InvalidOperationException(message);
    }
}
