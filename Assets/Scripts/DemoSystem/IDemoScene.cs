using UnityEngine;

namespace DemoSystem
{

    public interface IDemoScene
    {

        string SceneId { get; }

        string DisplayName { get; }

        void Init();

        void Resize(int width, int height);

        void UpdateScene(float deltaTime);

        void RenderToTexture(RenderTexture target);

        void Release();

        void Reset();
    }

    [System.Serializable]
    public class PlaylistItem
    {
        public string sceneId;
        public float durationSeconds;
        public string variant;

        public PlaylistItem(string id, float duration, string variantName = null)
        {
            sceneId = id;
            durationSeconds = duration;
            variant = variantName;
        }
    }

    public enum TransitionType
    {
        CinematicFade  = 0,
        TunnelSuck     = 1,
        GlitchWipe     = 2,
        Iris           = 3
    }

    public struct DemoManagerState
    {
        public int currentIndex;
        public int nextIndex;
        public bool isTransitioning;
        public float transitionProgress;
        public TransitionType transitionType;
        public float elapsedTime;
        public float totalDuration;
        public string currentSceneName;
        public string nextSceneName;
    }
}
