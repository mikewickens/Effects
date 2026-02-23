Shader "DemoSystem/Effect29"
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

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 p)
            {
                float2 fl = floor(p); float2 fr = frac(p);
                fr = fr * fr * (3.0 - 2.0 * fr);
                float a = hash(fl); float b = hash(fl + float2(1,0));
                float c = hash(fl + float2(0,1)); float d = hash(fl + float2(1,1));
                return lerp(lerp(a, b, fr.x), lerp(c, d, fr.x), fr.y);
            }

            float fbm(float2 p)
            {
                float val = 0.0; float amp = 0.5;
                for (int n = 0; n < 5; n++) { val += amp * noise(p); p *= 2.0; amp *= 0.5; }
                return val;
            }

            float terrain(float2 p)
            {
                return fbm(p * 0.3) * 3.0 - 1.0;
            }

            float3 terrainColor(float h, float3 norm)
            {
                float slope = 1.0 - norm.y;

                float3 col = float3(0.1, 0.2, 0.5);
                col = lerp(col, float3(0.8, 0.7, 0.5), smoothstep(-0.2, 0.0, h));
                col = lerp(col, float3(0.2, 0.5, 0.15), smoothstep(0.0, 0.3, h));
                col = lerp(col, float3(0.4, 0.35, 0.3), smoothstep(0.3, 0.8, h) * slope * 3.0);
                col = lerp(col, float3(0.45, 0.4, 0.35), smoothstep(0.6, 1.0, h));
                col = lerp(col, float3(0.9, 0.9, 0.95), smoothstep(1.2, 1.6, h));
                return col;
            }

            fixed4 frag(v2f inp) : SV_Target
            {
                float2 uv = inp.uv * 2.0 - 1.0;
                float t = _Time2;

                float3 ro = float3(t * 2.0, 3.0 + sin(t * 0.3) * 0.5, t * 1.5);
                float3 lookAt = ro + float3(cos(t * 0.1) * 2.0, -0.5, sin(t * 0.1) * 2.0 + 3.0);
                float3 fwd = normalize(lookAt - ro);
                float3 right = normalize(cross(fwd, float3(0, 1, 0)));
                float3 up = cross(right, fwd);
                float3 rd = normalize(fwd + uv.x * right + uv.y * up);

                float sky = max(rd.y, 0.0);
                float3 col = lerp(float3(0.6, 0.75, 0.9), float3(0.3, 0.5, 0.85), sky);
                col = lerp(col, float3(1.0, 0.95, 0.8), pow(max(dot(rd, normalize(float3(0.5, 0.3, 0.8))), 0.0), 32.0));

                float totalDist = 0.0;
                float maxDist = 60.0;
                bool hit = false;
                float3 hitPos = float3(0, 0, 0);

                for (int step = 0; step < 100; step++)
                {
                    float3 p = ro + rd * totalDist;
                    float h = terrain(p.xz);
                    if (p.y < h)
                    {

                        float lo = totalDist - 0.5;
                        float hi = totalDist;
                        for (int bs = 0; bs < 6; bs++)
                        {
                            float mid = (lo + hi) * 0.5;
                            float3 pm = ro + rd * mid;
                            if (pm.y < terrain(pm.xz)) hi = mid;
                            else lo = mid;
                        }
                        hitPos = ro + rd * hi;
                        hit = true;
                        totalDist = hi;
                        break;
                    }

                    totalDist += max(0.1, (p.y - h) * 0.4);
                    if (totalDist > maxDist) break;
                }

                if (hit)
                {

                    float2 e = float2(0.05, 0.0);
                    float3 norm = normalize(float3(
                        terrain(hitPos.xz - e.xy) - terrain(hitPos.xz + e.xy),
                        2.0 * e.x,
                        terrain(hitPos.xz - e.yx) - terrain(hitPos.xz + e.yx)
                    ));

                    float h = terrain(hitPos.xz);
                    float3 matCol = terrainColor(h, norm);

                    float3 light = normalize(float3(0.5, 0.8, 0.3));
                    float diff = max(dot(norm, light), 0.0);
                    float amb = 0.25;

                    float fog = exp(-totalDist * 0.03);

                    float3 terrCol = matCol * (amb + diff * 0.75);
                    col = lerp(col, terrCol, fog);
                }

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
