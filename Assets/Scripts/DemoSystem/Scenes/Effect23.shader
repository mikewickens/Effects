Shader "DemoSystem/Effect23"
{
    Properties
    {
        _Time2     ("Time",       Float) = 0
        _Contrast  ("Contrast",   Float) = 1.20
        _Saturation("Saturation", Float) = 1.30
        _Exposure  ("Exposure",   Float) = 1.50
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Overlay" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Time2;
            float _Contrast;
            float _Saturation;
            float _Exposure;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f     { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv  = v.uv;
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float3 satAdjust(float3 c, float s)
            {
                float l = dot(c, float3(0.2126, 0.7152, 0.0722));
                return lerp(float3(l, l, l), c, s);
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

            fixed4 frag(v2f inp) : SV_Target
            {
                float2 uv = inp.uv * 2.0 - 1.0;
                uv.x *= _ScreenParams.x / _ScreenParams.y;
                float t = _Time2;
                float3 col = float3(0, 0, 0);

                float pf = plasmaField(uv * 1.3, t);
                float px = pf * 0.5 + 0.5;
                float3 bg = cosinePalette(
                    float3(0.35, 0.25, 0.55),
                    float3(0.45, 0.45, 0.35),
                    float3(1, 1, 1),
                    float3(0.10, 0.30, 0.60),
                    px + t * 0.04
                );

                float vign = smoothstep(1.5, 0.2, length(uv));
                bg *= 0.28 * vign;
                col = bg;

                for (int n = 0; n < 120; n++)
                {
                    float fn = (float)n;
                    float seed  = hash(float2(fn * 13.7, fn * 7.3));
                    float seed2 = hash(float2(fn * 31.1, fn * 17.9));
                    float seed3 = hash(float2(fn * 47.3, fn * 23.1));

                    float angle = seed * 6.2832 + t * (0.3 + seed2 * 0.5);
                    float radius = seed2 * 0.85 + 0.05;
                    float swirlAngle = angle + sin(t * 0.7 + radius * 4.0) * 1.5;
                    float flowX = sin(seed * 10.0 + t * 0.8) * 0.35;
                    float flowY = cos(seed2 * 10.0 + t * 0.7) * 0.35;

                    float2 pos;
                    pos.x = cos(swirlAngle) * radius + flowX;
                    pos.y = sin(swirlAngle) * radius + flowY;

                    float dist = length(uv - pos);

                    float pulsate = 1.8 + sin(t * 0.7 + pos.x * 6.0 + seed3 * 3.0);
                    float sz = 0.035 * pulsate;
                    float particle = exp(-dist * dist / (sz * sz));

                    int palId = n % 4;
                    float cx = frac(seed3 + pos.x * 0.25 + pos.y * 0.25 + t * 0.06);
                    float3 pCol = euphoriaPalette(palId, cx);

                    col += particle * pCol * 0.18;
                }

                float centerDist = length(uv);
                float bloom = exp(-centerDist * centerDist * 1.2) * 0.15;
                float3 bloomCol = cosinePalette(
                    float3(0.6, 0.5, 0.7),
                    float3(0.4, 0.4, 0.3),
                    float3(1, 1, 1),
                    float3(0.0, 0.2, 0.5),
                    frac(t * 0.05)
                );
                col += bloom * bloomCol;

                col = satAdjust(col, _Saturation);
                col = pow(saturate(col), 1.0 / max(0.001, _Contrast));
                col *= _Exposure;
                col = pow(saturate(col), 0.9);

                return float4(saturate(col), 1.0);
            }
            ENDCG
        }
    }
}
