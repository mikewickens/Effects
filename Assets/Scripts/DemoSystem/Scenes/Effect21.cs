using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect21 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect21";
        public string DisplayName => "Effect 21";

        [Header("Description")]
        public string description = "Ray-marched icosahedron gem on reflective checker floor";

        [Header("Speed")] [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 8f;

        private Material _gemMaterial;
        private Shader _gemShader;
        private float _time;

        public void Init()
        {
            _gemShader = Shader.Find("DemoSystem/Effect21");
            if (_gemShader) _gemMaterial = new Material(_gemShader);
        }

        public void Resize(int w, int h) { }
        public void UpdateScene(float dt) { _time += dt * speed; }

        public void RenderToTexture(RenderTexture target)
        {
            if (!_gemMaterial) return;

            GL.PushMatrix();
            GL.LoadPixelMatrix(0, 1920, 1080, 0);
            RenderTexture.active = target;
            GL.Clear(true, true, Color.black);

            _gemMaterial.SetFloat("_Time2", _time);
            Graphics.Blit(null, target, _gemMaterial);

            GL.PopMatrix();
        }

        public void Release()
        {
            if (_gemMaterial) DestroyImmediate(_gemMaterial);
        }

        public void Reset() { _time = 0f; }
    }
}
