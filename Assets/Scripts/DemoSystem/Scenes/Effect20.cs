using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect20 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect20";
        public string DisplayName => "Effect 20";

        [Header("Description")]
        public string description = "Rotating zooming XOR-checker pattern with moire distortion";

        [Header("Speed")]
        [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 14f;

        private Material _mat;
        private float _time;

        public void Init()
        {
            var shader = Shader.Find("DemoSystem/Effect20");
            if (shader == null) { Debug.LogError("Effect20 shader not found!"); return; }
            _mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        public void Resize(int width, int height) { }

        public void UpdateScene(float deltaTime) { _time += deltaTime * 2f * speed; }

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
