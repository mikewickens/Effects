using UnityEngine;

/// <summary>
/// Press F8 to toggle between VSync capture mode (smooth) and uncapped (testing).
/// Auto-creates itself — no need to add to a GameObject manually.
/// </summary>
public class CaptureToggle : MonoBehaviour
{
    bool _captureOn = true; // starts ON because CaptureFrameLock already applied

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        var go = new GameObject("[CaptureToggle]");
        go.AddComponent<CaptureToggle>();
        DontDestroyOnLoad(go);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F8))
        {
            _captureOn = !_captureOn;

            if (_captureOn)
            {
                // Smooth capture: VSync hardware pacing
                QualitySettings.vSyncCount = 1;
                Application.targetFrameRate = -1;
                QualitySettings.maxQueuedFrames = 2;
            }
            else
            {
                // Uncapped for testing
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
            }

            Debug.Log("Capture mode: " + (_captureOn ? "ON (VSync hardware pacing)" : "OFF (uncapped)"));
        }
    }
}
