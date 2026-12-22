using PlantGrowth.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>One-click Editor menu that enters Play Mode (if needed) and runs Phase7PlayModeRegressionRunner.</summary>
public static class Phase7PlayModeLauncher
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";

    [MenuItem("PlantGrowth/UI/Phase 7 - Run Play Mode Regressions", priority = 703)]
    public static void LaunchRegressions()
    {
        if (EditorApplication.isPlaying)
        {
            Phase7PlayModeRegressionRunner.Launch();
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (EditorSceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        EditorPrefs.SetBool(Phase7PlayModeRegressionRunner.EditorPrefAutoRunKey, true);
        EditorApplication.isPlaying = true;
    }
}