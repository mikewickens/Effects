Shader "Holoplay/Lightfield" {
    Properties {
        _MainTex ("Texture", 2D) = "white" {}
        _JugglerTex ("Juggler Frames", 2DArray) = "" {}
        _AspectRatio ("Aspect Ratio", Float) = 1.777778
        _Fade ("Fade", Float) = 0
        _ExternalTime ("Time", Float) = 0
        _FloorShininess ("Floor Shininess", Float) = 160
        _FloorSpecStrength ("Floor Spec Strength", Float) = 1.6
        _FloorReflStrength ("Floor Refl Strength", Float) = 0.9
        _FloorReflFadeDist ("Floor Refl Fade Dist", Float) = 12.0
        _FloorColor1 ("Floor Color 1", Color) = (1.0, 0.95, 0.0, 1.0)
        _FloorColor2 ("Floor Color 2", Color) = (0.15, 0.8, 0.1, 1.0)
        _FloorPlasma ("Floor Plasma", Float) = 0
        _FloorPlasmaSpeed ("Floor Plasma Speed", Float) = 1.0
        _FloorPlasmaScale ("Floor Plasma Scale", Float) = 2.0
        _FloorColorCycle ("Floor Color Cycle", Float) = 0
        _FloorColorCycleSpeed ("Floor Color Cycle Speed", Float) = 0.5
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        LOD 200

        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 5.0

            #include "UnityCG.cginc"

            struct PerfectSphere {
                float3 position;
                float radius;
                int material;
            };

            struct appdata {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float3 rayDir : TEXCOORD1;
            };

            sampler2D _MainTex;
            UNITY_DECLARE_TEX2DARRAY(_JugglerTex);

            StructuredBuffer<PerfectSphere> _SphereArray;

            float4x4 _CameraTransform;
            float4x4 _GlobeRotations[3];
            float3 _LightPosition;

            float _AspectRatio;
            float _Fade;
            float _ExternalTime;
            float _FocusDistance;
            float _Adjust;
            float _Adjust2;
            float _Adjust3;
            float _Adjust4;
            int _GlassSpheres;
            int _CubeGlobes;
            int _ReflectiveFloor;
            int _2D;
            float _FloorShininess;
            float _FloorSpecStrength;
            float _FloorReflStrength;
            float _FloorReflFadeDist;
            float4 _FloorColor1;
            float4 _FloorColor2;
            float _FloorPlasma;
            float _FloorPlasmaSpeed;
            float _FloorPlasmaScale;
            float _FloorColorCycle;
            float _FloorColorCycleSpeed;

            sampler2D _SkyText;
            float _SkyTextVertPos;
            float _SkyTextDebug;
            sampler2D _ScrollerTex;
            float _ScrollerEnabled;

            sampler2D _TopText;
            float _TopTextVertPos;
            float _TopTextEnabled;
            sampler2D _BotText;
            float _BotTextVertPos;
            float _BotTextEnabled;

            static const float PI = 3.14159265359;
            static const float FLOOR_Y = -0.4755597;
            static const int NUM_SPHERES = 83;

            static const float3 COLORS[6] = {
                float3(0.9, 0.1, 0.05),
                float3(0.9, 0.7, 0.65),
                float3(0.7, 0.5, 0.45),
                float3(0.1, 0.15, 0.5),
                float3(0.7, 0.8, 0.95),
                float3(0.55, 0.05, 0.02)
            };

            static const float SHININESS[6] = { 48.0, 24.0, 20.0, 64.0, 96.0, 48.0 };
            static const float SPECULAR_STRENGTH[6] = { 0.5, 0.35, 0.25, 0.6, 0.8, 0.5 };

            v2f vert (appdata v) {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;

                float2 ndc = v.uv * 2.0 - 1.0;
                float fov = 0.75;
                float3 localRay = normalize(float3(ndc.x * fov * _AspectRatio, ndc.y * fov, 1.0));
                o.rayDir = mul((float3x3)_CameraTransform, localRay);

                return o;
            }

            float2 intersectSphere(float3 ro, float3 rd, float3 center, float radius) {
                float3 oc = ro - center;
                float b = dot(oc, rd);
                float c = dot(oc, oc) - radius * radius;
                float h = b * b - c;
                if (h < 0.0) return float2(-1.0, -1.0);
                h = sqrt(h);
                return float2(-b - h, -b + h);
            }

            float intersectFloor(float3 ro, float3 rd) {
                if (abs(rd.y) < 0.0001) return -1.0;
                float t = (FLOOR_Y - ro.y) / rd.y;
                return t > 0.0 ? t : -1.0;
            }

            float smin(float a, float b, float k) {
                float h = saturate(0.5 + 0.5*(a-b)/k);
                return lerp(a, b, h) - k*h*(1.0-h);
            }

            float sdCapsule(float3 p, float3 a, float3 b, float r) {
                float3 ab = b - a;
                float t2 = saturate(dot(p - a, ab) / dot(ab, ab));
                return length(p - a - ab * t2) - r;
            }

            float sdRoundBox(float3 p, float3 b, float r) {
                float3 q = abs(p) - b;
                return length(max(q, 0.0)) + min(max(q.x, max(q.y, q.z)), 0.0) - r;
            }

            float sdClub(float3 p) {

                float3 bp = p - float3(0, 0.07, 0);
                bp.y /= 2.2;
                bp.xz /= 0.85;
                float body = length(bp) - 0.038;
                body *= 0.85;

                float handle = sdCapsule(p, float3(0, -0.10, 0), float3(0, 0.02, 0), 0.006);

                float knob = length(p - float3(0, -0.11, 0)) - 0.010;

                float topCap = length(p - float3(0, 0.135, 0)) - 0.009;

                float d = smin(body, handle, 0.008);
                d = smin(d, knob, 0.004);
                d = smin(d, topCap, 0.005);
                return d;
            }

            float intersectRoundBox(float3 ro, float3 rd, float3 center, float radius, int globeIdx, out float3 outNormal) {
                float3x3 rot    = (float3x3)_GlobeRotations[globeIdx];
                float3x3 rotInv = transpose(rot);
                float3 localRo  = mul(rotInv, ro - center);
                float3 localRd  = normalize(mul(rotInv, rd));

                float3 halfExt = float3(0.045, 0.045, 0.045);
                float bevel    = 0.005;

                float boundRadius = 1.732 * 0.045 + 0.005;

                float3 oc = localRo;
                float bDot = dot(oc, localRd);
                float cDot = dot(oc, oc) - boundRadius * boundRadius;
                float disc = bDot * bDot - cDot;
                if (disc < 0.0) { outNormal = float3(0,1,0); return -1.0; }
                disc = sqrt(disc);
                float tStart = max(-bDot - disc, 0.001);
                float tEnd   = -bDot + disc;
                if (tEnd < 0.0) { outNormal = float3(0,1,0); return -1.0; }

                float t = tStart;
                for (int step = 0; step < 48; step++) {
                    float3 p = localRo + localRd * t;
                    float d  = sdRoundBox(p, halfExt, bevel);
                    if (d < 0.0002) {

                        float2 e = float2(0.0002, 0.0);
                        float3 n = normalize(float3(
                            sdRoundBox(p + e.xyy, halfExt, bevel) - sdRoundBox(p - e.xyy, halfExt, bevel),
                            sdRoundBox(p + e.yxy, halfExt, bevel) - sdRoundBox(p - e.yxy, halfExt, bevel),
                            sdRoundBox(p + e.yyx, halfExt, bevel) - sdRoundBox(p - e.yyx, halfExt, bevel)
                        ));
                        outNormal = normalize(mul(rot, n));

                        float3 worldHit = center + mul(rot, p);
                        return length(worldHit - ro);
                    }
                    t += d;
                    if (t > tEnd) break;
                }
                outNormal = float3(0,1,0);
                return -1.0;
            }

            float intersectClub(float3 ro, float3 rd, float3 center, float radius, int globeIdx, out float3 outNormal) {
                float3x3 rot    = (float3x3)_GlobeRotations[globeIdx];
                float3x3 rotInv = transpose(rot);
                float3 localRo  = mul(rotInv, ro - center);
                float3 localRd  = normalize(mul(rotInv, rd));

                float boundRadius = 0.12;
                float3 oc = localRo;
                float bDot = dot(oc, localRd);
                float cDot = dot(oc, oc) - boundRadius * boundRadius;
                float disc = bDot * bDot - cDot;
                if (disc < 0.0) { outNormal = float3(0,1,0); return -1.0; }
                disc = sqrt(disc);
                float tStart = max(-bDot - disc, 0.001);
                float tEnd   = -bDot + disc;
                if (tEnd < 0.0) { outNormal = float3(0,1,0); return -1.0; }

                float t = tStart;
                for (int step = 0; step < 64; step++) {
                    float3 p = localRo + localRd * t;
                    float d  = sdClub(p);
                    if (d < 0.0002) {
                        float2 e = float2(0.0003, 0.0);
                        float3 n = normalize(float3(
                            sdClub(p + e.xyy) - sdClub(p - e.xyy),
                            sdClub(p + e.yxy) - sdClub(p - e.yxy),
                            sdClub(p + e.yyx) - sdClub(p - e.yyx)
                        ));
                        outNormal = normalize(mul(rot, n));
                        float3 worldHit = center + mul(rot, p);
                        return length(worldHit - ro);
                    }
                    t += d;
                    if (t > tEnd) break;
                }
                outNormal = float3(0,1,0);
                return -1.0;
            }

            float hash11(float n) { return frac(sin(n) * 43758.5453123); }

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

            float3 floorPlasma(float3 pos)
            {
                float2 uv = pos.xz * _FloorPlasmaScale;
                float t = _ExternalTime * _FloorPlasmaSpeed;

                float tileSeed = floor(pos.x) * 17.0 + floor(pos.z) * 31.0;
                float a = 2.2 + hash11(tileSeed + 1.0) * 3.5;
                float b = 2.0 + hash11(tileSeed + 2.0) * 3.8;
                float c = 1.8 + hash11(tileSeed + 3.0) * 3.2;
                float d = 2.5 + hash11(tileSeed + 4.0) * 4.0;

                float2 p = uv * (2.4 + hash11(tileSeed + 8.0) * 2.2);
                float warp = 0.35 + hash11(tileSeed + 9.0) * 0.75;
                p += float2(
                        sin(p.y * 1.2 + t * 0.8),
                        cos(p.x * 1.1 - t * 0.7)
                     ) * warp;

                float v = plasmaCore(p, t + hash11(tileSeed + 10.0) * 10.0, a, b, c, d);
                float x = v * 0.5 + 0.5;
                int pid = (int)abs(fmod(tileSeed, 6.0));
                float3 col = palette(pid, x);
                return col;
            }

            static const float3 _CyclePairA[4] = {
                float3(0.0, 0.8, 0.0),
                float3(0.0, 0.0, 0.0),
                float3(0.9, 0.1, 0.1),
                float3(0.15, 0.25, 0.9)
            };
            static const float3 _CyclePairB[4] = {
                float3(1.0, 0.9, 0.0),
                float3(1.0, 1.0, 1.0),
                float3(1.0, 1.0, 1.0),
                float3(1.0, 1.0, 1.0)
            };

            float3 floorCycleColor() {
                float cycleDur = 2.0;
                float totalDur = 4.0 * cycleDur;
                float t = fmod(_ExternalTime * _FloorColorCycleSpeed, totalDur);
                int idx = (int)floor(t / cycleDur);
                int next = (idx + 1) % 4;
                float blend = frac(t / cycleDur);
                float fade = saturate(blend * cycleDur / 0.4 - (cycleDur - 0.4) / 0.4);
                fade = fade * fade * (3.0 - 2.0 * fade);
                float3 colA = lerp(_CyclePairA[idx], _CyclePairA[next], fade);
                float3 colB = lerp(_CyclePairB[idx], _CyclePairB[next], fade);

                float chromaA = max(colA.r, max(colA.g, colA.b)) - min(colA.r, min(colA.g, colA.b));
                float chromaB = max(colB.r, max(colB.g, colB.b)) - min(colB.r, min(colB.g, colB.b));
                return (chromaA >= chromaB) ? colA : colB;
            }

            float3 floorColor(float3 pos) {
                int ix = (int)floor(pos.x * 2.0);
                int iz = (int)floor(pos.z * 2.0);
                int checker = abs((ix + iz) % 2);
                float3 baseCol = checker == 0 ? _FloorColor1.rgb : _FloorColor2.rgb;

                if (_FloorPlasma > 0.5) return floorPlasma(pos);

                if (_FloorColorCycle > 0.5)
                {
                    float cycleDur = 2.0;
                    float totalDur = 4.0 * cycleDur;
                    float t = fmod(_ExternalTime * _FloorColorCycleSpeed, totalDur);
                    int idx = (int)floor(t / cycleDur);
                    int next = (idx + 1) % 4;
                    float blend = frac(t / cycleDur);

                    float fade = saturate(blend * cycleDur / 0.4 - (cycleDur - 0.4) / 0.4);
                    fade = fade * fade * (3.0 - 2.0 * fade);

                    float3 colA = lerp(_CyclePairA[idx], _CyclePairA[next], fade);
                    float3 colB = lerp(_CyclePairB[idx], _CyclePairB[next], fade);
                    baseCol = checker == 0 ? colA : colB;
                }

                return baseCol;
            }

            float3 calcLighting(float3 pos, float3 normal, float3 baseColor, float3 viewDir, int mat) {
                float3 lightDir = normalize(_LightPosition - pos);

                float diff = max(dot(normal, lightDir), 0.0);

                float3 halfDir = normalize(lightDir + viewDir);
                float shininess = SHININESS[clamp(mat, 0, 5)];
                float specStrength = SPECULAR_STRENGTH[clamp(mat, 0, 5)];
                float spec = pow(max(dot(normal, halfDir), 0.0), shininess);

                float3 ambient = float3(0.2, 0.22, 0.28);

                float3 diffuseLight = baseColor * (ambient + diff * 0.7);
                float3 specLight = float3(1,1,1) * spec * specStrength;

                return diffuseLight + specLight;
            }

            int effectiveShape() {
                if (_CubeGlobes >= 1 && _CubeGlobes <= 2) return _CubeGlobes;
                if (_CubeGlobes == 3) {
                    float cycleDur = 2.0;
                    float totalDur = 4.0 * cycleDur;
                    float superDur = totalDur * 3.0;
                    float t = fmod(_ExternalTime * _FloorColorCycleSpeed, superDur);
                    return (int)floor(t / totalDur);
                }
                return 0;
            }

            bool traceRay(float3 ro, float3 rd, out float t, out float3 normal, out int material, out int sphereIdx) {
                t = 1e10;
                material = -1;
                sphereIdx = -1;
                int shape = effectiveShape();

                for (int i = 0; i < NUM_SPHERES; i++) {
                    PerfectSphere s = _SphereArray[i];
                    if (s.radius <= 0.0) continue;

                    if (shape > 0 && s.material == 4) {
                        int gIdx = clamp(i - (NUM_SPHERES - 3), 0, 2);
                        float3 shapeN;
                        float shapeT;
                        if (shape == 1) {
                            shapeT = intersectRoundBox(ro, rd, s.position, s.radius, gIdx, shapeN);
                        } else {
                            shapeT = intersectClub(ro, rd, s.position, s.radius, gIdx, shapeN);
                        }
                        if (shapeT > 0.001 && shapeT < t) {
                            t = shapeT;
                            normal = shapeN;
                            material = s.material;
                            sphereIdx = i;
                        }
                        continue;
                    }

                    float2 hit = intersectSphere(ro, rd, s.position, s.radius);
                    if (hit.x > 0.001 && hit.x < t) {
                        t = hit.x;
                        float3 hitPos = ro + rd * t;
                        normal = normalize(hitPos - s.position);
                        material = s.material;
                        sphereIdx = i;
                    }
                }

                return material >= 0;
            }

            bool traceRay(float3 ro, float3 rd, out float t, out float3 normal, out int material) {
                int dummy;
                return traceRay(ro, rd, t, normal, material, dummy);
            }

            fixed4 frag (v2f i) : SV_Target {
                float3 ro = _CameraTransform._m03_m13_m23;
                float3 rd = normalize(i.rayDir);

                float skyGradient = saturate(rd.y * 0.5 + 0.5);
                float3 finalColor = lerp(float3(0.75, 0.78, 0.88), float3(0.6, 0.65, 0.9), skyGradient);

                {
                    float2 skyUV = i.uv;

                    float bandHeight = 0.12;
                    float bandCenter = _SkyTextVertPos;
                    float bandY = (skyUV.y - (bandCenter - bandHeight * 0.5)) / bandHeight;
                    float2 textUV = float2(skyUV.x, bandY);
                    float4 textSample = tex2D(_SkyText, textUV);

                    float bandFade = smoothstep(0.0, 0.15, bandY) * smoothstep(1.0, 0.85, bandY);

                    float skyMask = smoothstep(0.0, 0.1, rd.y);

                    float textMask = max(textSample.r, max(textSample.g, textSample.b));
                    float textAlpha = max(textSample.a, textMask);
                    if (_SkyTextDebug > 0.5)
                    {
                        finalColor = textSample.rgb;
                    }
                    else
                    {
                        float textBlend = textAlpha * bandFade * skyMask;
                        finalColor = lerp(finalColor, textSample.rgb, textBlend);
                    }
                }

                if (_TopTextEnabled > 0.5)
                {
                    float topBandH = 0.10;
                    float topCenter = _TopTextVertPos;
                    float topY = (i.uv.y - (topCenter - topBandH * 0.5)) / topBandH;
                    if (topY >= 0.0 && topY <= 1.0)
                    {
                        float2 topUV = float2(i.uv.x, topY);
                        float4 topSample = tex2D(_TopText, topUV);
                        float topMask = max(topSample.r, max(topSample.g, topSample.b));
                        float topAlpha = max(topSample.a, topMask);
                        float topFade = smoothstep(0.0, 0.15, topY) * smoothstep(1.0, 0.85, topY);
                        finalColor = lerp(finalColor, topSample.rgb, topAlpha * topFade);
                    }
                }

                float t;
                float3 normal;
                int material;
                int sphereIdx;

                if (traceRay(ro, rd, t, normal, material, sphereIdx)) {
                    float3 hitPos = ro + rd * t;
                    float3 baseColor = COLORS[clamp(material, 0, 5)];

                    if (material == 4) {

                        int globeIdx = clamp(sphereIdx - (NUM_SPHERES - 3), 0, 2);

                        if (_CubeGlobes == 2 || (effectiveShape() == 2)) {

                            float3x3 rotInvC = transpose((float3x3)_GlobeRotations[globeIdx]);
                            float3 localP = mul(rotInvC, hitPos - _SphereArray[sphereIdx].position);
                            float ly = localP.y;

                            float3 clubCol;
                            if (_FloorColorCycle > 0.5) {
                                clubCol = floorCycleColor();
                            } else if (_FloorPlasma > 0.5) {

                                clubCol = floorPlasma(float3(0, 0, 0));
                                clubCol = clubCol / max(0.01, max(clubCol.r, max(clubCol.g, clubCol.b)));
                            } else {
                                clubCol = _FloorColor1.rgb;
                            }

                            bool isKnob = (ly < -0.068) || (ly > 0.088);
                            bool isBand = abs(ly - 0.008) < 0.006;
                            float3 surfCol;
                            if (isKnob || isBand) surfCol = float3(0.95, 0.95, 0.95);
                            else if (ly < 0.008) surfCol = lerp(clubCol, float3(1,1,1), 0.5);
                            else surfCol = clubCol;

                            float3 lightDir = normalize(_LightPosition - hitPos);
                            float diff = max(dot(normal, lightDir), 0.0);
                            float3 halfDir = normalize(lightDir - rd);
                            float spec = pow(max(dot(normal, halfDir), 0.0), 48.0);
                            baseColor = surfCol * (0.25 + diff * 0.75) + float3(1,1,1) * spec * 0.45;
                            finalColor = baseColor;
                        }
                        else if (_GlassSpheres == 1) {

                            float ior = 2.0 / 3.0;
                            float cosi = dot(-rd, normal);
                            float sin2t = ior * ior * (1.0 - cosi * cosi);

                            float3 refractDir;
                            if (sin2t > 1.0) {

                                refractDir = reflect(rd, normal);
                            } else {
                                refractDir = ior * rd + (ior * cosi - sqrt(1.0 - sin2t)) * normal;
                                refractDir = normalize(refractDir);
                            }

                            float3 envColor = lerp(float3(0.75, 0.78, 0.88), float3(0.6, 0.65, 0.9),
                                                   saturate(refractDir.y * 0.5 + 0.5));

                            float floorT = intersectFloor(hitPos - normal * 0.002, refractDir);
                            if (floorT > 0.0 && floorT < 20.0) {
                                float3 floorPos = hitPos + refractDir * floorT;
                                float3 fc = floorColor(floorPos);
                                float3 floorLightDir = normalize(_LightPosition - floorPos);
                                float floorDiff = max(dot(float3(0,1,0), floorLightDir), 0.0);
                                envColor = fc * (0.6 + floorDiff * 0.4);
                            }

                            float refrT;
                            float3 refrN;
                            int refrMat;
                            if (traceRay(hitPos - normal * 0.002, refractDir, refrT, refrN, refrMat)) {
                                float3 refrPos = hitPos + refractDir * refrT;
                                float3 refrColor = COLORS[clamp(refrMat, 0, 5)];
                                float3 refrLightDir = normalize(_LightPosition - refrPos);
                                float refrDiff = max(dot(refrN, refrLightDir), 0.0);
                                envColor = refrColor * (0.35 + refrDiff * 0.65);
                            }

                            float fresnel = pow(1.0 - abs(cosi), 4.0);
                            float3 reflDir = reflect(rd, normal);
                            float reflSkyGrad = reflDir.y * 0.5 + 0.5;
                            float3 reflColor = lerp(float3(0.65, 0.7, 0.85), float3(0.5, 0.55, 0.85), reflSkyGrad);

                            baseColor = lerp(envColor, reflColor, fresnel * 0.6);

                            float3 lightDir = normalize(_LightPosition - hitPos);
                            float3 halfDir = normalize(lightDir - rd);
                            float spec = pow(max(dot(normal, halfDir), 0.0), 80.0);
                            baseColor += float3(1,1,1) * spec * 0.7;

                            finalColor = baseColor;
                        }
                        else if (_GlassSpheres == 2) {

                            float3 rotNormal = mul((float3x3)_GlobeRotations[globeIdx], normal);

                            float theta = acos(clamp(rotNormal.y, -1.0, 1.0));
                            float phi = atan2(rotNormal.z, rotNormal.x);

                            float u = frac(theta * 4.0 / PI);
                            float v = frac(phi * 4.0 / (2.0 * PI) + 0.5);
                            int checker = (int)(step(0.5, u) + step(0.5, v)) % 2;

                            float3 patternColor;
                            if (checker == 0) {
                                patternColor = float3(1.0, 0.0, 0.0);
                            } else {
                                patternColor = float3(1.0, 1.0, 1.0);
                            }

                            float3 lightDir = normalize(_LightPosition - hitPos);
                            float diff = max(dot(normal, lightDir), 0.0);
                            float3 halfDir = normalize(lightDir - rd);
                            float spec = pow(max(dot(normal, halfDir), 0.0), 2.5) * 0.9 + 0.1;

                            baseColor = patternColor * (0.3 + diff * 0.7) + float3(1,1,1) * spec * 0.15;
                            finalColor = baseColor;
                        }
                        else {

                            float3 reflDir = reflect(rd, normal);

                            float skyGrad = reflDir.y * 0.5 + 0.5;
                            float3 envColor = lerp(float3(0.65, 0.7, 0.85), float3(0.5, 0.55, 0.85), skyGrad);

                            float floorT = intersectFloor(hitPos + normal * 0.001, reflDir);
                            if (floorT > 0.0 && floorT < 20.0) {
                                float3 floorPos = hitPos + reflDir * floorT;
                                envColor = floorColor(floorPos);
                            }

                            float reflT;
                            float3 reflN;
                            int reflMat;
                            if (traceRay(hitPos + normal * 0.001, reflDir, reflT, reflN, reflMat)) {
                                float3 reflPos = hitPos + reflDir * reflT;
                                float3 reflColor = COLORS[clamp(reflMat, 0, 5)];
                                float3 reflLightDir = normalize(_LightPosition - reflPos);
                                float reflDiff = max(dot(reflN, reflLightDir), 0.0);
                                envColor = reflColor * (0.35 + reflDiff * 0.65);
                            }

                            envColor = lerp(envColor, float3(0.4, 0.5, 0.8), 0.15);

                            float fresnel = pow(1.0 - abs(dot(normal, -rd)), 3.0);
                            baseColor = lerp(envColor, float3(0.9, 0.95, 1.0), fresnel * 0.5);

                            float3 lightDir = normalize(_LightPosition - hitPos);
                            float3 halfDir = normalize(lightDir - rd);
                            float spec = pow(max(dot(normal, halfDir), 0.0), 80.0);
                            baseColor += float3(1,1,1) * spec * 0.9;

                            finalColor = baseColor;
                        }
                    }
                    else {
                        finalColor = calcLighting(hitPos, normal, baseColor, -rd, material);
                    }

                    float3 shadowRo = hitPos + normal * 0.001;
                    float3 lightDir = normalize(_LightPosition - hitPos);
                    float shadowT;
                    float3 shadowN;
                    int shadowMat;
                    if (traceRay(shadowRo, lightDir, shadowT, shadowN, shadowMat)) {
                        finalColor *= 0.5;
                    }
                }
                else {

                    float floorT = intersectFloor(ro, rd);
                    if (floorT > 0.0 && floorT < 50.0) {
                        float3 floorPos = ro + rd * floorT;
                        float3 floorN = float3(0, 1, 0);
                        float3 baseFloor = floorColor(floorPos);

                        float3 lightDir = normalize(_LightPosition - floorPos);
                        float3 viewDir = normalize(-rd);

                        float diff = max(dot(floorN, lightDir), 0.0);
                        float3 diffuseColor = baseFloor * (0.45 + diff * 0.55);

                        float3 R = reflect(-lightDir, floorN);
                        float spec = pow(saturate(dot(R, viewDir)), _FloorShininess);
                        float3 specColor = float3(1, 1, 1) * spec * _FloorSpecStrength;

                        float3 mirrorDir = reflect(rd, floorN);
                        float reflT;
                        float3 reflN;
                        int reflMat;
                        float3 reflColor = float3(0, 0, 0);
                        bool hasRefl = traceRay(floorPos + floorN * 0.001, mirrorDir, reflT, reflN, reflMat);
                        if (hasRefl) {
                            float3 reflPos = floorPos + mirrorDir * reflT;
                            reflColor = COLORS[clamp(reflMat, 0, 5)];
                            reflColor = calcLighting(reflPos, reflN, reflColor, -mirrorDir, reflMat);
                        }

                        float fresnel = pow(1.0 - saturate(dot(floorN, viewDir)), 5.0);
                        float distFromOrigin = length(floorPos.xz);
                        float reflFade = saturate(1.0 - distFromOrigin / _FloorReflFadeDist);
                        reflFade = reflFade * reflFade;
                        float reflAmount = hasRefl ? fresnel * reflFade * _FloorReflStrength : 0.0;

                        finalColor = diffuseColor + reflColor * reflAmount + specColor;

                        float3 shadowRo = floorPos + floorN * 0.001;
                        float3 shadowLightDir = normalize(_LightPosition - floorPos);
                        float shadowT;
                        float3 shadowN;
                        int shadowMat;
                        if (traceRay(shadowRo, shadowLightDir, shadowT, shadowN, shadowMat)) {

                            float3 shadowDiffuse = diffuseColor * 0.35 + reflColor * reflAmount * 0.8 + specColor * 0.5;
                            finalColor = shadowDiffuse;
                        }

                        finalColor = saturate(finalColor);
                    }
                }

                if (_ScrollerEnabled > 0.5)
                {

                    float stripHeight = 0.25;
                    float stripBottom = 0.10;
                    float stripTop    = stripBottom + stripHeight;
                    float sy = (i.uv.y - stripBottom) / stripHeight;
                    if (sy >= 0.0 && sy <= 1.0)
                    {
                        float2 scrollUV = float2(i.uv.x, sy);
                        float4 scroller = tex2D(_ScrollerTex, scrollUV);
                        finalColor = lerp(finalColor, scroller.rgb, scroller.a);
                    }
                }

                if (_BotTextEnabled > 0.5)
                {
                    float botBandH = 0.10;
                    float botCenter = _BotTextVertPos;
                    float botY = (i.uv.y - (botCenter - botBandH * 0.5)) / botBandH;
                    if (botY >= 0.0 && botY <= 1.0)
                    {
                        float2 botUV = float2(i.uv.x, botY);
                        float4 botSample = tex2D(_BotText, botUV);
                        float botMask = max(botSample.r, max(botSample.g, botSample.b));
                        float botAlpha = max(botSample.a, botMask);
                        float botFade = smoothstep(0.0, 0.15, botY) * smoothstep(1.0, 0.85, botY);
                        finalColor = lerp(finalColor, botSample.rgb, botAlpha * botFade);
                    }
                }

                return float4(finalColor, 1.0);
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
