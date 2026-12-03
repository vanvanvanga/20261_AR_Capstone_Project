using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Runs on demand through Unity Pipeline, outside the project's compiled assemblies.
public static class IntegratePlantGrowth
{
    private const string Models = "Assets/Models/PlantGrowth";
    private const string Materials = "Assets/Materials/PlantGrowth";
    private const string Prefabs = "Assets/Prefabs/PlantGrowth";
    private const string Anchor = "Assets/Prefabs/BeanAnchor.prefab";
    private const string Backup = Prefabs + "/BeanAnchor_PrePhase01.prefab";
    private const string Preview = "Assets/Scenes/Main/PlantGrowth_Models_Preview.unity";

    private static readonly string[] StageNames =
    {
        "Stage_01_Seed", "Stage_02_Radicle", "Stage_03_Root", "Stage_04_Sprout"
    };

    public static object ImportStages()
    {
        string[] glbs = StageNames.Select(name => $"{Models}/{name.Substring(0, 8)}/{name}.glb").ToArray();
        foreach (string path in glbs)
        {
            if (!System.IO.File.Exists(path))
                throw new InvalidOperationException($"Missing GLB: {path}");
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        EnsureFolder(Materials);
        var measurements = new List<object>();
        Scene scratch = EditorSceneManager.NewPreviewScene();
        try
        {
            for (int index = 0; index < StageNames.Length; index++)
            {
                string stageName = StageNames[index];
                GameObject imported = RequirePrefab(glbs[index]);
                var stage = new GameObject(stageName);
                SceneManager.MoveGameObjectToScene(stage, scratch);
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(imported, stage.transform);
                visual.name = "Visual";
                Geometry geometry = Measure(stage);
                if (geometry.Triangles == 0 || geometry.InvalidNormals != 0)
                    throw new InvalidOperationException($"Invalid imported geometry in {stageName}: {geometry.InvalidNormals} invalid normal(s).");

                StoreMaterials(visual, $"{Materials}/{stageName.Substring(0, 8)}");
                string prefabPath = StagePrefab(stageName);
                if (PrefabUtility.SaveAsPrefabAsset(stage, prefabPath) == null)
                    throw new InvalidOperationException($"Could not save {prefabPath}.");
                measurements.Add(Describe(RequirePrefab(prefabPath)));
                Object.DestroyImmediate(stage);
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scratch);
        }
        return measurements;
    }

    public static object BuildPreview()
    {
        var stageAssets = StageNames.Select(name => RequirePrefab(StagePrefab(name))).ToArray();
        var stageGeometry = stageAssets.Select(Measure).ToArray();
        Quaternion displayYaw = Quaternion.Euler(0f, 36f, 0f);
        float maxWidth = stageGeometry.Max(geometry => geometry.Bounds.size.x * 0.81f + geometry.Bounds.size.z * 0.59f);
        float pitch = Mathf.Max(0.052f, maxWidth + 0.009f);
        float maxHeight = stageGeometry.Max(geometry => geometry.Bounds.size.y);
        float maxDepth = stageGeometry.Max(geometry => geometry.Bounds.size.z);
        float labelDepth = -Mathf.Max(0.029f, maxDepth / 2f + 0.013f);
        Scene previous = SceneManager.GetActiveScene();
        Scene scene = SceneManager.GetSceneByPath(Preview);
        bool wasOpen = scene.isLoaded;
        if (!wasOpen)
            scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Preview) == null
                ? EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive)
                : EditorSceneManager.OpenScene(Preview, OpenSceneMode.Additive);
        if (scene.isDirty)
            throw new InvalidOperationException("Save the current preview changes before arranging the models.");
        SceneManager.SetActiveScene(scene);
        try
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.48f, 0.52f, 0.50f);
            var existingRoots = scene.GetRootGameObjects().ToDictionary(root => root.name);
            GameObject ExhibitRoot(string name) => existingRoots.TryGetValue(name, out GameObject existing) ? existing : new GameObject(name);
            var exhibit = ExhibitRoot("Models - same physical scale");
            var labels = ExhibitRoot("Stage labels");
            var lights = ExhibitRoot("Studio lighting");
            var cameraObject = ExhibitRoot("Preview Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>() ?? cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.092f, 0.122f, 0.117f);
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(pitch * 2.22f / (16f / 9f), maxHeight * 0.64f + 0.018f);
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 5f;
            camera.allowHDR = false;
            Vector3 target = new Vector3(0f, maxHeight * 0.38f, 0f);
            cameraObject.transform.position = target + new Vector3(0f, 0.235f, -0.34f);
            cameraObject.transform.LookAt(target);

            SetLight(lights.transform, "Key", new Vector3(43f, -34f, 0f), new Color(1f, 0.94f, 0.83f), 1.2f);
            SetLight(lights.transform, "Fill", new Vector3(19f, 37f, 0f), new Color(0.81f, 0.91f, 1f), 0.48f);
            SetLight(lights.transform, "Rim", new Vector3(25f, 157f, 0f), new Color(1f, 0.97f, 0.88f), 0.58f);

            string[] labelsByStage = { "01  SEED", "02  RADICLE", "03  ROOT", "04  SPROUT" };
            for (int index = 0; index < stageAssets.Length; index++)
            {
                var stage = exhibit.transform.Find(StageNames[index])?.gameObject ??
                    (GameObject)PrefabUtility.InstantiatePrefab(stageAssets[index], exhibit.transform);
                Bounds bounds = stageGeometry[index].Bounds;
                float positionX = (index - 1.5f) * pitch;
                Vector3 rotatedCenter = displayYaw * bounds.center;
                stage.transform.localRotation = displayYaw;
                stage.transform.localPosition = new Vector3(positionX - rotatedCenter.x, -bounds.min.y, -rotatedCenter.z);
                var label = labels.transform.Find(labelsByStage[index])?.gameObject ?? new GameObject(labelsByStage[index]);
                label.transform.SetParent(labels.transform, false);
                label.transform.position = new Vector3(positionX, -0.01f, labelDepth);
                label.transform.rotation = cameraObject.transform.rotation;
                var text = label.GetComponent<TextMesh>() ?? label.AddComponent<TextMesh>();
                text.text = labelsByStage[index];
                text.anchor = TextAnchor.MiddleCenter;
                text.alignment = TextAlignment.Center;
                text.fontSize = 56;
                text.characterSize = 0.00088f;
                text.color = new Color(0.89f, 0.93f, 0.89f);
            }

            if (!EditorSceneManager.SaveScene(scene, Preview))
                throw new InvalidOperationException($"Could not save {Preview}.");
        }
        finally
        {
            if (previous != scene)
                SceneManager.SetActiveScene(previous);
            if (!wasOpen)
                EditorSceneManager.CloseScene(scene, true);
        }
        return new { previewPath = Preview, spacingMeters = pitch, comparisonScale = 1 };
    }

    public static object InstallAnchor()
    {
        GameObject savedBackup = RequirePrefab(Backup);
        if (savedBackup.transform.Find("BeanModel/Stage_04_Sprout/Root_Short") == null)
            throw new InvalidOperationException("The pre-Phase-01 backup is missing the original stage geometry.");
        var stages = StageNames.Select(name => RequirePrefab(StagePrefab(name))).ToArray();
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Preview) == null)
            throw new InvalidOperationException("Save and inspect the preview scene before installing the stages.");

        GameObject anchor = PrefabUtility.LoadPrefabContents(Anchor);
        try
        {
            Transform model = anchor.transform.Find("BeanModel");
            if (model == null)
                throw new InvalidOperationException("BeanAnchor/BeanModel no longer exists.");
            Transform[] stageRoots = StageNames.Select(name => model.Find(name)).ToArray();
            if (stageRoots.Any(stage => stage == null))
                throw new InvalidOperationException("An original stage root is missing.");

            for (int index = 0; index < stageRoots.Length; index++)
            {
                Transform stage = stageRoots[index];
                foreach (Transform child in stage.Cast<Transform>().ToArray())
                    Object.DestroyImmediate(child.gameObject);
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(stages[index], stage);
                visual.name = "Stage Model";
                stage.gameObject.SetActive(index == 0);
            }
            if (PrefabUtility.SaveAsPrefabAsset(anchor, Anchor) == null)
                throw new InvalidOperationException($"Failed to save {Anchor}.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(anchor);
        }
        return Verify();
    }

    public static object Verify()
    {
        GameObject anchor = RequirePrefab(Anchor);
        Transform bean = anchor.transform.Find("BeanModel");
        if (bean == null)
            throw new InvalidOperationException("Could not read BeanModel in BeanAnchor.");

        var liveStages = new List<object>();
        for (int index = 0; index < StageNames.Length; index++)
        {
            string name = StageNames[index];
            Transform stage = bean.Find(name);
            if (stage == null || stage.gameObject.activeSelf != (index == 0) || stage.childCount != 1)
                throw new InvalidOperationException($"Unexpected hierarchy or active state for {name}.");
            GameObject instance = stage.GetChild(0).gameObject;
            Transform placement = instance.transform;
            if (placement.localPosition != Vector3.zero || placement.localRotation != Quaternion.identity || placement.localScale != Vector3.one)
                throw new InvalidOperationException($"The model is no longer at the marker-aligned stage origin: {name}.");
            var origin = PrefabUtility.GetCorrespondingObjectFromSource(instance);
            if (AssetDatabase.GetAssetPath(origin) != StagePrefab(name))
                throw new InvalidOperationException($"{name} does not reference its own prefab.");
            liveStages.Add(new { stage = name, active = stage.gameObject.activeSelf, prefab = StagePrefab(name) });
        }

        var tracker = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include)
            .Single(component => component != null && component.GetType().Name == "BeanImageTracker");
        var trackerPrefab = new SerializedObject(tracker).FindProperty("cubePrefab").objectReferenceValue;
        if (trackerPrefab != anchor)
            throw new InvalidOperationException("The existing Scene tracker no longer addresses BeanAnchor.");
        if (EditorBuildSettings.scenes.Any(scene => scene.path == Preview))
            throw new InvalidOperationException("The preview must stay out of the Build scene list.");

        return new
        {
            anchor = Anchor,
            rootPosition = XYZ(anchor.transform.localPosition),
            rootRotation = XYZ(anchor.transform.localEulerAngles),
            rootScale = XYZ(anchor.transform.localScale),
            trackerPath = AssetDatabase.GetAssetPath(trackerPrefab),
            liveStages,
            models = StageNames.Select(name => Describe(RequirePrefab(StagePrefab(name)))).ToArray(),
            buildScenes = EditorBuildSettings.scenes.Select(scene => new { scene.path, scene.enabled }).ToArray()
        };
    }

    private static void SetLight(Transform parent, string name, Vector3 angles, Color color, float intensity)
    {
        var source = parent.Find(name)?.gameObject ?? new GameObject(name);
        source.transform.SetParent(parent, false);
        source.transform.rotation = Quaternion.Euler(angles);
        var light = source.GetComponent<Light>() ?? source.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = intensity;
        light.color = color;
        light.shadows = LightShadows.None;
    }

    private static string StagePrefab(string name) => $"{Prefabs}/{name}.prefab";

    private static GameObject RequirePrefab(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        return prefab != null ? prefab : throw new InvalidOperationException($"Could not load model or prefab: {path}");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        int slash = path.LastIndexOf('/');
        string parent = path.Substring(0, slash);
        EnsureFolder(parent);
        if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, path.Substring(slash + 1))))
            throw new InvalidOperationException($"Could not create {path}.");
    }

    private static void StoreMaterials(GameObject visual, string folder)
    {
        var materialMap = new Dictionary<Material, Material>();
        EnsureFolder(folder);
        foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            for (int index = 0; index < materials.Length; index++)
            {
                Material imported = materials[index];
                if (imported == null || imported.shader == null || !imported.shader.isSupported ||
                    imported.shader.name == "Hidden/InternalErrorShader")
                    throw new InvalidOperationException($"Unsupported glTF material in {renderer.name}.");
                if (!materialMap.TryGetValue(imported, out Material reusable))
                {
                    string name = new string(imported.name.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_').ToArray());
                    string path = $"{folder}/{name}.mat";
                    reusable = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (reusable == null)
                    {
                        reusable = new Material(imported) { name = name };
                        AssetDatabase.CreateAsset(reusable, path);
                    }
                    else
                    {
                        reusable.shader = imported.shader;
                        reusable.CopyPropertiesFromMaterial(imported);
                        EditorUtility.SetDirty(reusable);
                        AssetDatabase.SaveAssetIfDirty(reusable);
                    }
                    materialMap.Add(imported, reusable);
                }
                materials[index] = reusable;
            }
            renderer.sharedMaterials = materials;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
    }

    private sealed class Geometry
    {
        public Bounds Bounds;
        public long Triangles;
        public int InvalidNormals;
        public int MeshCount;
    }

    private static Geometry Measure(GameObject root)
    {
        var result = new Geometry();
        bool hasVertex = false;
        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = filter.sharedMesh;
            if (mesh == null)
                throw new InvalidOperationException($"Mesh Filter {filter.name} has no mesh.");
            result.MeshCount++;
            Matrix4x4 local = root.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            foreach (Vector3 position in mesh.vertices)
            {
                Vector3 point = local.MultiplyPoint3x4(position);
                if (hasVertex)
                    result.Bounds.Encapsulate(point);
                else
                {
                    result.Bounds = new Bounds(point, Vector3.zero);
                    hasVertex = true;
                }
            }
            Vector3[] normals = mesh.normals;
            result.InvalidNormals += Math.Abs(mesh.vertexCount - normals.Length) +
                normals.Count(normal => !float.IsFinite(normal.sqrMagnitude) || normal.sqrMagnitude < 0.5f);
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                if (mesh.GetTopology(submesh) != MeshTopology.Triangles)
                    throw new InvalidOperationException($"Non-triangle topology in {filter.name}.");
                result.Triangles += mesh.GetIndexCount(submesh) / 3;
            }
        }
        return result;
    }

    private static object Describe(GameObject prefab)
    {
        Geometry geometry = Measure(prefab);
        return new
        {
            name = prefab.name,
            minMeters = XYZ(geometry.Bounds.min),
            maxMeters = XYZ(geometry.Bounds.max),
            sizeMeters = XYZ(geometry.Bounds.size),
            triangles = geometry.Triangles,
            meshCount = geometry.MeshCount,
            invalidNormals = geometry.InvalidNormals,
            hierarchy = prefab.GetComponentsInChildren<Transform>(true)
                .Select(node => AnimationUtility.CalculateTransformPath(node, prefab.transform))
                .Where(path => path.Length != 0).ToArray(),
            materials = prefab.GetComponentsInChildren<Renderer>(true).SelectMany(renderer => renderer.sharedMaterials)
                .Distinct().Select(material => new
                {
                    material.name,
                    shader = material.shader.name,
                    supported = material.shader.isSupported,
                    asset = AssetDatabase.GetAssetPath(material),
                    colors = Enumerable.Range(0, material.shader.GetPropertyCount())
                        .Where(index => material.shader.GetPropertyType(index) == ShaderPropertyType.Color)
                        .Select(index => material.shader.GetPropertyName(index))
                        .Select(key => new { key, rgba = RGBA(material.GetColor(key)) }).ToArray(),
                    textures = material.GetTexturePropertyNames().Where(key => material.GetTexture(key) != null)
                        .Select(key => new { key, texture = material.GetTexture(key).name }).ToArray()
                }).ToArray(),
            meshPivotsMeters = prefab.GetComponentsInChildren<MeshFilter>(true).Select(filter => new
            {
                objectName = filter.name,
                position = XYZ(prefab.transform.InverseTransformPoint(filter.transform.position)),
                vertices = filter.sharedMesh.vertexCount
            }).ToArray()
        };
    }

    private static float[] XYZ(Vector3 value) => new[] { value.x, value.y, value.z };
    private static float[] RGBA(Color value) => new[] { value.r, value.g, value.b, value.a };
}
