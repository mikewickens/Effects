using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect28 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect28";
        public string DisplayName => "Effect 28";

        [Header("Description")]
        public string description = "Ray-marched rotating cube with plasma background";

        [Header("Speed")]
        [Range(0.1f, 10f)] public float speed = 1f;

        [Header("Duration")]
        [Range(1f, 120f)] public float playDuration = 12f;

        [Header("Look")]
        [Range(0.2f, 2.0f)] public float contrast = 1.25f;
        [Range(0.2f, 2.0f)] public float saturation = 1.35f;
        [Range(0.5f, 3.0f)] public float exposure = 1.45f;
        public int seed = 1;

        [Header("Cubes")]
        public bool twoCubes = false;

        [Range(0.3f, 2.5f)] public float cube1Size = 1.0f;
        [Range(0.3f, 2.5f)] public float cube2Size = 0.8f;

        [Range(0.5f, 3.0f)] public float cubeSeparation = 1.35f;
        [Range(0.0f, 1.0f)] public float secondCubeMix = 0.9f;

        [Header("Background")]
        public bool plasmaBackground = true;
        [Range(0.0f, 1.0f)] public float backgroundIntensity = 0.25f;
        [Range(0.2f, 3.0f)] public float backgroundScale = 1.2f;

        private Material _material;
        private float _time;

        public void Init()
        {
            Shader shader = Shader.Find("DemoSystem/Effect28");
            if (shader)
                _material = new Material(shader);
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

            _material.SetFloat("_TwoCubes", twoCubes ? 1f : 0f);
            _material.SetFloat("_Cube1Size", cube1Size);
            _material.SetFloat("_Cube2Size", cube2Size);
            _material.SetFloat("_CubeSeparation", cubeSeparation);
            _material.SetFloat("_SecondCubeMix", secondCubeMix);

            _material.SetFloat("_PlasmaBG", plasmaBackground ? 1f : 0f);
            _material.SetFloat("_BGIntensity", backgroundIntensity);
            _material.SetFloat("_BGScale", backgroundScale);

            Graphics.Blit(null, target, _material);
        }

        public void Release()
        {
            if (_material) DestroyImmediate(_material);
        }

        public void Reset()
        {
            _time = 0f;
        }
    }
}
