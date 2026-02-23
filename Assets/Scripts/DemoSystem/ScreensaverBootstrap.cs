using UnityEngine;
using System;

namespace DemoSystem
{
    /// <summary>
    /// Windows screensaver bootstrap for the Juggler scene.
    /// 
    /// Attach to a GameObject in the Juggler scene (e.g. Main Camera).
    /// Handles /s (fullscreen), /p (preview), /c (config) command-line args.
    /// Exits on any mouse movement or key press while in screensaver mode.
    /// 
    /// Build as Windows Standalone, rename .exe → .scr, copy to System32.
    /// </summary>
    public class ScreensaverBootstrap : MonoBehaviour
    {
        [Header("Screensaver Settings")]
        [Tooltip("Enable screensaver behavior (auto-detected from command line when built)")]
        public bool forceScreensaverMode = false;

        [Tooltip("Mouse movement threshold in pixels before exit")]
        public float mouseMoveThreshold = 5f;

        [Tooltip("Seconds to ignore input after launch (prevents instant exit)")]
        public float inputGracePeriod = 1.5f;

        [Tooltip("Target frame rate for preview mode (/p)")]
        public int previewFrameRate = 30;

        [Tooltip("Target frame rate for fullscreen mode (/s)")]
        public int fullscreenFrameRate = 60;

        [Tooltip("Auto-activate the Effect2 juggler GameObject on start")]
        public bool autoActivateJuggler = true;

        private enum ScreensaverMode { None, Fullscreen, Preview, Config }

        private ScreensaverMode _mode = ScreensaverMode.None;
        private Vector3 _initialMousePos;
        private bool _mouseInitialized = false;
        private float _launchTime;

        void Awake()
        {
            _launchTime = Time.realtimeSinceStartup;
            _mode = ParseCommandLine();

            if (forceScreensaverMode && _mode == ScreensaverMode.None)
                _mode = ScreensaverMode.Fullscreen;

            switch (_mode)
            {
                case ScreensaverMode.Fullscreen:
                    SetupFullscreen();
                    break;

                case ScreensaverMode.Preview:
                    SetupPreview();
                    break;

                case ScreensaverMode.Config:
                    // No config dialog — just quit
                    Debug.Log("[ScreensaverBootstrap] /c config mode — no settings, exiting.");
                    Application.Quit();
                    return;

                case ScreensaverMode.None:
                    // Not running as screensaver, do nothing special
                    break;
            }

            if (autoActivateJuggler)
                ActivateJugglerScene();
        }

        void Update()
        {
            if (_mode == ScreensaverMode.None)
                return;

            // Grace period — ignore input right after launch
            if (Time.realtimeSinceStartup - _launchTime < inputGracePeriod)
            {
                // Keep updating initial mouse pos during grace period
                _initialMousePos = Input.mousePosition;
                _mouseInitialized = true;
                return;
            }

            if (!_mouseInitialized)
            {
                _initialMousePos = Input.mousePosition;
                _mouseInitialized = true;
                return;
            }

            // Exit on any key press
            if (Input.anyKeyDown)
            {
                Debug.Log("[ScreensaverBootstrap] Key press detected — exiting.");
                Application.Quit();
                return;
            }

            // Exit on mouse movement beyond threshold
            float mouseDelta = Vector3.Distance(Input.mousePosition, _initialMousePos);
            if (mouseDelta > mouseMoveThreshold)
            {
                Debug.Log($"[ScreensaverBootstrap] Mouse moved {mouseDelta:F1}px — exiting.");
                Application.Quit();
                return;
            }
        }

        private ScreensaverMode ParseCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i].ToLowerInvariant();

                if (arg.StartsWith("/s") || arg == "-s")
                    return ScreensaverMode.Fullscreen;

                if (arg.StartsWith("/p") || arg == "-p")
                    return ScreensaverMode.Preview;

                if (arg.StartsWith("/c") || arg == "-c")
                    return ScreensaverMode.Config;
            }

            return ScreensaverMode.None;
        }

        private void SetupFullscreen()
        {
            Debug.Log("[ScreensaverBootstrap] Starting in fullscreen screensaver mode.");
            Screen.fullScreen = true;
            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Confined;
            Application.targetFrameRate = fullscreenFrameRate;
            QualitySettings.vSyncCount = 1;
        }

        private void SetupPreview()
        {
            Debug.Log("[ScreensaverBootstrap] Starting in preview mode.");
            Screen.SetResolution(320, 240, false);
            Application.targetFrameRate = previewFrameRate;
            QualitySettings.vSyncCount = 0;
            Cursor.visible = true;
        }

        /// <summary>
        /// Finds and activates the Effect2 juggler GameObject so the scene renders.
        /// Works whether Effect2 is a child of this object, a sibling, or anywhere in the scene.
        /// </summary>
        private void ActivateJugglerScene()
        {
            // Strategy 1: Look for the Effect2 component anywhere (including inactive)
            var effect2 = FindEffect2InScene();
            if (effect2 != null)
            {
                effect2.gameObject.SetActive(true);
                Debug.Log("[ScreensaverBootstrap] Activated Effect2 juggler scene.");
                return;
            }

            // Strategy 2: Find JugglerHD directly
            var juggler = FindObjectOfType<JugglerHD>(true);
            if (juggler != null)
            {
                juggler.gameObject.SetActive(true);
                // Also activate parent chain
                Transform t = juggler.transform.parent;
                while (t != null)
                {
                    t.gameObject.SetActive(true);
                    t = t.parent;
                }
                Debug.Log("[ScreensaverBootstrap] Activated JugglerHD directly.");
                return;
            }

            Debug.LogWarning("[ScreensaverBootstrap] Could not find Effect2 or JugglerHD to activate.");
        }

        /// <summary>
        /// Searches all root GameObjects (including inactive) for an Effect2 IDemoScene.
        /// Unity's FindObjectOfType with includeInactive doesn't search inactive root objects
        /// in all Unity versions, so we manually traverse.
        /// </summary>
        private MonoBehaviour FindEffect2InScene()
        {
            // Try the fast path first
            foreach (var scene in GetAllIDemoScenes())
            {
                if (scene.SceneId == "effect2")
                    return scene as MonoBehaviour;
            }

            // Fallback: search by GameObject name
            var roots = gameObject.scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                var match = FindInHierarchy(root.transform, "Effect2");
                if (match != null)
                    return match.GetComponent<MonoBehaviour>();
            }

            return null;
        }

        private System.Collections.Generic.List<IDemoScene> GetAllIDemoScenes()
        {
            var result = new System.Collections.Generic.List<IDemoScene>();
            var roots = gameObject.scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                result.AddRange(root.GetComponentsInChildren<IDemoScene>(true));
            }
            return result;
        }

        private Transform FindInHierarchy(Transform parent, string name)
        {
            if (parent.name == name) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindInHierarchy(parent.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
