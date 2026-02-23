using System;
using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect11 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect11";
        public string DisplayName => "Effect 11";

        [Header("Description")]
        public string description = "CPU plasma with moving spherical lens distortion";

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

        private int Pattern(float u, float v)
        {

            float p = Mathf.Sin(u * 8f + _t) * Mathf.Cos(v * 8f + _t * 0.7f);
            float q = Mathf.Sin((u + v) * 6f - _t * 1.3f) + Mathf.Cos((u - v) * 4f + _t * 0.9f);
            float val = p + q * 0.5f;

            int r = (int)(127 + 127 * Mathf.Sin(val * 3f));
            int g = (int)(127 + 127 * Mathf.Sin(val * 3f + 2.094f));
            int b = (int)(127 + 127 * Mathf.Sin(val * 3f + 4.189f));
            return (Mathf.Clamp(r, 0, 255) << 16) | (Mathf.Clamp(g, 0, 255) << 8) | Mathf.Clamp(b, 0, 255);
        }

        public void RenderToTexture(RenderTexture target)
        {
            if (_buf == null) return;

            float lcx = 0.5f + 0.25f * Mathf.Sin(_t * 0.6f);
            float lcy = 0.5f + 0.25f * Mathf.Cos(_t * 0.8f);
            float lensR = 0.18f + 0.04f * Mathf.Sin(_t * 0.5f);
            float mag = 2.5f;

            for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                float u = (float)x / _w;
                float v = (float)y / _h;
                float dx = u - lcx, dy = v - lcy;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                if (dist < lensR)
                {

                    float nd = dist / lensR;
                    float refract = 1f - Mathf.Sqrt(1f - nd * nd);
                    float ru = lcx + dx * (1f - refract * (mag - 1f));
                    float rv = lcy + dy * (1f - refract * (mag - 1f));
                    int c = Pattern(ru, rv);

                    float boost = 1f + 0.3f * (1f - nd);
                    int cr = Mathf.Min(255, (int)((c >> 16) * boost));
                    int cg = Mathf.Min(255, (int)(((c >> 8) & 0xFF) * boost));
                    int cb = Mathf.Min(255, (int)((c & 0xFF) * boost));
                    _buf[y * _w + x] = (cr << 16) | (cg << 8) | cb;
                }
                else
                {
                    _buf[y * _w + x] = Pattern(u, v);
                }
            }

            for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                float dx = (float)x / _w - lcx, dy = (float)y / _h - lcy;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float edge = Mathf.Abs(dist - lensR);
                if (edge < 0.005f)
                {
                    float hi = 1f - edge / 0.005f;
                    int c = _buf[y * _w + x];
                    int r = Mathf.Min(255, (int)((c >> 16) + 200 * hi));
                    int g = Mathf.Min(255, (int)(((c >> 8) & 0xFF) + 200 * hi));
                    int b = Mathf.Min(255, (int)((c & 0xFF) + 200 * hi));
                    _buf[y * _w + x] = (r << 16) | (g << 8) | b;
                }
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
