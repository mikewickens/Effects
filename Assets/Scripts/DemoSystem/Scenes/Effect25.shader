Shader "DemoSystem/Effect25"
{
    Properties { _Time2 ("Time", Float) = 0 }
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
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }

            float3 hsv2rgb(float3 c)
            {
                float3 rgb = clamp(abs(frac(c.x + float3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0);
                return c.z * lerp(float3(1,1,1), rgb, c.y);
            }

            fixed4 frag(v2f inp) : SV_Target
            {
                float2 uv = inp.uv * 2.0 - 1.0;
                float t = _Time2;

                float3 col = float3(0, 0, 0);

                for (int layer = 0; layer < 8; layer++)
                {
                    float fl = (float)layer;
                    float offset = fl * 0.785;

                    float freq1 = 1.5 + fl * 0.3;
                    float freq2 = 2.0 + fl * 0.4;
                    float amp1 = 0.3 + sin(t * 0.3 + fl) * 0.15;
                    float amp2 = 0.2 + cos(t * 0.4 + fl * 0.7) * 0.1;

                    float angle = t * 0.1 + fl * 0.4;
                    float ca = cos(angle);
                    float sa = sin(angle);
                    float2 ruv = float2(uv.x * ca - uv.y * sa, uv.x * sa + uv.y * ca);

                    float wave = sin(ruv.x * freq1 + t * (0.5 + fl * 0.1) + offset) * amp1 +
                                 sin(ruv.x * freq2 - t * 0.3 + offset * 2.0) * amp2;
                    float dist = abs(ruv.y - wave);

                    float width = 0.04 + sin(t * 0.5 + fl * 1.5) * 0.02;
                    float ribbon = smoothstep(width, 0.0, dist);

                    float hue = frac(fl * 0.12 + t * 0.02 + ruv.x * 0.1);
                    float3 ribbonCol = hsv2rgb(float3(hue, 0.8, 1.0));
                    col += ribbon * ribbonCol * 0.4;

                    col += ribbonCol * 0.005 / (dist + 0.01);
                }

                col += float3(0.02, 0.01, 0.03) * (1.0 - length(uv) * 0.5);

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
