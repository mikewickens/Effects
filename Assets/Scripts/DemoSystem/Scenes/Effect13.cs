using System;
using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect13 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect13";
        public string DisplayName => "Effect 13";

        [Header("Description")]
        public string description = "CPU animated equalizer bars with peak indicators";

        public int maxWidth = 480; public int maxHeight = 480;
        [Header("Speed")] [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 14f;
        private Texture2D _tex; private Color32[] _px; private int[] _buf;
        private int _w, _h; private float _t;
        private const int BARS = 32;
        private float[] _barH;
        private float[] _barTarget;

        public void Init()
        {
            _barH = new float[BARS];
            _barTarget = new float[BARS];
        }

        public void Resize(int w, int h)
        {
            _w = Mathf.Min(maxWidth, w); _h = Mathf.Min(maxHeight, h);
            _tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            _px = new Color32[_w * _h]; _buf = new int[_w * _h];
        }

        public void UpdateScene(float dt)
        {
            dt *= speed;
            _t += dt;
            if (_barH == null) return;
            for (int i = 0; i < BARS; i++)
            {

                _barTarget[i] = 0.2f + 0.7f * Mathf.Abs(Mathf.Sin(_t * (2f + i * 0.3f) + i * 0.8f))
                              * Mathf.Abs(Mathf.Sin(_t * 1.5f + i * 0.5f));
                _barH[i] = Mathf.Lerp(_barH[i], _barTarget[i], dt * 8f);
            }
        }

        public void RenderToTexture(RenderTexture target)
        {
            if (_buf == null || _barH == null) return;

            for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                int gv = ((x % 16 == 0 || y % 16 == 0) ? 20 : 8);
                _buf[y * _w + x] = (gv << 16) | (gv << 8) | gv;
            }

            float barW = (float)_w / BARS;
            for (int i = 0; i < BARS; i++)
            {
                int bx0 = (int)(i * barW) + 1;
                int bx1 = (int)((i + 1) * barW) - 1;
                int barHeight = (int)(_barH[i] * _h);
                int barTop = _h - barHeight;

                for (int y = barTop; y < _h; y++)
                {
                    float ny = 1f - (float)(y - barTop) / Mathf.Max(1, barHeight);

                    int r, g;
                    if (ny > 0.7f) { r = (int)(255 * ((ny - 0.7f) / 0.3f)); g = 255; }
                    else { r = 0; g = (int)(100 + 155 * (ny / 0.7f)); }
                    if (ny > 0.9f) g = (int)(255 * (1f - (ny - 0.9f) / 0.1f));

                    int color = (Mathf.Clamp(r, 0, 255) << 16) | (Mathf.Clamp(g, 0, 255) << 8) | 20;
                    for (int x = bx0; x < bx1 && x < _w; x++)
                        if (x >= 0) _buf[y * _w + x] = color;
                }

                int peakY = Mathf.Max(0, barTop - 3);
                for (int y = peakY; y < peakY + 2 && y < _h; y++)
                for (int x = bx0; x < bx1 && x < _w; x++)
                    if (x >= 0) _buf[y * _w + x] = (255 << 16) | (255 << 8) | 255;
            }

            int scanY = (int)((_t * 60f) % _h);
            for (int x = 0; x < _w; x++)
            {
                int c = _buf[scanY * _w + x];
                int r = Mathf.Min(255, (c >> 16) + 40);
                int g = Mathf.Min(255, ((c >> 8) & 0xFF) + 40);
                int b = Mathf.Min(255, (c & 0xFF) + 40);
                _buf[scanY * _w + x] = (r << 16) | (g << 8) | b;
            }

            Flip(); _tex.SetPixels32(_px); _tex.Apply(false); Graphics.Blit(_tex, target);
        }

        public void Release() { if (_tex) { DestroyImmediate(_tex); _tex = null; } }
        public void Reset() { _t = 0f; if (_barH != null) Array.Clear(_barH, 0, BARS); }
        private void Flip()
        {
            for (int y = 0; y < _h; y++)
            { int s = y * _w, d = (_h - 1 - y) * _w;
              for (int x = 0; x < _w; x++)
              { int c = _buf[s + x]; _px[d + x] = new Color32((byte)(c >> 16), (byte)((c >> 8) & 0xFF), (byte)(c & 0xFF), 0xFF); } }
        }
    }
}
