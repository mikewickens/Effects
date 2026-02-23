using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect30 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect30";
        public string DisplayName => "Effect 30";

        [Header("Description")]
        public string description = "CPU 3D supersphere with pulsing fire-wave layers and glow";

        public int maxWidth  = 480;
        public int maxHeight = 480;

        [Header("Speed")]
        [Range(0.1f, 10f)] public float speed = 1f;

        [Header("Duration")]
        [Range(1f, 120f)] public float playDuration = 30f;

        [Header("Sphere Config")]
        [Range(20, 60)]  public int   sphereLayers   = 40;
        [Range(4, 12)]   public int   spheresPerRing  = 8;
        [Range(0.3f, 1f)] public float sphereRadius   = 0.55f;

        [Header("Glow")]
        [Range(0f, 2f)]  public float glowIntensity = 1.4f;

        [Header("Camera")]
        [Range(50f, 400f)] public float cameraDistance = 200f;

        private Texture2D _tex;
        private Color32[] _px;
        private int[] _buf;
        private int _w, _h;
        private float _t, _frame;

        private float[] _layerIntensity;
        private bool[]  _layerFiring, _layerPrevFiring;
        private float[] _layerRotX;
        private float _pulseCooldown;
        private float _pulseInterval = 0.46f;
        private int   _beatCount;

        public void Init() { }

        public void Resize(int w, int h)
        {
            _w = Mathf.Min(maxWidth, w);
            _h = Mathf.Min(maxHeight, h);
            _tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            _px  = new Color32[_w * _h];
            _buf = new int[_w * _h];
            _layerIntensity  = new float[sphereLayers];
            _layerFiring     = new bool[sphereLayers];
            _layerPrevFiring = new bool[sphereLayers];
            _layerRotX       = new float[sphereLayers];
        }

        public void UpdateScene(float dt)
        {
            _t += dt * speed;
            _frame += dt * 60f * speed;

            _pulseCooldown -= dt * speed;
            bool fire = false;
            if (_pulseCooldown <= 0f)
            {
                fire = true;
                _beatCount++;
                float interval = _pulseInterval;
                if (_beatCount % 8 >= 6) interval *= 0.5f;
                _pulseCooldown = interval;
            }

            bool neighborFiring = false;
            for (int i = 0; i < sphereLayers; i++)
            {
                _layerIntensity[i] *= 0.9f;
                _layerPrevFiring[i] = _layerFiring[i];
                _layerFiring[i] = neighborFiring;
                neighborFiring = _layerPrevFiring[i];
                if (i == 0) _layerFiring[i] = fire;
                _layerRotX[i] = Mathf.Sin((float)i / 9f + _frame / 300f);
                if (_layerFiring[i]) _layerIntensity[i] = 1f;
            }
        }

        public void RenderToTexture(RenderTexture target)
        {
            if (_buf == null || _layerIntensity == null) return;

            int bgCol = (12 << 16) | (7 << 8) | 22;
            for (int i = 0; i < _buf.Length; i++) _buf[i] = bgCol;

            float[] rAcc = new float[_buf.Length];
            float[] gAcc = new float[_buf.Length];
            float[] bAcc = new float[_buf.Length];

            float halfW = _w * 0.5f;
            float halfH = _h * 0.5f;
            float radius = cameraDistance * 0.45f;

            float camAngleY = _t * 0.3f;
            float camAngleX = Mathf.Sin(_t * 0.17f) * 0.3f;
            float cosY = Mathf.Cos(camAngleY), sinY = Mathf.Sin(camAngleY);
            float cosX = Mathf.Cos(camAngleX), sinX = Mathf.Sin(camAngleX);

            for (int layer = 0; layer < sphereLayers; layer++)
            {
                float latAngle = Mathf.PI * layer / (sphereLayers - 1f);
                float ringRadius = Mathf.Sin(latAngle) * radius;
                float layerX = Mathf.Cos(latAngle) * radius;

                float intensity = _layerIntensity[layer];
                float cr, cg, cb;
                GetLayerColor(intensity, out cr, out cg, out cb);

                float rotX = _layerRotX[layer];
                float cosRX = Mathf.Cos(rotX), sinRX = Mathf.Sin(rotX);

                for (int s = 0; s < spheresPerRing; s++)
                {
                    float ringAngle = Mathf.PI * 2f * s / spheresPerRing;
                    float sy = Mathf.Cos(ringAngle) * ringRadius;
                    float sz2 = Mathf.Sin(ringAngle) * ringRadius;

                    float sy2 = sy * cosRX - sz2 * sinRX;
                    float sz3 = sy * sinRX + sz2 * cosRX;

                    float rx = layerX * cosY + sz3 * sinY;
                    float rz = -layerX * sinY + sz3 * cosY;
                    float ry = sy2 * cosX - rz * sinX;
                    float rz2 = sy2 * sinX + rz * cosX;

                    float z = rz2 + cameraDistance * 1.5f;
                    if (z < 10f) continue;

                    float projScale = cameraDistance / z;
                    float sx = halfW + rx * projScale;
                    float sy3 = halfH - ry * projScale;

                    float drawRadius = sphereRadius * radius * 0.08f * projScale;
                    if (drawRadius < 0.5f) drawRadius = 0.5f;

                    float glow = glowIntensity * (0.5f + intensity * 1.5f);
                    float areaR = drawRadius * 2.5f * glow;
                    float areaR2 = areaR * areaR;
                    float dRsq = drawRadius * drawRadius * 1.5f;

                    float depthFade = Mathf.Clamp01(1f - (z - cameraDistance) / (cameraDistance * 2f));
                    depthFade *= depthFade;

                    int x0 = Mathf.Max(0, (int)(sx - areaR));
                    int x1 = Mathf.Min(_w - 1, (int)(sx + areaR));
                    int y0 = Mathf.Max(0, (int)(sy3 - areaR));
                    int y1 = Mathf.Min(_h - 1, (int)(sy3 + areaR));

                    for (int py = y0; py <= y1; py++)
                    for (int px = x0; px <= x1; px++)
                    {
                        float dx = px - sx;
                        float dy = py - sy3;
                        float d2 = dx * dx + dy * dy;
                        if (d2 > areaR2) continue;

                        float att = Mathf.Exp(-d2 / dRsq) * depthFade;
                        if (att < 0.005f) continue;

                        int idx = py * _w + px;
                        rAcc[idx] += cr * att * glow;
                        gAcc[idx] += cg * att * glow;
                        bAcc[idx] += cb * att * glow;
                    }
                }
            }

            for (int i = 0; i < _buf.Length; i++)
            {
                int r = Mathf.Min(255, 12 + (int)(Tonemap(rAcc[i]) * 255f));
                int g = Mathf.Min(255,  7 + (int)(Tonemap(gAcc[i]) * 255f));
                int b = Mathf.Min(255, 22 + (int)(Tonemap(bAcc[i]) * 255f));
                _buf[i] = (r << 16) | (g << 8) | b;
            }

            Flip(); _tex.SetPixels32(_px); _tex.Apply(false); Graphics.Blit(_tex, target);
        }

        static float Tonemap(float v)
        {
            if (v <= 0f) return 0f;
            float m = v / (1f + v);
            return Mathf.Pow(m, 0.85f);
        }

        static void GetLayerColor(float intensity, out float r, out float g, out float b)
        {
            if (intensity >= 0.5f)
            {
                float t = (intensity - 0.5f) * 2f;
                r = Mathf.Lerp(0.125f, 0.588f, t);
                g = Mathf.Lerp(0.858f, 0.101f, t);
                b = Mathf.Lerp(0.478f, 0.588f, t);
            }
            else
            {
                float t = intensity * 2f;
                r = Mathf.Pow(Mathf.Lerp(0f, 0.125f, t), 2f);
                g = Mathf.Pow(Mathf.Lerp(0f, 0.858f, t), 5f);
                b = Mathf.Pow(Mathf.Lerp(0f, 0.478f, t), 2f);
            }
        }

        public void Release() { if (_tex) { DestroyImmediate(_tex); _tex = null; } }
        public void Reset()
        {
            _t = 0f; _frame = 0f; _beatCount = 0; _pulseCooldown = 0f;
            if (_layerIntensity != null)
                for (int i = 0; i < _layerIntensity.Length; i++) _layerIntensity[i] = 0f;
        }

        private void Flip()
        {
            for (int y = 0; y < _h; y++)
            { int s = y * _w, d = (_h - 1 - y) * _w;
              for (int x = 0; x < _w; x++)
              { int c = _buf[s + x]; _px[d + x] = new Color32((byte)(c >> 16), (byte)((c >> 8) & 0xFF), (byte)(c & 0xFF), 0xFF); } }
        }
    }
}
