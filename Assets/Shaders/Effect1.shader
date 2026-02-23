Shader "DemoSystem/Effect1"
{
    Properties
    {
        _Time2 ("Time", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"

            float _Time2;
            float _MainChars[20];
            float _MainLen;
            float _SubChars[20];
            float _SubLen;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f     { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float sdLine(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a;
                float2 ba = b - a;
                float h = clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0);
                return length(pa - ba * h);
            }

            float drawCharA(float2 p) {
                float d = sdLine(p, float2(-0.04, -0.06), float2(0.0, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(0.04, -0.06), float2(0.0, 0.06)) - 0.012);
                d = min(d, sdLine(p, float2(-0.025, -0.01), float2(0.025, -0.01)) - 0.008);
                return d;
            }
            float drawCharB(float2 p) {
                float d = sdLine(p, float2(-0.03, -0.06), float2(-0.03, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(-0.03, 0.06), float2(0.02, 0.06)) - 0.012);
                d = min(d, sdLine(p, float2(0.02, 0.06), float2(0.03, 0.03)) - 0.012);
                d = min(d, sdLine(p, float2(0.03, 0.03), float2(-0.03, 0.0)) - 0.012);
                d = min(d, sdLine(p, float2(-0.03, 0.0), float2(0.03, -0.03)) - 0.012);
                d = min(d, sdLine(p, float2(0.03, -0.03), float2(0.02, -0.06)) - 0.012);
                d = min(d, sdLine(p, float2(0.02, -0.06), float2(-0.03, -0.06)) - 0.012);
                return d;
            }
            float drawCharC(float2 p) {
                float d = sdLine(p, float2(0.03, 0.05), float2(-0.01, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(-0.01, 0.06), float2(-0.035, 0.0)) - 0.012);
                d = min(d, sdLine(p, float2(-0.035, 0.0), float2(-0.01, -0.06)) - 0.012);
                d = min(d, sdLine(p, float2(-0.01, -0.06), float2(0.03, -0.05)) - 0.012);
                return d;
            }
            float drawCharD(float2 p) {
                float d = sdLine(p, float2(-0.03, -0.06), float2(-0.03, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(-0.03, 0.06), float2(0.02, 0.04)) - 0.012);
                d = min(d, sdLine(p, float2(0.02, 0.04), float2(0.035, 0.0)) - 0.012);
                d = min(d, sdLine(p, float2(0.035, 0.0), float2(0.02, -0.04)) - 0.012);
                d = min(d, sdLine(p, float2(0.02, -0.04), float2(-0.03, -0.06)) - 0.012);
                return d;
            }
            float drawCharE(float2 p) {
                float d = sdLine(p, float2(-0.03, -0.06), float2(-0.03, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(-0.03, 0.06), float2(0.03, 0.06)) - 0.012);
                d = min(d, sdLine(p, float2(-0.03, 0.0), float2(0.02, 0.0)) - 0.012);
                d = min(d, sdLine(p, float2(-0.03, -0.06), float2(0.03, -0.06)) - 0.012);
                return d;
            }
            float drawCharF(float2 p) {
                float d = sdLine(p, float2(-0.03, -0.06), float2(-0.03, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(-0.03, 0.06), float2(0.03, 0.06)) - 0.012);
                d = min(d, sdLine(p, float2(-0.03, 0.0), float2(0.02, 0.0)) - 0.012);
                return d;
            }
            float drawCharG(float2 p) {
                float d = sdLine(p, float2(0.03, 0.05), float2(-0.02, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(-0.02, 0.06), float2(-0.035, 0.0)) - 0.012);
                d = min(d, sdLine(p, float2(-0.035, 0.0), float2(-0.02, -0.06)) - 0.012);
                d = min(d, sdLine(p, float2(-0.02, -0.06), float2(0.03, -0.06)) - 0.012);
                d = min(d, sdLine(p, float2(0.03, -0.06), float2(0.03, -0.01)) - 0.012);
                d = min(d, sdLine(p, float2(0.03, -0.01), float2(0.0, -0.01)) - 0.012);
                return d;
            }
            float drawCharH(float2 p) {
                float d = sdLine(p, float2(-0.03, -0.06), float2(-0.03, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(0.03, -0.06), float2(0.03, 0.06)) - 0.012);
                d = min(d, sdLine(p, float2(-0.03, 0.0), float2(0.03, 0.0)) - 0.012);
                return d;
            }
            float drawCharI(float2 p) {
                float d = sdLine(p, float2(0.0, -0.06), float2(0.0, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(-0.02, 0.06), float2(0.02, 0.06)) - 0.012);
                d = min(d, sdLine(p, float2(-0.02, -0.06), float2(0.02, -0.06)) - 0.012);
                return d;
            }
            float drawCharJ(float2 p) {
                float d = sdLine(p, float2(0.02, 0.06), float2(0.02, -0.04)) - 0.012;
                d = min(d, sdLine(p, float2(0.02, -0.04), float2(0.0, -0.06)) - 0.012);
                d = min(d, sdLine(p, float2(0.0, -0.06), float2(-0.02, -0.04)) - 0.012);
                return d;
            }
            float drawCharK(float2 p) {
                float d = sdLine(p, float2(-0.03, -0.06), float2(-0.03, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(0.03, 0.06), float2(-0.03, 0.0)) - 0.012);
                d = min(d, sdLine(p, float2(-0.03, 0.0), float2(0.03, -0.06)) - 0.012);
                return d;
            }
            float drawCharL(float2 p) {
                float d = sdLine(p, float2(-0.03, 0.06), float2(-0.03, -0.06)) - 0.012;
                d = min(d, sdLine(p, float2(-0.03, -0.06), float2(0.03, -0.06)) - 0.012);
                return d;
            }
            float drawCharM(float2 p) {
                float d = sdLine(p, float2(-0.04, -0.06), float2(-0.04, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(-0.04, 0.06), float2(0.0, 0.0)) - 0.012);
                d = min(d, sdLine(p, float2(0.0, 0.0), float2(0.04, 0.06)) - 0.012);
                d = min(d, sdLine(p, float2(0.04, 0.06), float2(0.04, -0.06)) - 0.012);
                return d;
            }
            float drawCharN(float2 p) {
                float d = sdLine(p, float2(-0.03, -0.06), float2(-0.03, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(-0.03, 0.06), float2(0.03, -0.06)) - 0.012);
                d = min(d, sdLine(p, float2(0.03, -0.06), float2(0.03, 0.06)) - 0.012);
                return d;
            }
            float drawCharO(float2 p) {
                return abs(length(p) - 0.05) - 0.012;
            }
            float drawCharP(float2 p) {
                float d = sdLine(p, float2(-0.03, -0.06), float2(-0.03, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(-0.03, 0.06), float2(0.02, 0.06)) - 0.012);
                d = min(d, sdLine(p, float2(0.02, 0.06), float2(0.03, 0.03)) - 0.012);
                d = min(d, sdLine(p, float2(0.03, 0.03), float2(-0.03, 0.0)) - 0.012);
                return d;
            }
            float drawCharQ(float2 p) {
                float d = abs(length(p) - 0.05) - 0.012;
                d = min(d, sdLine(p, float2(0.02, -0.02), float2(0.05, -0.06)) - 0.012);
                return d;
            }
            float drawCharR(float2 p) {
                float d = sdLine(p, float2(-0.03, -0.06), float2(-0.03, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(-0.03, 0.06), float2(0.02, 0.06)) - 0.012);
                d = min(d, sdLine(p, float2(0.02, 0.06), float2(0.03, 0.03)) - 0.012);
                d = min(d, sdLine(p, float2(0.03, 0.03), float2(0.02, 0.0)) - 0.012);
                d = min(d, sdLine(p, float2(0.02, 0.0), float2(-0.03, 0.0)) - 0.012);
                d = min(d, sdLine(p, float2(0.0, 0.0), float2(0.03, -0.06)) - 0.012);
                return d;
            }
            float drawCharS(float2 p) {
                float d = sdLine(p, float2(0.03, 0.05), float2(-0.01, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(-0.01, 0.06), float2(-0.03, 0.04)) - 0.012);
                d = min(d, sdLine(p, float2(-0.03, 0.04), float2(0.03, -0.04)) - 0.012);
                d = min(d, sdLine(p, float2(0.03, -0.04), float2(0.01, -0.06)) - 0.012);
                d = min(d, sdLine(p, float2(0.01, -0.06), float2(-0.03, -0.05)) - 0.012);
                return d;
            }
            float drawCharT(float2 p) {
                float d = sdLine(p, float2(0.0, -0.06), float2(0.0, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(-0.04, 0.06), float2(0.04, 0.06)) - 0.012);
                return d;
            }
            float drawCharU(float2 p) {
                float d = sdLine(p, float2(-0.03, 0.06), float2(-0.03, -0.04)) - 0.012;
                d = min(d, sdLine(p, float2(-0.03, -0.04), float2(0.0, -0.06)) - 0.012);
                d = min(d, sdLine(p, float2(0.0, -0.06), float2(0.03, -0.04)) - 0.012);
                d = min(d, sdLine(p, float2(0.03, -0.04), float2(0.03, 0.06)) - 0.012);
                return d;
            }
            float drawCharV(float2 p) {
                float d = sdLine(p, float2(-0.04, 0.06), float2(0.0, -0.06)) - 0.012;
                d = min(d, sdLine(p, float2(0.04, 0.06), float2(0.0, -0.06)) - 0.012);
                return d;
            }
            float drawCharW(float2 p) {
                float d = sdLine(p, float2(-0.05, 0.06), float2(-0.025, -0.06)) - 0.012;
                d = min(d, sdLine(p, float2(-0.025, -0.06), float2(0.0, 0.02)) - 0.012);
                d = min(d, sdLine(p, float2(0.0, 0.02), float2(0.025, -0.06)) - 0.012);
                d = min(d, sdLine(p, float2(0.025, -0.06), float2(0.05, 0.06)) - 0.012);
                return d;
            }
            float drawCharX(float2 p) {
                float d = sdLine(p, float2(-0.03, 0.06), float2(0.03, -0.06)) - 0.012;
                d = min(d, sdLine(p, float2(0.03, 0.06), float2(-0.03, -0.06)) - 0.012);
                return d;
            }
            float drawCharY(float2 p) {
                float d = sdLine(p, float2(-0.04, 0.06), float2(0.0, 0.0)) - 0.012;
                d = min(d, sdLine(p, float2(0.04, 0.06), float2(0.0, 0.0)) - 0.012);
                d = min(d, sdLine(p, float2(0.0, 0.0), float2(0.0, -0.06)) - 0.012);
                return d;
            }
            float drawCharZ(float2 p) {
                float d = sdLine(p, float2(-0.03, 0.06), float2(0.03, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(0.03, 0.06), float2(-0.03, -0.06)) - 0.012);
                d = min(d, sdLine(p, float2(-0.03, -0.06), float2(0.03, -0.06)) - 0.012);
                return d;
            }
            float drawChar0(float2 p) {
                return abs(length(p * float2(0.8, 1.0)) - 0.05) - 0.012;
            }
            float drawChar1(float2 p) {
                float d = sdLine(p, float2(0.0, -0.06), float2(0.0, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(-0.02, 0.04), float2(0.0, 0.06)) - 0.012);
                return d;
            }
            float drawChar2(float2 p) {
                float d = sdLine(p, float2(-0.03, 0.04), float2(0.0, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(0.0, 0.06), float2(0.03, 0.04)) - 0.012);
                d = min(d, sdLine(p, float2(0.03, 0.04), float2(-0.03, -0.06)) - 0.012);
                d = min(d, sdLine(p, float2(-0.03, -0.06), float2(0.03, -0.06)) - 0.012);
                return d;
            }
            float drawChar3(float2 p) {
                float d = sdLine(p, float2(-0.03, 0.06), float2(0.03, 0.06)) - 0.012;
                d = min(d, sdLine(p, float2(0.03, 0.06), float2(0.03, 0.0)) - 0.012);
                d = min(d, sdLine(p, float2(0.03, 0.0), float2(-0.01, 0.0)) - 0.012);
                d = min(d, sdLine(p, float2(0.03, 0.0), float2(0.03, -0.06)) - 0.012);
                d = min(d, sdLine(p, float2(0.03, -0.06), float2(-0.03, -0.06)) - 0.012);
                return d;
            }

            float drawCharByCode(float2 p, float code)
            {
                if (code < 0.5) return drawCharA(p);
                if (code < 1.5) return drawCharB(p);
                if (code < 2.5) return drawCharC(p);
                if (code < 3.5) return drawCharD(p);
                if (code < 4.5) return drawCharE(p);
                if (code < 5.5) return drawCharF(p);
                if (code < 6.5) return drawCharG(p);
                if (code < 7.5) return drawCharH(p);
                if (code < 8.5) return drawCharI(p);
                if (code < 9.5) return drawCharJ(p);
                if (code < 10.5) return drawCharK(p);
                if (code < 11.5) return drawCharL(p);
                if (code < 12.5) return drawCharM(p);
                if (code < 13.5) return drawCharN(p);
                if (code < 14.5) return drawCharO(p);
                if (code < 15.5) return drawCharP(p);
                if (code < 16.5) return drawCharQ(p);
                if (code < 17.5) return drawCharR(p);
                if (code < 18.5) return drawCharS(p);
                if (code < 19.5) return drawCharT(p);
                if (code < 20.5) return drawCharU(p);
                if (code < 21.5) return drawCharV(p);
                if (code < 22.5) return drawCharW(p);
                if (code < 23.5) return drawCharX(p);
                if (code < 24.5) return drawCharY(p);
                if (code < 25.5) return drawCharZ(p);
                if (code < 26.5) return drawChar0(p);
                if (code < 27.5) return drawChar1(p);
                if (code < 28.5) return drawChar2(p);
                if (code < 29.5) return drawChar3(p);
                return 1000.0;
            }

            float renderTextLine(float2 p, float chars[20], float len, float spacing, float yOffset)
            {
                float d = 1000.0;
                float totalW = (len - 1.0) * spacing;
                float startX = -totalW * 0.5;
                for (int i = 0; i < 20; i++)
                {
                    if ((float)i >= len) break;
                    float ch = chars[i];
                    if (ch >= 0.0)
                    {
                        d = min(d, drawCharByCode(p - float2(startX + (float)i * spacing, yOffset), ch));
                    }
                }
                return d;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time2;

                float2 uv = i.uv * 2.0 - 1.0;
                uv.x *= _ScreenParams.x / _ScreenParams.y;

                float spinSpeed = 0.8;
                float rotAngle = t * spinSpeed;

                float cosY = cos(rotAngle);
                float sinY = sin(rotAngle);

                float2 p = uv;

                float perspectiveZ = 2.0 + sinY * 0.5;
                p.x = (uv.x * cosY) / (perspectiveZ * 0.5);

                float bounceVal = abs(sin(t * 2.5)) * 0.05;
                float wobbleY = sin(t * 1.8) * 0.03;
                p.y = p.y + wobbleY + bounceVal * sign(sin(t * 5.0));

                float zoomPulse = 1.0 + sin(t * 1.2) * 0.15;
                p /= zoomPulse;

                p.y += sin(p.x * 8.0 + t * 3.0) * 0.01;

                float mainSpacing = 0.15;
                if (_MainLen > 10.0) mainSpacing = 1.5 / _MainLen;
                float d = renderTextLine(p, _MainChars, _MainLen, mainSpacing, 0.08);

                float dSub = 1000.0;
                float3 subColor = float3(0,0,0);
                float subMask = 0.0;
                float subGlow = 0.0;

                float2 pSub = uv;
                pSub.y += 0.32;
                pSub.x += sin(pSub.y * 10.0 + t * 4.0) * 0.02;
                pSub.y += cos(pSub.x * 8.0 + t * 3.0) * 0.015;

                float subSpacing = 0.13;
                if (_SubLen > 10.0) subSpacing = 1.3 / _SubLen;
                dSub = renderTextLine(pSub, _SubChars, _SubLen, subSpacing, 0.0);

                float rainbowPhase = pSub.x * 3.0 + t * 2.0;
                subColor = float3(
                    sin(rainbowPhase) * 0.5 + 0.5,
                    sin(rainbowPhase + 2.094) * 0.5 + 0.5,
                    sin(rainbowPhase + 4.188) * 0.5 + 0.5
                );
                subColor = lerp(subColor, float3(1.0, 0.5, 0.9), 0.3);

                subMask = 1.0 - smoothstep(0.0, 0.006, dSub);
                subGlow = exp(-dSub * 20.0) * 0.5;

                float3 col = float3(0,0,0);

                float shadowAngle = rotAngle + 0.785;
                float2 shadowDir = float2(cos(shadowAngle), -abs(sin(shadowAngle))) * 0.003;

                for (int si = 0; si < 12; si++)
                {
                    float fi = (float)si;
                    float2 offset = shadowDir * fi;
                    float shadowD = d + length(offset) * 3.0;
                    float shadowVal = 1.0 - smoothstep(0.0, 0.02, shadowD);
                    float depth = (float)(12 - si) / 12.0;
                    col += float3(0.15, 0.1, 0.25) * shadowVal * depth * 0.15;
                }

                float textMask = 1.0 - smoothstep(0.0, 0.008, d);

                float hueShift = t * 0.2;
                float gradient = (p.y + p.x * 0.5 + 0.1) * 2.0 + hueShift;

                float3 color1 = float3(
                    sin(gradient * 3.14159) * 0.5 + 0.5,
                    sin(gradient * 3.14159 + 2.094) * 0.5 + 0.5,
                    sin(gradient * 3.14159 + 4.188) * 0.5 + 0.5
                );

                float3 color2 = float3(1.0, 0.9, 0.3);
                float3 textColor = lerp(color1, color2, sin(t * 0.5) * 0.5 + 0.5);

                float specX = cos(rotAngle * 2.0) * 0.02;
                float spec = pow(max(0.0, 1.0 - abs(p.y - 0.02 + sin(t) * 0.01) * 8.0), 3.0);
                spec *= pow(max(0.0, 1.0 - abs(p.x - specX) * 3.0), 2.0);
                textColor += float3(1.0, 1.0, 0.9) * spec * 0.8;

                float edge = 1.0 - smoothstep(0.0, 0.015, d);
                float edgeFade = smoothstep(0.0, 0.008, d);
                float3 edgeColor = float3(1.0, 0.8, 0.4) * edge * edgeFade * (0.5 + 0.5 * cosY);

                col += textColor * textMask + edgeColor;

                col += subColor * subMask * 0.9;
                col += subColor * subGlow;

                float glowVal = exp(-d * 12.0) * 0.6;
                float3 glowColor = float3(
                    0.3 + 0.2 * sin(t * 1.1),
                    0.5 + 0.2 * sin(t * 1.3 + 1.0),
                    1.0
                );
                col += glowColor * glowVal;

                for (int pi = 0; pi < 20; pi++)
                {
                    float pfi = (float)pi;
                    float particleTime = t * 2.0 + pfi * 0.5;
                    float particleAngle = pfi * 0.314159 + particleTime * 0.3;
                    float particleRadius = 0.3 + sin(particleTime) * 0.15;
                    float2 particlePos = float2(cos(particleAngle), sin(particleAngle)) * particleRadius;
                    float particleDist = length(uv - particlePos);
                    float sparkle = exp(-particleDist * 80.0) * (sin(particleTime * 5.0) * 0.5 + 0.5);
                    col += float3(1.0, 0.9, 0.5) * sparkle * 0.4;
                }

                float stars = 0.0;
                for (int si2 = 0; si2 < 80; si2++)
                {
                    float sfi = (float)si2;
                    float2 starPos = float2(
                        frac(sin(sfi * 127.1) * 43758.5453) * 2.0 - 1.0,
                        frac(sin(sfi * 269.5) * 43758.5453) * 2.0 - 1.0
                    );
                    starPos.x *= _ScreenParams.x / _ScreenParams.y;
                    starPos += float2(sin(t * 0.1 + sfi), cos(t * 0.08 + sfi * 0.7)) * 0.02;
                    float starDist = length(uv - starPos);
                    float twinkle = sin(t * (2.0 + frac(sfi * 0.1) * 4.0) + sfi) * 0.5 + 0.5;
                    float starSize = 80.0 + frac(sfi * 0.37) * 40.0;
                    stars += exp(-starDist * starSize) * twinkle * 0.4;
                }
                col += float3(0.8, 0.85, 1.0) * stars;

                float vignette = 1.0 - length(uv) * 0.4;
                col *= vignette;

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    FallBack Off
}
