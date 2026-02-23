Shader "DemoSystem/Effect28"
{
    Properties
    {
        _Time2("Time2", Float) = 0
        _Contrast("Contrast", Float) = 1.25
        _Saturation("Saturation", Float) = 1.35
        _Exposure("Exposure", Float) = 1.45
        _Seed("Seed", Int) = 1

        _TwoCubes("Two Cubes", Float) = 0
        _CubeSeparation("Cube Separation", Float) = 1.35
        _SecondCubeMix("Second Cube Mix", Float) = 0.9

        _PlasmaBG("Plasma BG", Float) = 1
        _BGIntensity("BG Intensity", Float) = 0.25
        _BGScale("BG Scale", Float) = 1.2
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

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
            };

            float _Time2;
            float _Contrast;
            float _Saturation;
            float _Exposure;
            int   _Seed;

            float _TwoCubes;
            float _CubeSeparation;
            float _SecondCubeMix;

            float _PlasmaBG;
            float _BGIntensity;
            float _BGScale;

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

            float plasmaCore(float2 p, float t, float a, float b, float c, float d)
            {
                float v = 0;
                v += sin(p.x * a + t * 1.2);
                v += sin(p.y * b - t * 1.35);
                v += sin((p.x + p.y) * c + t * 0.9);
                v += sin(sqrt(dot(p, p)) * d - t * 1.1);
                return v * 0.25;
            }

            float3 cosinePalette(float3 A, float3 B, float3 C, float3 D, float x)
            {
                return saturate(A + B * cos(6.28318 * (C * x + D)));
            }

            float3 palette(int id, float x)
            {
                x = frac(x);
                if (id == 0) return cosinePalette(float3(0.55,0.35,0.75), float3(0.45,0.45,0.25), float3(1,1,1), float3(0.00,0.15,0.35), x);
                if (id == 1) return cosinePalette(float3(0.45,0.55,0.65), float3(0.55,0.35,0.30), float3(1,1,1), float3(0.10,0.35,0.00), x);
                if (id == 2) return cosinePalette(float3(0.60,0.45,0.25), float3(0.40,0.45,0.60), float3(1,1,1), float3(0.20,0.05,0.00), x);
                if (id == 3) return cosinePalette(float3(0.40,0.55,0.40), float3(0.60,0.35,0.55), float3(1,1,1), float3(0.35,0.10,0.25), x);
                if (id == 4) return cosinePalette(float3(0.55,0.50,0.35), float3(0.45,0.50,0.65), float3(1,1,1), float3(0.65,0.10,0.05), x);
                return            cosinePalette(float3(0.50,0.50,0.55), float3(0.50,0.35,0.45), float3(1,1,1), float3(0.15,0.25,0.65), x);
            }

            bool rayBox(float3 ro, float3 rd, float3 C, out float tHit, out float3 nHit, out float3 pHit)
            {
                float3 bmin = C + float3(-1,-1,-1);
                float3 bmax = C + float3( 1, 1, 1);

                float3 inv = 1.0 / rd;
                float3 t0 = (bmin - ro) * inv;
                float3 t1 = (bmax - ro) * inv;

                float3 tmin3 = min(t0, t1);
                float3 tmax3 = max(t0, t1);

                float tmin = max(max(tmin3.x, tmin3.y), tmin3.z);
                float tmax = min(min(tmax3.x, tmax3.y), tmax3.z);

                if (tmax < 0 || tmin > tmax) { tHit = 0; nHit = 0; pHit = 0; return false; }

                tHit = (tmin > 0) ? tmin : tmax;
                pHit = ro + rd * tHit;

                float3 n = 0;
                float eps = 1e-4;

                if (abs(pHit.x - bmin.x) < eps) n = float3(-1,0,0);
                else if (abs(pHit.x - bmax.x) < eps) n = float3( 1,0,0);
                else if (abs(pHit.y - bmin.y) < eps) n = float3(0,-1,0);
                else if (abs(pHit.y - bmax.y) < eps) n = float3(0, 1,0);
                else if (abs(pHit.z - bmin.z) < eps) n = float3(0,0,-1);
                else if (abs(pHit.z - bmax.z) < eps) n = float3(0,0, 1);

                nHit = n;
                return true;
            }

            int faceIdFromNormal(float3 n)
            {
                if (n.x >  0.5) return 0;
                if (n.x < -0.5) return 1;
                if (n.y >  0.5) return 2;
                if (n.y < -0.5) return 3;
                if (n.z >  0.5) return 4;
                return 5;
            }

            float2 uvForFace(int fid, float3 pLocal)
            {
                if (fid == 0) return float2( pLocal.z,  pLocal.y);
                if (fid == 1) return float2(-pLocal.z,  pLocal.y);
                if (fid == 2) return float2( pLocal.x, -pLocal.z);
                if (fid == 3) return float2( pLocal.x,  pLocal.z);
                if (fid == 4) return float2( pLocal.x,  pLocal.y);
                return            float2(-pLocal.x,  pLocal.y);
            }

            float3 shadeFacePlasma(float2 uv, int fid, float t, float seedAdd)
            {
                float s = (float)fid + (float)_Seed * 7.13 + seedAdd;

                float a = 2.2 + hash11(s + 1.0) * 3.5;
                float b = 2.0 + hash11(s + 2.0) * 3.8;
                float c = 1.8 + hash11(s + 3.0) * 3.2;
                float d = 2.5 + hash11(s + 4.0) * 4.0;

                float2 p = uv * (2.4 + hash11(s + 8.0) * 2.2);
                float warp = 0.35 + hash11(s + 9.0) * 0.75;
                p += float2(
                        sin(p.y * (1.2 + 0.1 * fid) + t * (0.8 + 0.06 * fid)),
                        cos(p.x * (1.1 + 0.08 * fid) - t * (0.7 + 0.05 * fid))
                     ) * warp;

                float v = plasmaCore(p, t + hash11(s + 10.0) * 10.0, a, b, c, d);
                float x = v * 0.5 + 0.5;

                x = frac(x + 0.10 * sin(t * (1.2 + 0.15 * fid) + p.x * 2.0 + p.y * 1.3));

                float3 col = palette(fid, x);

                col = satAdjust(col, _Saturation);
                col = pow(saturate(col), 1.0 / max(0.001, _Contrast));
                return saturate(col);
            }

            float3 plasmaBackground(float2 suv, float t)
{
    float2 p = suv * _BGScale;

    float v = 0;
    v += sin(p.x * 2.2 + t * 0.9);
    v += sin(p.y * 2.6 - t * 1.1);
    v += sin((p.x + p.y) * 1.9 + t * 0.7);
    v += sin(sqrt(dot(p,p)) * 3.2 - t * 0.8);
    v *= 0.25;

    float x = v * 0.5 + 0.5;

    float3 col =
        0.6 +
        0.6 * cos(6.28318 * (x + float3(0.0, 0.33, 0.67)));

    col *= _BGIntensity * 2.2;

    float vign = smoothstep(1.6, 0.1, length(suv));
    col *= vign;

    return saturate(col);
}

            void buildRotation(float t, out float3x3 R)
            {
                float ax = t * 0.7;
                float ay = t * 0.9;
                float az = t * 0.6;

                float sx = sin(ax), cx = cos(ax);
                float sy = sin(ay), cy = cos(ay);
                float sz = sin(az), cz = cos(az);

                float3x3 Rx = float3x3(1,0,0,  0,cx,-sx,  0,sx,cx);
                float3x3 Ry = float3x3(cy,0,sy,  0,1,0,  -sy,0,cy);
                float3x3 Rz = float3x3(cz,-sz,0,  sz,cz,0,  0,0,1);

                R = mul(Rz, mul(Ry, Rx));
            }

            float3 shadeCube(float3 roL, float3 rdL, float3x3 R, float3 cubeCenter, float t, float seedAdd,
                             out bool hitAny, out float hitT)
            {
                hitAny = false;
                hitT = 1e9;

                float tHit; float3 nHit; float3 pHit;
                if (!rayBox(roL, rdL, cubeCenter, tHit, nHit, pHit))
                    return 0;

                hitAny = true;
                hitT = tHit;

                float3 pLocal = pHit - cubeCenter;

                int fid = faceIdFromNormal(nHit);
                float2 fuv = uvForFace(fid, pLocal);

                float3 plasma = shadeFacePlasma(fuv, fid, t, seedAdd);

                float3 nV = mul(R, nHit);
                float3 lightDir = normalize(float3(-0.4, 0.6, -0.7));

                float ndl = saturate(dot(nV, -lightDir));
                float shade = 0.78 + ndl * 0.22;

                float3 V = normalize(-(mul(R, pHit) - float3(0,0,-3.2)));
                float3 H = normalize((-lightDir) + V);
                float spec = pow(saturate(dot(nV, H)), 96.0) * 0.75;

                float3 col = plasma * shade + spec;

                float edge = max(max(abs(pLocal.x), abs(pLocal.y)), abs(pLocal.z));
                float edgeFade = smoothstep(0.90, 1.0, edge);
                col *= (1.0 - edgeFade * 0.12);

                return saturate(col);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 suv = i.uv * 2.0 - 1.0;
                suv.x *= _ScreenParams.x / _ScreenParams.y;

                float3 ro = float3(0, 0, -3.2);
                float3 rd = normalize(float3(suv, 1.6));

                float t = _Time2;

                float3x3 R;
                buildRotation(t, R);

                float3 roL = mul(transpose(R), ro);
                float3 rdL = mul(transpose(R), rd);

                float3 bg = 0;
                if (_PlasmaBG > 0.5)
                    bg = plasmaBackground(suv, t);

                bool hit1; float t1;
                float3 col1 = shadeCube(roL, rdL, R, float3(0,0,0), t, 0.0, hit1, t1);

                bool hit2; float t2;
                float3 col2 = 0;
                if (_TwoCubes > 0.5)
                    col2 = shadeCube(roL, rdL, R, float3(_CubeSeparation, 0, 0), t, 19.7, hit2, t2);

                bool anyHit = hit1 || hit2;
                float3 col = 0;

                if (!anyHit)
                {
                    col = bg;
                }
                else
                {

                    if (hit1 && (!hit2 || t1 <= t2)) col = col1;
                    else col = col2;

                    if (_TwoCubes > 0.5 && hit1 && hit2)
                    {
                        float3 other = (t1 <= t2) ? col2 : col1;
                        col = saturate(col + other * _SecondCubeMix * 0.35);
                    }

                    col = saturate(col + bg * 0.35);
                }

                col *= _Exposure;
                col = pow(saturate(col), 0.9);

                return float4(saturate(col), 1);
            }
            ENDCG
        }
    }
}
