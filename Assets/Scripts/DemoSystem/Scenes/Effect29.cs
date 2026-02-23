using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect29 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect29";
        public string DisplayName => "Effect 29";

        [Header("Description")]
        public string description = "Procedural terrain flyover with noise heightmap and shading";

        [Header("Speed")] [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 14f;

        private Material _material;
        private Shader _shader;
        private float _time;

        public void Init()
        {
            _shader = Shader.Find("DemoSystem/Effect29");
            if (_shader) _material = new Material(_shader);
        }

        public void Resize(int w, int h) { }
        public void UpdateScene(float dt) { _time += dt * speed; }

        public void RenderToTexture(RenderTexture target)
        {
            if (!_material) return;
            _material.SetFloat("_Time2", _time);
            Graphics.Blit(null, target, _material);
        }

        public void Release()
        {
            if (_material) DestroyImmediate(_material);
        }

        public void Reset() { _time = 0f; }
    }
}
