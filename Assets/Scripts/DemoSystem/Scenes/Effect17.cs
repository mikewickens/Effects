using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect17 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect17";
        public string DisplayName => "Effect 17";

        [Header("Description")]
        public string description = "Procedural fireworks with multi-explosion particle bursts";

        [Header("Speed")]
        [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 14f;

        private Material _mat;
        private float _time;

        public void Init()
        {
            var shader = Shader.Find("DemoSystem/Effect17");
            if (shader == null) { Debug.LogError("Effect17 shader not found!"); return; }
            _mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        public void Resize(int width, int height) { }

        public void UpdateScene(float deltaTime) { _time += deltaTime * speed; }

        public void RenderToTexture(RenderTexture target)
        {
            if (_mat == null) return;
            _mat.SetFloat("_Time2", _time);
            Graphics.Blit(null, target, _mat);
        }

        public void Release()
        {
            if (_mat != null) { DestroyImmediate(_mat); _mat = null; }
        }

        public void Reset() { _time = 0f; }
    }
}
