using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect8 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect8";
        public string DisplayName => "Effect 8";

        [Header("Description")]
        public string description = "Copper-bar sine-wave text scroller with raster bars";

        public int maxWidth = 640; public int maxHeight = 640;
        [Header("Speed")] [Range(0.1f, 10f)] public float speed = 1f;
        [Header("Duration")] [Range(1f, 120f)] public float playDuration = 15f;

        [Header("Scroll Text")]
        [TextArea(4, 10)]
        public string scrollText =
            "REMEMBER WHEN COPPERBAR SCROLLER RULED THE WORLD...     " +
            "GREETINGS TO NUANCE    PADUA    LFT    GENESIS PROJECT    LEMON.    TEK    " +
            "INSANE    NINJAFORCE    DESIRE    PMC    ABYSS CONNECTION    OFFENCE    " +
            "PHENOMENA    OXYRON    LOONIES" +
            "                                              ";

        [Header("Text Colors - Warm (Top Half)")]
        public Color warmHighlight = new Color(1f, 0.8f, 0.27f);
        public Color warmShadow   = new Color(0.33f, 0.2f, 0.067f);

        [Header("Text Colors - Cool (Bottom Half)")]
        public Color coolHighlight = new Color(0.27f, 0.73f, 1f);
        public Color coolShadow   = new Color(0.067f, 0.17f, 0.33f);

        [Header("Raster Bars")]
        public Color barWarmColor = new Color(0.4f, 0.22f, 0.08f);
        public Color barCoolColor = new Color(0.06f, 0.16f, 0.35f);
        [Range(0.5f, 3f)] public float barBrightness = 1.5f;

        [Header("Edge & Glow")]
        public Color edgeColor = new Color(0.7f, 0.5f, 0.25f);
        public Color glowColor = new Color(1f, 0.7f, 0.3f);
        [Range(0f, 3f)] public float glowIntensity = 1.2f;

        [Header("Color Cycling")]
        public bool enableColorCycling = true;
        [Range(0.01f, 0.5f)] public float colorCycleSpeed = 0.04f;

        [Header("Text Overlay")]
        public bool showTextOverlay = true;
        [TextArea(1, 3)]
        public string topText = "THE JUGGLER 2026";
        [TextArea(1, 3)]
        public string bottomText = "BY MIKE ... JUST FOR FUN ...   GREETINGS TO ALL DEMOSCENERS PAST AND PRESENT ...   RESPECT ...   ";

        private Material _mat;
        private Texture2D _fontAtlas;
        private Texture2D _textTex;
        private float _t;
        private float _scrollChars;
        private int _w, _h;
        private float _charsOnScreen;
        private float _ribbonFrac;

        private Texture2D _topOverlayTex;
        private Texture2D _botOverlayTex;
        private float _botScrollOffset;
        private int _botTexWidth;

        private const int GW = 8, GH = 10, NumGlyphs = 41;
        private static readonly byte[,] Font = BuildFont();

        public void Init()
        {
            var s = Shader.Find("DemoSystem/Effect8");
            if (s)
            {
                _mat = new Material(s);
            }
            else
            {
                Debug.LogError("[Effect8] Shader 'DemoSystem/Effect8' not found. In builds this usually means shader stripping; add it to Always Included Shaders.");
            }
            BuildFontAtlas();
            RebuildTextData();
            if (showTextOverlay) BuildOverlayTextures();
        }

        public void Resize(int w, int h)
        {
            _w = Mathf.Min(maxWidth, w);
            _h = Mathf.Min(maxHeight, h);
            int scale = Mathf.Max(1, (int)(_h * 0.21f / GH));
            _charsOnScreen = (float)_w / ((GW + 2) * scale);
            _ribbonFrac = scale * 14f / _h;
        }

        public void UpdateScene(float dt)
        {
            float s = dt * speed;
            _t += s;
            _scrollChars += s * 1.0f;
            if (showTextOverlay && _botTexWidth > 0)
                _botScrollOffset += dt * speed * 60f;
        }

        public void RenderToTexture(RenderTexture target)
        {
            if (!_mat || !_fontAtlas || !_textTex) return;

            _mat.SetTexture("_FontAtlas", _fontAtlas);
            _mat.SetTexture("_TextTex", _textTex);
            _mat.SetFloat("_Time2", _t);
            _mat.SetFloat("_ScrollChars", _scrollChars);
            _mat.SetFloat("_TextLength", _textTex.width);
            _mat.SetFloat("_CharsOnScreen", _charsOnScreen);
            _mat.SetFloat("_ColorCycle", _t * 3f);
            _mat.SetFloat("_RibbonFrac", _ribbonFrac);

            Color wHi = warmHighlight, wLo = warmShadow;
            Color cHi = coolHighlight, cLo = coolShadow;
            Color bW = barWarmColor, bC = barCoolColor;
            Color eC = edgeColor, gC = glowColor;

            if (enableColorCycling)
            {

                float hueShift = Mathf.Sin(_t * colorCycleSpeed * Mathf.PI) * 0.25f;
                wHi = ShiftHue(warmHighlight, hueShift);
                wLo = ShiftHue(warmShadow, hueShift);
                cHi = ShiftHue(coolHighlight, hueShift);
                cLo = ShiftHue(coolShadow, hueShift);
                bW  = ShiftHue(barWarmColor, hueShift);
                bC  = ShiftHue(barCoolColor, hueShift);
                eC  = ShiftHue(edgeColor, hueShift);
                gC  = ShiftHue(glowColor, hueShift);
            }

            _mat.SetColor("_WarmHi", wHi);
            _mat.SetColor("_WarmLo", wLo);
            _mat.SetColor("_CoolHi", cHi);
            _mat.SetColor("_CoolLo", cLo);
            _mat.SetColor("_BarWarm", bW);
            _mat.SetColor("_BarCool", bC);
            _mat.SetFloat("_BarBright", barBrightness);
            _mat.SetColor("_EdgeColor", eC);
            _mat.SetColor("_GlowColor", gC);
            _mat.SetFloat("_GlowIntensity", glowIntensity);

            if (showTextOverlay)
            {
                if (_topOverlayTex != null)
                {
                    _mat.SetTexture("_TopText", _topOverlayTex);
                    _mat.SetFloat("_TopTextVertPos", 0.90f);
                    _mat.SetFloat("_TopTextEnabled", 1f);
                }
                if (_botOverlayTex != null)
                {
                    _mat.SetTexture("_BotText", _botOverlayTex);
                    _mat.SetFloat("_BotTextVertPos", 0.08f);
                    _mat.SetFloat("_BotTextEnabled", 1f);
                    _mat.SetFloat("_BotTextScrollX", _botTexWidth > 0 ? _botScrollOffset / _botTexWidth : 0f);
                }
            }
            else
            {
                _mat.SetFloat("_TopTextEnabled", 0f);
                _mat.SetFloat("_BotTextEnabled", 0f);
            }

            Graphics.Blit(null, target, _mat);
        }

        private static Color ShiftHue(Color c, float shift)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            h = Mathf.Repeat(h + shift, 1f);
            return Color.HSVToRGB(h, s, v);
        }

        private void BuildFontAtlas()
        {
            int aw = NumGlyphs * GW;
            int ah = GH;
            _fontAtlas = new Texture2D(aw, ah, TextureFormat.R8, false)
            {
                filterMode = FilterMode.Point,
                wrapMode   = TextureWrapMode.Clamp
            };
            byte[] data = new byte[aw * ah];
            for (int g = 0; g < NumGlyphs; g++)
                for (int gy = 0; gy < GH; gy++)
                    for (int gx = 0; gx < GW; gx++)
                        data[gy * aw + g * GW + gx] = (byte)(Font[g, gy * GW + gx] * 255);
            _fontAtlas.SetPixelData(data, 0);
            _fontAtlas.Apply(false);
        }

        private void RebuildTextData()
        {
            string txt = scrollText ?? " ";
            int n = txt.Length;
            if (_textTex) DestroyImmediate(_textTex);
            _textTex = new Texture2D(n, 1, TextureFormat.R8, false)
            {
                filterMode = FilterMode.Point,
                wrapMode   = TextureWrapMode.Repeat
            };
            byte[] data = new byte[n];
            for (int i = 0; i < n; i++)
            {
                int gi = GlyphIdx(txt[i]);
                data[i] = (byte)(gi >= 0 ? gi : 255);
            }
            _textTex.SetPixelData(data, 0);
            _textTex.Apply(false);
        }

        private static int GlyphIdx(char c)
        {
            if (c >= 'A' && c <= 'Z') return c - 'A';
            if (c >= 'a' && c <= 'z') return c - 'a';
            if (c == '.') return 26;
            if (c == '!') return 27;
            if (c == ',') return 28;
            if (c == '-') return 29;
            if (c >= '0' && c <= '9') return 30 + c - '0';
            if (c == '*') return 40;
            return -1;
        }

        private static byte[,] BuildFont()
        {
            string[] raw = {

                "00111100" +
                "01111110" +
                "11000011" +
                "11000011" +
                "11111111" +
                "11111111" +
                "11000011" +
                "11000011" +
                "11000011" +
                "11000011",

                "11111100" +
                "11111110" +
                "11000011" +
                "11111110" +
                "11111110" +
                "11000011" +
                "11000011" +
                "11000011" +
                "11111110" +
                "11111100",

                "00111110" +
                "01111111" +
                "11100000" +
                "11000000" +
                "11000000" +
                "11000000" +
                "11000000" +
                "11100000" +
                "01111111" +
                "00111110",

                "11111100" +
                "11111110" +
                "11000111" +
                "11000011" +
                "11000011" +
                "11000011" +
                "11000011" +
                "11000111" +
                "11111110" +
                "11111100",

                "11111111" +
                "11111111" +
                "11000000" +
                "11111100" +
                "11111100" +
                "11000000" +
                "11000000" +
                "11000000" +
                "11111111" +
                "11111111",

                "11111111" +
                "11111111" +
                "11000000" +
                "11111100" +
                "11111100" +
                "11000000" +
                "11000000" +
                "11000000" +
                "11000000" +
                "11000000",

                "00111110" +
                "01111111" +
                "11100000" +
                "11000000" +
                "11001111" +
                "11001111" +
                "11000011" +
                "11100011" +
                "01111111" +
                "00111110",

                "11000011" +
                "11000011" +
                "11000011" +
                "11111111" +
                "11111111" +
                "11000011" +
                "11000011" +
                "11000011" +
                "11000011" +
                "11000011",

                "01111110" +
                "01111110" +
                "00011000" +
                "00011000" +
                "00011000" +
                "00011000" +
                "00011000" +
                "00011000" +
                "01111110" +
                "01111110",

                "00001111" +
                "00001111" +
                "00000011" +
                "00000011" +
                "00000011" +
                "00000011" +
                "11000011" +
                "11000011" +
                "01111110" +
                "00111100",

                "11000110" +
                "11001100" +
                "11011000" +
                "11110000" +
                "11111000" +
                "11011100" +
                "11001110" +
                "11000110" +
                "11000011" +
                "11000011",

                "11000000" +
                "11000000" +
                "11000000" +
                "11000000" +
                "11000000" +
                "11000000" +
                "11000000" +
                "11000000" +
                "11111111" +
                "11111111",

                "11000011" +
                "11100111" +
                "11111111" +
                "11111111" +
                "11011011" +
                "11000011" +
                "11000011" +
                "11000011" +
                "11000011" +
                "11000011",

                "11000011" +
                "11100011" +
                "11110011" +
                "11111011" +
                "11011111" +
                "11001111" +
                "11000111" +
                "11000011" +
                "11000011" +
                "11000011",

                "00111100" +
                "01111110" +
                "11000011" +
                "11000011" +
                "11000011" +
                "11000011" +
                "11000011" +
                "11000011" +
                "01111110" +
                "00111100",

                "11111100" +
                "11111110" +
                "11000011" +
                "11000011" +
                "11111110" +
                "11111100" +
                "11000000" +
                "11000000" +
                "11000000" +
                "11000000",

                "00111100" +
                "01111110" +
                "11000011" +
                "11000011" +
                "11000011" +
                "11001011" +
                "11000111" +
                "11000110" +
                "01111111" +
                "00111101",

                "11111100" +
                "11111110" +
                "11000011" +
                "11000011" +
                "11111110" +
                "11111100" +
                "11001100" +
                "11000110" +
                "11000011" +
                "11000011",

                "00111110" +
                "01111111" +
                "11100000" +
                "01110000" +
                "00111100" +
                "00001110" +
                "00000111" +
                "00000011" +
                "11111110" +
                "01111100",

                "11111111" +
                "11111111" +
                "00011000" +
                "00011000" +
                "00011000" +
                "00011000" +
                "00011000" +
                "00011000" +
                "00011000" +
                "00011000",

                "11000011" +
                "11000011" +
                "11000011" +
                "11000011" +
                "11000011" +
                "11000011" +
                "11000011" +
                "11000011" +
                "01111110" +
                "00111100",

                "11000011" +
                "11000011" +
                "11000011" +
                "11000011" +
                "01100110" +
                "01100110" +
                "00110100" +
                "00111100" +
                "00011000" +
                "00011000",

                "11000011" +
                "11000011" +
                "11000011" +
                "11000011" +
                "11011011" +
                "11011011" +
                "11111111" +
                "11111111" +
                "01100110" +
                "01100110",

                "11000011" +
                "11000011" +
                "01100110" +
                "00111100" +
                "00011000" +
                "00011000" +
                "00111100" +
                "01100110" +
                "11000011" +
                "11000011",

                "11000011" +
                "11000011" +
                "01100110" +
                "00111100" +
                "00011000" +
                "00011000" +
                "00011000" +
                "00011000" +
                "00011000" +
                "00011000",

                "11111111" +
                "11111111" +
                "00000110" +
                "00001100" +
                "00011000" +
                "00110000" +
                "01100000" +
                "11000000" +
                "11111111" +
                "11111111",

                "00000000" +
                "00000000" +
                "00000000" +
                "00000000" +
                "00000000" +
                "00000000" +
                "00000000" +
                "00000000" +
                "00011000" +
                "00011000",

                "00011000" +
                "00011000" +
                "00011000" +
                "00011000" +
                "00011000" +
                "00011000" +
                "00011000" +
                "00000000" +
                "00011000" +
                "00011000",

                "00000000" +
                "00000000" +
                "00000000" +
                "00000000" +
                "00000000" +
                "00000000" +
                "00000000" +
                "00011000" +
                "00011000" +
                "00110000",

                "00000000" +
                "00000000" +
                "00000000" +
                "00000000" +
                "01111110" +
                "01111110" +
                "00000000" +
                "00000000" +
                "00000000" +
                "00000000",

                "00111100" +
                "01111110" +
                "11100111" +
                "11100111" +
                "11100111" +
                "11100111" +
                "11100111" +
                "11100111" +
                "01111110" +
                "00111100",

                "00011000" +
                "00111000" +
                "01111000" +
                "00011000" +
                "00011000" +
                "00011000" +
                "00011000" +
                "00011000" +
                "01111110" +
                "01111110",

                "01111100" +
                "11111110" +
                "11000011" +
                "00000011" +
                "00001110" +
                "00111000" +
                "01100000" +
                "11000000" +
                "11111111" +
                "11111111",

                "01111100" +
                "11111110" +
                "00000011" +
                "00011110" +
                "00011110" +
                "00000011" +
                "00000011" +
                "00000011" +
                "11111110" +
                "01111100",

                "00001100" +
                "00011100" +
                "00111100" +
                "01101100" +
                "11001100" +
                "11111111" +
                "11111111" +
                "00001100" +
                "00001100" +
                "00001100",

                "11111111" +
                "11111111" +
                "11000000" +
                "11111100" +
                "11111110" +
                "00000011" +
                "00000011" +
                "00000011" +
                "11111110" +
                "11111100",

                "00111110" +
                "01111111" +
                "11000000" +
                "11111100" +
                "11111110" +
                "11000011" +
                "11000011" +
                "11000011" +
                "01111110" +
                "00111100",

                "11111111" +
                "11111111" +
                "00000011" +
                "00000110" +
                "00001100" +
                "00011000" +
                "00110000" +
                "00110000" +
                "00110000" +
                "00110000",

                "00111100" +
                "01111110" +
                "11000011" +
                "01111110" +
                "00111100" +
                "01111110" +
                "11000011" +
                "11000011" +
                "01111110" +
                "00111100",

                "00111100" +
                "01111110" +
                "11000011" +
                "11000011" +
                "01111111" +
                "00111110" +
                "00000011" +
                "00000011" +
                "11111110" +
                "01111100",

                "00000000" +
                "00011000" +
                "01011010" +
                "00111100" +
                "11111111" +
                "00111100" +
                "01011010" +
                "00011000" +
                "00000000" +
                "00000000",
            };

            var f = new byte[NumGlyphs, GW * GH];
            for (int g = 0; g < NumGlyphs && g < raw.Length; g++)
            {
                string s = raw[g];
                for (int i = 0; i < GW * GH && i < s.Length; i++)
                    f[g, i] = (byte)(s[i] == '1' ? 1 : 0);
            }
            return f;
        }

        public void Release()
        {
            if (_mat) DestroyImmediate(_mat);
            if (_fontAtlas) DestroyImmediate(_fontAtlas);
            if (_textTex) DestroyImmediate(_textTex);
            if (_topOverlayTex) DestroyImmediate(_topOverlayTex);
            if (_botOverlayTex) DestroyImmediate(_botOverlayTex);
        }

        public void Reset()
        {
            _t = 0f;
            _scrollChars = 0f;
            _botScrollOffset = 0f;
        }

        private void BuildOverlayTextures()
        {

            _topOverlayTex = RenderBitmapText(topText, 2048, 256, 8, true);
            _topOverlayTex.wrapMode = TextureWrapMode.Clamp;

            _botOverlayTex = RenderBitmapText(bottomText, 0, 256, 5, false);
            _botOverlayTex.wrapMode = TextureWrapMode.Repeat;
            _botTexWidth = _botOverlayTex.width;
        }

        private Texture2D RenderBitmapText(string text, int fixedWidth, int height, int scale, bool center)
        {
            int cellW = (GW + 2) * scale;
            int cellH = GH * scale;
            int textPixelW = text.Length * cellW;
            int texW = fixedWidth > 0 ? fixedWidth : Mathf.NextPowerOfTwo(Mathf.Max(textPixelW + cellW, 64));

            var tex = new Texture2D(texW, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear
            };

            var px = new Color32[texW * height];

            for (int i = 0; i < px.Length; i++)
                px[i] = new Color32(0, 0, 0, 0);

            int startX = center ? (texW - textPixelW) / 2 : 0;
            int startY = (height - cellH) / 2;

            for (int ci = 0; ci < text.Length; ci++)
            {
                int gi = GlyphIdx(text[ci]);
                if (gi < 0) continue;

                int charX = startX + ci * cellW + scale;
                for (int gy = 0; gy < GH; gy++)
                {
                    for (int gx = 0; gx < GW; gx++)
                    {
                        if (Font[gi, gy * GW + gx] == 0) continue;

                        for (int sy = 0; sy < scale; sy++)
                        {
                            for (int sx = 0; sx < scale; sx++)
                            {
                                int pxX = charX + gx * scale + sx;
                                int pxY = startY + (GH - 1 - gy) * scale + sy;
                                if (pxX >= 0 && pxX < texW && pxY >= 0 && pxY < height)
                                    px[pxY * texW + pxX] = new Color32(255, 255, 255, 255);
                            }
                        }
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false);
            return tex;
        }
    }
}
