Shader "DemoSystem/Effect15"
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

            static const float3 egaPalette[16] = {
                float3(0.0, 0.0, 0.0),
                float3(0.0, 0.0, 0.67),
                float3(0.0, 0.67, 0.0),
                float3(0.0, 0.67, 0.67),
                float3(0.67, 0.0, 0.0),
                float3(0.67, 0.0, 0.67),
                float3(0.67, 0.33, 0.0),
                float3(0.67, 0.67, 0.67),
                float3(0.33, 0.33, 0.33),
                float3(0.33, 0.33, 1.0),
                float3(0.33, 1.0, 0.33),
                float3(0.33, 1.0, 1.0),
                float3(1.0, 0.33, 0.33),
                float3(1.0, 0.33, 1.0),
                float3(1.0, 1.0, 0.33),
                float3(1.0, 1.0, 1.0)
            };

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _Time2;

                float wave1 = sin(uv.x * 20.0 + t * 3.0) * 0.5 + 0.5;
                float wave2 = sin(uv.y * 15.0 - t * 2.5) * 0.5 + 0.5;
                float wave3 = sin((uv.x + uv.y) * 12.0 + t * 4.0) * 0.5 + 0.5;
                float wave4 = sin((uv.x - uv.y) * 18.0 - t * 3.5) * 0.5 + 0.5;

                float combined = (wave1 + wave2 + wave3 + wave4) * 0.25;

                float bars = sin(uv.x * 40.0 + t * 8.0);
                bars = step(0.0, bars);

                float scanlines = sin(uv.y * 480.0);
                scanlines = 0.9 + 0.1 * scanlines;

                int colorIdx = clamp((int)(combined * 15.99), 0, 15);
                float3 col = egaPalette[colorIdx];

                int barColorIdx = ((int)(uv.x * 8.0 + t * 4.0)) % 16;
                barColorIdx = barColorIdx < 0 ? barColorIdx + 16 : barColorIdx;
                float3 barColor = egaPalette[clamp(barColorIdx, 0, 15)];

                col = lerp(col, barColor, bars * 0.3);

                col *= scanlines;

                float cycle = sin(t * 0.5) * 0.5 + 0.5;
                col = lerp(col, col.gbr, cycle * 0.3);

                float glow = 1.0 + 0.1 * sin(uv.y * 960.0 + t * 30.0);
                col *= glow;

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
