using UnityEngine;
using System.Runtime.InteropServices;

/// <summary>
/// Automatically locks the build to butter-smooth frame pacing for ShadowPlay capture.
/// Forces Exclusive Fullscreen at 1080p60 — bypasses DWM compositor for perfect frame delivery.
/// No need to add this to a GameObject — it runs automatically on startup.
/// </summary>
public static class CaptureFrameLock
{
    // Windows multimedia timer — sets Sleep() precision to 1ms instead of 15.6ms
    [DllImport("winmm.dll", EntryPoint = "timeBeginPeriod")]
    static extern uint TimeBeginPeriod(uint uMilliseconds);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplyCaptureLock()
    {
        // In Editor, let Unity Recorder handle timing (it uses Time.captureFramerate)
        if (Application.isEditor)
        {
            Debug.Log("[CaptureFrameLock] Editor detected — skipping (Unity Recorder controls timing)");
            return;
        }

        // Set Windows timer resolution to 1ms (prevents Sleep() granularity judder)
        TimeBeginPeriod(1);

        // Force Exclusive Fullscreen at 1080p — bypasses DWM compositor entirely.
        // DWM (Desktop Window Manager) adds its own frame buffering that causes
        // judder in ShadowPlay/NVFBC captures. Exclusive fullscreen = GPU presents
        // directly to the display, with VSync handled by the driver.
        Screen.SetResolution(1920, 1080, FullScreenMode.ExclusiveFullScreen, 60);

        // VSync ON — hardware-timed frame pacing at 59.95/60Hz
        QualitySettings.vSyncCount = 1;

        // Don't use software frame limiter (VSync handles pacing)
        Application.targetFrameRate = -1;

        // Allow 2 frames of render-ahead for smoother GPU frame delivery
        QualitySettings.maxQueuedFrames = 2;

        // Stable fixed timestep
        Time.fixedDeltaTime = 1f / 60f;

        // Force the highest quality level (Ultra = index 5)
        if (QualitySettings.GetQualityLevel() != 5)
            QualitySettings.SetQualityLevel(5, true);

        Debug.Log("[CaptureFrameLock] Exclusive Fullscreen 1920x1080@60, VSync ON, maxQueuedFrames=2, Quality=Ultra");
    }
}
