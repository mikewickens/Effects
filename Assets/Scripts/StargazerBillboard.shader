Shader "Stargazer/BillboardCubes"
{
    Properties
    {
        _MainTex ("Cube Sprite Texture", 2D) = "white" {}
        _Intensity ("Intensity (g_Intensity)", Range(0, 3)) = 1
        _SizeMul ("Size Multiplier", Range(0.1, 3)) = 1
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest Off
        Blend SrcAlpha One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;

            float _Intensity;
            float _SizeMul;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv     : TEXCOORD0;
                fixed4 color  : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
                fixed4 col : COLOR;
            };

            v2f vert (appdata v)
            {
                v2f o;

                float4 clip = UnityObjectToClipPos(v.vertex);

                float2 corner = v.normal.xy;

                float size = v.normal.z * _SizeMul;

                clip.xy += corner * clip.w * size * 0.01;

                o.pos = clip;
                o.uv  = TRANSFORM_TEX(v.uv, _MainTex);
                o.col = v.color;

                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 t = tex2D(_MainTex, i.uv);

                float3 c = t.rgb * _Intensity;

                float3 tint = float3(0.96, 0.98, 1.0);
                float3 outRgb = c * tint;

                float a = (c.r * 0.96 + c.g * 0.98 + (_Intensity * t.b)) * 0.5;

                outRgb *= i.col.rgb;
                a *= i.col.a;

                return fixed4(outRgb, a);
            }
            ENDCG
        }
    }
}
