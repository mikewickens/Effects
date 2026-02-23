Shader "DemoSystem/Effect27"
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

            float3 palette(float x)
            {
                float3 a = float3(0.5, 0.5, 0.5);
                float3 b = float3(0.5, 0.5, 0.5);
                float3 c = float3(1.0, 1.0, 1.0);
                float3 d = float3(0.0, 0.33, 0.67);
                return a + b * cos(6.2832 * (c * x + d));
            }

            float metafield(float3 p, float t)
            {
                float val = 0.0;

                for (int b = 0; b < 6; b++)
                {
                    float fb = (float)b;
                    float3 center;
                    center.x = sin(t * 0.5 + fb * 1.1) * 0.8;
                    center.y = cos(t * 0.6 + fb * 0.9) * 0.6;
                    center.z = sin(t * 0.4 + fb * 1.3) * 0.7;
                    float r2 = dot(p - center, p - center);
                    val += 0.15 / (r2 + 0.01);
                }
                return val;
            }

            fixed4 frag(v2f inp) : SV_Target
            {
                float2 uv = inp.uv * 2.0 - 1.0;
                float t = _Time2;

                float camA = t * 0.2;
                float3 ro = float3(sin(camA) * 2.5, 0.5, cos(camA) * 2.5);
                float3 target = float3(0, 0, 0);
                float3 fwd = normalize(target - ro);
                float3 right = normalize(cross(fwd, float3(0, 1, 0)));
                float3 up = cross(right, fwd);
                float3 rd = normalize(fwd + uv.x * right + uv.y * up);

                float3 col = float3(0.02, 0.01, 0.04);

                float totalDist = 0.0;
                float threshold = 3.0;
                for (int step = 0; step < 60; step++)
                {
                    float3 p = ro + rd * totalDist;
                    float val = metafield(p, t);
                    if (val > threshold)
                    {

                        float lo = totalDist - 0.05;
                        float hi = totalDist;
                        for (int bs = 0; bs < 5; bs++)
                        {
                            float mid = (lo + hi) * 0.5;
                            float3 pm = ro + rd * mid;
                            if (metafield(pm, t) > threshold) hi = mid;
                            else lo = mid;
                        }
                        totalDist = hi;
                        float3 p2 = ro + rd * totalDist;

                        float2 e = float2(0.01, 0.0);
                        float3 norm = normalize(float3(
                            metafield(p2 + e.xyy, t) - metafield(p2 - e.xyy, t),
                            metafield(p2 + e.yxy, t) - metafield(p2 - e.yxy, t),
                            metafield(p2 + e.yyx, t) - metafield(p2 - e.yyx, t)
                        ));

                        float3 matCol = palette(totalDist * 0.15 + t * 0.05);
                        float3 light = normalize(float3(0.5, 1.0, 0.3));
                        float diff = max(dot(norm, light), 0.0);
                        float spec = pow(max(dot(reflect(-light, norm), -rd), 0.0), 32.0);
                        float fresnel = pow(1.0 - max(dot(norm, -rd), 0.0), 3.0);

                        col = matCol * (0.12 + diff * 0.6) + float3(1, 1, 1) * (spec * 0.4 + fresnel * 0.2);
                        break;
                    }
                    totalDist += 0.05;
                    if (totalDist > 5.0) break;
                }

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
