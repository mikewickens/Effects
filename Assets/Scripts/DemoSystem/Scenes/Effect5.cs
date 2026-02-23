using System;
using System.Collections.Generic;
using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect5 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect5";
        public string DisplayName => "Effect 5";

        [Header("Description")]
        public string description = "CPU lightning-ring tunnel with expanding radius and glow";

        [Header("Render")]
        public int maxWidth = 640;
        public int maxHeight = 640;

        [Header("Behavior")]
        [Range(0.01f, 2.0f)]
        [Tooltip("Speed multiplier: 1.0 = original, 0.2 = 5x slower")]
        public float speedMultiplier = 0.2f;
        [Header("Speed")] [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 17f;
        public bool enableRadiusDelta = false;
        public bool enableAngleDelta = false;
        public float lightningLinecountDest = 1f;
        public float lightningLinecountDelta = 0f;
        public float lightningRndDest = 1f;
        public float lightningRndDelta = 0f;

        private const int SHIFT = 12;
        private const int TUNNEL_RINGCOUNT = 48 + 16;
        private const int TUNNEL_ANGLESTEP = 12;
        private const int TUNNEL_POINTCOUNT = 360 / TUNNEL_ANGLESTEP;
        private const int TUNNEL_NEWRINGDELAY = 5;
        private const int TABLESIZE = TUNNEL_RINGCOUNT * TUNNEL_NEWRINGDELAY;

        private Texture2D _frameTexture;
        private Color32[] _pixels;
        private int _w;
        private int _h;
        private float _time;
        private float _scale;
        private float _stepAccumulator;

        private List<Ring> _rings;
        private int[] _radTable;
        private byte[] _colTable;

        private double _lightningLinecount;
        private double _lightningRnd;
        private int _newRingDelayCount;
        private int _masterX;
        private int _masterY;
        private int _masterXDelta;
        private int _masterYDelta;

        private SinGenerator _sinX;
        private SinGenerator _sinY;
        private SinGenerator _sinR;
        private SinGenerator _sinA;
        private readonly System.Random _rand = new System.Random(1);

        public void Init()
        {
            _radTable = new int[TABLESIZE];
            _colTable = new byte[TABLESIZE];

            _sinX = new SinGenerator(new double[] { 2048.0, 3.0, 1.0, 0.703125, 0.0, 360.0, 460.0, 0.17578125, 0.0, 360.0, 250.0, 0.3515625, 0.0, 360.0, 0.0, 0.0, 0.0 });
            _sinY = new SinGenerator(new double[] { 2048.0, 2.0, 1.0, 0.703125, 0.0, 360.0, 260.0, 0.17578125, 0.0, 360.0, 250.0, 0.3515625, 0.0, 360.0, 0.0, 0.0, 0.0 });
            _sinR = new SinGenerator(new double[] { 3600.0, 3.0, 40.0, 0.3, 0.0, 360.0, 50.0, 0.5, 0.0, 360.0, 10.0, 2.0, 0.0, 360.0 });
            _sinA = new SinGenerator(new double[] { 185040.0, 3.0, 180.0, 0.5, 0.0, 360.0, 90.0, 0.7, 0.0, 360.0, 83.0, 1.0, 0.0, 360.0 });

            ResetState();
        }

        public void Resize(int width, int height)
        {
            _w = Mathf.Min(maxWidth, width);
            _h = Mathf.Min(maxHeight, height);
            _scale = Mathf.Min(_w, _h) / 800f;

            _frameTexture = new Texture2D(_w, _h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _pixels = new Color32[_w * _h];

            RebuildTables();
        }

        public void UpdateScene(float deltaTime)
        {
            _time += deltaTime * speed;

            _stepAccumulator += speedMultiplier * speed;
            while (_stepAccumulator >= 1f)
            {
                StepVbi();
                _stepAccumulator -= 1f;
            }
        }

        public void RenderToTexture(RenderTexture target)
        {
            if (_frameTexture == null || _pixels == null) return;

            ClearScreen(new Color32(0x00, 0x00, 0x20, 0xFF));
            DrawTunnel();

            _frameTexture.SetPixels32(_pixels);
            _frameTexture.Apply(false);

            Graphics.Blit(_frameTexture, target);
        }

        public void Release()
        {
            if (_frameTexture != null)
            {
                DestroyImmediate(_frameTexture);
                _frameTexture = null;
            }
        }

        public void Reset()
        {
            ResetState();
        }

        private void ResetState()
        {
            _rings = new List<Ring>(TUNNEL_RINGCOUNT);
            for (int i = 0; i < TUNNEL_RINGCOUNT; i++)
            {
                _rings.Add(new Ring(TUNNEL_POINTCOUNT));
            }

            _lightningLinecount = 1;
            lightningLinecountDelta = 0f;
            lightningLinecountDest = 1f;
            _lightningRnd = 1;
            lightningRndDelta = 0f;
            lightningRndDest = 1f;

            _newRingDelayCount = TUNNEL_NEWRINGDELAY;
            _stepAccumulator = 0f;
            _masterX = 100 << SHIFT;
            _masterY = 50 << SHIFT;
            _masterXDelta = 0;
            _masterYDelta = 0;

            if (_sinX != null)
            {
                _sinX.Reset();
                _sinY.Reset();
                _sinR.Reset();
                _sinA.Reset();
            }
        }

        private void RebuildTables()
        {
            for (int i = 0; i < TABLESIZE; i++)
            {
                double radius = 20.0 + 850.0 / ((double)(TABLESIZE - i) / 20.0);
                _radTable[i] = (int)(radius * _scale);
                _colTable[i] = (byte)(255.0 * i / TABLESIZE);
            }
        }

        private void StepVbi()
        {
            for (int t = 0; t < TUNNEL_RINGCOUNT; t++)
            {
                _rings[t].radiusIndex++;
            }

            _masterX += _masterXDelta;
            _masterY += _masterYDelta;

            if (--_newRingDelayCount == 0)
            {
                _newRingDelayCount = TUNNEL_NEWRINGDELAY;
                Ring ring = _rings[0];
                _rings.RemoveAt(0);
                _rings.Add(ring);

                ring.x = _sinX.GetNextValue(22) << SHIFT;
                ring.y = _sinY.GetNextValue(20) << SHIFT;
                ring.radiusIndex = 0;

                if (enableRadiusDelta)
                {
                    ring.radiusDelta = _sinR.GetNextValue(30);
                }
                if (enableAngleDelta)
                {
                    ring.angleDelta = _sinA.GetNextValue(3);
                }

                Ring first = _rings[0];
                _masterXDelta = (-first.x - _masterX) / TUNNEL_NEWRINGDELAY;
                _masterYDelta = (-first.y - _masterY) / TUNNEL_NEWRINGDELAY;
            }

            _lightningLinecount = MoveTowards(_lightningLinecount, lightningLinecountDest, lightningLinecountDelta);
            _lightningRnd = MoveTowards(_lightningRnd, lightningRndDest, lightningRndDelta);
        }

        private double MoveTowards(double current, double target, double delta)
        {
            if (delta < 0)
            {
                current += delta;
                if (current <= target) return target;
            }
            else if (delta > 0)
            {
                current += delta;
                if (current >= target) return target;
            }
            return current;
        }

        private void DrawTunnel()
        {
            int screenCenterX = _w / 2;
            int screenCenterY = _h / 2;

            Ring lastRing = null;
            for (int ringNumber = TUNNEL_RINGCOUNT - 1; ringNumber >= 0; ringNumber--)
            {
                Ring ring = _rings[ringNumber];
                int colorValue = _colTable[Mathf.Clamp(ring.radiusIndex, 0, TABLESIZE - 1)];
                Color32 color = new Color32((byte)colorValue, (byte)colorValue, (byte)colorValue, 255);

                int radius = _radTable[Mathf.Clamp(ring.radiusIndex, 0, TABLESIZE - 1)] + ring.radiusDelta;
                int angle = ring.angleDelta;

                int lastX = 0;
                int lastY = 0;
                int firstX = 0;
                int firstY = 0;

                for (int ringCount = 0; ringCount < TUNNEL_POINTCOUNT; ringCount++, angle += TUNNEL_ANGLESTEP)
                {
                    int x = PolarCalcX(radius, angle) + screenCenterX + ((ring.x + _masterX) >> SHIFT);
                    int y = PolarCalcY(radius, angle) + screenCenterY + ((ring.y + _masterY) >> SHIFT);

                    if (ringCount == 0)
                    {
                        firstX = x;
                        firstY = y;
                    }

                    if (lastX + lastY > 0)
                    {
                        DrawLightningLine(lastX, lastY, x, y, color);
                    }

                    if (lastRing != null)
                    {
                        DrawLightningLine(x, y, lastRing.pointsX[ringCount], lastRing.pointsY[ringCount], color);
                    }

                    ring.pointsX[ringCount] = x;
                    ring.pointsY[ringCount] = y;
                    lastX = x;
                    lastY = y;
                }

                DrawLightningLine(lastX, lastY, firstX, firstY, color);
                lastRing = ring;
            }
        }

        private int PolarCalcX(int radius, int angle)
        {
            return (int)(Mathf.Cos(angle * Mathf.Deg2Rad) * radius);
        }

        private int PolarCalcY(int radius, int angle)
        {
            return (int)(Mathf.Sin(angle * Mathf.Deg2Rad) * radius);
        }

        private void ClearScreen(Color32 color)
        {
            for (int i = 0; i < _pixels.Length; i++)
            {
                _pixels[i] = color;
            }
        }

        private void DrawLightningLine(int x0, int y0, int x1, int y1, Color32 color)
        {
            int parts = Mathf.Max(1, (int)_lightningLinecount);
            int rnd = Mathf.Max(0, (int)_lightningRnd);

            int lastX = x0;
            int lastY = y0;

            for (int i = 1; i <= parts; i++)
            {
                float t = i / (float)parts;
                int nx = (int)Mathf.Lerp(x0, x1, t);
                int ny = (int)Mathf.Lerp(y0, y1, t);

                if (i < parts && rnd > 0)
                {
                    nx += _rand.Next(-rnd, rnd + 1);
                    ny += _rand.Next(-rnd, rnd + 1);
                }

                DrawLine(lastX, lastY, nx, ny, color);
                lastX = nx;
                lastY = ny;
            }
        }

        private void DrawLine(int x0, int y0, int x1, int y1, Color32 color)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            while (true)
            {
                if (x0 >= 0 && x0 < _w && y0 >= 0 && y0 < _h)
                {
                    _pixels[y0 * _w + x0] = color;
                }

                if (x0 == x1 && y0 == y1) break;

                int e2 = 2 * err;
                if (e2 > -dy)
                {
                    err -= dy;
                    x0 += sx;
                }
                if (e2 < dx)
                {
                    err += dx;
                    y0 += sy;
                }
            }
        }

        private sealed class Ring
        {
            public int[] pointsX;
            public int[] pointsY;
            public int radiusIndex;
            public int radiusDelta;
            public int angleDelta;
            public int x;
            public int y;

            public Ring(int pointCount)
            {
                pointsX = new int[pointCount];
                pointsY = new int[pointCount];
            }
        }

        private sealed class SinGenerator
        {
            private readonly double _base;
            private readonly Component[] _components;

            public SinGenerator(double[] data)
            {
                _base = data[0];
                int count = (int)data[1];
                _components = new Component[count];

                int index = 2;
                for (int i = 0; i < count; i++)
                {
                    double amp = data[index++];
                    double speed = data[index++];
                    double min = data[index++];
                    double max = data[index++];
                    _components[i] = new Component(amp, speed, min, max);
                }
            }

            public void Reset()
            {
                foreach (Component c in _components)
                {
                    c.Reset();
                }
            }

            public int GetNextValue(int speedMul)
            {
                double sum = 0;
                foreach (Component c in _components)
                {
                    sum += c.Next(speedMul);
                }
                return (int)(sum);
            }

            private sealed class Component
            {
                private readonly double _amp;
                private readonly double _speed;
                private readonly double _min;
                private readonly double _max;
                private double _phase;

                public Component(double amp, double speed, double min, double max)
                {
                    _amp = amp;
                    _speed = speed;
                    _min = min;
                    _max = max;
                    _phase = min;
                }

                public void Reset()
                {
                    _phase = _min;
                }

                public double Next(int speedMul)
                {
                    _phase += _speed * speedMul;
                    if (_phase > _max) _phase = _min + (_phase - _max);
                    return _amp * Math.Sin(_phase * Math.PI / 180.0);
                }
            }
        }
    }
}
