Shader "DemoSystem/Effect20"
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

            float3 getPattern(float2 uv, float t)
            {
                float checker1 = fmod(floor(uv.x) + floor(uv.y), 2.0);

                int ix = ((int)(uv.x * 8.0)) & 255;
                int iy = ((int)(uv.y * 8.0)) & 255;
                float xorPattern = (float)(ix ^ iy) / 255.0;

                float3 col1 = float3(0.1, 0.2, 0.5);
                float3 col2 = float3(0.9, 0.4, 0.1);
                float3 col3 = float3(0.2, 0.8, 0.3);

                float3 baseCol = lerp(col1, col2, checker1);
                baseCol = lerp(baseCol, col3, xorPattern * 0.5);

                return baseCol;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time2;

                float2 uv = i.uv * 2.0 - 1.0;

                float angle = t * 0.5;
                float c1 = cos(angle);
                float s1 = sin(angle);
                float2x2 rot1 = float2x2(c1, -s1, s1, c1);
                uv = mul(rot1, uv);

                float zoom = 2.0 + sin(t * 0.7) * 1.5;
                uv *= zoom;

                uv += float2(sin(t * 0.3) * 2.0, cos(t * 0.4) * 2.0);

                float2 uv2 = i.uv * 2.0 - 1.0;
                float angle2 = -t * 0.3;
                float c2 = cos(angle2);
                float s2 = sin(angle2);
                float2x2 rot2 = float2x2(c2, -s2, s2, c2);
                uv2 = mul(rot2, uv2);
                float zoom2 = 3.0 + cos(t * 0.5) * 2.0;
                uv2 *= zoom2;
                uv2 += float2(cos(t * 0.2) * 3.0, sin(t * 0.3) * 3.0);

                float3 pattern1 = getPattern(uv, t);
                float3 pattern2 = getPattern(uv2, t + 3.14159);

                float blend = sin(t * 0.8) * 0.25 + 0.5;
                float3 col = lerp(pattern1, pattern2, blend);

                float2 vigUV = i.uv * 2.0 - 1.0;
                float vig = 1.0 - dot(vigUV, vigUV) * 0.3;
                col *= vig;

                col = pow(col, 0.9);

                return fixed4(saturate(col), 1.0);
            }
            ENDCG
        }
    }
}
