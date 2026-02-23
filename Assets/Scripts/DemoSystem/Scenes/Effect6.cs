using System;
using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect6 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect6";
        public string DisplayName => "Effect 6";

        [Header("Description")]
        public string description = "CPU kaleidoscopic plasma with symmetry folds and spirals";

        public int maxWidth = 480; public int maxHeight = 480;
        [Header("Speed")] [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 46f;
        [Header("Visuals")]
        [Range(1, 8)] public int symmetryFolds = 6;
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

            float halfW = _w * 0.5f;
            float halfH = _h * 0.5f;
            float foldAngle = Mathf.PI * 2f / symmetryFolds;

            for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                float fx = (x - halfW) / halfH;
                float fy = (y - halfH) / halfH;

                float dist = Mathf.Sqrt(fx * fx + fy * fy);
                float angle = Mathf.Atan2(fy, fx);

                float ka = angle % foldAngle;
                if (ka < 0) ka += foldAngle;
                if (ka > foldAngle * 0.5f) ka = foldAngle - ka;
                float kx = dist * Mathf.Cos(ka);
                float ky = dist * Mathf.Sin(ka);

                float p1 = Mathf.Sin(kx * 5f  + _t * 1.7f)
                         + Mathf.Sin(ky * 6f  - _t * 1.3f);
                float p2 = Mathf.Sin(kx * 3f  + ky * 4f + _t * 0.9f)
                         + Mathf.Sin(dist * 8f - _t * 2.1f);
                float p3 = Mathf.Sin(kx * 7f  - ky * 2f + _t * 1.5f)
                         + Mathf.Cos(dist * 5f + _t * 1.1f);
                float v = (p1 + p2 + p3 + 6f) / 12f;

                float ring = Mathf.Sin(dist * 12f - _t * 3f) * 0.5f + 0.5f;

                float spiral = Mathf.Sin(angle * 3f + dist * 6f - _t * 2f) * 0.5f + 0.5f;

                float bright = v * (0.7f + ring * 0.3f) + spiral * 0.15f;

                float hue = v * 3f + _t * 0.4f;
                float phase = ((hue % 3f) + 3f) % 3f;

                float r1, g1, b1;
                if (phase < 1f)
                {
                    r1 = Mathf.Lerp(0.1f, 1.0f, phase);
                    g1 = Mathf.Lerp(0.9f, 0.15f, phase);
                    b1 = Mathf.Lerp(1.0f, 0.85f, phase);
                }
                else if (phase < 2f)
                {
                    float t2 = phase - 1f;
                    r1 = 1.0f;
                    g1 = Mathf.Lerp(0.15f, 0.95f, t2);
                    b1 = Mathf.Lerp(0.85f, 1.0f, t2);
                }
                else
                {
                    float t2 = phase - 2f;
                    r1 = Mathf.Lerp(1.0f, 0.1f, t2);
                    g1 = Mathf.Lerp(0.95f, 0.9f, t2);
                    b1 = 1.0f;
                }

                int r = Mathf.Min(255, (int)(r1 * bright * 255f) + 15);
                int g = Mathf.Min(255, (int)(g1 * bright * 255f) + 8);
                int b = Mathf.Min(255, (int)(b1 * bright * 255f) + 30);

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
