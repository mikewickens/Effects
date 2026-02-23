Shader "DemoSystem/Effect14"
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
            #include "UnityCG.cginc"

            float _Time2;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f     { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float3 hsv2rgb(float3 c)
            {
                float4 K = float4(1.0, 2.0/3.0, 1.0/3.0, 3.0);
                float3 p = abs(frac(c.xxx + K.xyz) * 6.0 - K.www);
                return c.z * lerp(K.xxx, saturate(p - K.xxx), c.y);
            }

            float2 rot2d(float2 p, float angle)
            {
                float c = cos(angle);
                float s = sin(angle);
                return float2(p.x * c - p.y * s, p.x * s + p.y * c);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv * 2.0 - 1.0;
                float t = _Time2 * 2.5;

                float3 col = float3(0, 0, 0);

                for (int idx = 0; idx < 8; idx++)
                {
                    float fi = (float)idx;
                    float barSpeed = t * (1.0 + fi * 0.3);
                    float barAngle = barSpeed + fi * 0.785;

                    float2 ruv = rot2d(uv, barAngle);

                    float barFreq = 4.0 + fi * 0.5;
                    float bars = sin(ruv.y * barFreq + t * (2.0 + fi * 0.5));
                    bars = smoothstep(0.0, 0.3, bars);

                    float barWidth = 0.4 - fi * 0.03;
                    float mask = smoothstep(barWidth, barWidth - 0.1, abs(ruv.x));

                    float depthFade = 1.0 - fi * 0.08;
                    mask *= depthFade;

                    float hue = frac(fi * 0.125 + t * 0.2);
                    float3 barColor = hsv2rgb(float3(hue, 0.8, 1.0));

                    float flash = 0.5 + 0.5 * sin(t * 8.0 + fi);
                    barColor *= 0.7 + 0.3 * flash;

                    col += barColor * bars * mask * 0.4;
                }

                float centerGlow = 1.0 - length(uv) * 0.5;
                centerGlow = max(0.0, centerGlow);
                col += float3(0.2, 0.1, 0.3) * centerGlow * 0.5;

                float scanline = 0.95 + 0.05 * sin(i.uv.y * 960.0);
                col *= scanline;

                float vig = 1.0 - length(i.uv - 0.5) * 0.8;
                col *= vig;

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
