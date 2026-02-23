using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace DemoSystem
{

    [ExecuteAlways]
    public class ScenePreviewer : MonoBehaviour
    {
        [Header("Render Settings")]
        public Vector2Int renderSize = new Vector2Int(1080, 1080);

        [Header("Overlay")]
        public bool showOverlay = true;
        public int overlayFontSize = 28;

        [Header("Auto Advance")]
        public bool autoAdvance = true;
        public bool useScenePlayDuration = true;
        public float defaultAutoAdvanceSeconds = 12f;

        [Header("Audio")]
        public AudioClip demoMusic;
        public bool playMusicOnStart = true;
        [Range(0f, 1f)] public float musicVolume = 0.8f;

        [Header("Transitions")]
        [Tooltip("Duration of transitions between scenes")]
        public float transitionDuration = 0.8f;

        [Header("Scene Filtering")]
        [Tooltip("When false, only use scenes already in the hierarchy (for test scenes with fewer objects)")]
        public bool autoCreateMissingScenes = true;

        [Header("Playback Speed")]
        [Tooltip("Global scene playback speed. Applied to any scene with a public float 'speed' field.")]
        [Range(0.1f, 10f)] public float globalPlaybackSpeed = 2f;

        private List<IDemoScene> _scenes = new List<IDemoScene>();
        private int _currentIndex = 0;
        private RenderTexture _rt;
        private RenderTexture _rtNext;
        private bool _initialized = false;
        private float _autoAdvanceTimer = 0f;
        private AudioSource _audioSource;

        private bool   _transActive = false;
        private float  _transProgress = 0f;
        private int    _transFromIndex = -1;
        private int    _transCounter = 0;
        private TransitionType _transType = TransitionType.CinematicFade;
        private Material _transMat;

        private enum Verdict { Undecided, Keep, Remove }
        private Dictionary<string, Verdict> _verdicts = new Dictionary<string, Verdict>();

        private GUIStyle _overlayStyle;
        private GUIStyle _keepStyle;
        private GUIStyle _removeStyle;
        private GUIStyle _undecidedStyle;

        void OnEnable()
        {
            if (!Application.isPlaying) return;

            var dm = FindObjectOfType<DemoManager>();
            if (dm != null && dm.enabled)
            {
                dm.enabled = false;
            }

            if (demoMusic == null && dm != null)
            {
                demoMusic = dm.demoMusic;
            }

            InitRT();
            CollectScenes();
            SetupAudio();

            if (_scenes.Count > 0)
            {
                _currentIndex = 0;
                ActivateScene(_currentIndex);
                _initialized = true;
            }
            else
            {
                Debug.LogWarning("[ScenePreviewer] No IDemoScene components found!");
            }
        }

        void OnDisable()
        {
            if (_rt != null) { _rt.Release(); Destroy(_rt); _rt = null; }
            if (_rtNext != null) { _rtNext.Release(); Destroy(_rtNext); _rtNext = null; }
            if (_transMat != null) { Destroy(_transMat); _transMat = null; }
            if (_audioSource != null) { _audioSource.Stop(); }
        }

        private void SetupAudio()
        {
            if (!Application.isPlaying || !playMusicOnStart || demoMusic == null) return;

            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
            }

            _audioSource.clip = demoMusic;
            _audioSource.volume = musicVolume;
            _audioSource.loop = true;
            _audioSource.playOnAwake = false;
            _audioSource.Play();
        }

        void Update()
        {
            if (!Application.isPlaying || !_initialized) return;

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.RightArrow))
                GoNext();
            else if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.LeftArrow))
                GoPrev();
            else if (Input.GetKeyDown(KeyCode.K))
                MarkVerdict(Verdict.Keep);
            else if (Input.GetKeyDown(KeyCode.X))
                MarkVerdict(Verdict.Remove);
            else if (Input.GetKeyDown(KeyCode.P))
                PrintReport();
            else if (Input.GetKeyDown(KeyCode.R))
                ResetCurrent();

            HandleSpeedHotkeys();

            if (_transActive)
            {
                _transProgress += Time.deltaTime / Mathf.Max(transitionDuration, 0.01f);
                if (_transProgress >= 1f)
                {
                    FinishTransition();
                }
            }

            var scene = CurrentScene;
            if (scene != null)
            {
                try { scene.UpdateScene(Time.deltaTime); }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[ScenePreviewer] {scene.SceneId}.UpdateScene error: {ex.Message}");
                }
            }

            if (_transActive && _transFromIndex >= 0 && _transFromIndex != _currentIndex
                && _transFromIndex < _scenes.Count)
            {
                var fromScene = _scenes[_transFromIndex];
                if (fromScene != null)
                {
                    try { fromScene.UpdateScene(Time.deltaTime); }
                    catch (System.Exception) {  }
                }
            }

            if (autoAdvance && scene != null && !_transActive)
            {
                _autoAdvanceTimer += Time.deltaTime;
                float targetSeconds = GetSceneAdvanceDuration(scene);
                if (_autoAdvanceTimer >= targetSeconds)
                {
                    _autoAdvanceTimer = 0f;
                    GoNext();
                }
            }
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (!Application.isPlaying || !_initialized || CurrentScene == null)
            {
                Graphics.Blit(source, destination);
                return;
            }

            if (_transActive && _transFromIndex >= 0 && _transFromIndex < _scenes.Count)
            {
                var fromScene = _scenes[_transFromIndex];
                var toScene = CurrentScene;

                try { fromScene.RenderToTexture(_rt); }
                catch (System.Exception) { Graphics.Blit(source, _rt); }

                try { toScene.RenderToTexture(_rtNext); }
                catch (System.Exception) { Graphics.Blit(source, _rtNext); }

                ApplyTransition(_rt, _rtNext, destination, Mathf.Clamp01(_transProgress));
                return;
            }

            try
            {
                CurrentScene.RenderToTexture(_rt);
                Graphics.Blit(_rt, destination);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[ScenePreviewer] {CurrentScene.SceneId}.Render error: {ex.Message}");
                Graphics.Blit(source, destination);
            }
        }

        void OnGUI()
        {
            if (!Application.isPlaying || !_initialized || !showOverlay) return;

            EnsureStyles();

            var scene = CurrentScene;
            if (scene == null) return;

            string id = scene.SceneId;
            Verdict v = _verdicts.ContainsKey(id) ? _verdicts[id] : Verdict.Undecided;
            string verdictStr = v == Verdict.Keep ? "  [KEEP]" : v == Verdict.Remove ? "  [REMOVE]" : "";
            GUIStyle verdictStyle = v == Verdict.Keep ? _keepStyle : v == Verdict.Remove ? _removeStyle : _undecidedStyle;

            int keepCount = _verdicts.Values.Count(x => x == Verdict.Keep);
            int removeCount = _verdicts.Values.Count(x => x == Verdict.Remove);
            int undecided = _scenes.Count - keepCount - removeCount;

            string info = $"{_currentIndex + 1} / {_scenes.Count}  —  {scene.DisplayName}  ({id})";
            string controls = "SPACE/→ next | ←/BS prev | K keep | X remove | P report | R reset | 0..9 speed (Shift+0 = 10x)";
            string stats = $"Keep: {keepCount}   Remove: {removeCount}   Undecided: {undecided}";
            string speedInfo = $"Speed: {globalPlaybackSpeed:0.##}x";

            float pad = 10f;
            float lineH = overlayFontSize + 6f;
            float boxH = lineH * 5 + pad * 2;

            GUI.Box(new Rect(0, 0, Screen.width, boxH), "");

            GUI.Label(new Rect(pad, pad, Screen.width - pad * 2, lineH), info, _overlayStyle);

            GUI.Label(new Rect(pad, pad + lineH, Screen.width - pad * 2, lineH), verdictStr != "" ? verdictStr.Trim() : "— undecided —", verdictStyle);

            GUI.Label(new Rect(pad, pad + lineH * 2, Screen.width - pad * 2, lineH), stats, _overlayStyle);

            GUI.Label(new Rect(pad, pad + lineH * 3, Screen.width - pad * 2, lineH), controls, _overlayStyle);

            GUI.Label(new Rect(pad, pad + lineH * 4, Screen.width - pad * 2, lineH), speedInfo, _overlayStyle);
        }

        private void GoNext()
        {
            if (_scenes.Count == 0) return;
            int next = (_currentIndex + 1) % _scenes.Count;

            // If we've wrapped back to 0, stop instead of looping (for recording)
            if (next == 0)
            {
                Debug.Log($"[ScenePreviewer] All {_scenes.Count} scenes played. Stopping.");
                if (_audioSource != null) _audioSource.Stop();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
                return;
            }

            SwitchTo(next);
        }

        private void GoPrev()
        {
            if (_scenes.Count == 0) return;
            int prev = (_currentIndex - 1 + _scenes.Count) % _scenes.Count;
            SwitchTo(prev);
        }

        private void SwitchTo(int index)
        {
            if (index == _currentIndex) return;

            if (transitionDuration > 0f && !_transActive)
            {
                _transFromIndex = _currentIndex;
                _transActive = true;
                _transProgress = 0f;
                _transCounter++;
                int typeIdx = _transCounter % 4;
                _transType = (TransitionType)typeIdx;

                _currentIndex = index;
                ActivateScene(_currentIndex);
                _autoAdvanceTimer = 0f;
                return;
            }

            ReleaseSceneAt(_currentIndex);
            _currentIndex = index;
            ActivateScene(_currentIndex);
            _autoAdvanceTimer = 0f;
        }

        private void FinishTransition()
        {
            _transActive = false;
            _transProgress = 0f;

            if (_transFromIndex >= 0 && _transFromIndex < _scenes.Count && _transFromIndex != _currentIndex)
            {
                ReleaseSceneAt(_transFromIndex);
            }
            _transFromIndex = -1;
        }

        private void ReleaseSceneAt(int index)
        {
            if (index < 0 || index >= _scenes.Count) return;
            var scene = _scenes[index];
            if (scene != null)
            {
                try { scene.Release(); } catch { }
                var go = (scene as MonoBehaviour)?.gameObject;
                if (go != null) go.SetActive(false);
            }
        }

        private void ApplyTransition(RenderTexture from, RenderTexture to, RenderTexture dest, float t)
        {
            if (_transMat == null)
            {
                var shader = Shader.Find("Hidden/DemosceneTransition");
                if (shader == null)
                {

                    Graphics.Blit(t < 0.5f ? from : to, dest);
                    return;
                }
                _transMat = new Material(shader);
            }

            RenderTexture source;
            float shaderProgress;
            if (t < 0.5f)
            {
                source = from;
                shaderProgress = t * 2f;
            }
            else
            {
                source = to;
                shaderProgress = (1f - t) * 2f;
            }

            _transMat.SetFloat("_Progress", Mathf.Clamp01(shaderProgress));
            _transMat.SetFloat("_Style", (float)(int)_transType);
            _transMat.SetFloat("_Seed", (float)_transCounter);
            _transMat.SetFloat("_Intensity", 1.0f);

            Graphics.Blit(source, dest, _transMat);
        }

        private static void ForceSpeed(IDemoScene scene, float spd)
        {
            if (scene is MonoBehaviour mb)
            {
                var f = mb.GetType().GetField("speed",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                if (f != null && f.FieldType == typeof(float))
                    f.SetValue(mb, spd);
            }
        }

        private void ApplySpeedToAllScenes(float spd)
        {
            for (int i = 0; i < _scenes.Count; i++)
            {
                ForceSpeed(_scenes[i], spd);
            }
        }

        private void SetGlobalPlaybackSpeed(float spd)
        {
            spd = Mathf.Clamp(spd, 0.1f, 10f);
            if (Mathf.Approximately(globalPlaybackSpeed, spd)) return;

            globalPlaybackSpeed = spd;
            ApplySpeedToAllScenes(globalPlaybackSpeed);
        }

        private void HandleSpeedHotkeys()
        {
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) { SetGlobalPlaybackSpeed(1f); return; }
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) { SetGlobalPlaybackSpeed(2f); return; }
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) { SetGlobalPlaybackSpeed(3f); return; }
            if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) { SetGlobalPlaybackSpeed(4f); return; }
            if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5)) { SetGlobalPlaybackSpeed(5f); return; }
            if (Input.GetKeyDown(KeyCode.Alpha6) || Input.GetKeyDown(KeyCode.Keypad6)) { SetGlobalPlaybackSpeed(6f); return; }
            if (Input.GetKeyDown(KeyCode.Alpha7) || Input.GetKeyDown(KeyCode.Keypad7)) { SetGlobalPlaybackSpeed(7f); return; }
            if (Input.GetKeyDown(KeyCode.Alpha8) || Input.GetKeyDown(KeyCode.Keypad8)) { SetGlobalPlaybackSpeed(8f); return; }
            if (Input.GetKeyDown(KeyCode.Alpha9) || Input.GetKeyDown(KeyCode.Keypad9)) { SetGlobalPlaybackSpeed(9f); return; }

            if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0))
            {
                SetGlobalPlaybackSpeed(shift ? 10f : 0.5f);
            }
        }

        private void ActivateScene(int index)
        {
            var scene = _scenes[index];
            var go = (scene as MonoBehaviour)?.gameObject;
            if (go != null) go.SetActive(true);

            try
            {
                scene.Init();
                scene.Resize(renderSize.x, renderSize.y);
                scene.Reset();
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[ScenePreviewer] {scene.SceneId}.Init/Resize error: {ex.Message}");
            }
        }

        private void ResetCurrent()
        {
            if (CurrentScene != null)
            {
                try { CurrentScene.Reset(); }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[ScenePreviewer] Reset error: {ex.Message}");
                }
            }
            _autoAdvanceTimer = 0f;
        }

        private float GetSceneAdvanceDuration(IDemoScene scene)
        {
            if (!useScenePlayDuration || scene == null) return defaultAutoAdvanceSeconds;

            if (scene is MonoBehaviour mb)
            {
                var field = mb.GetType().GetField("playDuration",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                if (field != null && field.FieldType == typeof(float))
                {
                    float value = (float)field.GetValue(mb);
                    if (value > 0.1f) return value;
                }
            }

            return defaultAutoAdvanceSeconds;
        }

        private void MarkVerdict(Verdict v)
        {
            if (CurrentScene == null) return;
            string id = CurrentScene.SceneId;
            _verdicts[id] = v;
        }

        private void PrintReport()
        {

        }

        private IDemoScene CurrentScene => (_currentIndex >= 0 && _currentIndex < _scenes.Count) ? _scenes[_currentIndex] : null;

        private void InitRT()
        {
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            _rt = new RenderTexture(renderSize.x, renderSize.y, 0, RenderTextureFormat.ARGB32);
            _rt.Create();

            if (_rtNext != null) { _rtNext.Release(); Destroy(_rtNext); }
            _rtNext = new RenderTexture(renderSize.x, renderSize.y, 0, RenderTextureFormat.ARGB32);
            _rtNext.Create();
        }

        private void CollectScenes()
        {
            _scenes.Clear();

            if (!autoCreateMissingScenes)
            {

                var demoMgr = FindObjectOfType<DemoManager>(true);
                Transform scanRoot = demoMgr != null ? demoMgr.transform : transform;

                for (int i = 0; i < scanRoot.childCount; i++)
                {
                    var child = scanRoot.GetChild(i);
                    var scene = child.GetComponent<IDemoScene>();
                    if (scene != null)
                    {
                        _scenes.Add(scene);
                    }
                }
                return;
            }

            var sceneTypes = new System.Type[]
            {
                typeof(Scenes.Effect1),
                typeof(Scenes.Effect3),
                typeof(Scenes.Effect4),
                typeof(Scenes.Effect5),
                typeof(Scenes.Effect6),
                typeof(Scenes.Effect7),
                typeof(Scenes.Effect8),
                typeof(Scenes.Effect9),
                typeof(Scenes.Effect10),
                typeof(Scenes.Effect11),
                typeof(Scenes.Effect12),
                typeof(Scenes.Effect13),
                typeof(Scenes.Effect14),
                typeof(Scenes.Effect15),
                typeof(Scenes.Effect16),
                typeof(Scenes.Effect17),
                typeof(Scenes.Effect18),
                typeof(Scenes.Effect19),
                typeof(Scenes.Effect20),
                typeof(Scenes.Effect21),
                typeof(Scenes.Effect22),
                typeof(Scenes.Effect23),
                typeof(Scenes.Effect24),
                typeof(Scenes.Effect25),
                typeof(Scenes.Effect26),
                typeof(Scenes.Effect27),
                typeof(Scenes.Effect28),
                typeof(Scenes.Effect29),
                typeof(Scenes.Effect30),
                typeof(Scenes.Effect31),
                typeof(Scenes.Effect32),
                typeof(Scenes.Effect33),
            };

            var collectedScenes = new System.Collections.Generic.Dictionary<System.Type, IDemoScene>();
            foreach (var t in sceneTypes)
            {

                var existing = FindObjectOfType(t, true) as IDemoScene;
                if (existing != null)
                {
                    collectedScenes[t] = existing;
                    continue;
                }

                if (!autoCreateMissingScenes) continue;

                var go = new GameObject(t.Name);
                go.transform.SetParent(transform);
                go.SetActive(false);
                var comp = go.AddComponent(t) as IDemoScene;
                if (comp != null)
                {
                    collectedScenes[t] = comp;
                }
                else
                {
                    Debug.LogError($"  Failed to add component {t.Name}");
                }
            }

            foreach (var t in sceneTypes)
            {
                if (collectedScenes.TryGetValue(t, out var scene))
                {
                    _scenes.Add(scene);
                }
            }
        }

        private void EnsureStyles()
        {
            if (_overlayStyle != null) return;

            _overlayStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = overlayFontSize,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };

            _keepStyle = new GUIStyle(_overlayStyle)
            {
                normal = { textColor = Color.green },
                fontSize = overlayFontSize + 4
            };

            _removeStyle = new GUIStyle(_overlayStyle)
            {
                normal = { textColor = Color.red },
                fontSize = overlayFontSize + 4
            };

            _undecidedStyle = new GUIStyle(_overlayStyle)
            {
                normal = { textColor = Color.yellow }
            };
        }
    }
}
