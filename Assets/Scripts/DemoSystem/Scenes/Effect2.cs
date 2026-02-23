using System;
using DemoSystem;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DemoSystem.Scenes
{

    public class Effect2 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect2";
        public string DisplayName => "Effect 2";

        [Header("Description")]
        public string description = "3D ray-traced juggler scene with reflective balls and lightfield";

        public int maxWidth = 480; public int maxHeight = 480;
        [Header("Speed")] [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 14f;

        [Header("Lightfield (optional)")]
        public JugglerHD lightfieldJuggler;
        public Camera lightfieldCamera;
        public bool autoFindLightfield = true;
        public bool allowGlobeToggle = true;
        [Range(0, 2)] public int glassSpheres = 0;
        public bool allowCubeToggle = true;
        public int cubeGlobes = 3;

        [Header("Floor Plasma")]
        public bool plasmaFloor = false;
        public bool allowPlasmaToggle = true;
        [Range(0.1f, 5f)] public float plasmaSpeed = 1.0f;
        [Range(0.5f, 6f)] public float plasmaScale = 2.0f;

        [Header("Floor Color Cycle")]
        public bool colorCycle = true;
        [Range(0.0f, 5f)] public float colorCycleSpeed = 0.5f;

        [Header("Text Overlay")]
        public bool showTextOverlay = false;
        private JugglerTextOverlay _textOverlay;

        private Texture2D _tex; private Color32[] _px; private int[] _buf;
        private int _w, _h; private float _t;
        private const int BALL_COUNT = 5;
        private readonly Color32[] _ballColors = {
            new Color32(255, 60, 60, 255),
            new Color32(60, 255, 60, 255),
            new Color32(60, 100, 255, 255),
            new Color32(255, 255, 60, 255),
            new Color32(255, 60, 255, 255)
        };

        public void Init() { TryResolveLightfield(); EnsureTextOverlay(); }
        public void Resize(int w, int h)
        {
            if (TryResolveLightfield()) return;
            _w = Mathf.Min(maxWidth, w); _h = Mathf.Min(maxHeight, h);
            _tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            _px = new Color32[_w * _h]; _buf = new int[_w * _h];
        }
        public void UpdateScene(float dt)
        {
            if (TryResolveLightfield())
            {
                lightfieldJuggler.speed = speed;
                lightfieldJuggler.cubeGlobes = cubeGlobes;
                HandleInput();
                ApplyFloorOverrides();
                ApplyTextOverlay();
                return;
            }
            _t += dt * speed;
        }

        public void RenderToTexture(RenderTexture target)
        {
            if (TryResolveLightfield())
            {
                RenderLightfield(target);
                return;
            }
            if (_buf == null) return;

            for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                float gy = (float)y / _h;
                int v = (int)(10 + 20 * gy);
                _buf[y * _w + x] = (v << 16) | ((int)(v * 0.8f) << 8) | (int)(v * 1.5f);
            }

            for (int b = 0; b < BALL_COUNT; b++)
            {
                float phase = b * Mathf.PI * 2f / BALL_COUNT;
                float period = 1.8f;
                float tt = _t + phase / (Mathf.PI * 2f) * period;

                for (int tr = 0; tr < 8; tr++)
                {
                    float trT = tt - tr * 0.03f;
                    float cycle = (trT % period) / period;
                    float bx = 0.25f + 0.5f * cycle;
                    float by = 0.7f - 0.5f * Mathf.Sin(cycle * Mathf.PI);
                    int sx = (int)(bx * _w), sy = (int)(by * _h);
                    int sr = 4 - tr / 2;
                    float alpha = 0.3f * (1f - (float)tr / 8f);
                    var col = _ballColors[b];
                    DrawCircle(sx, sy, sr, (int)(col.r * alpha), (int)(col.g * alpha), (int)(col.b * alpha), true);
                }

                float cyc = (tt % period) / period;
                float ballX = 0.25f + 0.5f * cyc;
                float ballY = 0.7f - 0.5f * Mathf.Sin(cyc * Mathf.PI);
                int px = (int)(ballX * _w), py = (int)(ballY * _h);
                int radius = (int)(_w * 0.025f);

                DrawCircle(px + 2, py + 2, radius, 0, 0, 0, false);

                DrawShadedBall(px, py, radius, _ballColors[b]);
            }

            DrawHand(0.25f, 0.75f);
            DrawHand(0.75f, 0.75f);

            Flip(); _tex.SetPixels32(_px); _tex.Apply(false); Graphics.Blit(_tex, target);
        }

        private void DrawShadedBall(int cx, int cy, int r, Color32 col)
        {
            for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
            {
                if (dx * dx + dy * dy > r * r) continue;
                int px = cx + dx, py = cy + dy;
                if (px < 0 || px >= _w || py < 0 || py >= _h) continue;
                float nrm = 1f - Mathf.Sqrt((float)(dx * dx + dy * dy)) / r;
                float light = 0.4f + 0.6f * nrm;

                float sdx = (float)dx / r + 0.3f, sdy = (float)dy / r - 0.3f;
                float spec = Mathf.Max(0, 1f - (sdx * sdx + sdy * sdy) * 3f);
                int cr = Mathf.Min(255, (int)(col.r * light + 200 * spec * spec));
                int cg = Mathf.Min(255, (int)(col.g * light + 200 * spec * spec));
                int cb = Mathf.Min(255, (int)(col.b * light + 200 * spec * spec));
                _buf[py * _w + px] = (cr << 16) | (cg << 8) | cb;
            }
        }

        private void DrawCircle(int cx, int cy, int r, int cr, int cg, int cb, bool additive)
        {
            for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
            {
                if (dx * dx + dy * dy > r * r) continue;
                int px = cx + dx, py = cy + dy;
                if (px < 0 || px >= _w || py < 0 || py >= _h) continue;
                if (additive)
                {
                    int e = _buf[py * _w + px];
                    int er = Mathf.Min(255, (e >> 16) + cr);
                    int eg = Mathf.Min(255, ((e >> 8) & 0xFF) + cg);
                    int eb = Mathf.Min(255, (e & 0xFF) + cb);
                    _buf[py * _w + px] = (er << 16) | (eg << 8) | eb;
                }
                else
                    _buf[py * _w + px] = (cr << 16) | (cg << 8) | cb;
            }
        }

        private void DrawHand(float hx, float hy)
        {
            int cx = (int)(hx * _w), cy = (int)(hy * _h);
            int rr = (int)(_w * 0.015f);
            for (int dy = -rr; dy <= rr; dy++)
            for (int dx = -rr; dx <= rr * 2; dx++)
            {
                if (dx * dx / 4 + dy * dy > rr * rr) continue;
                int px = cx + dx - rr / 2, py = cy + dy;
                if (px < 0 || px >= _w || py < 0 || py >= _h) continue;
                _buf[py * _w + px] = (200 << 16) | (160 << 8) | 130;
            }
        }

        public void Release()
        {
            if (_tex) { DestroyImmediate(_tex); _tex = null; }

            if (_textOverlay != null)
            {
                _textOverlay.enabled = false;

                if (lightfieldJuggler != null)
                {
                    var mat = lightfieldJuggler.LightfieldMaterial;
                    if (mat != null)
                    {
                        mat.SetFloat("_TopTextEnabled", 0f);
                        mat.SetFloat("_BotTextEnabled", 0f);
                    }
                }
            }
        }
        public void Reset()
        {
            _t = 0f;
            if (_textOverlay != null) _textOverlay.ResetAnimation();
        }
        private bool TryResolveLightfield()
        {
            if (lightfieldJuggler == null && autoFindLightfield)
                lightfieldJuggler = GetComponentInChildren<JugglerHD>(true);
            if (lightfieldJuggler != null && lightfieldCamera == null)
                lightfieldCamera = lightfieldJuggler.GetComponent<Camera>() ??
                                   lightfieldJuggler.GetComponentInChildren<Camera>(true);
            if (lightfieldCamera != null)
                lightfieldCamera.enabled = false;
            if (lightfieldJuggler != null)
            {
                lightfieldJuggler.glassSpheres = glassSpheres;
                lightfieldJuggler.cubeGlobes = cubeGlobes;
            }
            ApplyFloorOverrides();
            return lightfieldJuggler != null && lightfieldCamera != null;
        }

        private void ApplyFloorOverrides()
        {
            if (lightfieldJuggler == null) return;
            var mat = lightfieldJuggler.LightfieldMaterial;
            if (mat == null) return;
            mat.SetFloat("_FloorPlasma", plasmaFloor ? 1f : 0f);
            mat.SetFloat("_FloorPlasmaSpeed", plasmaSpeed);
            mat.SetFloat("_FloorPlasmaScale", plasmaScale);
            mat.SetFloat("_FloorColorCycle", colorCycle ? 1f : 0f);
            mat.SetFloat("_FloorColorCycleSpeed", colorCycleSpeed);
        }

        private void EnsureTextOverlay()
        {
            if (_textOverlay != null) return;
            _textOverlay = GetComponentInChildren<JugglerTextOverlay>(true);
            if (_textOverlay == null)
            {
                var go = new GameObject("JugglerTextOverlay");
                go.transform.SetParent(transform);
                _textOverlay = go.AddComponent<JugglerTextOverlay>();
            }
            _textOverlay.enabled = showTextOverlay;
        }

        private void ApplyTextOverlay()
        {
            if (lightfieldJuggler == null) return;
            var mat = lightfieldJuggler.LightfieldMaterial;
            if (mat == null) return;

            EnsureTextOverlay();
            _textOverlay.enabled = showTextOverlay;

            if (!showTextOverlay)
            {
                mat.SetFloat("_TopTextEnabled", 0f);
                mat.SetFloat("_BotTextEnabled", 0f);
                return;
            }

            _textOverlay.floorColorCycleActive = colorCycle;
            _textOverlay.floorColorCycleSpeed = colorCycleSpeed;
            _textOverlay.externalTime = lightfieldJuggler.ExternalTime;

            _textOverlay.ApplyToMaterial(mat);
        }

        private void HandleInput()
        {
            if (!allowGlobeToggle && !allowCubeToggle) return;
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (allowGlobeToggle && keyboard.gKey.wasPressedThisFrame)
            {
                glassSpheres = (glassSpheres + 1) % 3;
                if (lightfieldJuggler != null)
                    lightfieldJuggler.glassSpheres = glassSpheres;
            }

            if (allowCubeToggle && keyboard.lKey.wasPressedThisFrame)
            {
                cubeGlobes = (cubeGlobes + 1) % 4;
                if (lightfieldJuggler != null)
                    lightfieldJuggler.cubeGlobes = cubeGlobes;
            }
        }

        private void LateUpdate()
        {
            if (!allowPlasmaToggle) return;
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (!keyboard.fKey.wasPressedThisFrame) return;

            if (!plasmaFloor && !colorCycle)
            {
                plasmaFloor = true;
                colorCycle = false;
            }
            else if (plasmaFloor && !colorCycle)
            {
                plasmaFloor = false;
                colorCycle = true;
            }
            else
            {
                plasmaFloor = false;
                colorCycle = false;
            }
        }

        private void RenderLightfield(RenderTexture target)
        {
            if (lightfieldCamera == null || target == null) return;
            var prevTarget = lightfieldCamera.targetTexture;
            var prevEnabled = lightfieldCamera.enabled;
            lightfieldCamera.enabled = false;
            lightfieldCamera.targetTexture = target;
            lightfieldCamera.Render();
            lightfieldCamera.targetTexture = prevTarget;
            lightfieldCamera.enabled = prevEnabled;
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
