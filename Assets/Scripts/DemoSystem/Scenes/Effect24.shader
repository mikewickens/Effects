Shader "DemoSystem/Effect24"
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

                float2 ions[4];
                ions[0] = float2(sin(t * 0.7) * 0.5, cos(t * 0.5) * 0.5);
                ions[1] = float2(sin(t * 0.5 + 2.0) * 0.5, cos(t * 0.7 + 1.0) * 0.5);
                ions[2] = float2(sin(t * 0.8 + 4.0) * 0.4, cos(t * 0.6 + 3.0) * 0.4);
                ions[3] = float2(sin(t * 0.6 + 1.5) * 0.6, cos(t * 0.4 + 2.5) * 0.6);

                float2 field = float2(0, 0);
                float potential = 0.0;
                for (int j = 0; j < 4; j++)
                {
                    float charge = (j % 2 == 0) ? 1.0 : -1.0;
                    float2 diff = uv - ions[j];
                    float dist = length(diff) + 0.001;
                    field += charge * diff / (dist * dist * dist);
                    potential += charge / dist;
                }

                float fieldAngle = atan2(field.y, field.x);
                float fieldMag = length(field);
                float linePattern = sin(fieldAngle * 8.0 + potential * 3.0);
                float lineWidth = 0.6 / (1.0 + fieldMag * 0.5);
                float lineVal = smoothstep(lineWidth, 0.0, abs(linePattern));

                float hue = frac(fieldAngle / 6.2832 + 0.5);
                float3 lineColor = hsv2rgb(float3(hue, 0.8, 1.0));
                col += lineVal * lineColor * min(fieldMag * 0.15, 1.0);

                for (int k = 0; k < 4; k++)
                {
                    float d = length(uv - ions[k]);
                    float ionCharge = (k % 2 == 0) ? 1.0 : -1.0;
                    float3 ionColor = ionCharge > 0.0 ? float3(1, 0.3, 0.1) : float3(0.1, 0.3, 1.0);
                    col += ionColor * 0.02 / (d * d + 0.005);
                }

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
