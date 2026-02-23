Shader "DemoSystem/Effect26"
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

            float hash(float3 p) { return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453); }

            float sdTorus(float3 p, float2 t)
            {
                float2 q = float2(length(p.xz) - t.x, p.y);
                return length(q) - t.y;
            }

            float mapLattice(float3 p)
            {
                float cell = 2.5;
                float3 rep = frac(p / cell) * cell - cell * 0.5;
                float d1 = sdTorus(rep, float2(0.7, 0.08));
                float d2 = sdTorus(rep.yzx, float2(0.7, 0.08));
                float d3 = sdTorus(rep.zxy, float2(0.7, 0.08));
                return min(min(d1, d2), d3);
            }

            fixed4 frag(v2f inp) : SV_Target
            {
                float2 uv = inp.uv * 2.0 - 1.0;
                float t = _Time2;

                float3 ro = float3(t * 0.8, sin(t * 0.3) * 1.5, cos(t * 0.2) * 2.0);
                float3 lookAt = ro + float3(cos(t * 0.2), sin(t * 0.15) * 0.3, sin(t * 0.2));
                float3 fwd = normalize(lookAt - ro);
                float3 right = normalize(cross(fwd, float3(0, 1, 0)));
                float3 up = cross(right, fwd);
                float3 rd = normalize(fwd + uv.x * right + uv.y * up);

                float3 col = float3(0.01, 0.01, 0.02);

                float totalDist = 0.0;
                for (int step = 0; step < 80; step++)
                {
                    float3 p = ro + rd * totalDist;
                    float d = mapLattice(p);
                    if (d < 0.001)
                    {

                        float2 e = float2(0.001, 0.0);
                        float3 norm = normalize(float3(
                            mapLattice(p + e.xyy) - mapLattice(p - e.xyy),
                            mapLattice(p + e.yxy) - mapLattice(p - e.yxy),
                            mapLattice(p + e.yyx) - mapLattice(p - e.yyx)
                        ));

                        float cell = 2.5;
                        float3 cellId = floor(p / cell);
                        float hue = frac(hash(cellId) + t * 0.05);
                        float3 matColor = hsv2rgb(float3(hue, 0.7, 1.0));

                        float3 lightDir = normalize(float3(0.5, 1.0, 0.3));
                        float diff = max(dot(norm, lightDir), 0.0);
                        float spec = pow(max(dot(reflect(-lightDir, norm), -rd), 0.0), 32.0);
                        float fog = exp(-totalDist * 0.06);

                        col = (matColor * (0.1 + diff * 0.6) + float3(1, 1, 1) * spec * 0.3) * fog;
                        break;
                    }
                    totalDist += d;
                    if (totalDist > 30.0) break;
                }

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
