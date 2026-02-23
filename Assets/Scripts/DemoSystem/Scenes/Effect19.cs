using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DemoSystem.Scenes
{

    public class Effect19 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect19";
        public string DisplayName => "Effect 19";

        [Header("Description")]
        public string description = "CPU bouncing wireframe shapes with color trail fadeout";

        public int maxWidth = 480;
        public int maxHeight = 480;
        [Header("Speed")]
        [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 14f;

        private Texture2D _tex;
        private Color32[] _px;
        private int[] _buf;
        private int _w, _h;
        private float _t;

        private const int NUM_WIRES = 4;
        private const int CORNERS_PER_WIRE = 4;
        private const int MAX_SNAPSHOTS = 32;
        private const float SPEED = 0.7f;
        private const float SNAPSHOT_INTERVAL = 0.03f;

        private Wire[] _wires;

        private class Corner
        {
            public float x, y, vx, vy;

            public void Randomize()
            {
                x = Random.Range(-1f, 1f);
                y = Random.Range(-1f, 1f);
                vx = (Random.value - 0.5f) * SPEED;
                vy = (Random.value - 0.5f) * SPEED;
            }

            public void Move(float dt)
            {
                x += vx * dt;
                y += vy * dt;
                if (x < -1f || x > 1f) { vx = -vx * 0.95f; x = Mathf.Clamp(x, -1f, 1f); }
                if (y < -1f || y > 1f) { vy = -vy * 0.95f; y = Mathf.Clamp(y, -1f, 1f); }
            }
        }

        private struct CornerPos
        {
            public float x, y;
            public CornerPos(float x, float y) { this.x = x; this.y = y; }
        }

        private struct Snapshot
        {
            public CornerPos[] corners;
            public float hue;
        }

        private class Wire
        {
            public Corner[] corners;
            public List<Snapshot> snapshots = new List<Snapshot>();
            public float baseHue;
            public float snapshotTimer;

            public Wire(int index)
            {
                corners = new Corner[CORNERS_PER_WIRE];
                for (int i = 0; i < CORNERS_PER_WIRE; i++)
                    corners[i] = new Corner();

                baseHue = index switch
                {
                    0 => 0.58f,
                    1 => 0.83f,
                    2 => 0.33f,
                    3 => 0.08f,
                    _ => (index * 0.2f) % 1f
                };
            }

            public void Init()
            {
                foreach (var c in corners) c.Randomize();
                snapshots.Clear();
                snapshotTimer = 0f;
            }

            public void Update(float dt)
            {
                foreach (var c in corners) c.Move(dt);

                snapshotTimer += dt;
                if (snapshotTimer >= SNAPSHOT_INTERVAL)
                {
                    snapshotTimer = 0f;
                    baseHue = (baseHue + 0.002f) % 1f;

                    var cp = new CornerPos[corners.Length];
                    for (int i = 0; i < corners.Length; i++)
                        cp[i] = new CornerPos(corners[i].x, corners[i].y);

                    snapshots.Add(new Snapshot { corners = cp, hue = baseHue });
                    while (snapshots.Count > MAX_SNAPSHOTS)
                        snapshots.RemoveAt(0);
                }
            }
        }

        public void Init()
        {
            _wires = new Wire[NUM_WIRES];
            for (int i = 0; i < NUM_WIRES; i++)
                _wires[i] = new Wire(i);
        }

        public void Resize(int w, int h)
        {
            _w = Mathf.Min(maxWidth, w);
            _h = Mathf.Min(maxHeight, h);
            _tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            _px = new Color32[_w * _h];
            _buf = new int[_w * _h];

            if (_wires != null)
                foreach (var wire in _wires)
                    wire.Init();
        }

        public void UpdateScene(float dt)
        {
            dt *= speed;
            _t += dt;
            if (_wires == null) return;
            foreach (var wire in _wires)
                wire.Update(dt);
        }

        public void RenderToTexture(RenderTexture target)
        {
            if (_buf == null || _wires == null) return;

            Array.Clear(_buf, 0, _buf.Length);

            foreach (var wire in _wires)
            {
                var snapshots = wire.snapshots;
                for (int i = 0; i < snapshots.Count; i++)
                {
                    var snap = snapshots[i];
                    float t = (i + 1f) / snapshots.Count;
                    float alpha = Mathf.Min(t * 2f, 1f) * Mathf.Max(0f, 1f - t);

                    Color headCol = Color.HSVToRGB((snap.hue + 0.03f) % 1f, 0.95f, 1f);
                    Color tailCol = Color.HSVToRGB(snap.hue, 0.95f, 1f);

                    headCol *= 1.8f;
                    tailCol *= 1.8f;

                    var corners = snap.corners;
                    for (int j = 0; j < corners.Length; j++)
                    {
                        var c1 = corners[j];
                        var c2 = corners[(j + 1) % corners.Length];

                        int x0 = (int)((c1.x + 1f) * 0.5f * _w);
                        int y0 = (int)((c1.y + 1f) * 0.5f * _h);
                        int x1 = (int)((c2.x + 1f) * 0.5f * _w);
                        int y1 = (int)((c2.y + 1f) * 0.5f * _h);

                        Color lineCol = Color.Lerp(headCol, tailCol, 0.5f);
                        int cr = Mathf.Clamp((int)(lineCol.r * alpha * 255f), 0, 255);
                        int cg = Mathf.Clamp((int)(lineCol.g * alpha * 255f), 0, 255);
                        int cb = Mathf.Clamp((int)(lineCol.b * alpha * 255f), 0, 255);
                        int color = (cr << 16) | (cg << 8) | cb;

                        DrawLine(x0, y0, x1, y1, color, alpha);
                    }
                }
            }

            Flip();
            _tex.SetPixels32(_px);
            _tex.Apply(false);
            Graphics.Blit(_tex, target);
        }

        private void DrawLine(int x0, int y0, int x1, int y1, int color, float alpha)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            int cr = (color >> 16) & 0xFF;
            int cg = (color >> 8) & 0xFF;
            int cb = color & 0xFF;

            int maxSteps = dx + dy + 1;
            for (int step = 0; step < maxSteps; step++)
            {
                if (x0 >= 0 && x0 < _w && y0 >= 0 && y0 < _h)
                {
                    int idx = y0 * _w + x0;
                    int existing = _buf[idx];
                    int er = Mathf.Min(255, ((existing >> 16) & 0xFF) + cr);
                    int eg = Mathf.Min(255, ((existing >> 8) & 0xFF) + cg);
                    int eb = Mathf.Min(255, (existing & 0xFF) + cb);
                    _buf[idx] = (er << 16) | (eg << 8) | eb;
                }

                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        public void Release()
        {
            if (_tex) { DestroyImmediate(_tex); _tex = null; }
        }

        public void Reset()
        {
            _t = 0f;
            if (_wires != null)
                foreach (var wire in _wires)
                    wire.Init();
        }

        private void Flip()
        {
            for (int y = 0; y < _h; y++)
            {
                int s = y * _w, d = (_h - 1 - y) * _w;
                for (int x = 0; x < _w; x++)
                {
                    int c = _buf[s + x];
                    _px[d + x] = new Color32(
                        (byte)((c >> 16) & 0xFF),
                        (byte)((c >> 8) & 0xFF),
                        (byte)(c & 0xFF),
                        0xFF);
                }
            }
        }
    }
}
