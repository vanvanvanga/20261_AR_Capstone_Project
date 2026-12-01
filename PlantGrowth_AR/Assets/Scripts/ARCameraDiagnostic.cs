
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.Rendering;

public class ARCameraDiagnostic : MonoBehaviour
{
    public ARCameraManager arCamera;

    [SerializeField] private bool showDebugHud = false;

    private int frameCount = 0;

    private void Awake()
    {
        if (arCamera == null)
            
                arCamera = FindAnyObjectByType<ARCameraManager>();

    }

    private void OnEnable()
    {
        if (arCamera != null)
            arCamera.frameReceived += OnCameraFrame;
    }

    private void OnDisable()
    {
        if (arCamera != null)
            arCamera.frameReceived -= OnCameraFrame;
    }

    private void OnCameraFrame(ARCameraFrameEventArgs args)
    {
        frameCount++;
    }

    private void OnGUI()
    {
        if (!showDebugHud)
            return;

        GUI.skin.label.fontSize = 28;
        GUI.skin.label.normal.textColor = Color.red;

        GUI.Box(new Rect(10, 20, Screen.width - 20, 190), "");

        GUI.Label(new Rect(20, 35, Screen.width - 40, 50),
            "AR State: " + ARSession.state);

        GUI.Label(new Rect(20, 90, Screen.width - 40, 50),
            "Camera Frames: " + frameCount);

        string pipeline = GraphicsSettings.currentRenderPipeline != null
            ? GraphicsSettings.currentRenderPipeline.name
            : "Built-in / None";

        GUI.Label(new Rect(20, 145, Screen.width - 40, 50),
            "Pipeline: " + pipeline);
    }
}
