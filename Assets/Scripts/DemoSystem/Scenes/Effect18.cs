using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DemoSystem.Scenes
{

    public class Effect18 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect18";
        public string DisplayName => "Effect 18";

        [Header("Description")]
        public string description = "CPU 3D starfield with perspective projection and swirl";

        public int maxWidth = 480;
        public int maxHeight = 480;
        [Header("Speed")]
        [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 14f;

        private Texture2D _tex;
        private Color32[] _px;
        private int _w, _h;
        private float _t;

        private const int STAR_COUNT = 1800;
        private const float NEAR_Z = 0.05f;
        private const float FAR_Z = 1.6f;
        private const float FOV = 1.35f;
        private const float SWIRL = 0.6f;
        private const float DRIFT = 0.05f;
        private const float SPEED_MIN = 0.35f;
        private const float SPEED_MAX = 0.8f;
        private const float SPAWN_RADIUS = 0.85f;

        private float[] _starX, _starY, _starZ, _starSpeed, _starHue;

        private float[] _bufR, _bufG, _bufB;

        public void Init()
        {
            _starX = new float[STAR_COUNT];
            _starY = new float[STAR_COUNT];
            _starZ = new float[STAR_COUNT];
            _starSpeed = new float[STAR_COUNT];
            _starHue = new float[STAR_COUNT];

            for (int i = 0; i < STAR_COUNT; i++)
            {
                _starHue[i] = Random.value;
                Respawn(i);
                _starZ[i] = Random.Range(NEAR_Z, FAR_Z);
            }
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

        private void Respawn(int i)
        {
            float radius = Mathf.Sqrt(Random.value) * SPAWN_RADIUS;
            float angle = Random.value * Mathf.PI * 2f;
            _starX[i] = Mathf.Cos(angle) * radius;
            _starY[i] = Mathf.Sin(angle) * radius;
            _starZ[i] = FAR_Z - Random.value * (FAR_Z - NEAR_Z);
            _starSpeed[i] = Random.Range(SPEED_MIN, SPEED_MAX);
            _starHue[i] = (_starHue[i] + Random.value * 0.2f + 0.05f) % 1f;
        }

        public void UpdateScene(float dt)
        {
            dt *= speed;
            _t += dt;
            if (_starX == null) return;

            for (int i = 0; i < STAR_COUNT; i++)
            {
                _starZ[i] -= _starSpeed[i] * dt;

                float r = Mathf.Sqrt(_starX[i] * _starX[i] + _starY[i] * _starY[i]) + 1e-5f;
                float theta = Mathf.Atan2(_starY[i], _starX[i]);
                theta += SWIRL * dt / (0.25f + _starZ[i]);
                float newR = r * (1f + DRIFT * dt);
                _starX[i] = Mathf.Cos(theta) * newR;
                _starY[i] = Mathf.Sin(theta) * newR;

                float projScale = 1f / (_starZ[i] * FOV + 0.05f);
                float sx = _starX[i] * projScale;
                float sy = _starY[i] * projScale;

                if (_starZ[i] < NEAR_Z || _starZ[i] > FAR_Z ||
                    Mathf.Abs(sx) > 1.2f || Mathf.Abs(sy) > 1.2f)
                {
                    Respawn(i);
                }
            }
        }

        public void RenderToTexture(RenderTexture target)
        {
            if (_bufR == null || _starX == null) return;
            int total = _w * _h;

            for (int i = 0; i < total; i++)
            {
                _bufR[i] *= 0.85f;
                _bufG[i] *= 0.85f;
                _bufB[i] *= 0.85f;
            }

            float halfW = _w * 0.5f;
            float halfH = _h * 0.5f;

            for (int i = 0; i < STAR_COUNT; i++)
            {
                float projScale = 1f / (_starZ[i] * FOV + 0.05f);
                float sx = _starX[i] * projScale;
                float sy = _starY[i] * projScale;

                int px = (int)(sx * halfW + halfW);
                int py = (int)(sy * halfH + halfH);

                if (px < 0 || px >= _w || py < 0 || py >= _h) continue;

                float brightness = Mathf.Clamp01(1.2f - _starZ[i]) * 0.9f;
                Color c = Color.HSVToRGB(_starHue[i] % 1f, 0.85f, 1f);

                float pointSize = Mathf.Clamp(18f * brightness, 1.5f, 14f) * 0.15f;
                int radius = Mathf.Max(1, (int)pointSize);

                for (int dy = -radius; dy <= radius; dy++)
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int xx = px + dx;
                    int yy = py + dy;
                    if (xx < 0 || xx >= _w || yy < 0 || yy >= _h) continue;

                    float dist2 = dx * dx + dy * dy;
                    float r2 = radius * radius;
                    if (dist2 > r2) continue;

                    float alpha = Mathf.Exp(-2.5f * dist2 / r2) * brightness;
                    int idx = yy * _w + xx;
                    _bufR[idx] += c.r * alpha;
                    _bufG[idx] += c.g * alpha;
                    _bufB[idx] += c.b * alpha;
                }
            }

            for (int y = 0; y < _h; y++)
            {
                int srcRow = y * _w;
                int dstRow = (_h - 1 - y) * _w;
                for (int x = 0; x < _w; x++)
                {
                    int si = srcRow + x;
                    byte cr = (byte)Mathf.Min(255, (int)(_bufR[si] * 255f));
                    byte cg = (byte)Mathf.Min(255, (int)(_bufG[si] * 255f));
                    byte cb = (byte)Mathf.Min(255, (int)(_bufB[si] * 255f));
                    _px[dstRow + x] = new Color32(cr, cg, cb, 255);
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
            if (_starX != null)
                for (int i = 0; i < STAR_COUNT; i++)
                {
                    _starHue[i] = Random.value;
                    Respawn(i);
                    _starZ[i] = Random.Range(NEAR_Z, FAR_Z);
                }
            if (_bufR != null)
            {
                Array.Clear(_bufR, 0, _bufR.Length);
                Array.Clear(_bufG, 0, _bufG.Length);
                Array.Clear(_bufB, 0, _bufB.Length);
            }
        }
    }
}
