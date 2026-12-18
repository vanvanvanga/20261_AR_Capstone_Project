using UnityEditor;

/// <summary>Unified QA audit entry point delegating to BuildPlantGrowthUI.VerifyAll().</summary>
public static class VerifyPhase5UI
{
    [MenuItem("PlantGrowth/UI/Phase 5 - Run Full UI QA Audit")]
    public static void RunFullAudit()
    {
        BuildPlantGrowthUI.VerifyAll();
    }
}
