using System;
using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect10 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect10";
        public string DisplayName => "Effect 10";

        [Header("Description")]
        public string description = "CPU classic plasma with multi-wave color sine interference";

        public int maxWidth = 480; public int maxHeight = 480;
        [Header("Speed")] [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 14f;
        private Texture2D _tex; private Color32[] _px; private int[] _buf;
        private int _w, _h; private float _t;

        public void Init() { }
        public void Resize(int w, int h)
        {
            _w = Mathf.Min(maxWidth, w); _h = Mathf.Min(maxHeight, h);
            _tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            _px = new Color32[_w * _h]; _buf = new int[_w * _h];
        }
        public void UpdateScene(float dt) { _t += dt * speed; }

        public void RenderToTexture(RenderTexture target)
        {
            if (_buf == null) return;
            for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                float v = Mathf.Sin(x * 0.03f + _t * 1.3f)
                        + Mathf.Sin(y * 0.04f + _t * 0.9f)
                        + Mathf.Sin((x + y) * 0.02f + _t * 1.1f)
                        + Mathf.Sin(Mathf.Sqrt(x * x + y * y) * 0.04f + _t * 0.7f);
                v = (v + 4f) / 8f;
                int r = (int)(128 + 127 * Mathf.Sin(v * Mathf.PI * 2f));
                int g = (int)(128 + 127 * Mathf.Sin(v * Mathf.PI * 2f + 2.094f));
                int b = (int)(128 + 127 * Mathf.Sin(v * Mathf.PI * 2f + 4.188f));
                _buf[y * _w + x] = (r << 16) | (g << 8) | b;
            }
            Flip(); _tex.SetPixels32(_px); _tex.Apply(false); Graphics.Blit(_tex, target);
        }

        public void Release() { if (_tex) { DestroyImmediate(_tex); _tex = null; } }
        public void Reset() { _t = 0f; }

        private void Flip()
        {
            for (int y = 0; y < _h; y++)
            { int s = y * _w, d = (_h - 1 - y) * _w;
              for (int x = 0; x < _w; x++)
              { int c = _buf[s + x]; _px[d + x] = new Color32((byte)(c >> 16), (byte)((c >> 8) & 0xFF), (byte)(c & 0xFF), 0xFF); } }
        }
    }
}
