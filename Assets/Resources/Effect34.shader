Shader "DemoSystem/Effect34" {
    Properties {
        _MainTex ("Texture", 2D) = "white" {}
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
            StructuredBuffer<PerfectSphere> _SphereArray;

            float4x4 _CameraTransform;
            float4x4 _GlobeRotations[3];

            float _AspectRatio;
            float _CameraFov;
            float _Fade;
            float _ExternalTime;

            float3 _Light0Pos;
            float3 _Light0Color;
            float3 _Light1Pos;
            float3 _Light1Color;
            float3 _Light2Pos;
            float3 _Light2Color;

            float3 _Light0Right;
            float3 _Light0Up;
            float3 _Light1Right;
            float3 _Light1Up;
            float2 _PanelSize;

            float4 _FloorColor1;
            float4 _FloorColor2;
            float _FloorMetallic;
            float _FloorRoughness;

            int _GlassSpheres;

            static const float PI = 3.14159265359;
            static const float FLOOR_Y = -0.4755597;
            static const int NUM_SPHERES = 83;

            static const float3 COLORS[6] = {
                float3(0.85, 0.08, 0.04),
                float3(0.82, 0.62, 0.56),
                float3(0.65, 0.45, 0.38),
                float3(0.08, 0.12, 0.45),
                float3(0.90, 0.92, 0.95),
                float3(0.50, 0.04, 0.02)
            };

            static const float ROUGHNESS[6]  = { 0.30, 0.55, 0.65, 0.20, 0.05, 0.35 };
            static const float METALLIC[6]   = { 0.10, 0.02, 0.02, 0.30, 0.95, 0.10 };

            v2f vert(appdata v) {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                float2 ndc = v.uv * 2.0 - 1.0;
                float fov = tan(radians(_CameraFov * 0.5));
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

            float intersectRect(float3 ro, float3 rd, float3 center, float3 normal,
                                float3 right, float3 up, float2 halfSize) {
                float denom = dot(normal, rd);
                if (abs(denom) < 0.0001) return -1.0;
                float t = dot(center - ro, normal) / denom;
                if (t < 0.001) return -1.0;
                float3 p = ro + rd * t - center;
                float u = dot(p, right);
                float v = dot(p, up);
                if (abs(u) <= halfSize.x && abs(v) <= halfSize.y) return t;
                return -1.0;
            }

            float3 floorColor(float3 pos) {

                float scale = 2.0;
                int ix = (int)floor(pos.x * scale);
                int iz = (int)floor(pos.z * scale);
                int checker = abs((ix + iz) % 2);
                return checker == 0 ? _FloorColor1.rgb : _FloorColor2.rgb;
            }

            float D_GGX(float NdotH, float roughness) {
                float a = roughness * roughness;
                float a2 = a * a;
                float d = NdotH * NdotH * (a2 - 1.0) + 1.0;
                return a2 / (PI * d * d + 0.0001);
            }

            float G_SchlickGGX(float NdotV, float roughness) {
                float r = roughness + 1.0;
                float k = (r * r) / 8.0;
                return NdotV / (NdotV * (1.0 - k) + k + 0.0001);
            }

            float G_Smith(float NdotV, float NdotL, float roughness) {
                return G_SchlickGGX(NdotV, roughness) * G_SchlickGGX(NdotL, roughness);
            }

            float3 F_Schlick(float cosTheta, float3 F0) {
                return F0 + (1.0 - F0) * pow(saturate(1.0 - cosTheta), 5.0);
            }

            float3 calcPBRLight(float3 pos, float3 N, float3 V, float3 baseColor,
                                float metallic, float roughness,
                                float3 lightPos, float3 lightColor) {
                float3 L = normalize(lightPos - pos);
                float3 H = normalize(V + L);

                float NdotL = max(dot(N, L), 0.0);
                float NdotV = max(dot(N, V), 0.001);
                float NdotH = max(dot(N, H), 0.0);
                float HdotV = max(dot(H, V), 0.0);

                if (NdotL <= 0.0) return float3(0, 0, 0);

                float dist = length(lightPos - pos);
                float atten = 1.0 / (1.0 + dist * dist * 0.3);

                float3 F0 = lerp(float3(0.04, 0.04, 0.04), baseColor, metallic);

                float D = D_GGX(NdotH, roughness);
                float G = G_Smith(NdotV, NdotL, roughness);
                float3 F = F_Schlick(HdotV, F0);

                float3 specular = (D * G * F) / (4.0 * NdotV * NdotL + 0.001);

                float3 kD = (1.0 - F) * (1.0 - metallic);
                float3 diffuse = kD * baseColor / PI;

                return (diffuse + specular) * lightColor * atten * NdotL;
            }

            bool traceRay(float3 ro, float3 rd, out float t, out float3 normal,
                          out int material, out int sphereIdx) {
                t = 1e10;
                material = -1;
                sphereIdx = -1;

                for (int i = 0; i < NUM_SPHERES; i++) {
                    PerfectSphere s = _SphereArray[i];
                    if (s.radius <= 0.0) continue;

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

            float traceShadow(float3 origin, float3 lightPos) {
                float3 dir = normalize(lightPos - origin);
                float lightDist = length(lightPos - origin);
                float t;
                float3 n;
                int mat;
                if (traceRay(origin, dir, t, n, mat)) {
                    if (t < lightDist) return 0.15;
                }
                return 1.0;
            }

            fixed4 frag(v2f i) : SV_Target {
                float3 ro = _CameraTransform._m03_m13_m23;
                float3 rd = normalize(i.rayDir);

                float skyGrad = saturate(rd.y * 0.5 + 0.5);
                float3 finalColor = lerp(float3(0.012, 0.010, 0.018),
                                         float3(0.005, 0.005, 0.012), skyGrad);

                float3 light0Normal = normalize(cross(_Light0Right, _Light0Up));
                float tPanel0 = intersectRect(ro, rd, _Light0Pos, light0Normal,
                                              normalize(_Light0Right), normalize(_Light0Up), _PanelSize);

                float3 light1Normal = normalize(cross(_Light1Right, _Light1Up));
                float tPanel1 = intersectRect(ro, rd, _Light1Pos, light1Normal,
                                              normalize(_Light1Right), normalize(_Light1Up), _PanelSize);

                float panelT = 1e10;
                float3 panelColor = float3(0, 0, 0);
                if (tPanel0 > 0.0 && tPanel0 < panelT) {
                    panelT = tPanel0;

                    float3 p = ro + rd * tPanel0 - _Light0Pos;
                    float u = dot(p, normalize(_Light0Right)) / _PanelSize.x;
                    float v = dot(p, normalize(_Light0Up)) / _PanelSize.y;
                    float edge = (1.0 - u * u) * (1.0 - v * v);
                    edge = saturate(edge * 2.0);
                    panelColor = _Light0Color * (3.0 + 7.0 * edge);
                }
                if (tPanel1 > 0.0 && tPanel1 < panelT) {
                    panelT = tPanel1;
                    float3 p = ro + rd * tPanel1 - _Light1Pos;
                    float u = dot(p, normalize(_Light1Right)) / _PanelSize.x;
                    float v = dot(p, normalize(_Light1Up)) / _PanelSize.y;
                    float edge = (1.0 - u * u) * (1.0 - v * v);
                    edge = saturate(edge * 2.0);
                    panelColor = _Light1Color * (3.0 + 7.0 * edge);
                }

                float t;
                float3 normal;
                int material;
                int sphereIdx;

                if (traceRay(ro, rd, t, normal, material, sphereIdx)) {
                    float3 hitPos = ro + rd * t;
                    float3 V = normalize(-rd);
                    float3 baseColor = COLORS[clamp(material, 0, 5)];
                    float roughness = ROUGHNESS[clamp(material, 0, 5)];
                    float metallic = METALLIC[clamp(material, 0, 5)];

                    if (material == 4) {
                        int globeIdx = clamp(sphereIdx - (NUM_SPHERES - 3), 0, 2);

                        if (_GlassSpheres == 1) {

                            float ior = 2.0 / 3.0;
                            float cosi = dot(-rd, normal);
                            float sin2t = ior * ior * (1.0 - cosi * cosi);
                            float3 refractDir;
                            if (sin2t > 1.0) {
                                refractDir = reflect(rd, normal);
                            } else {
                                refractDir = normalize(ior * rd + (ior * cosi - sqrt(1.0 - sin2t)) * normal);
                            }

                            float3 envColor = float3(0.01, 0.01, 0.02);

                            float refrT; float3 refrN; int refrMat;
                            if (traceRay(hitPos - normal * 0.002, refractDir, refrT, refrN, refrMat)) {
                                float3 refrPos = hitPos + refractDir * refrT;
                                float3 refrColor = COLORS[clamp(refrMat, 0, 5)];

                                float3 refrLit = float3(0, 0, 0);
                                refrLit += calcPBRLight(refrPos, refrN, normalize(-refractDir), refrColor,
                                                        0.0, 0.5, _Light0Pos, _Light0Color);
                                refrLit += calcPBRLight(refrPos, refrN, normalize(-refractDir), refrColor,
                                                        0.0, 0.5, _Light1Pos, _Light1Color);
                                refrLit += calcPBRLight(refrPos, refrN, normalize(-refractDir), refrColor,
                                                        0.0, 0.5, _Light2Pos, _Light2Color);
                                envColor = refrLit;
                            }

                            float floorT = intersectFloor(hitPos - normal * 0.002, refractDir);
                            if (floorT > 0.0 && floorT < 20.0 && (refrT <= 0 || floorT < refrT)) {
                                float3 floorPos = hitPos + refractDir * floorT;
                                float3 fc = floorColor(floorPos);
                                float3 floorLit = float3(0, 0, 0);
                                floorLit += calcPBRLight(floorPos, float3(0,1,0), normalize(-refractDir),
                                                         fc, _FloorMetallic, _FloorRoughness,
                                                         _Light0Pos, _Light0Color);
                                floorLit += calcPBRLight(floorPos, float3(0,1,0), normalize(-refractDir),
                                                         fc, _FloorMetallic, _FloorRoughness,
                                                         _Light1Pos, _Light1Color);
                                floorLit += calcPBRLight(floorPos, float3(0,1,0), normalize(-refractDir),
                                                         fc, _FloorMetallic, _FloorRoughness,
                                                         _Light2Pos, _Light2Color);
                                envColor = floorLit;
                            }

                            float fresnel = pow(1.0 - abs(cosi), 4.0);
                            float3 reflDir = reflect(rd, normal);
                            float3 reflEnv = float3(0.01, 0.01, 0.02);

                            float reflT; float3 reflN; int reflMat;
                            if (traceRay(hitPos + normal * 0.001, reflDir, reflT, reflN, reflMat)) {
                                float3 reflPos = hitPos + reflDir * reflT;
                                float3 reflColor = COLORS[clamp(reflMat, 0, 5)];
                                reflEnv = float3(0, 0, 0);
                                reflEnv += calcPBRLight(reflPos, reflN, -reflDir, reflColor,
                                                        0.0, 0.5, _Light0Pos, _Light0Color);
                                reflEnv += calcPBRLight(reflPos, reflN, -reflDir, reflColor,
                                                        0.0, 0.5, _Light1Pos, _Light1Color);
                                reflEnv += calcPBRLight(reflPos, reflN, -reflDir, reflColor,
                                                        0.0, 0.5, _Light2Pos, _Light2Color);
                            }

                            baseColor = lerp(envColor, reflEnv, fresnel * 0.6);

                            [unroll] for (int li = 0; li < 3; li++) {
                                float3 lp = li == 0 ? _Light0Pos : (li == 1 ? _Light1Pos : _Light2Pos);
                                float3 lc = li == 0 ? _Light0Color : (li == 1 ? _Light1Color : _Light2Color);
                                float3 lDir = normalize(lp - hitPos);
                                float3 hDir = normalize(lDir + V);
                                float spec = pow(max(dot(normal, hDir), 0.0), 120.0);
                                baseColor += lc * spec * 0.9;
                            }
                            finalColor = baseColor;
                        }
                        else {

                            float3 reflDir = reflect(rd, normal);
                            float3 envColor = float3(0.01, 0.01, 0.02);

                            float reflT; float3 reflN; int reflMat;
                            if (traceRay(hitPos + normal * 0.001, reflDir, reflT, reflN, reflMat)) {
                                float3 reflPos = hitPos + reflDir * reflT;
                                float3 reflColor = COLORS[clamp(reflMat, 0, 5)];
                                envColor = float3(0, 0, 0);
                                envColor += calcPBRLight(reflPos, reflN, -reflDir, reflColor,
                                                         METALLIC[clamp(reflMat, 0, 5)],
                                                         ROUGHNESS[clamp(reflMat, 0, 5)],
                                                         _Light0Pos, _Light0Color);
                                envColor += calcPBRLight(reflPos, reflN, -reflDir, reflColor,
                                                         METALLIC[clamp(reflMat, 0, 5)],
                                                         ROUGHNESS[clamp(reflMat, 0, 5)],
                                                         _Light1Pos, _Light1Color);
                                envColor += calcPBRLight(reflPos, reflN, -reflDir, reflColor,
                                                         METALLIC[clamp(reflMat, 0, 5)],
                                                         ROUGHNESS[clamp(reflMat, 0, 5)],
                                                         _Light2Pos, _Light2Color);
                            }

                            float floorT = intersectFloor(hitPos + normal * 0.001, reflDir);
                            if (floorT > 0.0 && floorT < 20.0 && (reflT <= 0 || floorT < reflT)) {
                                float3 floorPos = hitPos + reflDir * floorT;
                                float3 fc = floorColor(floorPos);
                                envColor = float3(0, 0, 0);
                                envColor += calcPBRLight(floorPos, float3(0,1,0), -reflDir,
                                                         fc, _FloorMetallic, _FloorRoughness,
                                                         _Light0Pos, _Light0Color);
                                envColor += calcPBRLight(floorPos, float3(0,1,0), -reflDir,
                                                         fc, _FloorMetallic, _FloorRoughness,
                                                         _Light1Pos, _Light1Color);
                                envColor += calcPBRLight(floorPos, float3(0,1,0), -reflDir,
                                                         fc, _FloorMetallic, _FloorRoughness,
                                                         _Light2Pos, _Light2Color);
                            }

                            float refPanel0 = intersectRect(hitPos + normal * 0.001, reflDir,
                                _Light0Pos, light0Normal, normalize(_Light0Right), normalize(_Light0Up), _PanelSize);
                            float refPanel1 = intersectRect(hitPos + normal * 0.001, reflDir,
                                _Light1Pos, light1Normal, normalize(_Light1Right), normalize(_Light1Up), _PanelSize);
                            float minRefPanel = 1e10;
                            if (refPanel0 > 0.0 && refPanel0 < minRefPanel) {
                                minRefPanel = refPanel0;
                                envColor = _Light0Color * 5.0;
                            }
                            if (refPanel1 > 0.0 && refPanel1 < minRefPanel) {
                                minRefPanel = refPanel1;
                                envColor = _Light1Color * 5.0;
                            }

                            float fresnel = pow(1.0 - abs(dot(normal, V)), 3.0);
                            baseColor = lerp(envColor, float3(0.95, 0.95, 1.0), fresnel * 0.4);

                            [unroll] for (int lli = 0; lli < 3; lli++) {
                                float3 lp = lli == 0 ? _Light0Pos : (lli == 1 ? _Light1Pos : _Light2Pos);
                                float3 lc = lli == 0 ? _Light0Color : (lli == 1 ? _Light1Color : _Light2Color);
                                float3 lDir = normalize(lp - hitPos);
                                float3 hDir = normalize(lDir + V);
                                float spec = pow(max(dot(normal, hDir), 0.0), 160.0);
                                baseColor += lc * spec * 1.2;
                            }
                            finalColor = baseColor;
                        }
                    }
                    else {

                        float3 ambient = float3(0.015, 0.013, 0.022);
                        float3 lit = baseColor * ambient;

                        float3 shadowOrigin = hitPos + normal * 0.002;

                        float shadow0 = traceShadow(shadowOrigin, _Light0Pos);
                        lit += calcPBRLight(hitPos, normal, V, baseColor, metallic, roughness,
                                           _Light0Pos, _Light0Color) * shadow0;

                        float shadow1 = traceShadow(shadowOrigin, _Light1Pos);
                        lit += calcPBRLight(hitPos, normal, V, baseColor, metallic, roughness,
                                           _Light1Pos, _Light1Color) * shadow1;

                        float shadow2 = traceShadow(shadowOrigin, _Light2Pos);
                        lit += calcPBRLight(hitPos, normal, V, baseColor, metallic, roughness,
                                           _Light2Pos, _Light2Color) * shadow2;

                        float rim = pow(1.0 - saturate(dot(normal, V)), 4.0);
                        float3 rimColor = (_Light0Color + _Light1Color) * 0.15;
                        lit += rimColor * rim;

                        finalColor = lit;
                    }

                    if (panelT < t) {
                        finalColor = panelColor;
                    }
                }
                else if (panelT < 1e9) {

                    finalColor = panelColor;
                }

                float floorT = intersectFloor(ro, rd);
                if (floorT > 0.0 && floorT < 50.0 && (t >= 1e10 || floorT < t) && floorT < panelT) {
                    float3 floorPos = ro + rd * floorT;
                    float3 floorN = float3(0, 1, 0);
                    float3 V = normalize(-rd);
                    float3 baseFloor = floorColor(floorPos);

                    float3 shadowOrigin = floorPos + floorN * 0.002;

                    float3 floorLit = baseFloor * float3(0.01, 0.008, 0.014);

                    float s0 = traceShadow(shadowOrigin, _Light0Pos);
                    floorLit += calcPBRLight(floorPos, floorN, V, baseFloor,
                                             _FloorMetallic, _FloorRoughness,
                                             _Light0Pos, _Light0Color) * s0;
                    float s1 = traceShadow(shadowOrigin, _Light1Pos);
                    floorLit += calcPBRLight(floorPos, floorN, V, baseFloor,
                                             _FloorMetallic, _FloorRoughness,
                                             _Light1Pos, _Light1Color) * s1;
                    float s2 = traceShadow(shadowOrigin, _Light2Pos);
                    floorLit += calcPBRLight(floorPos, floorN, V, baseFloor,
                                             _FloorMetallic, _FloorRoughness,
                                             _Light2Pos, _Light2Color) * s2;

                    float3 mirrorDir = reflect(rd, floorN);
                    float3 reflColor = float3(0, 0, 0);
                    bool hasRefl = false;

                    float reflT; float3 reflN; int reflMat;
                    if (traceRay(shadowOrigin, mirrorDir, reflT, reflN, reflMat)) {
                        float3 reflPos = floorPos + mirrorDir * reflT;
                        float3 rc = COLORS[clamp(reflMat, 0, 5)];
                        reflColor = float3(0, 0, 0);
                        reflColor += calcPBRLight(reflPos, reflN, -mirrorDir, rc,
                                                   METALLIC[clamp(reflMat, 0, 5)],
                                                   ROUGHNESS[clamp(reflMat, 0, 5)],
                                                   _Light0Pos, _Light0Color);
                        reflColor += calcPBRLight(reflPos, reflN, -mirrorDir, rc,
                                                   METALLIC[clamp(reflMat, 0, 5)],
                                                   ROUGHNESS[clamp(reflMat, 0, 5)],
                                                   _Light1Pos, _Light1Color);
                        reflColor += calcPBRLight(reflPos, reflN, -mirrorDir, rc,
                                                   METALLIC[clamp(reflMat, 0, 5)],
                                                   ROUGHNESS[clamp(reflMat, 0, 5)],
                                                   _Light2Pos, _Light2Color);
                        hasRefl = true;
                    }

                    float refP0 = intersectRect(shadowOrigin, mirrorDir,
                        _Light0Pos, light0Normal, normalize(_Light0Right), normalize(_Light0Up), _PanelSize);
                    float refP1 = intersectRect(shadowOrigin, mirrorDir,
                        _Light1Pos, light1Normal, normalize(_Light1Right), normalize(_Light1Up), _PanelSize);

                    float minFloorRefPanel = 1e10;
                    if (refP0 > 0.0 && refP0 < minFloorRefPanel && (!hasRefl || refP0 < reflT)) {
                        minFloorRefPanel = refP0;
                        reflColor = _Light0Color * 4.0;
                        hasRefl = true;
                    }
                    if (refP1 > 0.0 && refP1 < minFloorRefPanel && (!hasRefl || refP1 < reflT)) {
                        minFloorRefPanel = refP1;
                        reflColor = _Light1Color * 4.0;
                        hasRefl = true;
                    }

                    float fresnel = pow(1.0 - saturate(dot(floorN, V)), 5.0);
                    float distFade = saturate(1.0 - length(floorPos.xz) / 12.0);
                    distFade *= distFade;
                    float reflAmount = hasRefl ? saturate(fresnel * 0.5 + _FloorMetallic) * distFade * 0.9 : 0.0;

                    finalColor = floorLit + reflColor * reflAmount;
                }

                finalColor = finalColor / (finalColor + 0.5);
                finalColor = pow(max(finalColor, 0.0), 0.9);

                finalColor = lerp(finalColor, float3(0, 0, 0), _Fade);

                return float4(finalColor, 1.0);
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
