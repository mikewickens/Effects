using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;

namespace DemoSystem.Editor
{
    public static class DemoSystemMenuItems
    {
        [MenuItem("DemoSystem/New Scene", false, 1)]
        private static void NewDemoScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.gameObject.AddComponent<DemoCameraRenderHook>();
            }

            var go = new GameObject("DemoSystem");
            var dm = go.AddComponent<DemoManager>();
            dm.autoCreateMissingScenes = false;
            dm.forceDefaultTimelineOnPlay = false;

            var path = EditorUtility.SaveFilePanelInProject(
                "Save New Scene", "NewScene", "unity",
                "Choose where to save the new scene.", "Assets/Scenes");

            if (!string.IsNullOrEmpty(path))
            {
                EditorSceneManager.SaveScene(scene, path);
            }

            Selection.activeGameObject = go;
            Debug.Log("[DemoSystem] New scene created with Main Camera + DemoSystem. Use DemoSystem > Create New Effect to add effects.");
        }

        [MenuItem("DemoSystem/Effect Manager", false, 10)]
        private static void OpenEffectManager()
        {
            DemoSystemEditorWindow.ShowWindow();
        }

        [MenuItem("DemoSystem/Create New Effect...", false, 20)]
        private static void CreateNewEffect()
        {
            DemoSystemEditorWindow.ShowCreateTab();
        }

        [MenuItem("DemoSystem/Rebuild Timeline", false, 30)]
        private static void RebuildTimeline()
        {
            var dm = Object.FindObjectOfType<DemoManager>(true);
            if (dm == null)
            {
                EditorUtility.DisplayDialog("DemoSystem", "No DemoManager found in the scene.", "OK");
                return;
            }

            if (dm.timelineEvents.Count == 0)
            {
                EditorUtility.DisplayDialog("DemoSystem",
                    "No timeline events to rebuild. Add effects first using the Effect Manager.", "OK");
                return;
            }

            DemoSystemEditorWindow.RebuildTimelineStatic(dm);
            Debug.Log($"[DemoSystem] Timeline rebuilt: {dm.timelineEvents.Count} events recalculated.");
        }

        [MenuItem("DemoSystem/Select DemoManager", false, 100)]
        private static void SelectDemoManager()
        {
            var dm = Object.FindObjectOfType<DemoManager>(true);
            if (dm != null)
            {
                Selection.activeGameObject = dm.gameObject;
                EditorGUIUtility.PingObject(dm.gameObject);
            }
            else
            {
                EditorUtility.DisplayDialog("DemoSystem", "No DemoManager found in the scene.", "OK");
            }
        }

        [MenuItem("DemoSystem/List All Effects", false, 110)]
        private static void ListAllEffects()
        {
            var scenes = Object.FindObjectsOfType<MonoBehaviour>(true)
                .Where(mb => mb is IDemoScene)
                .Select(mb => (IDemoScene)mb)
                .OrderBy(s => s.SceneId)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.Log("[DemoSystem] No effects found in the current scene.");
                return;
            }

            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"[DemoSystem] {scenes.Length} effects found:");
            foreach (var s in scenes)
            {
                sb.AppendLine($"  {s.SceneId,-20} {s.DisplayName}");
            }
            Debug.Log(sb.ToString());
        }

        [MenuItem("DemoSystem/Create DemoManager", false, 200)]
        private static void CreateDemoManager()
        {
            var existing = Object.FindObjectOfType<DemoManager>(true);
            if (existing != null)
            {
                EditorUtility.DisplayDialog("DemoSystem", "A DemoManager already exists in the scene.", "OK");
                Selection.activeGameObject = existing.gameObject;
                return;
            }

            var go = new GameObject("DemoSystem");
            var dm = go.AddComponent<DemoManager>();
            dm.autoCreateMissingScenes = false;
            dm.forceDefaultTimelineOnPlay = false;
            Selection.activeGameObject = go;
            Undo.RegisterCreatedObjectUndo(go, "Create DemoManager");

            var cam = Camera.main;
            if (cam != null && cam.GetComponent<DemoCameraRenderHook>() == null)
            {
                Undo.AddComponent<DemoCameraRenderHook>(cam.gameObject);
            }
            else if (cam == null)
            {
                Debug.LogWarning("[DemoSystem] No Main Camera found. Add a DemoCameraRenderHook component to your camera manually.");
            }
        }

        [MenuItem("DemoSystem/Create DemoManager", true)]
        private static bool ValidateCreateDemoManager()
        {
            return Object.FindObjectOfType<DemoManager>(true) == null;
        }
    }
}
