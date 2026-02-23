Shader "Hidden/Effect31"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Frame ("Frame", Float) = 0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Frame;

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

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv  = v.uv;
                return o;
            }

            float2 remap(float2 vUv, float frame)
            {
                float2 pos;

                if (frame < 3991.0)
                {
                    pos = vUv;
                }
                else if (frame < 4100.0)
                {
                    pos = frac(vUv * 2.0);
                }
                else if (frame < 4265.0)
                {
                    pos = abs(vUv - 0.5);
                }
                else if (frame < 4320.0)
                {
                    pos = 0.5 + abs(vUv - 0.5);
                }
                else if (frame < 4343.0)
                {
                    pos = vUv;
                }
                else if (frame < 4360.0)
                {
                    pos = 0.25 + fmod(vUv, 0.5);
                }
                else if (frame < 4382.0)
                {
                    pos = 0.5 + abs(vUv - 0.5);
                }
                else if (frame < 4407.0)
                {
                    pos = 0.5 + abs(vUv - 0.5) / 2.0;
                }
                else if (frame < 4435.0)
                {
                    float2 inner = frac(vUv * 2.0);
                    pos = 0.5 + abs(inner - 0.5) / 2.0;
                }
                else if (frame < 4540.0)
                {
                    pos = 0.5 + abs(vUv - 0.5) / 1.5;
                }
                else
                {

                    pos = 0.5 + abs(vUv - 0.5) / 1.5;
                }

                return pos;
            }

            half4 frag(v2f i) : SV_Target
            {
                float2 pos = remap(i.uv, _Frame);
                return tex2D(_MainTex, pos);
            }
            ENDHLSL
        }
    }
}
