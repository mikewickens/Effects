using System;
using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect7 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect7";
        public string DisplayName => "Effect 7";

        [Header("Description")]
        public string description = "Julia set fractal background with rotating 3D torus point cloud";

        public int maxWidth = 480; public int maxHeight = 480;
        [Header("Speed")] [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 2f;
        [Header("Pulse")] [Range(0.2f, 2f)] public float pulseSpeed = 0.7f;
        [Range(0.5f, 1.5f)] public float pulseMin = 0.6f;
        [Range(1.0f, 3.0f)] public float pulseMax = 2.2f;
        private Texture2D _tex; private Color32[] _px;
        private int _w, _h; private float _t;

        private Material _fractalMat;
        private Material _overlayMat;

        private float[][] _verts1;
        private float[][] _verts2;
        private const int RING_SEG = 40;
        private const int TUBE_SEG = 20;

        public void Init()
        {

            var fractalShader = Shader.Find("DemoSystem/Effect7b");
            if (fractalShader) _fractalMat = new Material(fractalShader);
            var overlayShader = Shader.Find("DemoSystem/Effect7a");
            if (overlayShader) _overlayMat = new Material(overlayShader);

            int count = RING_SEG * TUBE_SEG;

            _verts1 = new float[count][];
            float R1 = 1.5f, r1 = 0.55f;
            for (int i = 0; i < RING_SEG; i++)
            for (int j = 0; j < TUBE_SEG; j++)
            {
                float theta = i * Mathf.PI * 2f / RING_SEG;
                float phi = j * Mathf.PI * 2f / TUBE_SEG;
                float x = (R1 + r1 * Mathf.Cos(phi)) * Mathf.Cos(theta);
                float y = (R1 + r1 * Mathf.Cos(phi)) * Mathf.Sin(theta);
                float z = r1 * Mathf.Sin(phi);
                _verts1[i * TUBE_SEG + j] = new float[] { x, y, z };
            }

            _verts2 = new float[count][];
            float R2 = 1.1f, r2 = 0.4f;
            for (int i = 0; i < RING_SEG; i++)
            for (int j = 0; j < TUBE_SEG; j++)
            {
                float theta = i * Mathf.PI * 2f / RING_SEG;
                float phi = j * Mathf.PI * 2f / TUBE_SEG;
                float x = (R2 + r2 * Mathf.Cos(phi)) * Mathf.Cos(theta);
                float y = (R2 + r2 * Mathf.Cos(phi)) * Mathf.Sin(theta);
                float z = r2 * Mathf.Sin(phi);
                _verts2[i * TUBE_SEG + j] = new float[] { x, y, z };
            }
        }

        public void Resize(int w, int h)
        {
            _w = Mathf.Min(maxWidth, w); _h = Mathf.Min(maxHeight, h);
            _tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            _px = new Color32[_w * _h];
        }

        public void UpdateScene(float dt) { _t += dt * speed; }

        public void RenderToTexture(RenderTexture target)
        {
            if (_verts1 == null || _verts2 == null) return;

            if (_fractalMat != null)
            {
                _fractalMat.SetFloat("_Time2", _t);
                Graphics.Blit(null, target, _fractalMat);
            }

            var clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < _px.Length; i++) _px[i] = clear;

            float pulse = pulseMin + (pulseMax - pulseMin) *
                (Mathf.Sin(_t * pulseSpeed * Mathf.PI * 2f) * 0.5f + 0.5f);

            float orbitAngle = _t * 0.7f;
            float orbitRadius = 1.3f;
            float ox1 = Mathf.Cos(orbitAngle) * orbitRadius;
            float oz1 = Mathf.Sin(orbitAngle) * orbitRadius;
            float oy1 = Mathf.Sin(_t * 0.9f) * 0.5f;

            float fov = 120f;
            float camZ = 6f;

            DrawTorus(_verts1, pulse, _t * 1.4f, _t * 0.9f, _t * 0.7f,
                      ox1, oy1, oz1, fov, camZ, 0f);
            DrawTorus(_verts2, pulse * 0.85f, -_t * 1.2f, _t * 1.1f, -_t * 0.8f,
                      -ox1, -oy1, -oz1, fov, camZ, 0.5f);

            _tex.SetPixels32(_px);
            _tex.Apply(false);
            if (_overlayMat != null)
                Graphics.Blit(_tex, target, _overlayMat);
            else
                Graphics.Blit(_tex, target);
        }

        private void DrawTorus(float[][] verts, float scale, float aY, float aX, float aZ,
                               float offX, float offY, float offZ, float fov, float camZ, float hueOff)
        {
            float cosY = Mathf.Cos(aY), sinY = Mathf.Sin(aY);
            float cosX = Mathf.Cos(aX), sinX = Mathf.Sin(aX);
            float cosZ = Mathf.Cos(aZ), sinZ = Mathf.Sin(aZ);

            for (int i = 0; i < verts.Length; i++)
            {
                float x = verts[i][0] * scale;
                float y = verts[i][1] * scale;
                float z = verts[i][2] * scale;

                float rx = x * cosY - z * sinY;
                float rz = x * sinY + z * cosY;
                float ry = y * cosX - rz * sinX;
                rz = y * sinX + rz * cosX;
                float rx2 = rx * cosZ - ry * sinZ;
                ry = rx * sinZ + ry * cosZ;
                rx = rx2;

                rx += offX; ry += offY; rz += offZ + camZ;
                if (rz < 0.1f) continue;

                int sx = (int)(_w / 2 + rx * fov / rz);
                int sy = (int)(_h / 2 - ry * fov / rz);

                float depth01 = Mathf.Clamp01(1f - rz / 10f);
                int dotR = Mathf.Max(1, (int)(3f * depth01 * Mathf.Clamp(scale * 0.6f, 0.5f, 1.4f)));

                int ri = i / TUBE_SEG;
                float hue = (float)ri / RING_SEG + _t * 0.15f + hueOff;
                float bright = 0.6f + 0.4f * depth01;
                ColorFromHue(hue, bright, out byte cr, out byte cg, out byte cb);

                for (int dy = -dotR; dy <= dotR; dy++)
                for (int dx = -dotR; dx <= dotR; dx++)
                {
                    if (dx * dx + dy * dy > dotR * dotR) continue;
                    int ppx = sx + dx, ppy = sy + dy;
                    if (ppx >= 0 && ppx < _w && ppy >= 0 && ppy < _h)
                        _px[ppy * _w + ppx] = new Color32(cr, cg, cb, 255);
                }
            }
        }

        private void ColorFromHue(float h, float bright, out byte r, out byte g, out byte b)
        {
            h = (h % 1f + 1f) % 1f;
            float i = h * 6f;
            float f = i - Mathf.Floor(i);
            int seg = (int)i % 6;
            float rv = 0, gv = 0, bv = 0;
            switch (seg)
            {
                case 0: rv = 1; gv = f; bv = 0; break;
                case 1: rv = 1f - f; gv = 1; bv = 0; break;
                case 2: rv = 0; gv = 1; bv = f; break;
                case 3: rv = 0; gv = 1f - f; bv = 1; break;
                case 4: rv = f; gv = 0; bv = 1; break;
                case 5: rv = 1; gv = 0; bv = 1f - f; break;
            }
            r = (byte)(rv * bright * 255);
            g = (byte)(gv * bright * 255);
            b = (byte)(bv * bright * 255);
        }

        public void Release()
        {
            if (_tex) { DestroyImmediate(_tex); _tex = null; }
            if (_fractalMat) { DestroyImmediate(_fractalMat); _fractalMat = null; }
            if (_overlayMat) { DestroyImmediate(_overlayMat); _overlayMat = null; }
        }

        public void Reset() { _t = 0f; }
    }
}
