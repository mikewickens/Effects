using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace DemoSystem
{

    [ExecuteAlways]
    public class DemoManager : MonoBehaviour
    {
        [Header("Playback")]
        [Tooltip("Automatically advance through playlist")]
        public bool autoAdvance = true;

        [Tooltip("Loop playlist when it reaches the end")]
        public bool loopPlaylist = true;

        [Tooltip("Duration of transitions in seconds")]
        public float transitionDuration = 0.8f;

        [Header("Timeline Scheduler")]
        [Tooltip("Use absolute time scheduling instead of playlist chaining")]
        public bool useTimelineScheduler = true;

        [Tooltip("Use external timeline (like DemoTimeline) that controls scene GameObjects. DemoManager only renders active scenes.")]
        public bool useExternalTimeline = false;

        [Tooltip("Start timeline at specific time (seconds) - useful for testing specific scenes")]
        public float startTimeOffset = 0f;

        [Tooltip("Absolute-time scene events (seconds from music start)")]
        public List<TimelineEvent> timelineEvents = new List<TimelineEvent>();

        [Tooltip("Replace timeline events with defaults on play")]
        public bool forceDefaultTimelineOnPlay = true;

        [Range(0f, 0.2f)]
        [Tooltip("Treat near-black pixels as transparent when layering")]
        public float layerKeyThreshold = 0.03f;

        [Tooltip("Skip placeholder scenes that flood the screen with solid color")]
        public bool suppressPlaceholderScenes = false;

        [Tooltip("When false, only use scenes already in the hierarchy (for test scenes)")]
        public bool autoCreateMissingScenes = true;

        [Header("Render Settings")]
        [Tooltip("Render texture size")]
        public Vector2Int renderSize = new Vector2Int(1920, 1080);

        [Tooltip("Show scene info overlay")]
        public bool showOverlay = true;

        [Header("Playlist")]
        [Tooltip("Define the sequence of scenes")]
        public List<PlaylistItem> playlist = new List<PlaylistItem>();

        [Header("Audio")]
        public AudioClip demoMusic;
        public bool playMusicOnStart = true;
        [Range(0f, 1f)]
        public float musicVolume = 0.8f;

        private Dictionary<string, IDemoScene> _scenes = new Dictionary<string, IDemoScene>();
        private readonly List<GameObject> _dynamicallyCreatedObjects = new List<GameObject>();
        private int _currentIndex = 0;
        private int _nextIndex = -1;
        private float _elapsedTime = 0f;
        private bool _isTransitioning = false;
        private float _transitionProgress = 0f;
        private TransitionType _transitionType = TransitionType.CinematicFade;

        private readonly List<TimelineEvent> _sortedTimelineEvents = new List<TimelineEvent>();
        private readonly List<IDemoScene> _activeTimelineScenes = new List<IDemoScene>();
        private readonly Dictionary<string, bool> _timelineActiveState = new Dictionary<string, bool>();
        private readonly Dictionary<string, int> _sceneRenderOrder = new Dictionary<string, int>();
        private readonly HashSet<string> _timelineMissingWarned = new HashSet<string>();

        private static readonly HashSet<string> PlaceholderSceneIds = new HashSet<string>();
        private double _dspStartTime = 0.0;
        private double _lastDspTime = 0.0;
        private bool _timelineStarted = false;
        private float _computedLoopTime = 465f;

        private readonly HashSet<string> _disabledScenes = new HashSet<string>();
        private bool _hasFinished = false;

        private string _prevTopSceneId = "";
        private string _tlTransFromId = "";
        private string _tlTransToId = "";
        private bool   _tlTransActive = false;
        private float  _tlTransProgress = 0f;
        private TransitionType _tlTransType = TransitionType.CinematicFade;
        private float _transitionSeed = 1f;
        private int    _tlTransCounter = 0;

        private int _updateCallsThisFrame;
        private int _renderCallsThisFrame;
        private int _sceneUpdateCallsThisFrame;
        private string _topSceneThisFrame = "none";
        private float _instrTimer = 0f;
        private float _instrTimelineTime = 0f;

        private RenderTexture _currentRT;
        private RenderTexture _nextRT;
        private RenderTexture _outputRT;

        private Material _transitionMat;
        private Material _layerBlendMat;
        private AudioSource _audioSource;

        public DemoManagerState State => new DemoManagerState
        {
            currentIndex = _currentIndex,
            nextIndex = _nextIndex,
            isTransitioning = _isTransitioning,
            transitionProgress = _transitionProgress,
            transitionType = _transitionType,
            elapsedTime = _elapsedTime,
            totalDuration = CurrentPlaylistItem?.durationSeconds ?? 0f,
            currentSceneName = CurrentScene?.DisplayName ?? "",
            nextSceneName = NextScene?.DisplayName ?? ""
        };

        public IDemoScene CurrentScene => GetSceneById(CurrentPlaylistItem?.sceneId);
        public IDemoScene NextScene => _nextIndex >= 0 ? GetSceneById(playlist[_nextIndex].sceneId) : null;
        public PlaylistItem CurrentPlaylistItem => _currentIndex < playlist.Count ? playlist[_currentIndex] : null;

        void OnEnable()
        {

            useExternalTimeline = false;
            useTimelineScheduler = true;

            forceDefaultTimelineOnPlay = false;

            // Reset timeline clock so it starts from 0 on each enable
            _timelineStarted = false;
            _hasFinished = false;
            _dspStartTime = 0;
            _lastDspTime = 0;
            _prevTopSceneId = "";
            _tlTransActive = false;
            _tlTransProgress = 0f;
            _activeTimelineScenes.Clear();
            _disabledScenes.Clear();

            var externalTimeline = FindObjectOfType<DemoTimeline>();
            if (externalTimeline != null)
            {
                externalTimeline.enabled = false;
            }

            InitializeRenderTextures();
            CreateMissingSceneComponents();
            RegisterScenes();
            InitializePlaylist();
            InitializeTimeline();
            StartScene(_currentIndex);
            SetupAudio();
        }

        void OnDisable()
        {
            ReleaseAllScenes();
            ReleaseRenderTextures();
            ReleaseMaterials();
            CleanupDynamicObjects();
            if (_audioSource != null)
            {
                _audioSource.Stop();
            }
        }

        void Update()
        {
            if (!Application.isPlaying) return;

            _updateCallsThisFrame++;
            _sceneUpdateCallsThisFrame = 0;
            _topSceneThisFrame = "none";

            if (Input.GetKeyDown(KeyCode.R))
                RestartTimeline();

            HandleSpeedHotkeys();

            float dt, timelineTime;
            ComputeTimingThisFrame(out dt, out timelineTime);
            _instrTimelineTime = timelineTime;

            if (useTimelineScheduler && !useExternalTimeline)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.RightArrow))
                {
                    JumpToNextTimelineEvent(timelineTime);
                }
            }

            if (useTimelineScheduler && !useExternalTimeline && timelineTime >= _computedLoopTime)
            {
                if (loopPlaylist)
                {
                    RestartTimeline();
                }
                else if (!_hasFinished)
                {
                    _hasFinished = true;
                    // Stop playback — in Editor this exits Play Mode (and stops Unity Recorder).
                    // In a build this quits the application.
                    Debug.Log($"[DemoManager] Timeline finished at {timelineTime:F1}s (loop time={_computedLoopTime:F1}s). Stopping.");
                    if (_audioSource != null) _audioSource.Stop();
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                }
                return;
            }

            if (useExternalTimeline)
            {
                TickExternalTimeline(dt);
            }
            else if (useTimelineScheduler)
            {
                TickInternalTimeline(dt, timelineTime);
            }
            else
            {
                TickPlaylist(dt);
            }

            _instrTimer += Time.unscaledDeltaTime;
            if (_instrTimer >= 10.0f)
            {
                _instrTimer = 0f;
                Debug.Log($"[DemoManager] timelineTime={timelineTime:F1}s / loopTime={_computedLoopTime:F1}s  loop={loopPlaylist}  captureMode={Time.captureFramerate}");
                _updateCallsThisFrame = 0;
                _renderCallsThisFrame = 0;
            }
        }

        private void ComputeTimingThisFrame(out float dt, out float timelineTime)
        {
            // When Unity Recorder is active, Time.captureFramerate > 0.
            // In that mode, Time.deltaTime/timeAsDouble are deterministic (exactly 1/captureFramerate per frame).
            // AudioSettings.dspTime is real-time (audio thread) and must NOT be used for timing,
            // otherwise animation advances at real-time speed while Recorder grabs frames at deterministic intervals = jerky.
            bool inCaptureMode = Time.captureFramerate > 0;

            bool hasAudio = !inCaptureMode && _audioSource != null && _audioSource.isPlaying;
            if (hasAudio)
            {
                if (!_timelineStarted)
                {
                    _dspStartTime = AudioSettings.dspTime - _audioSource.time - startTimeOffset;
                    _lastDspTime  = AudioSettings.dspTime;
                    _timelineStarted = true;
                }
                double dspNow = AudioSettings.dspTime;
                dt = Mathf.Max(0f, (float)(dspNow - _lastDspTime));
                _lastDspTime = dspNow;
                timelineTime = (float)(dspNow - _dspStartTime);
            }
            else
            {
                if (!_timelineStarted)
                {
                    _dspStartTime = Time.timeAsDouble - startTimeOffset;
                    _lastDspTime  = Time.timeAsDouble;
                    _timelineStarted = true;
                }
                double now = Time.timeAsDouble;
                dt = Mathf.Max(0f, (float)(now - _lastDspTime));
                _lastDspTime = now;
                timelineTime = (float)(now - _dspStartTime);

                // Guard: if Time.timeAsDouble reset (domain reload), re-anchor clock
                if (timelineTime < -1f)
                {
                    _dspStartTime = now - startTimeOffset;
                    _lastDspTime  = now;
                    timelineTime  = startTimeOffset;
                    dt = 0f;
                }
            }
        }

        private void RestartTimeline()
        {
            Debug.Log($"[DemoManager] RestartTimeline() called! loopPlaylist={loopPlaylist} stack={System.Environment.StackTrace}");
            if (_audioSource != null) { _audioSource.Stop(); _audioSource.time = startTimeOffset; }
            _timelineStarted = false;
            _disabledScenes.Clear();
            foreach (var key in _timelineActiveState.Keys.ToList())
                _timelineActiveState[key] = false;
            _activeTimelineScenes.Clear();
            foreach (var scene in _scenes.Values)
            {
                try { scene.Reset(); } catch { }
            }
            if (_audioSource != null && demoMusic != null)
            {
                _audioSource.Play();
            }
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
            if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0)) { SetGlobalPlaybackSpeed(shift ? 10f : 0.5f); }
        }

        private void SetGlobalPlaybackSpeed(float spd)
        {
            foreach (var scene in _scenes.Values)
            {
                if (scene is MonoBehaviour mb)
                {
                    var f = mb.GetType().GetField("speed",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                    if (f != null && f.FieldType == typeof(float))
                        f.SetValue(mb, spd);
                }
            }
        }

        private void JumpToNextTimelineEvent(float timelineTime)
        {
            if (_sortedTimelineEvents.Count == 0) return;

            float targetTime = -1f;
            for (int i = 0; i < _sortedTimelineEvents.Count; i++)
            {
                if (_sortedTimelineEvents[i].startTime > timelineTime + 0.05f)
                {
                    targetTime = _sortedTimelineEvents[i].startTime;
                    break;
                }
            }

            if (targetTime < 0f)
            {
                RestartTimeline();
                return;
            }

            foreach (var key in _timelineActiveState.Keys.ToList())
                _timelineActiveState[key] = false;
            _activeTimelineScenes.Clear();

            bool hasAudio = _audioSource != null && _audioSource.isPlaying;
            if (_audioSource != null && demoMusic != null)
            {
                _audioSource.time = Mathf.Clamp(targetTime, 0f, demoMusic.length - 0.05f);
                if (!_audioSource.isPlaying)
                {
                    _audioSource.Play();
                    hasAudio = true;
                }
            }

            if (hasAudio)
            {
                _dspStartTime = AudioSettings.dspTime - targetTime;
                _lastDspTime = AudioSettings.dspTime;
            }
            else
            {
                _dspStartTime = Time.timeAsDouble - targetTime;
                _lastDspTime = Time.timeAsDouble;
            }
            _timelineStarted = true;

        }

        private void TickExternalTimeline(float dt)
        {
            _activeTimelineScenes.Clear();

            foreach (var kvp in _scenes)
            {
                string id = kvp.Key;
                var scene = kvp.Value;
                if (_disabledScenes.Contains(id)) continue;

                if (!_sceneRenderOrder.ContainsKey(id)) continue;
                if (scene is MonoBehaviour mb && mb != null && mb.gameObject.activeInHierarchy)
                {
                    try
                    {
                        scene.UpdateScene(dt);
                        _sceneUpdateCallsThisFrame++;
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"[DemoManager] {id}.UpdateScene threw: {ex.Message}. Disabling.");
                        _disabledScenes.Add(id);
                        continue;
                    }
                    _activeTimelineScenes.Add(scene);
                }
            }

            _activeTimelineScenes.Sort((a, b) =>
            {
                int oA = _sceneRenderOrder.TryGetValue(a.SceneId, out var oa) ? oa : 0;
                int oB = _sceneRenderOrder.TryGetValue(b.SceneId, out var ob) ? ob : 0;
                return oA.CompareTo(oB);
            });
            PickTopScene();
        }

        private void TickInternalTimeline(float dt, float timelineTime)
        {
            _activeTimelineScenes.Clear();
            foreach (var evt in _sortedTimelineEvents)
            {
                string id = evt.sceneId;
                if (_disabledScenes.Contains(id))
                    continue;

                float effectiveEnd = evt.endTime;

                bool shouldBeActive = timelineTime >= evt.startTime &&
                                      (effectiveEnd <= 0f || timelineTime < effectiveEnd);
                if (!shouldBeActive)
                {
                    _timelineActiveState[id] = false;
                    continue;
                }

                var scene = GetSceneById(id);
                if (scene == null)
                {
                    if (_timelineMissingWarned.Add(id))
                        Debug.LogWarning($"[Timeline] Scene not found: {id}");
                    continue;
                }

                if (!_timelineActiveState[id])
                {
                    scene.Reset();
                    _timelineActiveState[id] = true;
                }

                try
                {
                    scene.UpdateScene(dt);
                    _sceneUpdateCallsThisFrame++;
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[DemoManager] {id}.UpdateScene threw: {ex.Message}. Disabling.");
                    _disabledScenes.Add(id);
                    continue;
                }

                _activeTimelineScenes.Add(scene);
            }

            if (_tlTransActive && !string.IsNullOrEmpty(_tlTransFromId))
            {
                var fromScene = GetSceneById(_tlTransFromId);
                if (fromScene != null && !_disabledScenes.Contains(_tlTransFromId)
                    && !_activeTimelineScenes.Contains(fromScene))
                {
                    try { fromScene.UpdateScene(dt); }
                    catch (System.Exception) {  }
                }
            }

            PickTopScene();


        }

        private void TickPlaylist(float dt)
        {
            _elapsedTime += dt;
            _activeTimelineScenes.Clear();

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.RightArrow))
                AdvanceToNext();
            else if (Input.GetKeyDown(KeyCode.LeftArrow))
                JumpToScene((_currentIndex - 1 + playlist.Count) % playlist.Count);
            else if (Input.GetKeyDown(KeyCode.A))
                autoAdvance = !autoAdvance;

            if (CurrentScene != null)
            {
                CurrentScene.UpdateScene(dt);
                _sceneUpdateCallsThisFrame++;
                _activeTimelineScenes.Add(CurrentScene);
            }

            if (autoAdvance && !_isTransitioning && CurrentPlaylistItem != null)
            {
                float dur = GetScenePlayDuration(CurrentPlaylistItem.sceneId, CurrentPlaylistItem.durationSeconds);
                if (_elapsedTime >= dur)
                    AdvanceToNext();
            }

            if (_isTransitioning && NextScene != null)
            {
                NextScene.UpdateScene(dt);
                _sceneUpdateCallsThisFrame++;
                _activeTimelineScenes.Add(NextScene);

                float effectiveDuration = _currentIndex == 0 ? 0f : transitionDuration;
                if (effectiveDuration <= 0f) { CompleteTransition(); return; }
                _transitionProgress += dt / effectiveDuration;
                if (_transitionProgress >= 1f) CompleteTransition();
            }

            _topSceneThisFrame = CurrentScene?.SceneId ?? "none";
        }

        private void PickTopScene()
        {

            string newTopId = "none";
            for (int i = _activeTimelineScenes.Count - 1; i >= 0; i--)
            {
                string id = _activeTimelineScenes[i].SceneId;
                if (!PlaceholderSceneIds.Contains(id) && !_disabledScenes.Contains(id))
                {
                    newTopId = id;
                    break;
                }
            }
            _topSceneThisFrame = newTopId;

            if (newTopId != _prevTopSceneId && _prevTopSceneId != "" && newTopId != "none")
            {
                if (transitionDuration > 0f && !_tlTransActive)
                {
                    _tlTransFromId = _prevTopSceneId;
                    _tlTransToId   = newTopId;
                    _tlTransActive = true;
                    _tlTransProgress = 0f;
                    _tlTransCounter++;

                    _tlTransType = (TransitionType)(_tlTransCounter % 4);
                }
            }
            _prevTopSceneId = newTopId;

            if (_tlTransActive)
            {
                _tlTransProgress += Time.deltaTime / transitionDuration;
                if (_tlTransProgress >= 1f)
                {
                    _tlTransActive = false;
                    _tlTransProgress = 0f;
                }
            }
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            RenderToScreen(source, destination);
        }

        public void RenderToScreen(RenderTexture source, RenderTexture destination)
        {
            if (!Application.isPlaying) { Graphics.Blit(source, destination); return; }

            _renderCallsThisFrame++;

            if (useExternalTimeline || useTimelineScheduler)
            {
                RenderTopScene(source, destination);
                return;
            }

            if (CurrentScene == null) { Graphics.Blit(source, destination); return; }

            try
            {
                CurrentScene.RenderToTexture(_currentRT);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[DemoManager] {CurrentScene.SceneId}.RenderToTexture threw: {ex.Message}. Disabling.");
                _disabledScenes.Add(CurrentScene.SceneId);
                Graphics.Blit(source, destination);
                return;
            }

            if (_isTransitioning && NextScene != null)
            {
                try { NextScene.RenderToTexture(_nextRT); }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[DemoManager] {NextScene.SceneId}.RenderToTexture threw: {ex.Message}. Disabling.");
                    _disabledScenes.Add(NextScene.SceneId);
                }
                ApplyTransition(_currentRT, _nextRT, destination, _transitionProgress);
            }
            else
            {
                Graphics.Blit(_currentRT, destination);
            }
        }

        private void RenderTopScene(RenderTexture source, RenderTexture destination)
        {
            IDemoScene topScene = null;
            for (int i = _activeTimelineScenes.Count - 1; i >= 0; i--)
            {
                string id = _activeTimelineScenes[i].SceneId;
                if (!PlaceholderSceneIds.Contains(id) && !_disabledScenes.Contains(id))
                {
                    topScene = _activeTimelineScenes[i];
                    break;
                }
            }

            if (topScene == null)
                topScene = _activeTimelineScenes.Count > 0 ? _activeTimelineScenes[0] : null;

            if (topScene == null) { Graphics.Blit(source, destination); return; }

            if (_tlTransActive && transitionDuration > 0f)
            {
                IDemoScene fromScene = GetSceneById(_tlTransFromId);
                IDemoScene toScene   = GetSceneById(_tlTransToId);

                if (fromScene != null && toScene != null)
                {
                    try { fromScene.RenderToTexture(_currentRT); }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"[DemoManager] {fromScene.SceneId}.RenderToTexture threw: {ex.Message}. Disabling.");
                        _disabledScenes.Add(fromScene.SceneId);
                        _tlTransActive = false;
                    }

                    try { toScene.RenderToTexture(_nextRT); }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"[DemoManager] {toScene.SceneId}.RenderToTexture threw: {ex.Message}. Disabling.");
                        _disabledScenes.Add(toScene.SceneId);
                        _tlTransActive = false;
                    }

                    if (_tlTransActive)
                    {
                        ApplyTransition(_currentRT, _nextRT, destination, _tlTransProgress);
                        return;
                    }
                }
                else
                {
                    _tlTransActive = false;
                }
            }

            try
            {
                topScene.RenderToTexture(_currentRT);
                Graphics.Blit(_currentRT, destination);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[DemoManager] {topScene.SceneId}.RenderToTexture threw: {ex.Message}. Disabling.");
                _disabledScenes.Add(topScene.SceneId);
                Graphics.Blit(source, destination);
            }
        }

        public void AdvanceToNext()
        {
            if (playlist.Count == 0) return;

            _nextIndex = (_currentIndex + 1) % playlist.Count;

            if (_nextIndex == 0 && !loopPlaylist)
            {

                return;
            }

            StartTransition();
        }

        public void JumpToScene(int index)
        {
            if (index < 0 || index >= playlist.Count) return;
            _nextIndex = index;
            StartTransition();
        }

        public void JumpToSceneById(string sceneId)
        {
            int index = playlist.FindIndex(p => p.sceneId == sceneId);
            if (index >= 0) JumpToScene(index);
        }

        public void RegisterScene(IDemoScene scene)
        {
            if (!_scenes.ContainsKey(scene.SceneId))
            {
                _scenes[scene.SceneId] = scene;
                try
                {
                    scene.Init();
                    scene.Resize(renderSize.x, renderSize.y);
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[DemoManager] Failed to initialize scene {scene.SceneId}: {ex.Message}. Disabling.");
                    _disabledScenes.Add(scene.SceneId);
                }
            }
        }

        private static System.Type[] DiscoverSceneTypes()
        {
            var iface = typeof(IDemoScene);
            return System.AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return System.Type.EmptyTypes; } })
                .Where(t => iface.IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract
                         && typeof(MonoBehaviour).IsAssignableFrom(t))
                .OrderBy(t => t.Name)
                .ToArray();
        }

        private void RegisterScenes()
        {
            var allSceneComponents = FindObjectsOfType<MonoBehaviour>(true)
                .Where(mb => mb is IDemoScene)
                .ToArray();

            foreach (var mb in allSceneComponents)
            {
                RegisterScene((IDemoScene)mb);
            }

            int siblingIndex = 0;
            foreach (var mb in allSceneComponents)
            {
                if (mb.transform.parent == transform)
                {
                    mb.transform.SetSiblingIndex(siblingIndex++);
                }
            }
        }

        private void CreateMissingSceneComponents()
        {
            if (!autoCreateMissingScenes) return;

            var referencedIds = new HashSet<string>();
            foreach (var te in timelineEvents)
                referencedIds.Add(te.sceneId.ToLowerInvariant());
            foreach (var pi in playlist)
                referencedIds.Add(pi.sceneId.ToLowerInvariant());

            if (referencedIds.Count == 0) return;

            var sceneTypes = DiscoverSceneTypes();

            int created = 0;
            foreach (var sceneType in sceneTypes)
            {
                if (FindObjectOfType(sceneType, true) != null) continue;

                string typeLower = sceneType.Name.ToLowerInvariant();
                if (!referencedIds.Contains(typeLower)) continue;

                var go = new GameObject(sceneType.Name);
                go.transform.SetParent(transform);
                go.AddComponent(sceneType);
                go.SetActive(false);
                _dynamicallyCreatedObjects.Add(go);
                created++;
            }
        }

        private void InitializePlaylist()
        {
        }

        private void InitializeTimeline()
        {
            if (forceDefaultTimelineOnPlay)
            {
                BuildDefaultTimeline();
            }

            _sortedTimelineEvents.Clear();
            _sortedTimelineEvents.AddRange(timelineEvents);
            _sortedTimelineEvents.Sort((a, b) =>
            {
                int order = a.renderOrder.CompareTo(b.renderOrder);
                if (order != 0) return order;
                order = a.startTime.CompareTo(b.startTime);
                return order != 0 ? order : string.CompareOrdinal(a.sceneId, b.sceneId);
            });

            _timelineActiveState.Clear();
            _sceneRenderOrder.Clear();
            foreach (var evt in _sortedTimelineEvents)
            {
                if (!_timelineActiveState.ContainsKey(evt.sceneId))
                {
                    _timelineActiveState[evt.sceneId] = false;
                }
                _sceneRenderOrder[evt.sceneId] = evt.renderOrder;
            }

            PatchExternalTimelineCues();

            ApplyScenePlayDurations();


        }

        private void ApplyScenePlayDurations()
        {
            float maxEnd = 0f;
            foreach (var evt in timelineEvents)
            {
                if (evt.endTime > maxEnd) maxEnd = evt.endTime;
            }
            foreach (var evt in _sortedTimelineEvents)
            {
                if (evt.endTime > maxEnd) maxEnd = evt.endTime;
            }
            _computedLoopTime = maxEnd;
        }

        private void BuildDefaultTimeline()
        {
            timelineEvents = new List<TimelineEvent>
            {
                new TimelineEvent("effect1",    0.00f,   8.00f, 200),
                new TimelineEvent("effect3",    8.00f,  15.50f, 100),
                new TimelineEvent("effect4",    7.50f,  68.65f,  10),
                new TimelineEvent("effect5",   28.00f,  45.10f, 100),
                new TimelineEvent("effect6",   45.10f,  91.10f,  10),
                new TimelineEvent("effect7",   71.10f,  73.25f, 100),
                new TimelineEvent("effect8",   76.25f,  91.10f, 100),
                new TimelineEvent("effect9",   91.10f, 106.10f, 100),
                new TimelineEvent("effect10", 106.10f, 120.10f, 200),
                new TimelineEvent("glenz",    120.10f, 134.10f, 200),
                new TimelineEvent("effect11", 134.10f, 148.10f, 200),
                new TimelineEvent("effect12", 148.10f, 162.10f, 200),
                new TimelineEvent("effect13", 162.10f, 176.10f, 200),
                new TimelineEvent("effect14", 176.10f, 190.10f, 200),
                new TimelineEvent("effect15", 190.10f, 204.10f, 200),
                new TimelineEvent("effect16", 204.10f, 218.10f, 200),
                new TimelineEvent("effect17", 218.10f, 232.10f, 200),
                new TimelineEvent("effect18", 232.10f, 246.10f, 200),
                new TimelineEvent("effect19", 246.10f, 260.10f, 200),
                new TimelineEvent("effect20", 260.10f, 274.10f, 200),
                new TimelineEvent("effect21", 274.10f, 288.10f, 200),
                new TimelineEvent("effect22", 288.10f, 302.10f, 200),
                new TimelineEvent("effect23", 302.10f, 316.10f, 200),
                new TimelineEvent("effect24", 316.10f, 330.10f, 200),
                new TimelineEvent("fire",     330.10f, 344.10f, 200),
                new TimelineEvent("effect25", 344.10f, 358.10f, 200),
                new TimelineEvent("effect26", 358.10f, 372.10f, 200),
                new TimelineEvent("effect27", 372.10f, 386.10f, 200),
                new TimelineEvent("effect28", 386.10f, 400.10f, 200),
                new TimelineEvent("effect29", 400.10f, 414.10f, 200),
                new TimelineEvent("effect30", 414.10f, 444.10f, 200),
                new TimelineEvent("effect31", 444.10f, 474.10f, 200),
                new TimelineEvent("effect32", 474.10f, 504.10f, 200),
                new TimelineEvent("effect34", 504.10f, 534.10f, 200),
            };
            playlist = new List<PlaylistItem>
            {
                new PlaylistItem("effect3", 16f),
                new PlaylistItem("effect4", 18f),
                new PlaylistItem("effect5", 30f),
            };
        }

        private readonly Dictionary<System.Type, System.Reflection.FieldInfo> _playDurationFieldCache
            = new Dictionary<System.Type, System.Reflection.FieldInfo>();

        private float GetScenePlayDuration(string sceneId, float defaultDuration)
        {
            var scene = GetSceneById(sceneId);
            if (scene is MonoBehaviour mb)
            {
                var type = mb.GetType();
                if (!_playDurationFieldCache.TryGetValue(type, out var field))
                {
                    field = type.GetField("playDuration",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                    _playDurationFieldCache[type] = field;
                }
                if (field != null && field.FieldType == typeof(float))
                {
                    return (float)field.GetValue(mb);
                }
            }
            return defaultDuration;
        }

        private void PatchExternalTimelineCues()
        {
            if (!useExternalTimeline) return;
            var timeline = FindObjectOfType<DemoTimeline>();
            if (timeline == null) return;

            float targetLoop = 480f;
            timeline.loopAtSec = targetLoop;

            var evtLookup = new Dictionary<string, TimelineEvent>();
            foreach (var evt in _sortedTimelineEvents)
            {

                evtLookup[evt.sceneId] = evt;
            }

            int patched = 0;
            var handledIds = new HashSet<string>();
            foreach (var cue in timeline.cues)
            {
                if (string.IsNullOrEmpty(cue.id)) continue;
                handledIds.Add(cue.id);

                if (evtLookup.TryGetValue(cue.id, out var evt))
                {
                    if (cue.startSec != evt.startTime || cue.endSec != evt.endTime)
                    {
                        cue.startSec = evt.startTime;
                        cue.endSec = evt.endTime;
                        patched++;
                    }
                }
            }

            int injected = 0;
            foreach (var evt in _sortedTimelineEvents)
            {
                if (handledIds.Contains(evt.sceneId)) continue;

                IDemoScene scene = GetSceneById(evt.sceneId);
                if (scene == null) continue;
                GameObject sceneGO = (scene is MonoBehaviour mb) ? mb.gameObject : null;
                if (sceneGO == null) continue;

                var newCue = new DemoTimeline.Cue
                {
                    id = evt.sceneId,
                    target = sceneGO,
                    startSec = evt.startTime,
                    endSec = evt.endTime
                };
                timeline.cues.Add(newCue);
                sceneGO.SetActive(false);
                injected++;
            }
        }

        private void InitializeRenderTextures()
        {
            _currentRT = CreateRT("DemoCurrent");
            _nextRT = CreateRT("DemoNext");
            _outputRT = CreateRT("DemoOutput");
        }

        private RenderTexture CreateRT(string name)
        {
            var rt = new RenderTexture(renderSize.x, renderSize.y, 0, RenderTextureFormat.ARGBHalf)
            {
                name = name,
                useMipMap = false,
                autoGenerateMips = false,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            rt.Create();
            return rt;
        }

        private void ReleaseRenderTextures()
        {
            Release(_currentRT);
            Release(_nextRT);
            Release(_outputRT);
        }

        private void Release(RenderTexture rt)
        {
            if (rt != null)
            {
                rt.Release();
                DestroyImmediate(rt);
            }
        }

        private void ReleaseAllScenes()
        {
            foreach (var scene in _scenes.Values)
            {
                scene.Release();
            }
            _scenes.Clear();
        }

        private void ReleaseMaterials()
        {
            if (_transitionMat != null)
            {
                DestroyImmediate(_transitionMat);
                _transitionMat = null;
            }
            if (_layerBlendMat != null)
            {
                DestroyImmediate(_layerBlendMat);
                _layerBlendMat = null;
            }
        }

        private void CleanupDynamicObjects()
        {
            foreach (var go in _dynamicallyCreatedObjects)
            {
                if (go != null)
                {
                    DestroyImmediate(go);
                }
            }
            _dynamicallyCreatedObjects.Clear();
            _timelineMissingWarned.Clear();
            _timelineStarted = false;
        }

        private void StartScene(int index)
        {
            if (index < 0 || index >= playlist.Count) return;
            _currentIndex = index;
            _elapsedTime = 0f;
            _isTransitioning = false;
            CurrentScene?.Reset();
        }

        private void StartTransition()
        {
            if (_nextIndex < 0) return;
            if (NextScene == null)
            {

                _currentIndex = _nextIndex;
                _nextIndex = -1;
                _elapsedTime = 0f;
                _isTransitioning = false;
                _transitionProgress = 0f;
                CurrentScene?.Reset();
                return;
            }
            float effectiveDuration = transitionDuration;
            if (_currentIndex == 0)
            {

                effectiveDuration = 0f;
            }

            if (effectiveDuration <= 0f)
            {
                _currentIndex = _nextIndex;
                _nextIndex = -1;
                _elapsedTime = 0f;
                _isTransitioning = false;
                _transitionProgress = 0f;
                CurrentScene?.Reset();
                return;
            }

            _isTransitioning = true;
            _transitionProgress = 0f;
            _transitionType = PickTransitionType();
            _transitionSeed = Random.Range(1f, 9999f);
            NextScene?.Reset();
        }

        private void CompleteTransition()
        {
            _isTransitioning = false;
            _transitionProgress = 0f;
            _currentIndex = _nextIndex;
            _nextIndex = -1;
            _elapsedTime = 0f;
        }

        private TransitionType PickTransitionType()
        {

            return (TransitionType)(((int)_transitionType + 1) % System.Enum.GetValues(typeof(TransitionType)).Length);
        }

        private void ApplyTransition(RenderTexture from, RenderTexture to, RenderTexture dest, float t)
        {
            if (_transitionMat == null)
            {
                var shader = Shader.Find("Hidden/DemosceneTransition");
                if (shader == null)
                {
                    Debug.LogWarning("[DemoManager] Hidden/DemosceneTransition shader not found. Falling back to crossfade.");
                    Graphics.Blit(from, dest);
                    return;
                }
                _transitionMat = new Material(shader);
            }

            int typeIdx = _tlTransActive ? (int)_tlTransType : (int)_transitionType;

            _transitionMat.SetTexture("_ToTex", to);
            _transitionMat.SetFloat("_Progress", Mathf.Clamp01(t));
            _transitionMat.SetFloat("_Style", (float)typeIdx);
            _transitionMat.SetFloat("_Seed", _transitionSeed);
            _transitionMat.SetFloat("_Intensity", 1.0f);

            Graphics.Blit(from, dest, _transitionMat);
        }

        private void SetupAudio()
        {
            if (_audioSource == null)
            {
                _audioSource = GetComponent<AudioSource>();
                if (_audioSource == null)
                {
                    _audioSource = gameObject.AddComponent<AudioSource>();
                }
            }

            _audioSource.loop = true;
            _audioSource.playOnAwake = false;
            _audioSource.volume = musicVolume;

            if (!Application.isPlaying)
            {
                return;
            }

            if (demoMusic == null)
            {

                demoMusic = Resources.Load<AudioClip>("Music/demo");
                if (demoMusic == null)
                {

                    demoMusic = Resources.Load<AudioClip>("demo");
                    if (demoMusic == null)
                    {
                        Debug.LogWarning("[Audio] Could not load demo.mp3 from Resources.");
                    }
                }
            }

            if (demoMusic != null)
            {
                _audioSource.clip = demoMusic;
                _audioSource.volume = musicVolume;

                if (playMusicOnStart)
                {
                    if (!_audioSource.isPlaying)
                    {
                        _audioSource.time = startTimeOffset;
                        _audioSource.Play();
                    }
                }
            }
            else
            {
                Debug.LogWarning("[Audio] No audio clip available.");
            }
        }

        private IDemoScene GetSceneById(string sceneId)
        {
            return _scenes.TryGetValue(sceneId, out var scene) ? scene : null;
        }

        private void ApplyLayerBlend(RenderTexture baseRt, RenderTexture layerRt, RenderTexture dest)
        {
            if (_layerBlendMat == null)
            {
                _layerBlendMat = new Material(Shader.Find("Hidden/DemoLayerBlend"));
            }

            if (_layerBlendMat == null)
            {
                Graphics.Blit(layerRt, dest);
                return;
            }

            _layerBlendMat.SetTexture("_BaseTex", baseRt);
            _layerBlendMat.SetTexture("_LayerTex", layerRt);
            if (_layerBlendMat.HasProperty("_KeyThreshold"))
            {
                _layerBlendMat.SetFloat("_KeyThreshold", layerKeyThreshold);
            }
            Graphics.Blit(baseRt, dest, _layerBlendMat);
        }

        private static void SwapRenderTargets(ref RenderTexture a, ref RenderTexture b)
        {
            var temp = a;
            a = b;
            b = temp;
        }

        [System.Serializable]
        public class TimelineEvent
        {
            public string sceneId;
            public float startTime;
            public float endTime;
            public int renderOrder;

            public TimelineEvent(string id, float start, float end = 0f, int order = 0)
            {
                sceneId = id;
                startTime = start;
                endTime = end;
                renderOrder = order;
            }
        }

        void OnGUI()
        {
            if (!showOverlay || !Application.isPlaying) return;

            float tl = _instrTimelineTime;

            GUILayout.BeginArea(new Rect(10, 10, 650, 400));
            GUILayout.Label($"t={tl:F2}s  |  Top={_topSceneThisFrame}  |  Active={_activeTimelineScenes.Count}  |  " +
                            $"SceneUpdates={_sceneUpdateCallsThisFrame}  |  RenderCalls={_renderCallsThisFrame}  |  " +
                            $"Disabled={_disabledScenes.Count}", GUI.skin.box);
            GUILayout.Label("Press R to restart", GUI.skin.label);

            foreach (var s in _activeTimelineScenes)
            {
                int ord = _sceneRenderOrder.TryGetValue(s.SceneId, out var o) ? o : 0;
                bool isPlaceholder = PlaceholderSceneIds.Contains(s.SceneId);
                bool isDisabled = _disabledScenes.Contains(s.SceneId);
                string flag = isDisabled ? " [DIS]" : isPlaceholder ? " [PH]" : "";
                string marker = (s.SceneId == _topSceneThisFrame) ? ">>>" : "   ";
                GUILayout.Label($"{marker} {s.SceneId} (order {ord}){flag}");
            }
            GUILayout.EndArea();
        }
    }
}
