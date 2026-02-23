using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect1 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect1";
        public string DisplayName => "Effect 1";

        [Header("Description")]
        public string description = "Animated vector text with 3D rotation, glow and particle effects";

        [Header("Text")]
        [Tooltip("Main title text (A-Z, 0-3, spaces)")]
        public string mainText = "YOUR TEXT HERE";
        [Tooltip("Subtitle text (A-Z, 0-3, spaces)")]
        public string subtitleText = "YOUR SUBTITLE";

        [Header("Speed")]  [Range(0.1f, 10f)]  public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 8f;

        private Material _material;
        private Shader   _shader;
        private float    _time;
        private float[]  _mainChars = new float[20];
        private float[]  _subChars  = new float[20];

        public void Init()
        {
            Debug.Log("[Effect1] Init()");
            _shader = Shader.Find("DemoSystem/Effect1");
            if (_shader != null)
            {
                _material = new Material(_shader);
                Debug.Log("[Effect1] Shader found: DemoSystem/Effect1");
            }
            else
            {
                Debug.LogError("[Effect1] Shader 'DemoSystem/Effect1' not found!");
            }
            EncodeText(mainText, _mainChars);
            EncodeText(subtitleText, _subChars);
        }

        public void Resize(int w, int h) { }

        public void UpdateScene(float dt)
        {
            _time += dt * speed;
        }

        public void RenderToTexture(RenderTexture target)
        {
            if (_material == null) return;
            _material.SetFloat("_Time2", _time);
            _material.SetFloatArray("_MainChars", _mainChars);
            _material.SetFloat("_MainLen", Mathf.Min(mainText.Length, 20));
            _material.SetFloatArray("_SubChars", _subChars);
            _material.SetFloat("_SubLen", Mathf.Min(subtitleText.Length, 20));
            Graphics.Blit(null, target, _material);
        }

        public void Release()
        {
            if (_material != null) DestroyImmediate(_material);
            _material = null;
        }

        public void Reset()
        {
            _time = 0f;
            EncodeText(mainText, _mainChars);
            EncodeText(subtitleText, _subChars);
        }

        private void EncodeText(string text, float[] output)
        {
            string upper = (text ?? "").ToUpper();
            for (int i = 0; i < 20; i++)
            {
                if (i < upper.Length)
                {
                    char c = upper[i];
                    if (c >= 'A' && c <= 'Z')
                        output[i] = c - 'A';
                    else if (c >= '0' && c <= '3')
                        output[i] = 26 + (c - '0');
                    else
                        output[i] = -1f;
                }
                else
                {
                    output[i] = -1f;
                }
            }
        }
    }
}
