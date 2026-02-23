Shader "DemoSystem/Effect33"
{
    Properties
    {
        _Time2("Time", Float) = 0
        _Contrast("Contrast", Float) = 1.25
        _Saturation("Saturation", Float) = 1.35
        _Exposure("Exposure", Float) = 1.50
        _Seed("Seed", Int) = 1
        _TunnelSpeed("Tunnel Speed", Float) = 1.0
        _CubeScale("Cube Scale", Float) = 0.35
        _CubeDist("Cube Distance", Float) = 3.0
        _MorphSpeed("Morph Speed", Float) = 0.3
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Overlay" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f     { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            float _Time2;
            float _Contrast;
            float _Saturation;
            float _Exposure;
            int   _Seed;
            float _TunnelSpeed;
            float _CubeScale;
            float _CubeDist;
            float _MorphSpeed;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float hash11(float n) { return frac(sin(n) * 43758.5453123); }

            float3 satAdjust(float3 c, float s)
            {
                float l = dot(c, float3(0.2126, 0.7152, 0.0722));
                return lerp(float3(l, l, l), c, s);
            }

            float3 cosinePalette(float3 A, float3 B, float3 C, float3 D, float x)
            {
                return saturate(A + B * cos(6.28318 * (C * x + D)));
            }

            float3 hsv2rgb(float3 c)
            {
                float3 p = abs(frac(c.xxx + float3(1.0, 2.0/3.0, 1.0/3.0)) * 6.0 - 3.0);
                return c.z * lerp(float3(1,1,1), saturate(p - 1.0), c.y);
            }

            float2 tunnelPath(float z)
            {
                return float2(
                    sin(z * 0.18) * 2.8 + sin(z * 0.09) * 1.5 + sin(z * 0.31) * 0.6,
                    cos(z * 0.14) * 1.6 + cos(z * 0.11) * 0.8
                );
            }

            static const float TUNNEL_RADIUS = 6.0;
            static const int   TUNNEL_STEPS  = 200;
            static const float TUNNEL_MAX_DIST = 80.0;

            float3 renderTunnel(float3 ro, float3 rd, float t, out float hitDist)
            {
                float3 col = float3(0, 0, 0);
                hitDist = -1.0;

                float d = 0.3;

                for (int i = 0; i < TUNNEL_STEPS; i++)
                {
                    if (d > TUNNEL_MAX_DIST) break;

                    float3 p = ro + rd * d;
                    float2 pathXY = tunnelPath(p.z);
                    float2 local = p.xy - pathXY;
                    float r = length(local);

                    float sdf = abs(r - TUNNEL_RADIUS);

                    if (sdf > 0.8)
                    {
                        d += max(sdf * 0.7, 0.15);
                        continue;
                    }

                    float wallProx = 1.0 - saturate(sdf / 0.8);
                    wallProx = wallProx * wallProx * wallProx;

                    float ringPhase = p.z * 1.5708 - t * _TunnelSpeed * 0.9425;
                    float ringLine = pow(max(0.0, cos(ringPhase)), 40.0);

                    float angleCos = local.x / max(r, 0.001);

                    float c1 = angleCos;

                    float c5 = c1 * (16.0 * c1 * c1 * c1 * c1 - 20.0 * c1 * c1 + 5.0);

                    float c10 = 2.0 * c5 * c5 - 1.0;

                    float strutLine = pow(max(0.0, c10), 20.0) * 0.5;

                    float wire = saturate(ringLine + strutLine);

                    float baseSurface = 0.08;
                    float intensity = max(wire, baseSurface);

                    float depthFade = exp(-d * 0.032);

                    float angle = atan2(local.y, local.x);
                    float phase = frac(p.z * 0.06 + t * 0.04 + angle * 0.08);
                    float3 wireCol = cosinePalette(
                        float3(0.5, 0.35, 0.65),
                        float3(0.5, 0.45, 0.35),
                        float3(1, 1, 1),
                        float3(0.10, 0.25, 0.55),
                        phase
                    );

                    float3 sample = wireCol * intensity * wallProx * depthFade * 1.6;

                    float stepContrib = max(sdf * 0.7, 0.15);
                    col += sample * stepContrib * 0.4;

                    if (hitDist < 0.0 && wallProx > 0.3)
                        hitDist = d;

                    d += max(sdf * 0.5, 0.12);
                }

                return col;
            }

            float sdRoundBox(float3 p, float boxHalf, float roundR)
            {
                float3 q = abs(p) - boxHalf + roundR;
                return length(max(q, 0.0)) - roundR
                     + min(max(q.x, max(q.y, q.z)), 0.0);
            }

            float3 calcNormal(float3 p, float bh, float rr)
            {
                float2 e = float2(0.001, 0.0);
                return normalize(float3(
                    sdRoundBox(p + e.xyy, bh, rr) - sdRoundBox(p - e.xyy, bh, rr),
                    sdRoundBox(p + e.yxy, bh, rr) - sdRoundBox(p - e.yxy, bh, rr),
                    sdRoundBox(p + e.yyx, bh, rr) - sdRoundBox(p - e.yyx, bh, rr)
                ));
            }

            bool marchShape(float3 ro, float3 rd, float bh, float rr,
                            out float tHit, out float3 nHit, out float3 pHit)
            {
                tHit = 0.0; nHit = 0.0; pHit = 0.0;
                float d = 0.01;
                for (int i = 0; i < 48; i++)
                {
                    float3 p = ro + rd * d;
                    float s = sdRoundBox(p, bh, rr);
                    if (s < 0.0008)
                    {
                        tHit = d;
                        pHit = p;
                        nHit = calcNormal(p, bh, rr);
                        return true;
                    }
                    d += s;
                    if (d > 20.0) break;
                }
                return false;
            }

            void buildRotation(float t, out float3x3 R)
            {
                float ax = t * 0.7, ay = t * 0.9, az = t * 0.6;
                float sx = sin(ax), cx = cos(ax);
                float sy = sin(ay), cy = cos(ay);
                float sz = sin(az), cz = cos(az);
                float3x3 Rx = float3x3(1,0,0, 0,cx,-sx, 0,sx,cx);
                float3x3 Ry = float3x3(cy,0,sy, 0,1,0, -sy,0,cy);
                float3x3 Rz = float3x3(cz,-sz,0, sz,cz,0, 0,0,1);
                R = mul(Rz, mul(Ry, Rx));
            }

            fixed4 frag(v2f inp) : SV_Target
            {
                float2 suv = inp.uv * 2.0 - 1.0;
                suv.x *= _ScreenParams.x / _ScreenParams.y;

                float t = _Time2;
                float flyZ = t * _TunnelSpeed * 2.0;

                float3 camPos = float3(tunnelPath(flyZ), flyZ);
                float lookZ = flyZ + 4.0;
                float3 lookAt = float3(tunnelPath(lookZ), lookZ);
                float3 camFwd = normalize(lookAt - camPos);

                float3 worldUp = float3(sin(t * 0.13) * 0.12, 1.0, 0.0);
                float3 camRight = normalize(cross(camFwd, worldUp));
                float3 camUp = cross(camRight, camFwd);

                float fov = 1.4;
                float3 rd = normalize(suv.x * camRight + suv.y * camUp + fov * camFwd);

                float tunnelHitDist = -1.0;
                float3 tunnelCol = renderTunnel(camPos, rd, t, tunnelHitDist);

                float3 fogCol = cosinePalette(
                    float3(0.04, 0.02, 0.08),
                    float3(0.04, 0.03, 0.06),
                    float3(1,1,1),
                    float3(t * 0.02, 0.1, 0.3),
                    frac(t * 0.01)
                ) * 0.12;
                tunnelCol += fogCol;

                float cubeZ = flyZ + _CubeDist;
                float2 cubePath = tunnelPath(cubeZ);
                float3 shapeCenter = float3(
                    cubePath.x + sin(t * 1.3) * 0.2,
                    cubePath.y + cos(t * 1.1) * 0.15,
                    cubeZ
                );

                float3x3 cubeR;
                buildRotation(t, cubeR);

                float3 roLocal = mul(transpose(cubeR), camPos - shapeCenter);
                float3 rdLocal = mul(transpose(cubeR), rd);

                float morphT = sin(t * _MorphSpeed) * 0.5 + 0.5;
                float roundR = morphT * _CubeScale;

                float shapeTHit;
                float3 shapeNLocal, shapePLocal;
                float3 shapeCol = float3(0,0,0);
                bool shapeHit = marchShape(roLocal, rdLocal, _CubeScale, roundR,
                                           shapeTHit, shapeNLocal, shapePLocal);

                if (shapeHit)
                {

                    float3 nW = mul(cubeR, shapeNLocal);

                    float3 L1 = normalize(float3(-0.4, 0.8, -0.5));
                    float3 L2 = normalize(float3( 0.6,-0.3,  0.7));
                    float3 V  = normalize(-rdLocal);

                    float hue1 = frac(t * 0.10 + dot(shapeNLocal, float3(0.3, 0.5, 0.7)) * 0.25);
                    float hue2 = frac(t * 0.14 + dot(shapePLocal, float3(0.2, 0.3, 0.1)) * 0.4);
                    float3 baseC = hsv2rgb(float3(hue1, 0.80, 1.0));
                    float3 accC  = hsv2rgb(float3(hue2, 0.65, 0.9));

                    float pattern = sin(shapePLocal.x * 6.0 + shapePLocal.y * 4.5
                                      + shapePLocal.z * 7.0 + t * 2.0)
                                  * cos(shapePLocal.y * 5.0 - shapePLocal.z * 3.0 + t * 1.3);
                    float mixF = pattern * 0.5 + 0.5;
                    float3 surfCol = lerp(baseC, accC, mixF * 0.55);

                    float diff1 = max(0.0, dot(shapeNLocal, -L1));
                    float diff2 = max(0.0, dot(shapeNLocal, -L2)) * 0.45;

                    float3 H1 = normalize(-L1 + V);
                    float3 H2 = normalize(-L2 + V);
                    float spec1 = pow(max(0.0, dot(shapeNLocal, H1)), 80.0);
                    float spec2 = pow(max(0.0, dot(shapeNLocal, H2)), 40.0) * 0.35;
                    float3 specCol = float3(1,1,1) * (spec1 + spec2) * 0.75;

                    float fresnel = pow(1.0 - max(0.0, dot(shapeNLocal, V)), 3.0);
                    float3 rimCol = hsv2rgb(float3(frac(hue1 + 0.5), 0.5, 1.0)) * fresnel * 0.55;

                    shapeCol = surfCol * (0.14 + diff1 + diff2) + specCol + rimCol;
                    shapeCol *= exp(-shapeTHit * 0.015);
                    shapeCol = saturate(shapeCol);
                }

                float3 toCube = shapeCenter - camPos;
                float dotFwd = dot(normalize(toCube), rd);
                float halo = pow(saturate(dotFwd), 60.0) * exp(-length(toCube) * 0.05) * 0.35;
                float3 haloCol = cosinePalette(
                    float3(0.5, 0.4, 0.6),
                    float3(0.5, 0.4, 0.3),
                    float3(1, 1, 1),
                    float3(0.0, 0.2, 0.5),
                    frac(t * 0.08)
                );

                float3 col;
                if (shapeHit && (tunnelHitDist < 0.0 || shapeTHit < tunnelHitDist))
                    col = shapeCol + tunnelCol * 0.3 + haloCol * halo;
                else
                    col = tunnelCol + haloCol * halo;

                col = satAdjust(col, _Saturation);
                col *= _Exposure;
                col = pow(saturate(col), 0.9);

                return float4(saturate(col), 1.0);
            }
            ENDCG
        }
    }
}
