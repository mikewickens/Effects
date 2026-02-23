using System;
using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect12 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect12";
        public string DisplayName => "Effect 12";

        [Header("Description")]
        public string description = "CPU rotating zooming XOR pattern with color-mapped lookup";

        public int maxWidth = 480; public int maxHeight = 480;
        [Header("Speed")] [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 14f;
        private Texture2D _tex; private Color32[] _px; private int[] _buf;
        private int _w, _h; private float _t;
        private int[] _pattern;
        private const int PS = 256;

        public void Init()
        {
            _pattern = new int[PS * PS];
            for (int y = 0; y < PS; y++)
            for (int x = 0; x < PS; x++)
            {
                int xor = (x ^ y);
                int r = (xor * 4) & 0xFF;
                int g = ((x * 3 + y * 5) * 2) & 0xFF;
                int b = ((xor * 7 + x) * 3) & 0xFF;
                _pattern[y * PS + x] = (r << 16) | (g << 8) | b;
            }
        }

        public void Resize(int w, int h)
        {
            _w = Mathf.Min(maxWidth, w); _h = Mathf.Min(maxHeight, h);
            _tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            _px = new Color32[_w * _h]; _buf = new int[_w * _h];
        }
        public void UpdateScene(float dt) { _t += dt * speed; }

        public void RenderToTexture(RenderTexture target)
        {
            if (_buf == null || _pattern == null) return;

            float angle = _t * 0.8f;
            float zoom = 1.5f + Mathf.Sin(_t * 0.6f) * 1.2f;
            float cos = Mathf.Cos(angle) * zoom;
            float sin = Mathf.Sin(angle) * zoom;
            float cx = _w * 0.5f, cy = _h * 0.5f;

            for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                float dx = x - cx, dy = y - cy;
                float tu = dx * cos - dy * sin;
                float tv = dx * sin + dy * cos;
                int ix = ((int)tu % PS + PS * 256) % PS;
                int iy = ((int)tv % PS + PS * 256) % PS;
                _buf[y * _w + x] = _pattern[iy * PS + ix];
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
