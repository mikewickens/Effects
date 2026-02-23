Shader "Hidden/Effect32"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Overlay" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Resolution;
            float _TimeParam;
            float _Frame;
            float _Bean;
            float _BeatEnv;

            float4 _Bg;
            float4 _ColorA;
            float4 _ColorB;

            float _GridSize;
            float _Zoom;
            float _Exposure;

            float _GridSpacing;
            float2 _GridOffset;
            float _HexRotation;
            float _ScaleA;
            float _ScaleB;
            float _ScalePulse;

            float2 rot2(float2 p, float a)
            {
                float s = sin(a), c = cos(a);
                return float2(c*p.x - s*p.y, s*p.x + c*p.y);
            }

            float2 hex_to_pixel(float2 h)
            {
                return float2(1.7320508 * h.x + 0.8660254 * h.y, 1.5 * h.y);
            }

            float2 pixel_to_hex(float2 p)
            {
                float q = (0.57735027 * p.x - 0.3333333 * p.y);
                float r = (0.6666667 * p.y);
                return float2(q, r);
            }

            float3 hex_round(float2 h)
            {
                float x = h.x;
                float z = h.y;
                float y = -x - z;

                float rx = round(x);
                float ry = round(y);
                float rz = round(z);

                float dx = abs(rx - x);
                float dy = abs(ry - y);
                float dz = abs(rz - z);

                if (dx > dy && dx > dz) rx = -ry - rz;
                else if (dy > dz)       ry = -rx - rz;
                else                    rz = -rx - ry;

                return float3(rx, ry, rz);
            }

            float sdHex(float2 p)
            {
                p = abs(p);
                return max(dot(p, float2(0.8660254, 0.5)), p.x) - 1.0;
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float2 p = (uv - 0.5) * float2(_Resolution.x / _Resolution.y, 1.0);

                float zoom = max(0.15, _Zoom);
                p /= zoom;

                float gs = max(6.0, _GridSize);
                float2 gp = p * gs;

                gp /= max(0.1, _GridSpacing);
                gp += _GridOffset;

                float2 h = pixel_to_hex(gp);
                float3 hr = hex_round(h);
                float2 hc = float2(hr.x, hr.z);
                float2 cellCenter = hex_to_pixel(hc);

                float2 lp = gp - cellCenter;

                float parity = fmod(abs(hr.x + hr.z), 2.0);

                float rotDir = (parity > 0.5) ? 1.0 : -1.0;
                lp = rot2(lp, _HexRotation * rotDir);

                float cellScale = (parity > 0.5) ? _ScaleA : _ScaleB;
                cellScale *= _ScalePulse;
                cellScale = max(0.1, cellScale);

                float2 scaledLp = lp / cellScale;

                float d = sdHex(scaledLp) * cellScale;
                float inside = smoothstep(0.02, -0.02, d);

                float border = smoothstep(0.02, 0.0, abs(d));
                float rim = smoothstep(0.08, 0.0, d);
                rim *= (1.0 - inside);

                float2 e = float2(0.002, 0.0);
                float gx2 = sdHex((lp + e.xy) / cellScale) - sdHex((lp - e.xy) / cellScale);
                float gy2 = sdHex((lp + e.yx) / cellScale) - sdHex((lp - e.yx) / cellScale);
                float3 n = normalize(float3(gx2, gy2, 0.08));

                float3 L = normalize(float3(-0.35, 0.55, 0.45));
                float ndl = saturate(dot(n, L));

                float3 baseCol = lerp(_ColorA.rgb, _ColorB.rgb, parity);

                float dpt = saturate(1.0 - (length(scaledLp) * 0.75));
                dpt = dpt * dpt;

                float3 col = _Bg.rgb;

                float3 fill = baseCol * (0.35 + 0.65 * ndl);
                fill *= (0.55 + 0.45 * dpt);

                float3 bevel = baseCol * (0.65 + 0.35 * ndl) * border * 1.6;
                float groove = smoothstep(-0.20, -0.02, d) * smoothstep(0.02, -0.12, d);
                float3 grooveCol = baseCol * 0.25 * groove;

                float beat = saturate(_BeatEnv);
                float3 glow = baseCol * (0.8 + 0.9 * parity);
                glow *= rim * (1.2 + 1.6 * beat);

                col = lerp(col, fill, inside);
                col += bevel * inside;
                col -= grooveCol * inside;
                col += glow;

                col *= _Exposure;

                return float4(col, 1);
            }
            ENDCG
        }
    }
}
