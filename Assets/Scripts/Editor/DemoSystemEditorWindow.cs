using UnityEngine;
using UnityEditor;
using UnityEditor.Callbacks;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace DemoSystem.Editor
{
    public class DemoSystemEditorWindow : EditorWindow
    {
        private enum Tab { Create, Effects, Timeline }
        private Tab _currentTab = Tab.Create;

        private Vector2 _effectListScroll;
        private Vector2 _timelineScroll;
        private int _selectedEffectIndex = -1;
        private string[] _effectNames;
        private MonoBehaviour[] _effectComponents;

        private Type[] _allEffectTypes;
        private string[] _allEffectTypeNames;

        private string _newEffectName;
        private int _templateIndex = 0;
        private static readonly string[] TemplateNames = { "Shader Effect", "CPU Pixel Effect", "Compute Shader Effect" };

        private static string NextAvailableName()
        {
            string dir = Path.Combine(Application.dataPath, "Scripts", "DemoSystem", "Scenes");
            for (int i = 1; i <= 999; i++)
            {
                string name = $"CustomEffect{i:D2}";
                if (!File.Exists(Path.Combine(dir, $"{name}.cs")))
                    return name;
            }
            return "CustomEffect";
        }

        private const string PendingEffectKey = "DemoSystem_PendingEffectClass";

        private DemoManager _demoManager;

        public static void ShowWindow()
        {
            var window = GetWindow<DemoSystemEditorWindow>("DemoSystem");
            window.minSize = new Vector2(450, 400);
        }

        public static void ShowCreateTab()
        {
            var window = GetWindow<DemoSystemEditorWindow>("DemoSystem");
            window.minSize = new Vector2(450, 400);
            window._currentTab = Tab.Create;
            window.Repaint();
        }

        private void OnEnable()
        {
            RefreshEffectList();
        }

        private void OnFocus()
        {
            RefreshEffectList();
        }

        private DemoManager FindDemoManager()
        {
            if (_demoManager == null)
                _demoManager = FindObjectOfType<DemoManager>(true);
            return _demoManager;
        }

        private void RefreshEffectList()
        {
            var scenes = FindObjectsOfType<MonoBehaviour>(true)
                .Where(mb => mb is IDemoScene)
                .OrderBy(mb => ((IDemoScene)mb).SceneId)
                .ToArray();

            _effectComponents = scenes;
            _effectNames = scenes.Select(mb =>
            {
                var s = (IDemoScene)mb;
                return $"{s.DisplayName}  ({s.SceneId})";
            }).ToArray();

            var iface = typeof(IDemoScene);
            _allEffectTypes = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .Where(t => iface.IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract
                         && typeof(MonoBehaviour).IsAssignableFrom(t))
                .OrderBy(t => t.Name)
                .ToArray();
            _allEffectTypeNames = _allEffectTypes.Select(t => t.Name).ToArray();
        }

        private void OnGUI()
        {
            DrawToolbar();

            switch (_currentTab)
            {
                case Tab.Effects:  DrawEffectsTab(); break;
                case Tab.Timeline: DrawTimelineTab(); break;
                case Tab.Create:   DrawCreateTab(); break;
            }
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (GUILayout.Toggle(_currentTab == Tab.Create, "Create New", EditorStyles.toolbarButton))
                _currentTab = Tab.Create;
            if (GUILayout.Toggle(_currentTab == Tab.Effects, "Existing Effects", EditorStyles.toolbarButton))
                _currentTab = Tab.Effects;
            if (GUILayout.Toggle(_currentTab == Tab.Timeline, "Timeline", EditorStyles.toolbarButton))
                _currentTab = Tab.Timeline;
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Refresh", EditorStyles.toolbarButton))
                RefreshEffectList();
            EditorGUILayout.EndHorizontal();
        }

        private static float GetEffectPlayDuration(Type effectType, MonoBehaviour instance = null)
        {
            var field = effectType.GetField("playDuration",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (field == null || field.FieldType != typeof(float)) return 14f;

            if (instance != null)
                return (float)field.GetValue(instance);

            var go = new GameObject { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var comp = go.AddComponent(effectType) as MonoBehaviour;
                if (comp != null)
                {
                    float val = (float)field.GetValue(comp);
                    DestroyImmediate(go);
                    return val;
                }
            }
            catch { }
            DestroyImmediate(go);
            return 14f;
        }

        public static void RebuildTimelineStatic(DemoManager dm) => RebuildTimeline(dm);

        private static void RebuildTimeline(DemoManager dm)
        {
            var idToMb = new Dictionary<string, MonoBehaviour>();
            foreach (var mb in dm.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb is IDemoScene scene)
                    idToMb[scene.SceneId] = mb;
            }

            // Add any effects in the hierarchy that are missing from the timeline
            var existingIds = new HashSet<string>();
            foreach (var evt in dm.timelineEvents)
                existingIds.Add(evt.sceneId);
            foreach (var kvp in idToMb)
            {
                if (!existingIds.Contains(kvp.Key))
                {
                    dm.timelineEvents.Add(new DemoManager.TimelineEvent(kvp.Key, 0f, 0f, 200));
                }
            }

            // Remove timeline entries for effects no longer in the hierarchy
            dm.timelineEvents.RemoveAll(e => !idToMb.ContainsKey(e.sceneId));

            if (dm.timelineEvents.Count == 0) return;

            float cursor = 0f;
            for (int i = 0; i < dm.timelineEvents.Count; i++)
            {
                var evt = dm.timelineEvents[i];
                float dur = 14f;
                if (idToMb.TryGetValue(evt.sceneId, out var mb2))
                    dur = GetEffectPlayDuration(mb2.GetType(), mb2);

                float overlap = (i > 0 && dm.transitionDuration > 0f) ? dm.transitionDuration : 0f;
                float start = Mathf.Max(0f, cursor - overlap);
                evt.startTime = start;
                evt.endTime = start + dur;
                cursor = evt.endTime;
            }

            dm.playlist.Clear();
            foreach (var evt in dm.timelineEvents)
            {
                dm.playlist.Add(new PlaylistItem(evt.sceneId, evt.endTime - evt.startTime));
            }

            EditorUtility.SetDirty(dm);
        }

        private static string GetEffectDescription(Type effectType, MonoBehaviour instance = null)
        {
            if (instance != null)
            {
                var field = effectType.GetField("description",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                if (field != null && field.FieldType == typeof(string))
                    return (string)field.GetValue(instance);
            }

            var staticField = effectType.GetField("description",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (staticField != null)
            {
                var go = new GameObject { hideFlags = HideFlags.HideAndDontSave };
                try
                {
                    var comp = go.AddComponent(effectType) as MonoBehaviour;
                    if (comp != null)
                    {
                        var val = staticField.GetValue(comp) as string;
                        DestroyImmediate(go);
                        return val;
                    }
                }
                catch { }
                DestroyImmediate(go);
            }
            return null;
        }

        private void DrawEffectsTab()
        {
            if (_allEffectTypes == null || _allEffectTypes.Length == 0)
            {
                EditorGUILayout.HelpBox("No effect scripts found in the project. Create a new effect using the Create New tab.", MessageType.Info);
                return;
            }

            var dm = FindDemoManager();

            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.BeginVertical(GUILayout.Width(220));
            EditorGUILayout.LabelField("Available Effects", EditorStyles.boldLabel);
            _effectListScroll = EditorGUILayout.BeginScrollView(_effectListScroll);

            for (int i = 0; i < _allEffectTypes.Length; i++)
            {
                var t = _allEffectTypes[i];
                bool inScene = _effectComponents != null && _effectComponents.Any(mb => mb.GetType() == t);

                EditorGUILayout.BeginHorizontal();

                string label = inScene ? "\u2713 " + t.Name : "   " + t.Name;
                bool selected = _selectedEffectIndex == i;
                bool newSelected = GUILayout.Toggle(selected, label, "Button");
                if (newSelected && !selected) _selectedEffectIndex = i;

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical();
            if (_selectedEffectIndex >= 0 && _selectedEffectIndex < _allEffectTypes.Length)
            {
                DrawEffectTypeDetail(_allEffectTypes[_selectedEffectIndex], dm);
            }
            else
            {
                EditorGUILayout.HelpBox("Select an effect from the list.\n\n\u2713 = added to DemoSystem in this scene.", MessageType.Info);
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.EndHorizontal();
        }

        private void DrawEffectTypeDetail(Type effectType, DemoManager dm)
        {
            MonoBehaviour existingMb = _effectComponents != null
                ? _effectComponents.FirstOrDefault(mb => mb.GetType() == effectType)
                : null;
            bool inScene = existingMb != null;

            EditorGUILayout.LabelField(effectType.Name, EditorStyles.boldLabel);

            string desc = GetEffectDescription(effectType, existingMb);
            if (!string.IsNullOrEmpty(desc))
            {
                EditorGUILayout.Space(2);
                var descStyle = new GUIStyle(EditorStyles.wordWrappedLabel)
                {
                    fontStyle = FontStyle.Italic,
                    normal = { textColor = new Color(0.7f, 0.85f, 1f) }
                };
                EditorGUILayout.LabelField(desc, descStyle);
                EditorGUILayout.Space(4);
            }

            if (inScene)
            {
                var scene = (IDemoScene)existingMb;
                EditorGUILayout.LabelField("Status", "Added to DemoSystem");
                EditorGUILayout.LabelField("Scene ID", scene.SceneId);
                EditorGUILayout.Space();

                EditorGUILayout.LabelField("Settings", EditorStyles.boldLabel);
                var so = new SerializedObject(existingMb);
                so.Update();
                var prop = so.GetIterator();
                prop.NextVisible(true);
                while (prop.NextVisible(false))
                {
                    EditorGUILayout.PropertyField(prop, true);
                }
                so.ApplyModifiedProperties();

                EditorGUILayout.Space();
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Select in Hierarchy"))
                {
                    Selection.activeGameObject = existingMb.gameObject;
                    EditorGUIUtility.PingObject(existingMb.gameObject);
                }
                if (GUILayout.Button("Open Script"))
                {
                    var script = MonoScript.FromMonoBehaviour(existingMb);
                    if (script != null) AssetDatabase.OpenAsset(script);
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space();
                GUI.backgroundColor = new Color(1f, 0.6f, 0.3f);
                if (GUILayout.Button("Remove from DemoSystem"))
                {
                    RemoveEffectFromScene(existingMb);
                }
                GUI.backgroundColor = Color.white;

                EditorGUILayout.Space();
                GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
                if (GUILayout.Button("Delete Effect (remove + delete files)"))
                {
                    DeleteEffect(existingMb);
                }
                GUI.backgroundColor = Color.white;
            }
            else
            {
                EditorGUILayout.LabelField("Status", "Not in scene");
                EditorGUILayout.Space();

                if (dm == null)
                {
                    EditorGUILayout.HelpBox("Create a DemoManager first (DemoSystem > Create DemoManager).", MessageType.Warning);
                }
                else
                {
                    EditorGUILayout.HelpBox("This effect exists in the project but is not in the current scene. Click below to add it.", MessageType.Info);
                    EditorGUILayout.Space();

                    GUI.backgroundColor = new Color(0.4f, 1f, 0.4f);
                    if (GUILayout.Button("Add to DemoSystem", GUILayout.Height(30)))
                    {
                        AddEffectToScene(effectType, dm);
                    }
                    GUI.backgroundColor = Color.white;
                }

                EditorGUILayout.Space();
                if (GUILayout.Button("Open Script"))
                {
                    string scriptPath = $"Assets/Scripts/DemoSystem/Scenes/{effectType.Name}.cs";
                    var scriptAsset = AssetDatabase.LoadAssetAtPath<MonoScript>(scriptPath);
                    if (scriptAsset != null) AssetDatabase.OpenAsset(scriptAsset);
                }
            }
        }

        private void AddEffectToScene(Type effectType, DemoManager dm)
        {
            var go = new GameObject(effectType.Name);
            go.transform.SetParent(dm.transform);
            var comp = go.AddComponent(effectType);
            go.SetActive(false);
            Undo.RegisterCreatedObjectUndo(go, $"Add {effectType.Name} to DemoSystem");

            string sceneId = effectType.Name.ToLowerInvariant();
            var scene = comp as IDemoScene;
            if (scene != null) sceneId = scene.SceneId;

            float dur = GetEffectPlayDuration(effectType, comp as MonoBehaviour);

            float lastEnd = 0f;
            foreach (var evt in dm.timelineEvents)
                if (evt.endTime > lastEnd) lastEnd = evt.endTime;

            float overlap = dm.timelineEvents.Count > 0 ? dm.transitionDuration : 0f;
            float start = Mathf.Max(0f, lastEnd - overlap);
            dm.timelineEvents.Add(new DemoManager.TimelineEvent(sceneId, start, start + dur, 200));
            dm.playlist.Add(new PlaylistItem(sceneId, dur));
            EditorUtility.SetDirty(dm);

            Selection.activeGameObject = go;
            RefreshEffectList();
        }

        private void RemoveEffectFromScene(MonoBehaviour effectMb)
        {
            var scene = (IDemoScene)effectMb;
            string id = scene.SceneId;

            if (!EditorUtility.DisplayDialog("Remove Effect",
                $"Remove '{scene.DisplayName}' from the DemoSystem?\n\nThis removes the GameObject but keeps the script files.",
                "Remove", "Cancel"))
                return;

            var dm = FindDemoManager();
            if (dm != null)
            {
                dm.timelineEvents.RemoveAll(e => e.sceneId == id);
                dm.playlist.RemoveAll(p => p.sceneId == id);
                EditorUtility.SetDirty(dm);
            }

            Undo.DestroyObjectImmediate(effectMb.gameObject);
            _selectedEffectIndex = -1;
            RefreshEffectList();
        }

        private void DeleteEffect(MonoBehaviour effectMb)
        {
            var scene = (IDemoScene)effectMb;
            string id = scene.SceneId;
            string typeName = effectMb.GetType().Name;

            int choice = EditorUtility.DisplayDialogComplex(
                "Delete Effect",
                $"Delete '{scene.DisplayName}' ({typeName})?\n\n" +
                "This will remove the GameObject from the scene and clean up timeline/playlist references.\n\n" +
                "Do you also want to delete the script and shader files from disk?",
                "Delete All (GameObject + Files)",
                "Cancel",
                "GameObject Only");

            if (choice == 1) return;

            bool removeFiles = choice == 0;

            var dm = FindDemoManager();
            if (dm != null)
            {
                dm.timelineEvents.RemoveAll(e => e.sceneId == id);
                dm.playlist.RemoveAll(p => p.sceneId == id);
                EditorUtility.SetDirty(dm);
            }

            Undo.DestroyObjectImmediate(effectMb.gameObject);

            if (removeFiles)
            {
                string[] searchPaths = {
                    $"Assets/Scripts/DemoSystem/Scenes/{typeName}.cs",
                    $"Assets/Scripts/DemoSystem/Scenes/{typeName}.shader",
                    $"Assets/Shaders/{typeName}.shader",
                };
                foreach (var path in searchPaths)
                {
                    if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null)
                    {
                        AssetDatabase.DeleteAsset(path);
                    }
                }
            }

            _selectedEffectIndex = -1;
            RefreshEffectList();
            AssetDatabase.Refresh();
        }

        private void DrawTimelineTab()
        {
            var dm = FindDemoManager();
            if (dm == null)
            {
                EditorGUILayout.HelpBox("No DemoManager found in the scene.", MessageType.Warning);
                return;
            }

            EditorGUILayout.LabelField("Timeline Events", EditorStyles.boldLabel);

            var so = new SerializedObject(dm);
            so.Update();

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Transition Settings", EditorStyles.boldLabel);
            var transDurProp = so.FindProperty("transitionDuration");
            if (transDurProp != null)
            {
                EditorGUILayout.PropertyField(transDurProp, new GUIContent("Transition Duration (s)"));
            }

            string[] transitionNames = System.Enum.GetNames(typeof(TransitionType));
            EditorGUILayout.HelpBox(
                "Transitions auto-cycle between effects: " + string.Join(", ", transitionNames) +
                ".\nSet duration to 0 for hard cuts. Timeline events overlap by this duration for smooth blending.",
                MessageType.Info);

            EditorGUILayout.Space(4);

            string[] availableIds = _effectComponents != null
                ? _effectComponents.Select(mb => ((IDemoScene)mb).SceneId).ToArray()
                : new string[0];

            var timelineEventsProp = so.FindProperty("timelineEvents");
            if (timelineEventsProp != null)
            {
                if (availableIds.Length == 0)
                {
                    EditorGUILayout.HelpBox("No effects found in the scene. Create some effects first using the Create New tab.", MessageType.Info);
                    so.ApplyModifiedProperties();
                    return;
                }

                _timelineScroll = EditorGUILayout.BeginScrollView(_timelineScroll);

                EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
                EditorGUILayout.LabelField("Effect", EditorStyles.miniLabel, GUILayout.Width(140));
                EditorGUILayout.LabelField("Start (s)", EditorStyles.miniLabel, GUILayout.Width(60));
                EditorGUILayout.LabelField("End (s)", EditorStyles.miniLabel, GUILayout.Width(60));
                EditorGUILayout.LabelField("Order", EditorStyles.miniLabel, GUILayout.Width(50));
                EditorGUILayout.LabelField("", GUILayout.Width(20));
                EditorGUILayout.EndHorizontal();

                for (int i = 0; i < timelineEventsProp.arraySize; i++)
                {
                    var evt = timelineEventsProp.GetArrayElementAtIndex(i);
                    var sceneIdProp = evt.FindPropertyRelative("sceneId");
                    string currentId = sceneIdProp.stringValue;

                    int selectedIdx = Array.IndexOf(availableIds, currentId);
                    bool isOrphan = selectedIdx < 0 && !string.IsNullOrEmpty(currentId);

                    if (isOrphan)
                        GUI.backgroundColor = new Color(1f, 0.7f, 0.7f);

                    EditorGUILayout.BeginHorizontal();

                    if (isOrphan)
                    {
                        EditorGUILayout.LabelField(currentId + " (missing)", GUILayout.Width(140));
                    }
                    else
                    {
                        int newIdx = EditorGUILayout.Popup(selectedIdx, availableIds, GUILayout.Width(140));
                        if (newIdx >= 0 && newIdx != selectedIdx)
                            sceneIdProp.stringValue = availableIds[newIdx];
                    }

                    EditorGUILayout.PropertyField(evt.FindPropertyRelative("startTime"), GUIContent.none, GUILayout.Width(60));
                    EditorGUILayout.PropertyField(evt.FindPropertyRelative("endTime"), GUIContent.none, GUILayout.Width(60));
                    EditorGUILayout.PropertyField(evt.FindPropertyRelative("renderOrder"), GUIContent.none, GUILayout.Width(50));
                    if (GUILayout.Button("X", GUILayout.Width(20)))
                    {
                        timelineEventsProp.DeleteArrayElementAtIndex(i);
                        break;
                    }
                    EditorGUILayout.EndHorizontal();

                    if (isOrphan)
                        GUI.backgroundColor = Color.white;
                }

                EditorGUILayout.EndScrollView();

                EditorGUILayout.Space();
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Add Effect to Timeline"))
                {
                    so.ApplyModifiedProperties();
                    var existingIds = new HashSet<string>();
                    foreach (var evt in dm.timelineEvents)
                        existingIds.Add(evt.sceneId);

                    float lastEnd = 0f;
                    foreach (var evt in dm.timelineEvents)
                        if (evt.endTime > lastEnd) lastEnd = evt.endTime;

                    float overlap = dm.transitionDuration;
                    bool added = false;
                    var idToMb = new Dictionary<string, MonoBehaviour>();
                    foreach (var mb in dm.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (mb is IDemoScene s) idToMb[s.SceneId] = mb;
                    }
                    foreach (string id in availableIds)
                    {
                        if (existingIds.Contains(id)) continue;
                        float dur = idToMb.TryGetValue(id, out var mb2)
                            ? GetEffectPlayDuration(mb2.GetType(), mb2) : 14f;
                        float start = added || dm.timelineEvents.Count > 0
                            ? Mathf.Max(0f, lastEnd - overlap) : 0f;
                        dm.timelineEvents.Add(new DemoManager.TimelineEvent(id, start, start + dur, 200));
                        dm.playlist.Add(new PlaylistItem(id, dur));
                        lastEnd = start + dur;
                        added = true;
                    }
                    if (!added)
                    {
                        float start = dm.timelineEvents.Count > 0
                            ? Mathf.Max(0f, lastEnd - overlap) : 0f;
                        dm.timelineEvents.Add(new DemoManager.TimelineEvent(
                            availableIds.Length > 0 ? availableIds[0] : "", start, start + 14f, 200));
                    }
                    EditorUtility.SetDirty(dm);
                    so.Update();
                }
                if (GUILayout.Button("Sort by Start Time"))
                {
                    so.ApplyModifiedProperties();
                    dm.timelineEvents.Sort((a, b) => a.startTime.CompareTo(b.startTime));
                    EditorUtility.SetDirty(dm);
                    so.Update();
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(4);
                GUI.backgroundColor = new Color(0.5f, 0.9f, 1f);
                if (GUILayout.Button("Rebuild Timeline", GUILayout.Height(26)))
                {
                    so.ApplyModifiedProperties();
                    RebuildTimeline(dm);
                    so.Update();
                }
                GUI.backgroundColor = Color.white;

                if (timelineEventsProp.arraySize > 0)
                {
                    bool hasMissing = false;
                    var availableSet = new HashSet<string>(availableIds);
                    for (int i = 0; i < timelineEventsProp.arraySize; i++)
                    {
                        string sid = timelineEventsProp.GetArrayElementAtIndex(i)
                            .FindPropertyRelative("sceneId").stringValue;
                        if (!availableSet.Contains(sid)) { hasMissing = true; break; }
                    }

                    EditorGUILayout.Space();
                    EditorGUILayout.BeginHorizontal();

                    if (hasMissing)
                    {
                        GUI.backgroundColor = new Color(1f, 0.85f, 0.4f);
                        if (GUILayout.Button("Remove Missing Effects"))
                        {
                            so.ApplyModifiedProperties();
                            dm.timelineEvents.RemoveAll(e => !availableSet.Contains(e.sceneId));
                            dm.playlist.RemoveAll(p => !availableSet.Contains(p.sceneId));
                            EditorUtility.SetDirty(dm);
                            so.Update();
                        }
                        GUI.backgroundColor = Color.white;
                    }

                    GUI.backgroundColor = new Color(1f, 0.6f, 0.3f);
                    if (GUILayout.Button("Clear All"))
                    {
                        if (EditorUtility.DisplayDialog("Clear Timeline",
                            "Remove all timeline events and playlist entries?", "Clear", "Cancel"))
                        {
                            timelineEventsProp.ClearArray();
                            var playlistProp = so.FindProperty("playlist");
                            if (playlistProp != null) playlistProp.ClearArray();
                        }
                    }
                    GUI.backgroundColor = Color.white;
                    EditorGUILayout.EndHorizontal();
                }
            }

            so.ApplyModifiedProperties();
        }

        private void DrawCreateTab()
        {
            if (string.IsNullOrEmpty(_newEffectName))
                _newEffectName = NextAvailableName();

            EditorGUILayout.LabelField("Create New Effect", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            _newEffectName = EditorGUILayout.TextField("Effect Name", _newEffectName);
            _templateIndex = EditorGUILayout.Popup("Template", _templateIndex, TemplateNames);

            EditorGUILayout.Space();

            string className = SanitizeClassName(_newEffectName);
            string effectId = className.ToLowerInvariant();
            EditorGUILayout.LabelField("Class Name", className);
            EditorGUILayout.LabelField("Scene ID", effectId);

            EditorGUILayout.Space();

            string[] descriptions = {
                "GPU shader-based effect. Best for fullscreen procedural visuals (plasma, tunnels, fractals). Renders via Graphics.Blit with a custom shader.",
                "CPU pixel buffer effect. Best for retro-style effects that manipulate individual pixels. Renders to a Texture2D then blits to the target.",
                "Compute shader effect. Best for particle systems, simulations, and massively parallel effects. Uses ComputeShader for GPU computation."
            };
            EditorGUILayout.HelpBox(descriptions[_templateIndex], MessageType.Info);

            EditorGUILayout.Space();

            bool valid = !string.IsNullOrEmpty(className) && char.IsLetter(className[0]);
            string outputPath = $"Assets/Scripts/DemoSystem/Scenes/{className}.cs";
            string shaderPath = $"Assets/Scripts/DemoSystem/Scenes/{className}.shader";
            bool fileExists = File.Exists(Path.Combine(Application.dataPath, "..", outputPath));

            if (fileExists)
            {
                EditorGUILayout.HelpBox($"A file named {className}.cs already exists!", MessageType.Error);
            }

            EditorGUI.BeginDisabledGroup(!valid || fileExists);
            if (GUILayout.Button("Create Effect", GUILayout.Height(30)))
            {
                CreateEffectFromTemplate(className, effectId, _templateIndex);
            }
            EditorGUI.EndDisabledGroup();
        }

        private static string SanitizeClassName(string name)
        {
            var sb = new System.Text.StringBuilder();
            bool nextUpper = true;
            foreach (char c in name)
            {
                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(nextUpper ? char.ToUpper(c) : c);
                    nextUpper = false;
                }
                else
                {
                    nextUpper = true;
                }
            }
            return sb.ToString();
        }

        private void CreateEffectFromTemplate(string className, string effectId, int templateIndex)
        {
            string scriptsDir = "Assets/Scripts/DemoSystem/Scenes";
            string scriptPath = Path.Combine(scriptsDir, $"{className}.cs");

            string code;
            switch (templateIndex)
            {
                case 0: code = GenerateShaderTemplate(className, effectId); break;
                case 1: code = GenerateCpuPixelTemplate(className, effectId); break;
                case 2: code = GenerateComputeTemplate(className, effectId); break;
                default: return;
            }

            File.WriteAllText(scriptPath, code);

            if (templateIndex == 0)
            {
                string shaderPath = Path.Combine(scriptsDir, $"{className}.shader");
                string shaderCode = GenerateShaderFile(className);
                File.WriteAllText(shaderPath, shaderCode);
            }

            EditorPrefs.SetString(PendingEffectKey, className);
            EditorPrefs.SetString("DemoSystem_PendingScriptPath", scriptPath);
            _newEffectName = null;
            AssetDatabase.Refresh();
        }

        [DidReloadScripts]
        private static void OnScriptsReloaded()
        {
            string pendingClass = EditorPrefs.GetString(PendingEffectKey, "");
            if (string.IsNullOrEmpty(pendingClass)) return;
            EditorPrefs.DeleteKey(PendingEffectKey);

            var iface = typeof(IDemoScene);
            Type effectType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == pendingClass && iface.IsAssignableFrom(t)
                                     && !t.IsInterface && !t.IsAbstract);

            if (effectType == null) return;

            var dm = FindObjectOfType<DemoManager>(true);
            if (dm != null)
            {
                if (dm.GetComponentsInChildren<MonoBehaviour>(true)
                    .Any(mb => mb.GetType() == effectType))
                    return;

                var go = new GameObject(pendingClass);
                go.transform.SetParent(dm.transform);
                var comp = go.AddComponent(effectType);
                go.SetActive(false);
                Undo.RegisterCreatedObjectUndo(go, $"Add {pendingClass} to DemoSystem");

                string sceneId = pendingClass.ToLowerInvariant();
                var scene = comp as IDemoScene;
                if (scene != null) sceneId = scene.SceneId;

                float dur = GetEffectPlayDuration(effectType, comp as MonoBehaviour);

                float lastEnd = 0f;
                foreach (var evt in dm.timelineEvents)
                    if (evt.endTime > lastEnd) lastEnd = evt.endTime;

                float overlap = dm.timelineEvents.Count > 0 ? dm.transitionDuration : 0f;
                float start = Mathf.Max(0f, lastEnd - overlap);
                dm.timelineEvents.Add(new DemoManager.TimelineEvent(sceneId, start, start + dur, 200));
                dm.playlist.Add(new PlaylistItem(sceneId, dur));

                EditorUtility.SetDirty(dm);
                Selection.activeGameObject = go;
            }

            string pendingScript = EditorPrefs.GetString("DemoSystem_PendingScriptPath", "");
            EditorPrefs.DeleteKey("DemoSystem_PendingScriptPath");
            if (!string.IsNullOrEmpty(pendingScript))
            {
                var scriptAsset = AssetDatabase.LoadAssetAtPath<MonoScript>(pendingScript);
                if (scriptAsset != null)
                    AssetDatabase.OpenAsset(scriptAsset);
            }

            var window = GetWindow<DemoSystemEditorWindow>("DemoSystem");
            if (window != null)
            {
                window.RefreshEffectList();
                window.Repaint();
            }
        }

        private string GenerateShaderTemplate(string className, string effectId)
        {
            return $@"using UnityEngine;

namespace DemoSystem.Scenes
{{
    // ========================================================================
    // SHADER EFFECT TEMPLATE
    // ========================================================================
    // This effect renders using a GPU shader ({className}.shader in the same folder).
    // Perfect for: plasma, tunnels, fractals, color cycling, distortion effects.
    //
    // HOW IT WORKS:
    //   1. OnInit()   - loads the shader and creates a material
    //   2. OnRender() - passes parameters to the shader, then blits to screen
    //
    // QUICK START:
    //   - Edit the .shader file to change the visual output
    //   - Pass custom parameters via EffectMaterial.SetFloat / SetColor / SetVector
    //   - The 'Time' property gives you elapsed time (already scaled by 'speed')
    //   - 'Width' and 'Height' give you the current render resolution
    //
    // EXAMPLES FROM INCLUDED EFFECTS:
    //   - Effect17 (SkyRocket):  shader-based with _Time2 for animation
    //   - Effect20 (RotoZoomer): shader UV manipulation for rotation + zoom
    //   - Effect23 (Euphoria):   multi-pass shader with palette cycling
    //   - Effect29 (VoxelLandscape): raymarching shader for 3D voxels
    // ========================================================================
    public class {className} : CustomEffect
    {{
        protected override void OnInit()
        {{
            effectId = ""{effectId}"";
            effectName = ""{className}"";

            // Load the companion shader file (DemoSystem/{className})
            // The shader must exist at: Assets/Scripts/DemoSystem/Scenes/{className}.shader
            LoadShader(""DemoSystem/{className}"");
        }}

        protected override void OnRender(RenderTexture target)
        {{
            if (EffectMaterial == null) return;

            // Pass time to the shader - this drives all animation
            // Change '_Time2' to match your shader's property name
            EffectMaterial.SetFloat(""_Time2"", Time);

            // TRY: Add more shader parameters for interactive control:
            // EffectMaterial.SetFloat(""_Scale"", 5.0f);
            // EffectMaterial.SetColor(""_Color1"", Color.red);
            // EffectMaterial.SetVector(""_Resolution"", new Vector4(Width, Height, 0, 0));

            // Render the shader fullscreen to the target
            Graphics.Blit(null, target, EffectMaterial);
        }}

        // TRY: Override OnUpdate(float deltaTime) if you need per-frame logic
        //   beyond what the shader does (e.g. parameter smoothing, state machines)
        //
        // TRY: Override OnResize(int width, int height) if you need extra render
        //   textures or buffers sized to the output
        //
        // TRY: Override OnRelease() to clean up any extra resources you create
    }}
}}
";
        }

        private string GenerateCpuPixelTemplate(string className, string effectId)
        {
            return $@"using UnityEngine;

namespace DemoSystem.Scenes
{{
    // ========================================================================
    // CPU PIXEL EFFECT TEMPLATE
    // ========================================================================
    // This effect renders by writing pixels on the CPU, then uploading to GPU.
    // Perfect for: retro effects, plasma, fire, water, cellular automata,
    //              anything that manipulates individual pixels.
    //
    // HOW IT WORKS:
    //   1. OnResize() - allocates a Texture2D and pixel buffer
    //   2. OnRender() - fills pixel buffer with colors, uploads, then blits
    //
    // QUICK START:
    //   - Change the math in the pixel loop to create your effect
    //   - Use 'Time' for animation, 'Width'/'Height' for dimensions
    //   - For better performance, reduce maxWidth/maxHeight (renders at low
    //     res then upscales with bilinear filtering - looks great for retro)
    //
    // EXAMPLES FROM INCLUDED EFFECTS:
    //   - Effect10 (Plasma):     classic demoscene plasma with sine waves
    //   - Effect6  (RGB):        kaleidoscopic symmetry + distance fields
    //   - Effect12 (Rotazoomer): rotating/zooming texture lookup
    //   - Effect16 (SolarWinds): particle simulation drawn to pixel buffer
    //
    // PERFORMANCE TIP: maxWidth/maxHeight default to 480. Lowering these
    //   values (e.g. 240x240) gives a retro pixel look AND runs faster.
    //   The result is automatically upscaled to fill the render target.
    // ========================================================================
    public class {className} : CustomEffect
    {{
        private Texture2D _tex;
        private Color32[] _pixels;

        protected override void OnInit()
        {{
            effectId = ""{effectId}"";
            effectName = ""{className}"";

            // TRY: Lower these for a chunky retro look (great for old-school effects)
            // maxWidth = 320;
            // maxHeight = 240;
        }}

        protected override void OnResize(int width, int height)
        {{
            // CreateTexture respects maxWidth/maxHeight automatically
            _tex = CreateTexture(width, height);
            _pixels = new Color32[Width * Height];
        }}

        protected override void OnRender(RenderTexture target)
        {{
            if (_pixels == null) return;

            // ============================================================
            // PIXEL LOOP - This is where you create your effect!
            // Each pixel gets a color based on its position and time.
            // ============================================================
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {{
                // Normalize coordinates to 0..1 range
                float u = (float)x / Width;
                float v = (float)y / Height;

                // TRY: Change these sine wave formulas to create different patterns
                // TRY: Replace with Mathf.PerlinNoise(u * 5 + Time, v * 5) for noise
                // TRY: Use distance from center: Mathf.Sqrt((u-0.5f)*(u-0.5f) + (v-0.5f)*(v-0.5f))
                float r = (Mathf.Sin(u * 10f + Time) + 1f) * 0.5f;
                float g = (Mathf.Sin(v * 10f + Time * 1.3f) + 1f) * 0.5f;
                float b = (Mathf.Sin((u + v) * 8f + Time * 0.7f) + 1f) * 0.5f;

                _pixels[y * Width + x] = new Color32(
                    (byte)(r * 255), (byte)(g * 255), (byte)(b * 255), 255);
            }}

            // Upload pixels to texture and render
            _tex.SetPixels32(_pixels);
            _tex.Apply(false);
            Graphics.Blit(_tex, target);
        }}

        protected override void OnRelease()
        {{
            if (_tex != null) {{ DestroyImmediate(_tex); _tex = null; }}
        }}

        // TRY: Override OnUpdate(float deltaTime) for state that accumulates
        //   between frames (particle positions, simulation grids, etc.)
        //
        // TRY: Add [Header(""""Visuals"""")] public fields above to expose parameters
        //   in the Unity Inspector, e.g.:
        //   [Range(1, 20)] public float waveFrequency = 10f;
        //   [Range(0, 1)]  public float intensity = 1f;
    }}
}}
";
        }

        private string GenerateComputeTemplate(string className, string effectId)
        {
            return $@"using UnityEngine;

namespace DemoSystem.Scenes
{{
    // ========================================================================
    // COMPUTE SHADER EFFECT TEMPLATE
    // ========================================================================
    // This effect uses a compute shader for massively parallel GPU computation.
    // Perfect for: particle systems, fluid simulation, game of life, GPU physics,
    //              anything that benefits from thousands of parallel threads.
    //
    // HOW IT WORKS:
    //   1. OnInit()   - loads the compute shader
    //   2. OnResize() - creates a RenderTexture with random-write enabled
    //   3. OnRender() - dispatches the compute shader, then blits to screen
    //
    // SETUP REQUIRED:
    //   - Create a .compute file: Assets/Scripts/DemoSystem/Scenes/{className}.compute
    //   - Or use a regular shader for post-processing (included by default)
    //
    // QUICK START (with regular shader, as included):
    //   - Edit the companion .shader file to change visuals
    //   - This works identically to a Shader Effect but gives you the
    //     _rt RenderTexture for multi-pass or feedback effects
    //
    // QUICK START (with compute shader):
    //   - Create a .compute file with a kernel that writes to a RWTexture2D
    //   - Use ComputeShader.Dispatch() to run it
    //   - Use ComputeBuffers for particle data, simulation grids, etc.
    //
    // EXAMPLES FROM INCLUDED EFFECTS:
    //   - Effect21 (BouncingGems):  compute-style particle simulation
    //   - Effect28 (PlasmaCube):    3D voxel rendering with GPU compute
    //   - Effect25 (Flux):          GPU field/flow simulation
    //   - Effect27 (Metaballs):     implicit surface rendering
    //
    // IMPORTANT: Always release ComputeBuffers and RenderTextures in OnRelease()
    //   to avoid GPU memory leaks!
    // ========================================================================
    public class {className} : CustomEffect
    {{
        private RenderTexture _rt;

        protected override void OnInit()
        {{
            effectId = ""{effectId}"";
            effectName = ""{className}"";

            // This loads a regular shader. For a compute shader, use:
            // _computeShader = Resources.Load<ComputeShader>(""YourComputeShader"");
            LoadShader(""DemoSystem/{className}"");
        }}

        protected override void OnResize(int width, int height)
        {{
            // Release old texture before creating a new one
            if (_rt != null) _rt.Release();

            // enableRandomWrite is required for compute shader output (UAV)
            _rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            _rt.enableRandomWrite = true;
            _rt.Create();

            // TRY: Create ComputeBuffers here for particle/simulation data:
            // _particleBuffer = new ComputeBuffer(particleCount, sizeof(float) * 4);
        }}

        protected override void OnRender(RenderTexture target)
        {{
            if (EffectMaterial == null) return;

            EffectMaterial.SetFloat(""_Time2"", Time);

            // For a regular shader effect, blit directly:
            Graphics.Blit(null, target, EffectMaterial);

            // TRY: For compute shader, dispatch then blit the result:
            // int kernel = _computeShader.FindKernel(""CSMain"");
            // _computeShader.SetTexture(kernel, ""Result"", _rt);
            // _computeShader.SetFloat(""_Time"", Time);
            // _computeShader.Dispatch(kernel, Width / 8, Height / 8, 1);
            // Graphics.Blit(_rt, target);

            // TRY: For feedback effects (trails, blur), blit _rt to target,
            //   then blit target back to _rt with a fade shader
        }}

        protected override void OnRelease()
        {{
            // Always release GPU resources to prevent memory leaks
            if (_rt != null) {{ _rt.Release(); _rt = null; }}

            // TRY: Release compute buffers here:
            // if (_particleBuffer != null) {{ _particleBuffer.Release(); _particleBuffer = null; }}
        }}
    }}
}}
";
        }

        private string GenerateShaderFile(string className)
        {
            return $@"// ========================================================================
// SHADER FILE for {className}
// ========================================================================
// This shader is rendered fullscreen via Graphics.Blit() from the C# script.
// Edit the frag() function below to change what you see on screen.
//
// COORDINATES:
//   i.uv = screen position, (0,0) bottom-left to (1,1) top-right
//   _Time2 = elapsed time in seconds (driven by the C# script)
//
// TRY THESE MODIFICATIONS:
//   - Change _Scale to make the pattern larger or smaller
//   - Change _Color1/_Color2 for different color schemes
//   - Add more sin() waves for complex interference patterns
//   - Use distance from center: length(uv - 0.5) for radial effects
//   - Use atan2(uv.y - 0.5, uv.x - 0.5) for spiral/rotation effects
//
// REFERENCE: Look at Effect17.shader, Effect20.shader, Effect23.shader
//   in Assets/Scripts/DemoSystem/Scenes/ for more complex examples.
// ========================================================================
Shader ""DemoSystem/{className}""
{{
    Properties
    {{
        _Time2 (""Time"", Float) = 0
        // TRY: Add your own properties here - they show up in the Material inspector
        _Color1 (""Color 1"", Color) = (0.1, 0.3, 0.8, 1)
        _Color2 (""Color 2"", Color) = (0.9, 0.2, 0.4, 1)
        _Speed (""Speed"", Float) = 1.0
        _Scale (""Scale"", Float) = 5.0
    }}
    SubShader
    {{
        Pass
        {{
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include ""UnityCG.cginc""

            float _Time2;
            float4 _Color1;
            float4 _Color2;
            float _Speed;
            float _Scale;

            struct appdata {{ float4 vertex : POSITION; float2 uv : TEXCOORD0; }};
            struct v2f {{ float2 uv : TEXCOORD0; float4 vertex : SV_POSITION; }};

            v2f vert(appdata v)
            {{
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }}

            // ============================================================
            // FRAGMENT SHADER - This is where the magic happens!
            // Change the math below to create your visual effect.
            // ============================================================
            float4 frag(v2f i) : SV_Target
            {{
                float2 uv = i.uv;
                float t = _Time2 * _Speed;

                // Simple interference pattern: two sine waves multiplied
                // TRY: Add more terms for complexity
                // TRY: Replace sin() with cos(), tan(), frac(), abs()
                float v = sin(uv.x * _Scale + t) * sin(uv.y * _Scale + t * 0.7);
                v = v * 0.5 + 0.5;

                // Blend between two colors based on the pattern value
                return lerp(_Color1, _Color2, v);
            }}
            ENDCG
        }}
    }}
}}
";
        }
    }
}
