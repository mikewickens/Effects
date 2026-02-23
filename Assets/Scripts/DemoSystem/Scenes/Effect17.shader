Shader "DemoSystem/Effect17"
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
            struct v2f     { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            #define NUM_EXPLOSIONS 5
            #define NUM_PARTICLES 50

            float hash(float n)
            {
                return frac(sin(n) * 43758.5453);
            }

            float3 hsv2rgb(float3 c)
            {
                float4 K = float4(1.0, 2.0/3.0, 1.0/3.0, 3.0);
                float3 p = abs(frac(c.xxx + K.xyz) * 6.0 - K.www);
                return c.z * lerp(K.xxx, saturate(p - K.xxx), c.y);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv * 2.0 - 1.0;
                float3 col = float3(0, 0, 0);

                for (int e = 0; e < NUM_EXPLOSIONS; e++)
                {
                    float explosionOffset = (float)e * 2.7;
                    float explosionTime = fmod(_Time2 + explosionOffset, 4.0);

                    float ex = hash((float)e * 127.1) * 1.6 - 0.8;
                    float ey = hash((float)e * 269.5) * 0.8 + 0.2;
                    float2 center = float2(ex, ey);

                    float hue = hash((float)e * 37.0 + floor((_Time2 + explosionOffset) / 4.0) * 13.0);

                    if (explosionTime < 1.0)
                    {
                        float riseY = explosionTime * (ey + 1.0) - 1.0;
                        float2 rocketPos = float2(ex, riseY);
                        float d = length(uv - rocketPos);
                        float trail = exp(-d * 30.0) * (1.0 - explosionTime);
                        col += float3(1.0, 0.8, 0.4) * trail;

                        for (int s = 0; s < 8; s++)
                        {
                            float sparkT = explosionTime - (float)s * 0.02;
                            if (sparkT > 0.0)
                            {
                                float sparkY = sparkT * (ey + 1.0) - 1.0;
                                float sparkX = ex + (hash((float)s * 73.0) - 0.5) * 0.05;
                                float sd = length(uv - float2(sparkX, sparkY));
                                col += float3(1.0, 0.6, 0.2) * exp(-sd * 50.0) * (1.0 - sparkT) * 0.3;
                            }
                        }
                    }

                    else if (explosionTime < 3.5)
                    {
                        float t2 = explosionTime - 1.0;
                        float fade = 1.0 - t2 / 2.5;
                        fade = fade * fade;

                        for (int p = 0; p < NUM_PARTICLES; p++)
                        {
                            float angle = hash((float)p * 127.0 + (float)e * 311.0) * 6.28318;
                            float speed = hash((float)p * 233.0 + (float)e * 419.0) * 0.4 + 0.2;

                            float2 vel = float2(cos(angle), sin(angle)) * speed;
                            vel.y -= t2 * 0.15;

                            float2 particlePos = center + vel * t2;
                            float d = length(uv - particlePos);

                            float brightness = exp(-d * 40.0) * fade;
                            float pHue = hue + hash((float)p * 47.0) * 0.1;
                            col += hsv2rgb(float3(pHue, 0.8, 1.0)) * brightness;
                        }
                    }
                }

                float stars = 0.0;
                for (int si = 0; si < 30; si++)
                {
                    float2 starPos = float2(hash((float)si * 123.0), hash((float)si * 456.0)) * 2.0 - 1.0;
                    float d = length(uv - starPos);
                    float twinkle = sin(_Time2 * (2.0 + hash((float)si) * 3.0) + (float)si) * 0.5 + 0.5;
                    stars += exp(-d * 200.0) * twinkle * 0.5;
                }
                col += float3(stars, stars, stars);

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
