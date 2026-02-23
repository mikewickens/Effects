Shader "DemoSystem/Effect22"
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

            fixed4 frag(v2f inp) : SV_Target
            {
                float2 uv = inp.uv * 2.0 - 1.0;
                uv.x *= 1.777;
                float t = _Time2;
                float3 col = float3(0.02, 0.02, 0.05);

                float spiralTurns = 4.0;
                float rotY2 = t * 0.4;
                float rotX2 = sin(t * 0.3) * 0.3 + 0.25;
                float cosRx = cos(rotX2); float sinRx = sin(rotX2);
                float cosRy = cos(rotY2); float sinRy = sin(rotY2);
                float floorY = -0.5;
                float camZ = 2.8;

                [loop] for (int n = 0; n < 128; n++)
                {
                    float fn = (float)n;
                    float tt = fn / 128.0;
                    float angle = tt * spiralTurns * 6.2832 + t * 0.8;
                    float sy = lerp(-0.8, 0.8, tt);
                    float sr = 0.7 * (0.7 + 0.3 * sin(t + tt * 4.0));
                    float sx = cos(angle) * sr;
                    float sz = sin(angle) * sr;

                    float rz1 = sz * cosRx - sy * sinRx;
                    float ry1 = sz * sinRx + sy * cosRx;
                    float rx2 = sx * cosRy - rz1 * sinRy;
                    float rz2 = sx * sinRy + rz1 * cosRy;

                    float depth = rz2 + camZ;
                    float2 proj = float2(rx2 / depth / 1.777, (ry1 + 0.3) / depth);

                    float dist = length(uv / float2(1.777, 1.0) - proj * float2(1.0, 1.0));
                    float dotSize = 0.035 * (3.0 / max(depth, 0.5));
                    float bright = 0.6 + 0.4 * saturate(1.0 - (depth - camZ + 1.0) * 0.5);

                    float glow = exp(-dist * dist / (dotSize * dotSize));
                    col += glow * float3(0.2 * bright, 0.9 * bright, 1.0 * bright) * 0.3;

                    float reflY = floorY - (ry1 + 0.3 - floorY);
                    float2 reflProj = float2(rx2 / depth / 1.777, reflY / depth);
                    float reflDist = length(uv / float2(1.777, 1.0) - reflProj);
                    float reflAlpha = 0.15 * saturate(1.0 - abs(reflY - floorY) / 1.6);
                    col += exp(-reflDist * reflDist / (dotSize * dotSize * 0.8)) * float3(0.15, 0.6, 0.8) * reflAlpha;
                }

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
