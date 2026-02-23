using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect4 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect4";
        public string DisplayName => "Effect 4";

        [Header("Description")]
        public string description = "CPU bob-sprite tunnel with multi-path sinusoidal trajectories";

        [Header("Render")]
        public int maxWidth = 960;
        public int maxHeight = 960;

        [Header("Resources")]
        public string bobResourcePath = "pm/ball32";

        private const int SHIFT = 12;
        private const int TUNNEL_LENGTH = 1160;
        private const int BG_COLOR_START = 0x000B16;
        private const int BG_COLOR_END = 0x0A0103;

        private Texture2D _frameTexture;
        private Color32[] _pixels;
        private int[] _buffer;
        private int _w, _h;
        [Header("Speed")] [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 61f;
        private float _time;
        private float _accum;

        private Sinatra[] _sinatraX, _sinatraY;
        private int[][] _tunnel;
        private int _tunnelIndex;

        private int _initialRadius = 40;
        private int _sinusOffset = 1;
        private int _sinStepX = 8, _sinStepY = 8;
        private bool _fadeOut;
        private bool _enableBackgroundFader;
        private int _bgFadeStep;
        private int _bgColor;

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

            _tunnel = new int[TUNNEL_LENGTH][];
            for (int i = 0; i < TUNNEL_LENGTH; i++)
            {
                _tunnel[i] = new int[] { 0, 0, _initialRadius, -1 };
            }

            LoadBob();
            BuildSinatra();
            _bgColor = BG_COLOR_START;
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
                FillBuffer(0x180028);
                DrawMissingResourcePattern();
                FlipToPixels();
                _frameTexture.SetPixels32(_pixels);
                _frameTexture.Apply(false);
                Graphics.Blit(_frameTexture, target);
                return;
            }
            FillBuffer(_bgColor);
            DrawTunnel();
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
            _tunnelIndex = 0;
            _fadeOut = false;
            _enableBackgroundFader = false;
            _bgFadeStep = 0;
            _bgColor = BG_COLOR_START;
            if (_tunnel != null)
                for (int i = 0; i < TUNNEL_LENGTH; i++)
                { _tunnel[i][0] = 0; _tunnel[i][1] = 0; _tunnel[i][2] = _initialRadius; _tunnel[i][3] = -1; }
            if (_sinatraX != null)
                for (int i = 0; i < _sinatraX.Length; i++)
                { _sinatraX[i].ResetIndex(); _sinatraY[i].ResetIndex(); }
        }

        private void BuildSinatra()
        {
            _sinatraX = new Sinatra[3];
            _sinatraY = new Sinatra[3];

            _sinatraX[0] = Sinatra.From(new double[] { 7200.0, 5.0, 100.0, 0.05, 0.0, 360.0, 80.0, 0.2, 0.0, 360.0, 72.0, 0.4, 0.0, 360.0, 116.0, 0.2, 0.0, 360.0, 199.0, 0.5, 0.0, 180.0 });
            _sinatraY[0] = Sinatra.From(new double[] { 7200.0, 4.0, 130.0, 0.05, 0.0, 360.0, 103.0, 0.3, 0.0, 360.0, 130.0, 1.0, 0.0, 180.0, 68.0, 2.0, 0.0, 360.0 });
            _sinatraX[1] = Sinatra.From(new double[] { 7200.0, 3.0, 100.0, 0.3, 0.0, 360.0, 199.0, 0.25, 0.0, 360.0, 156.0, 0.9, 0.0, 360.0 });
            _sinatraY[1] = Sinatra.From(new double[] { 7200.0, 3.0, 190.0, 0.25, 0.0, 360.0, 132.0, 0.2, 0.0, 360.0, 78.0, 1.5, 0.0, 360.0 });
            _sinatraX[2] = Sinatra.From(new double[] { 3600.0, 5.0, 400.0, 0.2, 180.0, 360.0, 168.0, 1.5, 0.0, 360.0, 83.0, 0.1, 0.0, 360.0, 116.0, 0.2, 0.0, 360.0, 400.0, 1.0, 0.0, 180.0 });
            _sinatraY[2] = Sinatra.From(new double[] { 3600.0, 4.0, 164.0, 0.05, 180.0, 360.0, 193.0, 0.3, 0.0, 360.0, 300.0, 1.0, 0.0, 180.0, 189.0, 1.5, 0.0, 360.0 });
        }

        private void VbiStep()
        {
            _tunnel[_tunnelIndex][0] = _sinatraX[_sinusOffset].GetNextValue(_sinStepX);
            _tunnel[_tunnelIndex][1] = _sinatraY[_sinusOffset].GetNextValue(_sinStepY);
            _tunnel[_tunnelIndex][2] = _initialRadius;

            if (_fadeOut)
            {
                _tunnel[_tunnelIndex][3] = -1;
                _tunnelIndex = (_tunnelIndex + 1) % TUNNEL_LENGTH;
                _tunnel[_tunnelIndex][3] = -1;
            }
            else
            {
                _tunnel[_tunnelIndex][3] = 0;
            }

            _tunnelIndex = (_tunnelIndex + 1) % TUNNEL_LENGTH;

            if (_enableBackgroundFader && _bgFadeStep < 90)
            {
                _bgFadeStep++;
                _bgColor = LerpColor(BG_COLOR_START, BG_COLOR_END, _bgFadeStep / 90f);
            }
        }

        private void DrawTunnel()
        {
            if (_bobFrames == null) return;
            float scaleX = _w / 1920f;
            float scaleY = _h / 960f;

            int deltaAngle = 0;
            for (int t = 0; t < TUNNEL_LENGTH; t++)
            {
                _tunnel[t][2] += 2;
                if (_tunnel[t][3] >= 0)
                {
                    int r = _tunnel[t][2];
                    for (int i = 0; i < 4; i++)
                    {
                        deltaAngle++;
                        int bx = CalcXint(r, i * -20 + deltaAngle) + (int)(960 * scaleX) + (int)(_tunnel[t][0] * scaleX);
                        int by = CalcYint(r, i * 40 + deltaAngle) + (int)(480 * scaleY) + (int)(_tunnel[t][1] * scaleY);
                        DrawBob(bx, by, 0);
                    }
                }
                else
                {
                    deltaAngle += 4;
                }
            }
        }

        private int CalcXint(int r, int a) { return (_cosTab[((a % 360) + 360) % 360] * r) >> SHIFT; }
        private int CalcYint(int r, int a) { return (_sinTab[((a % 360) + 360) % 360] * r) >> SHIFT; }

        private void DrawBob(int px, int py, int frame)
        {
            if (_bobFrames == null || frame >= _bobFrameCount) return;
            int[] bob = _bobFrames[frame];
            float scale = _w / 1920f;
            int drawW = Mathf.Max(1, (int)(_bobW * scale));
            int drawH = Mathf.Max(1, (int)(_bobH * scale));
            int halfW = drawW / 2, halfH = drawH / 2;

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

                if (i == 0)
                {
                    for (int j = 0; j < data.Length; j++)
                    {
                        int p = data[j];
                        if (p < 0)
                            data[j] = ((p & 0xfefefe) >> 1) | unchecked((int)0xff000000);
                    }
                }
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

        private static int LerpColor(int a, int b, float t)
        {
            t = Mathf.Clamp01(t);
            int ar = (a >> 16) & 0xFF, ag = (a >> 8) & 0xFF, ab = a & 0xFF;
            int br = (b >> 16) & 0xFF, bg = (b >> 8) & 0xFF, bb = b & 0xFF;
            int r = (int)Mathf.Lerp(ar, br, t);
            int g = (int)Mathf.Lerp(ag, bg, t);
            int bl = (int)Mathf.Lerp(ab, bb, t);
            return (r << 16) | (g << 8) | bl;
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
                    waves[i] = new Wave(
                        bi < data.Length ? (float)data[bi] : 0f,
                        bi + 1 < data.Length ? (float)data[bi + 1] : 0f,
                        bi + 2 < data.Length ? (float)data[bi + 2] : 0f);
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
