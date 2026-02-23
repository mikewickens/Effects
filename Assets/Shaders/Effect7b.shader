Shader "DemoSystem/Effect7b"
{
    Properties
    {
        _Time2 ("Time", Float) = 0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float2 uv : TEXCOORD0; float4 vertex : SV_POSITION; };

            float _Time2;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float3 hsv2rgb(float3 c)
            {
                float3 p = abs(frac(c.xxx + float3(1.0, 2.0/3.0, 1.0/3.0)) * 6.0 - 3.0);
                return c.z * lerp(float3(1,1,1), clamp(p - 1.0, 0.0, 1.0), c.y);
            }

            void getStyleParams(int style, float t,
                out float2 c, out float zoom, out float2 pan)
            {
                if (style == 0)
                {

                    c = float2(-0.7 + 0.15*sin(t*0.3), 0.27 + 0.1*cos(t*0.2));
                    zoom = 2.5 + 0.5*sin(t*0.15);
                    pan = float2(0.1*sin(t*0.1), 0.1*cos(t*0.12));
                }
                else if (style == 1)
                {

                    c = float2(-0.4 + 0.08*sin(t*0.25), 0.6 + 0.05*cos(t*0.3));
                    zoom = 2.0 + 0.8*sin(t*0.1);
                    pan = float2(0.15*cos(t*0.08), 0.1*sin(t*0.09));
                }
                else if (style == 2)
                {

                    c = float2(-0.75 + 0.03*sin(t*0.2), 0.11 + 0.03*cos(t*0.15));
                    zoom = 1.8 + 0.6*sin(t*0.12);
                    pan = float2(-0.1 + 0.05*sin(t*0.07), 0.05*cos(t*0.11));
                }
                else if (style == 3)
                {

                    c = float2(0.285, 0.01 + 0.02*sin(t*0.18));
                    zoom = 2.2 + 0.4*sin(t*0.13);
                    pan = float2(0.08*sin(t*0.09), 0.08*cos(t*0.1));
                }
                else
                {

                    c = float2(-0.12 + 0.05*sin(t*0.22), 0.74 + 0.04*cos(t*0.17));
                    zoom = 2.8 + 0.3*sin(t*0.11);
                    pan = float2(0.12*cos(t*0.06), 0.08*sin(t*0.08));
                }
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time2;
                float2 uv = i.uv - 0.5;
                uv.x *= 1.777;

                float styleT = t * 0.15;
                int style = ((int)floor(styleT)) % 5;
                int nextStyle = (style + 1) % 5;
                float blend = frac(styleT);
                blend = smoothstep(0.8, 1.0, blend);

                float2 c0, c1, pan0, pan1;
                float zoom0, zoom1;
                getStyleParams(style, t, c0, zoom0, pan0);
                getStyleParams(nextStyle, t, c1, zoom1, pan1);

                float2 c   = lerp(c0, c1, blend);
                float zoom  = lerp(zoom0, zoom1, blend);
                float2 pan  = lerp(pan0, pan1, blend);

                float2 z = uv * zoom + pan;
                float iter = 0;
                const float MAX_ITER = 80;

                for (float n = 0; n < MAX_ITER; n++)
                {
                    float x2 = z.x * z.x;
                    float y2 = z.y * z.y;
                    if (x2 + y2 > 4.0) break;
                    z = float2(x2 - y2 + c.x, 2.0 * z.x * z.y + c.y);
                    iter = n;
                }

                float sl = iter - log2(log2(dot(z, z))) + 4.0;
                float t01 = sl / MAX_ITER;

                float hue = frac(t01 * 2.5 + t * 0.06 + style * 0.2);
                float sat = 0.75 + 0.25 * sin(t01 * 6.28);
                float val = (iter >= MAX_ITER - 1) ? 0.03 : (0.35 + 0.65 * t01);

                float3 col = hsv2rgb(float3(hue, sat, val));

                col *= 0.65;

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
