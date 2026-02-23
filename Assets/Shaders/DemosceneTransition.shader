Shader "Hidden/DemosceneTransition"
{
    Properties
    {
        _MainTex ("Main", 2D) = "white" {}
        _ToTex ("To", 2D) = "black" {}
        _Progress ("Progress", Range(0,1)) = 0
        _Style ("Style", Float) = 0
        _Seed ("Seed", Float) = 1
        _Intensity ("Intensity", Range(0,2)) = 1
    }

    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        ZTest Always ZWrite Off Cull Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _ToTex;
            float4 _MainTex_TexelSize;
            float _Progress, _Style, _Seed, _Intensity;

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            float noise(float2 uv)
            {
                float2 i = floor(uv);
                float2 f = frac(uv);
                float a = hash21(i);
                float b = hash21(i + float2(1,0));
                float c = hash21(i + float2(0,1));
                float d = hash21(i + float2(1,1));
                float2 u = f*f*(3-2*f);
                return lerp(lerp(a,b,u.x), lerp(c,d,u.x), u.y);
            }

            float vignette(float2 uv)
            {
                float2 p = uv * (1.0 - uv);
                return pow(16.0 * p.x * p.y, 0.25);
            }

            float3 sampleRGB(sampler2D tex, float2 uv, float2 shift)
            {
                float r = tex2D(tex, uv + shift).r;
                float g = tex2D(tex, uv).g;
                float b = tex2D(tex, uv - shift).b;
                return float3(r,g,b);
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float p = saturate(_Progress);
                float t = p;

                float style = _Style;

                float vig = vignette(uv);
                float2 centered = uv - 0.5;
                float r = length(centered);

                float scan = 0.04 * sin((uv.y * 900.0) + (p * 30.0));

                float n = noise(uv * (120.0 + _Seed * 7.0) + p * 10.0) - 0.5;

                float3 fromCol = tex2D(_MainTex, uv).rgb;
                float3 toCol = tex2D(_ToTex, uv).rgb;

                if (style < 0.5)
                {
                    float e = t * t * (3 - 2 * t);

                    float burst = exp(-pow((t - 0.5) * 5.0, 2.0)) * 0.012 * _Intensity;
                    float2 ca = centered * (burst / max(r, 0.001));

                    float3 colFrom = sampleRGB(_MainTex, uv, ca);
                    colFrom += (burst * 8.0) * float3(1.0, 0.8, 1.2);
                    colFrom += scan + n * 0.08;
                    colFrom *= lerp(1.0, vig, 0.35);

                    float3 colTo = sampleRGB(_ToTex, uv, ca);
                    colTo += (burst * 8.0) * float3(1.0, 0.8, 1.2);
                    colTo *= lerp(1.0, vig, 0.35);

                    float3 col = lerp(colFrom, colTo, e);
                    return float4(col, 1);
                }

                if (style < 1.5)
                {
                    float e = smoothstep(0,1,t);

                    float warp = sin(e * 3.14159) * 0.18 * _Intensity;
                    float2 dir = centered / max(r, 0.001);
                    float2 uv2 = uv + dir * warp * (1.0 - r);

                    float3 colFrom = tex2D(_MainTex, uv2).rgb;
                    colFrom += scan + n * 0.12;
                    colFrom *= lerp(1.0, vig, 0.5);

                    float blendT = smoothstep(0.35, 0.65, t);
                    float3 col = lerp(colFrom, toCol, blendT);
                    return float4(col, 1);
                }

                if (style < 2.5)
                {
                    float e = t * t * (3 - 2 * t);

                    float slice = floor(uv.y * 60.0);
                    float jitter = (hash21(float2(slice, _Seed)) - 0.5) * 0.06 * _Intensity;
                    float2 uv2 = uv + float2(jitter * sin(t * 50.0 + slice), 0);

                    float thresh = lerp(-0.2, 1.2, e);
                    float edge = smoothstep(thresh - 0.03, thresh + 0.03, uv.x + n * 0.05);

                    float3 colFrom = tex2D(_MainTex, uv2).rgb;
                    colFrom += scan + n * 0.2;

                    float3 col = lerp(colFrom, toCol, edge);
                    return float4(col, 1);
                }

                {
                    float e = t * t * (3 - 2 * t);
                    float iris = smoothstep(e, e + 0.02, r * 1.25);
                    float3 colFrom = tex2D(_MainTex, uv).rgb;
                    colFrom += scan + n * 0.1;
                    colFrom *= lerp(1.0, vig, 0.45);
                    float3 col = lerp(colFrom, toCol, iris);
                    return float4(col, 1);
                }
            }
            ENDCG
        }
    }
}
