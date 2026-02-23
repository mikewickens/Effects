Shader "DemoSystem/Effect8"
{
    Properties
    {
        _FontAtlas ("Font Atlas", 2D) = "white" {}
        _TextTex   ("Text Data",  2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        ZTest Always Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _FontAtlas;
            sampler2D _TextTex;

            float _Time2;
            float _ScrollChars;
            float _TextLength;
            float _CharsOnScreen;
            float _ColorCycle;
            float _RibbonFrac;

            float4 _WarmHi, _WarmLo;
            float4 _CoolHi, _CoolLo;
            float4 _BarWarm, _BarCool;
            float  _BarBright;
            float4 _EdgeColor;
            float4 _GlowColor;
            float  _GlowIntensity;

            sampler2D _TopText;
            float _TopTextVertPos;
            float _TopTextEnabled;
            sampler2D _BotText;
            float _BotTextVertPos;
            float _BotTextEnabled;
            float _BotTextScrollX;

            #define GW        8.0
            #define GH       10.0
            #define CELL_W   10.0
            #define NUM_GL   41.0
            #define ATLAS_W 328.0
            #define PAD_F     0.142857
            #define TEXT_F    0.714286

            #define FW_NUM_EXPLOSIONS 5
            #define FW_NUM_PARTICLES  50

            float fmodp(float x, float m) { return x - floor(x / m) * m; }

            float hash(float n) { return frac(sin(n) * 43758.5453); }

            float hash2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float3 hsv2rgb(float3 c)
            {
                float4 K = float4(1.0, 2.0/3.0, 1.0/3.0, 3.0);
                float3 p = abs(frac(c.xxx + K.xyz) * 6.0 - K.www);
                return c.z * lerp(K.xxx, saturate(p - K.xxx), c.y);
            }

            float3 cosinePalette(float3 A, float3 B, float3 C, float3 D, float x)
            {
                return saturate(A + B * cos(6.28318 * (C * x + D)));
            }

            float3 euphoriaPalette(int id, float x)
            {
                x = frac(x);
                if (id == 0) return cosinePalette(float3(0.55,0.40,0.70), float3(0.50,0.50,0.30), float3(1,1,1), float3(0.00,0.15,0.30), x);
                if (id == 1) return cosinePalette(float3(0.45,0.55,0.60), float3(0.55,0.40,0.45), float3(1,1,1), float3(0.10,0.30,0.65), x);
                if (id == 2) return cosinePalette(float3(0.60,0.35,0.55), float3(0.40,0.55,0.45), float3(1,1,1), float3(0.25,0.05,0.40), x);
                return            cosinePalette(float3(0.50,0.50,0.45), float3(0.50,0.40,0.55), float3(1,1,1), float3(0.60,0.20,0.10), x);
            }

            float plasmaField(float2 p, float t)
            {
                float v = 0;
                v += sin(p.x * 2.4 + t * 0.9);
                v += sin(p.y * 2.8 - t * 1.15);
                v += sin((p.x + p.y) * 1.7 + t * 0.75);
                v += sin(sqrt(dot(p, p)) * 3.0 - t * 0.85);
                return v * 0.25;
            }

            float3 renderEuphoria(float2 uvc, float t)
            {
                float3 eu = float3(0,0,0);

                float pf = plasmaField(uvc * 1.3, t);
                float px = pf * 0.5 + 0.5;
                float3 bg = cosinePalette(
                    float3(0.35, 0.25, 0.55),
                    float3(0.45, 0.45, 0.35),
                    float3(1, 1, 1),
                    float3(0.10, 0.30, 0.60),
                    px + t * 0.04
                );
                float vign = smoothstep(1.5, 0.2, length(uvc));
                eu = bg * 0.25 * vign;

                for (int n = 0; n < 60; n++)
                {
                    float fn = (float)n;
                    float seed  = hash2(float2(fn * 13.7, fn * 7.3));
                    float seed2 = hash2(float2(fn * 31.1, fn * 17.9));
                    float seed3 = hash2(float2(fn * 47.3, fn * 23.1));

                    float angle = seed * 6.2832 + t * (0.3 + seed2 * 0.5);
                    float radius = seed2 * 0.85 + 0.05;
                    float swirlAngle = angle + sin(t * 0.7 + radius * 4.0) * 1.5;
                    float flowX = sin(seed * 10.0 + t * 0.8) * 0.35;
                    float flowY = cos(seed2 * 10.0 + t * 0.7) * 0.35;

                    float2 pos;
                    pos.x = cos(swirlAngle) * radius + flowX;
                    pos.y = sin(swirlAngle) * radius + flowY;

                    float dist = length(uvc - pos);
                    float pulsate = 1.8 + sin(t * 0.7 + pos.x * 6.0 + seed3 * 3.0);
                    float sz = 0.035 * pulsate;
                    float particle = exp(-dist * dist / (sz * sz));

                    int palId = n % 4;
                    float cx = frac(seed3 + pos.x * 0.25 + pos.y * 0.25 + t * 0.06);
                    float3 pCol = euphoriaPalette(palId, cx);

                    eu += particle * pCol * 0.15;
                }

                float centerDist = length(uvc);
                float bloom = exp(-centerDist * centerDist * 1.2) * 0.12;
                float3 bloomCol = cosinePalette(
                    float3(0.6, 0.5, 0.7),
                    float3(0.4, 0.4, 0.3),
                    float3(1, 1, 1),
                    float3(0.0, 0.2, 0.5),
                    frac(t * 0.05)
                );
                eu += bloom * bloomCol;

                return eu;
            }

            float3 renderFireworks(float2 uvc, float t)
            {
                float3 fw = float3(0,0,0);

                for (int e = 0; e < FW_NUM_EXPLOSIONS; e++)
                {
                    float fe = (float)e;
                    float explosionOffset = fe * 2.7;
                    float explosionTime = fmod(t + explosionOffset, 4.0);

                    float ex = hash(fe * 127.1) * 1.6 - 0.8;
                    float ey = hash(fe * 269.5) * 0.8 + 0.2;
                    float2 center = float2(ex, ey);

                    float hue = hash(fe * 37.0 + floor((t + explosionOffset) / 4.0) * 13.0);

                    if (explosionTime < 1.0)
                    {
                        float riseY = explosionTime * (ey + 1.0) - 1.0;
                        float2 rocketPos = float2(ex, riseY);
                        float d = length(uvc - rocketPos);
                        float trail = exp(-d * 30.0) * (1.0 - explosionTime);
                        fw += float3(1.0, 0.8, 0.4) * trail;

                        for (int s = 0; s < 8; s++)
                        {
                            float sparkT = explosionTime - (float)s * 0.02;
                            if (sparkT > 0.0)
                            {
                                float sparkY = sparkT * (ey + 1.0) - 1.0;
                                float sparkX = ex + (hash((float)s * 73.0) - 0.5) * 0.05;
                                float sd = length(uvc - float2(sparkX, sparkY));
                                fw += float3(1.0, 0.6, 0.2) * exp(-sd * 50.0) * (1.0 - sparkT) * 0.3;
                            }
                        }
                    }

                    else if (explosionTime < 3.5)
                    {
                        float t2 = explosionTime - 1.0;
                        float fade = 1.0 - t2 / 2.5;
                        fade = fade * fade;

                        for (int p = 0; p < FW_NUM_PARTICLES; p++)
                        {
                            float fp = (float)p;
                            float angle = hash(fp * 127.0 + fe * 311.0) * 6.28318;
                            float speed = hash(fp * 233.0 + fe * 419.0) * 0.4 + 0.2;

                            float2 vel = float2(cos(angle), sin(angle)) * speed;
                            vel.y -= t2 * 0.15;

                            float2 particlePos = center + vel * t2;
                            float d = length(uvc - particlePos);

                            float brightness = exp(-d * 40.0) * fade;
                            float pHue = hue + hash(fp * 47.0) * 0.1;
                            fw += hsv2rgb(float3(pHue, 0.8, 1.0)) * brightness;
                        }
                    }
                }

                for (int si = 0; si < 30; si++)
                {
                    float fsi = (float)si;
                    float2 starPos = float2(hash(fsi * 123.0), hash(fsi * 456.0)) * 2.0 - 1.0;
                    float d = length(uvc - starPos);
                    float twinkle = sin(t * (2.0 + hash(fsi) * 3.0) + fsi) * 0.5 + 0.5;
                    fw += float3(1,1,1) * exp(-d * 200.0) * twinkle * 0.5;
                }

                return fw;
            }

            float sampleFont(float gid, float gx, float gy)
            {
                if (gx < 0.0 || gx >= 1.0 || gy < 0.0 || gy >= 1.0) return 0.0;
                if (gid < 0.0 || gid >= NUM_GL) return 0.0;
                float u = (floor(gid) * GW + floor(gx * GW) + 0.5) / ATLAS_W;
                float v = (floor(gy * GH) + 0.5) / GH;
                return tex2Dlod(_FontAtlas, float4(u, v, 0, 0)).r;
            }

            float getTextMask(float charPos, float localY)
            {
                float tly = (localY - PAD_F) / TEXT_F;
                if (tly < 0.0 || tly >= 1.0) return 0.0;

                float ci = floor(charPos);
                float wc = charPos - ci;

                float glx = (wc * CELL_W - 1.0) / GW;
                if (glx < 0.0 || glx >= 1.0) return 0.0;

                float ti = fmodp(ci, _TextLength);
                float cid = tex2Dlod(_TextTex,
                    float4((ti + 0.5) / _TextLength, 0.5, 0, 0)).r * 255.0;
                cid = floor(cid + 0.5);

                return sampleFont(cid, glx, tly);
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float3 col = float3(0, 0, 0);

                [unroll] for (int b = 0; b < 7; b++)
                {
                    float fb = (float)b;
                    float phase = _Time2 * (0.8 + fb * 0.22) + fb * 0.9;
                    float bc = 0.5 + sin(phase) * 0.38;
                    float bw = 1.0 / 16.0;
                    float d  = abs(uv.y - bc) / bw;
                    float br = saturate(1.0 - d);
                    br = br * br * br;
                    float3 bCol = (b % 2 == 0) ? _BarWarm.rgb : _BarCool.rgb;
                    col += bCol * br * _BarBright;
                }

                float n = frac(sin(dot(uv + _Time2 * 0.01,
                    float2(12.9898, 78.233))) * 43758.5453);
                col += n * 0.005;

                float2 uvc = uv * 2.0 - 1.0;
                float3 fw  = renderFireworks(uvc, _Time2);
                col += fw * 0.6;

                float3 eu = renderEuphoria(uvc, _Time2);
                col += eu * 0.5;

                float cy = 0.5
                    + sin(uv.x * 6.28318 + _Time2 * 0.7) * 0.12
                    + sin(uv.x * 9.42478 - _Time2 * 0.5) * 0.05;
                float halfR = _RibbonFrac * 0.5;

                float localY = (cy + halfR - uv.y) / _RibbonFrac;

                if (localY >= 0.0 && localY <= 1.0)
                {
                    float charPos = uv.x * _CharsOnScreen + _ScrollChars;

                    float textMask = getTextMask(charPos, localY);

                    float ox = 1.0 / CELL_W;
                    float oy = 1.0 / 14.0;
                    float gBlur = (
                        getTextMask(charPos + ox, localY) +
                        getTextMask(charPos - ox, localY) +
                        getTextMask(charPos, localY + oy) +
                        getTextMask(charPos, localY - oy)) * 0.25;
                    float glowRing = saturate(gBlur - textMask * 0.7);

                    float3 copperCol;
                    if (localY < 0.5)
                    {
                        float f = localY * 2.0;
                        float wave = sin(f * 40.0 + _ColorCycle) * 0.5 + 0.5;
                        wave = lerp(wave, wave * wave, 0.3);
                        copperCol = lerp(_WarmLo.rgb, _WarmHi.rgb, wave);
                    }
                    else
                    {
                        float f = (localY - 0.5) * 2.0;
                        float wave = sin(f * 40.0 - _ColorCycle * 1.3) * 0.5 + 0.5;
                        wave = lerp(wave, wave * wave, 0.3);
                        copperCol = lerp(_CoolLo.rgb, _CoolHi.rgb, wave);
                    }

                    float spec = pow(saturate(
                        sin(localY * 25.13 + _ColorCycle * 0.7)), 8.0) * 0.25;
                    copperCol += float3(spec, spec * 0.8, spec * 0.5);

                    float3 ribbonBG = col * 0.2 + float3(0.012, 0.007, 0.003);

                    [unroll] for (int mb = 0; mb < 5; mb++)
                    {
                        float fmb = (float)mb;
                        float bp  = _Time2 * (1.0 + fmb * 0.2) + fmb * 1.1;
                        float barPos = 0.5 + sin(bp) * 0.38;
                        float bw2 = 0.04;
                        float bd  = abs(localY - barPos) / bw2;
                        float bb  = saturate(1.0 - bd);
                        bb = bb * bb;
                        float isFront = (mb % 2 == 0) ? 1.0 : 0.0;
                        float ba = lerp(bb * saturate(1.0 - textMask), bb, isFront);
                        float bv = lerp(0.12, 0.30, isFront);
                        ribbonBG += float3(bv, bv * 0.85, bv * 0.65) * ba;
                    }

                    col = lerp(ribbonBG, copperCol, textMask);

                    col += _GlowColor.rgb * glowRing * _GlowIntensity;
                    col += copperCol * textMask * 0.12 * _GlowIntensity;

                    float eDist = min(localY, 1.0 - localY);
                    float edge  = smoothstep(0.012, 0.0, eDist);
                    float ePulse = sin(uv.x * 12.56 + _Time2 * 3.0) * 0.3 + 0.55;
                    col += _EdgeColor.rgb * edge * ePulse;
                }

                col *= sin(uv.y * 800.0 * 3.14159) * 0.025 + 0.975;

                float2 vc = uv - 0.5;
                col *= 1.0 - dot(vc, vc) * 0.4;

                if (_TopTextEnabled > 0.5)
                {
                    float topBandH = 0.12;
                    float topCenter = _TopTextVertPos;

                    float topWave = sin(uv.x * 18.0 + _Time2 * 2.5) * 0.012;

                    float topBounce = sin(_Time2 * 1.3) * 0.005;

                    float topY = (uv.y - (topCenter + topWave + topBounce - topBandH * 0.5)) / topBandH;
                    if (topY >= 0.0 && topY <= 1.0)
                    {
                        float2 topUV = float2(uv.x, topY);
                        float4 topSample = tex2D(_TopText, topUV);
                        float topMask = max(topSample.r, max(topSample.g, topSample.b));
                        float topAlpha = max(topSample.a, topMask);
                        float topFade = smoothstep(0.0, 0.12, topY) * smoothstep(1.0, 0.88, topY);

                        float topGlow = 1.0 + 0.3 * sin(_Time2 * 2.1);

                        float shimmer = 0.85 + 0.15 * sin(uv.x * 40.0 + _Time2 * 4.0);
                        float3 topCol = topSample.rgb * topGlow * shimmer;

                        float haloU = 1.0 / 2048.0;
                        float haloV = 1.0 / topBandH * 0.003;
                        float halo = 0.0;
                        halo += max(0, tex2D(_TopText, topUV + float2( haloU, 0)).r);
                        halo += max(0, tex2D(_TopText, topUV + float2(-haloU, 0)).r);
                        halo += max(0, tex2D(_TopText, topUV + float2(0,  haloV)).r);
                        halo += max(0, tex2D(_TopText, topUV + float2(0, -haloV)).r);
                        halo = saturate(halo * 0.25 - topMask * 0.5) * 0.4 * topGlow;

                        float blendA = saturate(topAlpha * topFade + halo);
                        col = lerp(col, topCol, blendA);
                    }
                }

                if (_BotTextEnabled > 0.5)
                {
                    float botBandH = 0.12;
                    float botCenter = _BotTextVertPos;

                    float botWave = sin(uv.x * 12.0 + _Time2 * 3.0) * 0.025;

                    float botRipple = sin(uv.x * 30.0 - _Time2 * 5.0) * 0.006;

                    float botY = (uv.y - (botCenter + botWave + botRipple - botBandH * 0.5)) / botBandH;
                    if (botY >= 0.0 && botY <= 1.0)
                    {
                        float2 botUV = float2(frac(uv.x + _BotTextScrollX), botY);
                        float4 botSample = tex2D(_BotText, botUV);
                        float botMask = max(botSample.r, max(botSample.g, botSample.b));
                        float botAlpha = max(botSample.a, botMask);
                        float botFade = smoothstep(0.0, 0.12, botY) * smoothstep(1.0, 0.88, botY);

                        float hue = frac(uv.x * 0.5 + _Time2 * 0.15);
                        float3 tint = float3(
                            saturate(abs(hue * 6.0 - 3.0) - 1.0),
                            saturate(2.0 - abs(hue * 6.0 - 2.0)),
                            saturate(2.0 - abs(hue * 6.0 - 4.0))
                        );

                        float3 botCol = lerp(botSample.rgb, tint * 1.5, 0.25);

                        col = lerp(col, botCol, botAlpha * botFade);
                    }
                }

                return float4(saturate(col), 1.0);
            }
            ENDCG
        }
    }
    FallBack Off
}
