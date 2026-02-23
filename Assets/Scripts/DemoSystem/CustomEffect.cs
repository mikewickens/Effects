using UnityEngine;

namespace DemoSystem
{
    public abstract class CustomEffect : MonoBehaviour, IDemoScene
    {
        [Header("Effect Identity")]
        [Tooltip("Unique ID used by the timeline and playlist to reference this effect")]
        public string effectId = "myeffect";

        [Tooltip("Display name shown in menus and overlays")]
        public string effectName = "My Effect";

        [Tooltip("Short description of what this effect does")]
        public string description = "Custom visual effect";

        [Header("Render Settings")]
        [Tooltip("Maximum render resolution (effect will use the smaller of this and the global render size)")]
        public int maxWidth = 1920;
        public int maxHeight = 1080;

        [Header("Timing")]
        [Range(0.1f, 10f)]
        [Tooltip("Playback speed multiplier")]
        public float speed = 1f;

        [Range(1f, 300f)]
        [Tooltip("Default duration when used in a playlist")]
        public float playDuration = 14f;

        public string SceneId => effectId;
        public string DisplayName => effectName;

        protected float Time { get; private set; }
        protected int Width { get; private set; }
        protected int Height { get; private set; }

        protected Material EffectMaterial { get; set; }

        public void Init()
        {
            Time = 0f;
            OnInit();
        }

        public void Resize(int width, int height)
        {
            Width = Mathf.Min(maxWidth, width);
            Height = Mathf.Min(maxHeight, height);
            OnResize(Width, Height);
        }

        public void UpdateScene(float deltaTime)
        {
            Time += deltaTime * speed;
            OnUpdate(deltaTime * speed);
        }

        public void RenderToTexture(RenderTexture target)
        {
            OnRender(target);
        }

        public void Release()
        {
            OnRelease();
            if (EffectMaterial != null)
            {
                DestroyImmediate(EffectMaterial);
                EffectMaterial = null;
            }
        }

        public void Reset()
        {
            Time = 0f;
            OnReset();
        }

        protected Material LoadShader(string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"[{effectName}] Shader '{shaderName}' not found!");
                return null;
            }
            EffectMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            return EffectMaterial;
        }

        protected Texture2D CreateTexture(int w, int h, FilterMode filter = FilterMode.Bilinear)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = filter };
        }

        protected abstract void OnRender(RenderTexture target);

        protected virtual void OnInit() { }
        protected virtual void OnResize(int width, int height) { }
        protected virtual void OnUpdate(float deltaTime) { }
        protected virtual void OnRelease() { }
        protected virtual void OnReset() { }
    }
}
