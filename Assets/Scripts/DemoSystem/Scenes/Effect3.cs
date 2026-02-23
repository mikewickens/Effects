using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect3 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect3";
        public string DisplayName => "Effect 3";

        [Header("Description")]
        public string description = "CPU spiral tunnel of animated bob sprites with sine motion";

        [Header("Render")]
        public int maxWidth = 960;
        public int maxHeight = 960;

        [Header("Resources")]
        public string bobResourcePath = "pm/spiralbob";

        private const int SHIFT = 12;
        private const int SPIRAL_LENGTH = 260;
        private const int BACKGROUND_COLOR = 0x000B16;

        private Texture2D _frameTexture;
        private Color32[] _pixels;
        private int[] _buffer;
        private int _w, _h;
        [Header("Speed")] [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 8f;
        [Header("Growth")] [Range(0.5f, 5f)] public float growDuration = 3f;
        private float _time;
        private float _accum;
        private float _growScale;

        private Sinatra _sinatraX, _sinatraY;
        private int[][] _tunnel;
        private int[][] _tunnelWork;
        private int _tunnelIndex;
        private int _deltaAngle;
        private int _fadePos;
        private bool _fadeIn = true;

        private int[][] _bobFrames;
        private int _bobW, _bobH;
        private int _bobFrameCount;

        private int[] _sinTab, _cosTab;

        public void Init()
        {
            _sinTab = new int[360];
            _cosTab = new int[360];
            for (int i = 0; i < 360; i++)
            {
                _sinTab[i] = (int)(Math.Sin(i * Math.PI / 180) * (1 << SHIFT) + 0.5);
                _cosTab[i] = (int)(Math.Cos(i * Math.PI / 180) * (1 << SHIFT) + 0.5);
            }

            _tunnel = new int[SPIRAL_LENGTH][];
            _tunnelWork = new int[SPIRAL_LENGTH][];
            for (int i = 0; i < SPIRAL_LENGTH; i++)
            {
                _tunnel[i] = new int[3];
                _tunnelWork[i] = new int[3];
            }

            LoadBob();

            _sinatraX = Sinatra.From(new double[] { 2048.0, 3.0, 1.0, 0.703125, 0.0, 360.0, 160.0, 0.17578125, 0.0, 360.0, 200.0, 0.3515625, 0.0, 360.0, 0.0, 0.0, 0.0 });
            _sinatraY = Sinatra.From(new double[] { 2048.0, 2.0, 1.0, 0.703125, 0.0, 360.0, 160.0, 0.17578125, 0.0, 360.0, 180.0, 0.3515625, 0.0, 360.0, 0.0, 0.0, 0.0 });

            for (int i = 0; i < SPIRAL_LENGTH; i++) VbiStep();
            _fadePos = SPIRAL_LENGTH;
        }

        public void Resize(int width, int height)
        {
            _w = Mathf.Min(maxWidth, width);
            _h = Mathf.Min(maxHeight, height);
            _frameTexture = new Texture2D(_w, _h, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            _pixels = new Color32[_w * _h];
            _buffer = new int[_w * _h];
        }

        public void UpdateScene(float deltaTime)
        {
            deltaTime *= speed;
            _time += deltaTime;
            _accum += deltaTime;

            _growScale = Mathf.Clamp01(_time / growDuration);

            _growScale = 1f - (1f - _growScale) * (1f - _growScale);
            const float tick = 1f / 60f;
            while (_accum >= tick)
            {
                _accum -= tick;
                VbiStep();
            }
        }

        public void RenderToTexture(RenderTexture target)
        {
            if (_frameTexture == null || _buffer == null) return;
            if (_bobFrames == null || _bobFrameCount == 0)
            {
                FillBuffer(0x2A0038);
                DrawMissingResourcePattern();
                FlipToPixels();
                _frameTexture.SetPixels32(_pixels);
                _frameTexture.Apply(false);
                Graphics.Blit(_frameTexture, target);
                return;
            }
            FillBuffer(BACKGROUND_COLOR);
            DrawSpiral();
            FlipToPixels();
            _frameTexture.SetPixels32(_pixels);
            _frameTexture.Apply(false);
            Graphics.Blit(_frameTexture, target);
        }

        public void Release()
        {
            if (_frameTexture != null) { DestroyImmediate(_frameTexture); _frameTexture = null; }
        }

        public void Reset()
        {
            _time = 0f;
            _accum = 0f;
            _growScale = 0f;
            _tunnelIndex = 0;
            _deltaAngle = 0;
            _fadePos = SPIRAL_LENGTH;
            _fadeIn = true;
            if (_tunnel != null)
                for (int i = 0; i < SPIRAL_LENGTH; i++)
                    _tunnel[i][0] = _tunnel[i][1] = _tunnel[i][2] = 0;
            _sinatraX?.ResetIndex();
            _sinatraY?.ResetIndex();
            if (_sinatraX != null)
                for (int i = 0; i < SPIRAL_LENGTH; i++) VbiStep();
        }

        private void VbiStep()
        {
            if (_fadeIn)
            {
                if (_fadePos > 0) _fadePos--;
            }
            else
            {
                if (_fadePos < SPIRAL_LENGTH) _fadePos++;
            }

            for (int i = 0; i < SPIRAL_LENGTH; i++)
                _tunnel[i][2] += 1;

            _tunnelIndex = (_tunnelIndex + 1) % SPIRAL_LENGTH;
            _tunnel[_tunnelIndex][0] = _sinatraX.GetNextValue(4);
            _tunnel[_tunnelIndex][1] = _sinatraY.GetNextValue(4);
            _tunnel[_tunnelIndex][2] = 40;

            int idx = 0;
            for (int i = _tunnelIndex + 1; i < SPIRAL_LENGTH; i++)
                _tunnelWork[idx++] = _tunnel[i];
            for (int i = 0; i <= _tunnelIndex; i++)
                _tunnelWork[idx++] = _tunnel[i];

            _deltaAngle += 7;
        }

        private void DrawSpiral()
        {
            if (_bobFrames == null || _tunnelWork == null) return;

            float scaleX = _w / 1920f;
            float scaleY = _h / 960f;
            int centerX = _w / 2;
            int centerY = _h / 2;

            float gs = 0.05f + 0.95f * _growScale;

            int deltaLoop = _deltaAngle;
            for (int t = 0; t < SPIRAL_LENGTH; t++)
            {
                if (t >= _fadePos)
                {
                    int radius = (int)(_tunnelWork[t][2] * gs);
                    for (int i = 0; i < 180; i += 10)
                    {
                        deltaLoop++;

                        float rawX = CalcXint(radius, i + deltaLoop) + 960 * scaleX + _tunnelWork[t][0] * scaleX;
                        float rawY = CalcYint(radius, i + deltaLoop) + 480 * scaleY + _tunnelWork[t][1] * scaleY;
                        int bx = (int)(centerX + (rawX - centerX) * gs);
                        int by = (int)(centerY + (rawY - centerY) * gs);
                        DrawBob(bx, by, 0);
                    }
                }
                else
                {
                    deltaLoop += 18;
                }
            }
        }

        private int CalcXint(int r, int a)
        {
            int angle = ((a % 360) + 360) % 360;
            return (_cosTab[angle] * r) >> SHIFT;
        }

        private int CalcYint(int r, int a)
        {
            int angle = ((a % 360) + 360) % 360;
            return (_sinTab[angle] * r) >> SHIFT;
        }

        private void DrawBob(int px, int py, int frame)
        {
            if (_bobFrames == null || frame >= _bobFrameCount) return;
            int[] bob = _bobFrames[frame];
            int halfW = _bobW / 2, halfH = _bobH / 2;
            float scale = _w / 1920f;
            int drawW = Mathf.Max(1, (int)(_bobW * scale));
            int drawH = Mathf.Max(1, (int)(_bobH * scale));

            for (int y = 0; y < drawH; y++)
            {
                int sy = y * _bobH / drawH;
                int dy = py - halfH + y;
                if (dy < 0 || dy >= _h) continue;
                for (int x = 0; x < drawW; x++)
                {
                    int sx = x * _bobW / drawW;
                    int dx = px - halfW + x;
                    if (dx < 0 || dx >= _w) continue;
                    int c = bob[sx + sy * _bobW];
                    if ((c & 0xFFFFFF) != 0)
                        _buffer[dx + dy * _w] = c & 0xFFFFFF;
                }
            }
        }

        private void LoadBob()
        {
            byte[] archiveBytes = null;
            TextAsset asset = Resources.Load<TextAsset>(bobResourcePath);
            if (asset == null) asset = Resources.Load<TextAsset>(bobResourcePath + ".bytes");
            if (asset == null) asset = Resources.Load<TextAsset>(bobResourcePath + ".bob");
            if (asset != null) archiveBytes = asset.bytes;
            else
            {
                string root = Path.Combine(Application.dataPath, "Resources");
                string p1 = Path.Combine(root, bobResourcePath + ".bob");
                string p2 = Path.Combine(root, bobResourcePath + ".bytes");
                if (File.Exists(p1)) archiveBytes = File.ReadAllBytes(p1);
                else if (File.Exists(p2)) archiveBytes = File.ReadAllBytes(p2);
            }
            if (archiveBytes == null) { Debug.LogError("Bob not found: " + bobResourcePath); return; }

            using var ms = new MemoryStream(archiveBytes);
            using var zip = new ZipArchive(ms, ZipArchiveMode.Read, true);
            var entries = new List<ZipArchiveEntry>();
            foreach (var e in zip.Entries)
                if (e.FullName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                    entries.Add(e);
            entries.Sort((a, b) => string.CompareOrdinal(a.FullName, b.FullName));

            _bobFrameCount = entries.Count;
            _bobFrames = new int[_bobFrameCount][];
            for (int i = 0; i < entries.Count; i++)
            {
                using var s = entries[i].Open();
                using var tmp = new MemoryStream();
                s.CopyTo(tmp);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.LoadImage(tmp.ToArray());
                if (i == 0) { _bobW = tex.width; _bobH = tex.height; }
                Color32[] pix = tex.GetPixels32();
                int[] data = new int[pix.Length];
                for (int by = 0; by < tex.height; by++)
                {
                    int sRow = (tex.height - 1 - by) * tex.width;
                    int dRow = by * tex.width;
                    for (int bx = 0; bx < tex.width; bx++)
                    {
                        Color32 c = pix[sRow + bx];
                        data[dRow + bx] = (c.a << 24) | (c.r << 16) | (c.g << 8) | c.b;
                    }
                }
                _bobFrames[i] = data;
            }

            if (_bobFrameCount <= 0)
            {
                Debug.LogError("Bob archive has no PNG frames: " + bobResourcePath);
            }
        }

        private void DrawMissingResourcePattern()
        {
            int stride = Mathf.Max(8, _w / 48);
            for (int y = 0; y < _h; y++)
            {
                int row = y * _w;
                for (int x = 0; x < _w; x++)
                {
                    bool grid = (x % stride == 0) || (y % stride == 0);
                    bool diag = ((x + y) % (stride * 2)) < stride / 2;
                    if (grid || diag)
                        _buffer[row + x] = 0xFF00FF;
                }
            }
        }

        private void FillBuffer(int color)
        {
            for (int i = 0; i < _buffer.Length; i++) _buffer[i] = color;
        }

        private void FlipToPixels()
        {
            for (int y = 0; y < _h; y++)
            {
                int srcRow = y * _w;
                int dstRow = (_h - 1 - y) * _w;
                for (int x = 0; x < _w; x++)
                {
                    int c = _buffer[srcRow + x];
                    _pixels[dstRow + x] = new Color32(
                        (byte)((c >> 16) & 0xFF),
                        (byte)((c >> 8) & 0xFF),
                        (byte)(c & 0xFF), 0xFF);
                }
            }
        }

        private sealed class Sinatra
        {
            private readonly Wave[] _waves;
            private float _index;

            private Sinatra(Wave[] waves) { _waves = waves; }

            public static Sinatra From(double[] data)
            {
                int waveCount = data.Length >= 2 ? (int)data[1] : 0;
                var waves = new Wave[waveCount];
                for (int i = 0; i < waveCount; i++)
                {
                    int bi = 2 + i * 4;
                    float amp = bi < data.Length ? (float)data[bi] : 0f;
                    float spd = bi + 1 < data.Length ? (float)data[bi + 1] : 0f;
                    float ph = bi + 2 < data.Length ? (float)data[bi + 2] : 0f;
                    waves[i] = new Wave(amp, spd, ph);
                }
                return new Sinatra(waves);
            }

            public void ResetIndex() { _index = 0; }

            public int GetNextValue(int step)
            {
                _index += step;
                float sum = 0f;
                for (int i = 0; i < _waves.Length; i++)
                    sum += _waves[i].Amplitude * Mathf.Sin((_index * _waves[i].Speed + _waves[i].Phase) * Mathf.Deg2Rad);
                return Mathf.RoundToInt(sum);
            }

            private readonly struct Wave
            {
                public readonly float Amplitude, Speed, Phase;
                public Wave(float a, float s, float p) { Amplitude = a; Speed = s; Phase = p; }
            }
        }
    }
}
