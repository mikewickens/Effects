using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect23 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect23";
        public string DisplayName => "Effect 23";

        [Header("Description")]
        public string description = "Multi-palette plasma field with cosine color grading";

        [Header("Speed")] [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 12f;
        [Header("Color Grading")]
        [Range(0.5f, 2f)] public float contrast = 1.20f;
        [Range(0.5f, 2f)] public float saturation = 1.30f;
        [Range(0.5f, 3f)] public float exposure = 1.50f;

        private Material _material;
        private Shader _shader;
        private float _time;

        public void Init()
        {
            _shader = Shader.Find("DemoSystem/Effect23");
            if (_shader) _material = new Material(_shader);
        }

        public void Resize(int w, int h) { }
        public void UpdateScene(float dt) { _time += dt * speed; }

        public void RenderToTexture(RenderTexture target)
        {
            if (!_material) return;
            _material.SetFloat("_Time2", _time);
            _material.SetFloat("_Contrast", contrast);
            _material.SetFloat("_Saturation", saturation);
            _material.SetFloat("_Exposure", exposure);
            Graphics.Blit(null, target, _material);
        }

        public void Release()
        {
            if (_material) DestroyImmediate(_material);
        }

        public void Reset() { _time = 0f; }
    }
}
