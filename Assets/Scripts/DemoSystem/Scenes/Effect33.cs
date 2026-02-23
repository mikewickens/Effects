using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect33 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect33";
        public string DisplayName => "Effect 33";

        [Header("Description")]
        public string description = "Ray-marched tunnel with floating morphing cube";

        [Header("Speed")]
        [Range(0.1f, 10f)] public float speed = 1f;

        [Header("Duration")]
        [Range(1f, 120f)] public float playDuration = 18f;

        [Header("Color Grading")]
        [Range(0.5f, 2f)] public float contrast = 1.25f;
        [Range(0.5f, 2f)] public float saturation = 1.35f;
        [Range(0.5f, 3f)] public float exposure = 1.50f;
        public int seed = 1;

        [Header("Tunnel")]
        [Range(0.2f, 3f)] public float tunnelSpeed = 1.0f;

        [Header("Cube")]
        [Range(0.1f, 1f)] public float cubeScale = 0.35f;
        [Range(1f, 8f)] public float cubeDistance = 3.0f;
        [Range(0.05f, 2f)] public float morphSpeed = 0.3f;

        private Material _material;
        private float _time;

        public void Init()
        {
            Shader shader = Shader.Find("DemoSystem/Effect33");
            if (shader)
                _material = new Material(shader);
            else
                Debug.LogError("[Effect33] Shader 'DemoSystem/Effect33' not found!");
        }

        public void Resize(int w, int h) { }

        public void UpdateScene(float dt)
        {
            _time += dt * speed;
        }

        public void RenderToTexture(RenderTexture target)
        {
            if (!_material) return;

            _material.SetFloat("_Time2", _time);
            _material.SetFloat("_Contrast", contrast);
            _material.SetFloat("_Saturation", saturation);
            _material.SetFloat("_Exposure", exposure);
            _material.SetInt("_Seed", seed);
            _material.SetFloat("_TunnelSpeed", tunnelSpeed);
            _material.SetFloat("_CubeScale", cubeScale);
            _material.SetFloat("_CubeDist", cubeDistance);
            _material.SetFloat("_MorphSpeed", morphSpeed);

            Graphics.Blit(null, target, _material);
        }

        public void Release()
        {
            if (_material) DestroyImmediate(_material);
            _material = null;
        }

        public void Reset()
        {
            _time = 0f;
        }
    }
}
