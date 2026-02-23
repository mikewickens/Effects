using System;
using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect9 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect9";
        public string DisplayName => "Effect 9";

        [Header("Description")]
        public string description = "CPU scrolling credits text with lightning border effects";

        public int maxWidth = 640; public int maxHeight = 640;
        [Header("Speed")] [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 15f;
        private Texture2D _tex; private Color32[] _px; private int[] _buf;
        private int _w, _h; private float _t;

        private static readonly byte[,] Font = BuildFont();
        private const int GW = 5, GH = 7;

        private static readonly string[] Credits = {
            "", "", "",
            "PARALLEL MULTIVERSE",
            "by",
            "ABYSS",
            "the deepest experience",
            "", "",
            "released at",
            "REVISION 2020",
            "Saarbrucken",
            "Germany",
            "", "", "",
            "- credits -",
            "",
            "music",
            "by",
            "NEURODANCER",
            "neurowerx.bandcamp.com",
            "", "", "", "", "", "", "", "",
            "logo",
            "by",
            "CELTIC/AXIS",
            "", "", "", "", "",
            "eyeball",
            "by",
            "TYSHDOMOS",
            "", "", "", "", "",
            "java code",
            "by",
            "MOON",
            "",
            "may the source be with you",
            "github.com/Moon70",
            "/ParallelMultiverse",
            "", "", "", "", "", "", "",
            "Ogg Vorbis player",
            "by",
            "JON KRISTENSEN",
            "", "", "", "",
            "THANK YOU",
            "FOR WATCHING",
            "", "", "",
            "and always",
            "REMEMBER",
            "", "",
            "fur eine",
            "Extraportion",
            "ABYSS",
            "ist man nie",
            "zu alt",
            "", "", "", "", "", ""
        };

        private const int BG = 0x060300;

        private float _fadeIn;
        private float _borderY;

        public void Init() { }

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
            _fadeIn = Mathf.Clamp01(_t * 0.5f);
            _borderY = Mathf.Lerp(_h * 0.3f, _h * 0.12f, Mathf.Clamp01(_t * 0.15f));
        }

        public void RenderToTexture(RenderTexture target)
        {
            if (_buf == null) return;

            for (int y = 0; y < _h; y++)
            {
                float gy = (float)y / _h;
                int br = (int)(Mathf.Lerp(0, 6, gy) * _fadeIn);
                int bg = (int)(Mathf.Lerp(0, 3, gy) * _fadeIn);
                int bb = (int)(Mathf.Lerp(0, 0, gy) * _fadeIn);
                int col = (br << 16) | (bg << 8) | bb;
                int row = y * _w;
                for (int x = 0; x < _w; x++)
                    _buf[row + x] = col;
            }

            DrawScrollingCredits();
            DrawLightningBorder();

            Flip();
            _tex.SetPixels32(_px);
            _tex.Apply(false);
            Graphics.Blit(_tex, target);
        }

        private void DrawScrollingCredits()
        {
            int scale = 2;
            int lineH = (GH + 4) * scale;
            float scrollY = _h - _t * 40f;

            for (int i = 0; i < Credits.Length; i++)
            {
                float yPos = scrollY + i * lineH;
                if (yPos < -lineH * 2 || yPos > _h + lineH) continue;

                string line = Credits[i];
                if (string.IsNullOrEmpty(line)) continue;

                float fadeTop = Mathf.Clamp01((yPos - 15) / 40f);
                float fadeBot = Mathf.Clamp01((_h - yPos - 15) / 40f);
                float fade = Mathf.Min(fadeTop, fadeBot) * _fadeIn;

                bool heading = line.Length <= 18 && !line.Contains("by") && !line.Contains("the ") && !line.Contains("fur ");
                int cr, cg, cb;
                if (heading)
                {
                    cr = (int)(255 * fade); cg = (int)(220 * fade); cb = (int)(130 * fade);
                }
                else
                {
                    cr = (int)(140 * fade); cg = (int)(200 * fade); cb = (int)(220 * fade);
                }

                int textPxW = line.Length * (GW + 1) * scale;
                int startX = (_w - textPxW) / 2;

                for (int ci = 0; ci < line.Length; ci++)
                {
                    int gi = GlyphIdx(line[ci]);
                    if (gi < 0) continue;

                    int cx = startX + ci * (GW + 1) * scale;
                    int cy = (int)yPos;
                    RenderGlyph(gi, cx, cy, scale, cr, cg, cb);
                }
            }
        }

        private void RenderGlyph(int gi, int px, int py, int scale, int cr, int cg, int cb)
        {
            int col = (cr << 16) | (cg << 8) | cb;
            for (int gy = 0; gy < GH; gy++)
            for (int gx = 0; gx < GW; gx++)
            {
                if (Font[gi, gy * GW + gx] == 0) continue;
                int sx = px + gx * scale;
                int sy = py + gy * scale;
                for (int dy = 0; dy < scale; dy++)
                for (int dx = 0; dx < scale; dx++)
                {
                    int fx = sx + dx, fy = sy + dy;
                    if (fx >= 0 && fx < _w && fy >= 0 && fy < _h)
                        _buf[fy * _w + fx] = col;
                }
            }
        }

        private void DrawLightningBorder()
        {
            float fade = _fadeIn;
            int by = (int)_borderY;
            if (by < 0 || by >= _h) return;

            int lr = (int)(0 * fade);
            int lg = (int)(200 * fade);
            int lb = (int)(180 * fade);
            int col = (lr << 16) | (lg << 8) | lb;

            int cx = _w / 2;
            int segments = 50;
            float segLen = (float)(_w - cx) / segments;
            int prevY = by;

            for (int s = 0; s <= segments; s++)
            {
                int sx = cx + (int)(s * segLen);
                int offset = (int)(Mathf.Sin(_t * 8f + s * 0.7f) * 4f
                            + Mathf.Sin(_t * 12f + s * 1.3f) * 2f);
                int sy = by + offset;
                sy = Mathf.Clamp(sy, 0, _h - 1);

                DrawLineBuf(cx + (int)((s - 1) * segLen), prevY, sx, sy, col);
                prevY = sy;
            }

            prevY = by;
            for (int s = 0; s <= segments; s++)
            {
                int sx = cx - (int)(s * segLen);
                int offset = (int)(Mathf.Sin(_t * 8f + s * 0.7f + 2f) * 4f
                            + Mathf.Sin(_t * 12f + s * 1.3f + 2f) * 2f);
                int sy = by + offset;
                sy = Mathf.Clamp(sy, 0, _h - 1);
                DrawLineBuf(cx - (int)((s - 1) * segLen), prevY, sx, sy, col);
                prevY = sy;
            }
        }

        private void DrawLineBuf(int x0, int y0, int x1, int y1, int col)
        {
            int dx = Mathf.Abs(x1 - x0), dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
            int err = dx - dy, steps = 0, max = _w + _h;
            while (steps++ < max)
            {
                if (x0 >= 0 && x0 < _w && y0 >= 0 && y0 < _h)
                    _buf[y0 * _w + x0] = col;
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        private static int GlyphIdx(char c)
        {
            if (c >= 'A' && c <= 'Z') return c - 'A';
            if (c >= 'a' && c <= 'z') return c - 'a';
            if (c == '.') return 26;
            if (c == '/') return 27;
            if (c == '-') return 28;
            if (c >= '0' && c <= '9') return 29 + (c - '0');
            return -1;
        }

        private static byte[,] BuildFont()
        {
            string[] raw = {
                "01110100011000111111100011000101110",
                "01111100011000101111100011000101111",
                "01110100010000100001000011000101110",
                "01111100011000110001100011000101111",
                "11111100001000011100100001000011111",
                "00001100001000011100100001000011111",
                "01110100011100110001000011000101110",
                "10001100011000111111100011000110001",
                "01110001000010000100001000010001110",
                "00110010011000010000100001000011100",
                "10001100100101000110010100100110001",
                "11111100001000010000100001000010001",
                "10001110111010110101100011000110001",
                "10001110011010110011100011000110001",
                "01110100011000110001100011000101110",
                "00001000010011110001100011000101111",
                "10110011001000110001100011000101110",
                "10001010010011110001100011000101111",
                "01111100000111000010000011000101110",
                "00100001000010000100001000010011111",
                "01110100011000110001100011000110001",
                "00100010101000110001100011000110001",
                "01010101011101110001100011000110001",
                "10001010100010001000010101000110001",
                "00100001000010000100010101000110001",
                "11111100001000001000010001000011111",
                "01100011000000000000000000000000000",
                "00100001000010000100001000010000100",
                "00000000000000001110000000000000000",
                "01110100011001110101110011000101110",
                "01110001000010000100001100010000100",
                "11111100000100001110000011000101110",
                "01110100001000001100000011000101110",
                "10000100001111110001100011000110001",
                "01110100001000011110100001000011111",
                "01110100011000101110100001000001110",
                "00010000100010001000010001000011111",
                "01110100011000101110100011000101110",
                "01110000011000001110100011000101110",
            };

            var f = new byte[39, 35];
            for (int g = 0; g < 39; g++)
            {
                string s = raw[g];
                for (int i = 0; i < 35 && i < s.Length; i++)
                    f[g, i] = (byte)(s[i] == '1' ? 1 : 0);
            }
            return f;
        }

        public void Release() { if (_tex) { DestroyImmediate(_tex); _tex = null; } }
        public void Reset() { _t = 0f; _fadeIn = 0f; _borderY = 200f; }

        private void Flip()
        {
            for (int y = 0; y < _h; y++)
            {
                int s = y * _w, d = (_h - 1 - y) * _w;
                for (int x = 0; x < _w; x++)
                {
                    int c = _buf[s + x];
                    _px[d + x] = new Color32((byte)(c >> 16), (byte)((c >> 8) & 0xFF), (byte)(c & 0xFF), 0xFF);
                }
            }
        }
    }
}
