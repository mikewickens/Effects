using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DemoSystem.Scenes
{

    public class Effect16 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect16";
        public string DisplayName => "Effect 16";

        [Header("Description")]
        public string description = "CPU random-walk particles with additive glow trails";

        public int maxWidth = 480;
        public int maxHeight = 480;
        [Header("Speed")]
        [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 14f;

        private Texture2D _tex;
        private Color32[] _px;
        private int _w, _h;
        private float _t;

        private const int PARTICLE_COUNT = 500;
        private float[] _pX, _pY, _pVX, _pVY, _pAge;
        private float[] _pR, _pG, _pB;

        private float[] _bufR, _bufG, _bufB;

        public void Init()
        {
            _pX = new float[PARTICLE_COUNT];
            _pY = new float[PARTICLE_COUNT];
            _pVX = new float[PARTICLE_COUNT];
            _pVY = new float[PARTICLE_COUNT];
            _pAge = new float[PARTICLE_COUNT];
            _pR = new float[PARTICLE_COUNT];
            _pG = new float[PARTICLE_COUNT];
            _pB = new float[PARTICLE_COUNT];

            for (int i = 0; i < PARTICLE_COUNT; i++)
                RespawnParticle(i);
        }

        public void Resize(int w, int h)
        {
            _w = Mathf.Min(maxWidth, w);
            _h = Mathf.Min(maxHeight, h);
            _tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            _px = new Color32[_w * _h];
            _bufR = new float[_w * _h];
            _bufG = new float[_w * _h];
            _bufB = new float[_w * _h];
        }

        private void RespawnParticle(int i)
        {
            _pX[i] = Random.Range(-1.5f, 1.5f);
            _pY[i] = Random.Range(-1.5f, 1.5f);
            _pVX[i] = (Random.value - 0.5f) * 0.5f;
            _pVY[i] = (Random.value - 0.5f) * 0.5f;
            _pAge[i] = 0f;

            float hue = Random.value;
            Color c = Color.HSVToRGB(hue, 0.8f, 1.0f);
            _pR[i] = c.r;
            _pG[i] = c.g;
            _pB[i] = c.b;
        }

        public void UpdateScene(float dt)
        {
            dt *= speed;
            _t += dt;
            if (_pX == null) return;

            for (int i = 0; i < PARTICLE_COUNT; i++)
            {
                _pAge[i] += dt;
                _pX[i] += _pVX[i] * dt;
                _pY[i] += _pVY[i] * dt;
                _pVX[i] += (Random.value - 0.5f) * 0.1f * dt;
                _pVY[i] += (Random.value - 0.5f) * 0.1f * dt;

                if (_pX[i] > 1.5f) _pX[i] = -1.5f;
                if (_pY[i] > 1.5f) _pY[i] = -1.5f;
                if (_pX[i] < -1.5f) _pX[i] = 1.5f;
                if (_pY[i] < -1.5f) _pY[i] = 1.5f;
            }
        }

        public void RenderToTexture(RenderTexture target)
        {
            if (_bufR == null || _pX == null) return;

            int total = _w * _h;

            for (int i = 0; i < total; i++)
            {
                _bufR[i] *= 0.92f;
                _bufG[i] *= 0.92f;
                _bufB[i] *= 0.92f;
            }

            for (int p = 0; p < PARTICLE_COUNT; p++)
            {

                int cx = (int)((_pX[p] + 1.5f) / 3.0f * _w);
                int cy = (int)((_pY[p] + 1.5f) / 3.0f * _h);

                float size = 3f + Mathf.Sin(_pAge[p] * 3f) * 2f;
                int radius = Mathf.Max(1, (int)size);

                for (int dy = -radius; dy <= radius; dy++)
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int px = cx + dx;
                    int py = cy + dy;
                    if (px < 0 || px >= _w || py < 0 || py >= _h) continue;

                    float dist2 = dx * dx + dy * dy;
                    float r2 = radius * radius;
                    if (dist2 > r2) continue;

                    float alpha = (1f - dist2 / r2) * 0.6f;
                    int idx = py * _w + px;
                    _bufR[idx] += _pR[p] * alpha;
                    _bufG[idx] += _pG[p] * alpha;
                    _bufB[idx] += _pB[p] * alpha;
                }
            }

            for (int y = 0; y < _h; y++)
            {
                int srcRow = y * _w;
                int dstRow = (_h - 1 - y) * _w;
                for (int x = 0; x < _w; x++)
                {
                    int si = srcRow + x;
                    byte r = (byte)Mathf.Min(255, (int)(_bufR[si] * 255f));
                    byte g = (byte)Mathf.Min(255, (int)(_bufG[si] * 255f));
                    byte b = (byte)Mathf.Min(255, (int)(_bufB[si] * 255f));
                    _px[dstRow + x] = new Color32(r, g, b, 255);
                }
            }

            _tex.SetPixels32(_px);
            _tex.Apply(false);
            Graphics.Blit(_tex, target);
        }

        public void Release()
        {
            if (_tex) { DestroyImmediate(_tex); _tex = null; }
        }

        public void Reset()
        {
            _t = 0f;
            if (_pX != null)
                for (int i = 0; i < PARTICLE_COUNT; i++)
                    RespawnParticle(i);
            if (_bufR != null)
            {
                Array.Clear(_bufR, 0, _bufR.Length);
                Array.Clear(_bufG, 0, _bufG.Length);
                Array.Clear(_bufB, 0, _bufB.Length);
            }
        }
    }
}
