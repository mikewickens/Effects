Shader "DemoSystem/Effect21"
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
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float sdIcosahedron(float3 p, float r)
            {
                const float PHI = 1.618033988;
                float3 n1 = normalize(float3(PHI, 1.0, 0.0));
                float d = 0.0;
                float3 ap = abs(p);
                d = max(d, dot(ap, n1.xyz));
                d = max(d, dot(ap, n1.zxy));
                d = max(d, dot(ap, n1.yzx));
                return d - r;
            }

            float checker(float2 uv)
            {
                float2 grid = floor(uv * 4.0);
                return frac((grid.x + grid.y) * 0.5) * 2.0;
            }

            float3x3 rotY3(float a) { float c=cos(a), s=sin(a); return float3x3(c,0,s, 0,1,0, -s,0,c); }
            float3x3 rotX3(float a) { float c=cos(a), s=sin(a); return float3x3(1,0,0, 0,c,-s, 0,s,c); }

            fixed4 frag(v2f inp) : SV_Target
            {
                float2 uv = inp.uv * 2.0 - 1.0;
                uv.x *= 1.777;
                float t = _Time2;
                float3 ro = float3(0, 2.5, 5.5);
                float3 rd = normalize(float3(uv.x, uv.y - 0.2, -1.5));
                float3 col = float3(0, 0, 0);

                float floorYp = -1.2;
                if (rd.y < 0.0)
                {
                    float tFloor = (floorYp - ro.y) / rd.y;
                    float3 fp = ro + rd * tFloor;
                    float ch = checker(fp.xz);
                    float3 floorCol = lerp(float3(0.2, 0.2, 0.22), float3(0.4, 0.4, 0.45), ch);
                    float fade = 1.0 - saturate(length(fp.xz) * 0.15);
                    col = floorCol * fade;
                }

                float outerYpos = abs(sin(t * 1.3)) * 2.0 + floorYp + 1.6;
                float3 gc1 = float3(0, outerYpos, 0);
                float3 rp1 = ro + rd * max(0.0, dot(gc1 - ro, rd)) - gc1;
                float3x3 rot1 = mul(rotY3(t * 0.5), rotX3(t * 0.35));
                rp1 = mul(rot1, rp1);
                float d1 = sdIcosahedron(rp1, 1.0);
                if (d1 < 0.5)
                {
                    float shade = 0.6 + 0.4 * saturate(-d1 * 3.0);
                    float fv = frac(rp1.x * 2.1 + rp1.y * 1.7 + rp1.z * 3.3) * 0.2;
                    float3 gc = float3(0.9, 0.15, 0.1) * (shade + fv);
                    float alpha = smoothstep(0.5, -0.1, d1) * 0.7;
                    col = lerp(col, gc, alpha);
                }

                float innerYpos = abs(sin(t * 1.1 + 0.8)) * 1.5 + floorYp + 0.8;
                float3 gc2 = float3(0, innerYpos, 0);
                float3 rp2 = ro + rd * max(0.0, dot(gc2 - ro, rd)) - gc2;
                float3x3 rot2 = mul(rotY3(-t * 0.6), rotX3(-t * 0.45));
                rp2 = mul(rot2, rp2);
                float d2 = sdIcosahedron(rp2, 0.55);
                if (d2 < 0.4)
                {
                    float shade = 0.6 + 0.4 * saturate(-d2 * 4.0);
                    float fv2 = frac(rp2.x * 2.1 + rp2.y * 1.7 + rp2.z * 3.3) * 0.2;
                    float3 gc3 = float3(0.35, 0.4, 0.9) * (shade + fv2);
                    float alpha = smoothstep(0.4, -0.1, d2) * 0.75;
                    col = lerp(col, gc3, alpha);
                }

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
