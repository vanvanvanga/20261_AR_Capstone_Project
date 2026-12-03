using System;
using PlantGrowth;
using UnityEditor;
using UnityEngine;

// Preserves the existing BeanAnchor asset and uses the tested animation as a nested prefab.
public static class IntegratePlantGrowthAR
{
    private const string AnchorPath = "Assets/Prefabs/BeanAnchor.prefab";
    private const string AnchorGuid = "ec6b66e9a2351e848a8f17d3996cb030";
    private const string AnimationPath = "Assets/Prefabs/PlantGrowth/PlantGrowth_Animation.prefab";

    private static readonly string[] StaticStages =
    {
        "Stage_01_Seed", "Stage_02_Radicle", "Stage_03_Root", "Stage_04_Sprout"
    };

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.AssetPathToGUID(AnchorPath) != AnchorGuid)
            throw new InvalidOperationException("Use Edit Mode with the original BeanAnchor prefab.");

        var animation = AssetDatabase.LoadAssetAtPath<GameObject>(AnimationPath);
        if (animation == null)
            throw new InvalidOperationException("Phase 02 animation prefab is required.");

        GameObject anchor = PrefabUtility.LoadPrefabContents(AnchorPath);
        try
        {
            Transform beanModel = anchor.transform.Find("BeanModel") ?? throw new InvalidOperationException("BeanModel is missing.");
            foreach (string name in StaticStages)
                beanModel.Find(name)?.gameObject.SetActive(false);

            GameObject animated = beanModel.Find(animation.name)?.gameObject ??
                (GameObject)PrefabUtility.InstantiatePrefab(animation, beanModel);
            animated.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            animated.transform.localScale = Vector3.one;
            animated.SetActive(true);
            var timeline = animated.GetComponent<GrowthTimeline>();
            var timelineSettings = new SerializedObject(timeline);
            timelineSettings.FindProperty("playOnStart").boolValue = false;
            timelineSettings.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(timeline);

            var controller = anchor.GetComponent<PlantGrowthController>() ?? anchor.AddComponent<PlantGrowthController>();
            var controllerSettings = new SerializedObject(controller);
            controllerSettings.FindProperty("timeline").objectReferenceValue = timeline;
            controllerSettings.ApplyModifiedPropertiesWithoutUndo();

            if (PrefabUtility.SaveAsPrefabAsset(anchor, AnchorPath) == null)
                throw new InvalidOperationException("Could not save BeanAnchor.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(anchor);
        }

        var saved = AssetDatabase.LoadAssetAtPath<GameObject>(AnchorPath);
        Transform savedModel = saved.transform.Find("BeanModel");
        return new
        {
            guid = AssetDatabase.AssetPathToGUID(AnchorPath),
            localPosition = saved.transform.localPosition.ToString("F3"),
            localRotation = saved.transform.localEulerAngles.ToString("F3"),
            localScale = saved.transform.localScale.ToString("F3"),
            animation = savedModel.Find("PlantGrowth_Animation").gameObject.activeSelf,
            staticStages = Array.ConvertAll(Array.FindAll(StaticStages, name => savedModel.Find(name) != null), name =>
                new { name, active = savedModel.Find(name).gameObject.activeSelf })
        };
    }
}
