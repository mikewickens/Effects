Shader "Hidden/DemoLayerBlend"
{
    Properties
    {
        _BaseTex ("Base", 2D) = "black" {}
        _LayerTex ("Layer", 2D) = "black" {}
        _KeyThreshold ("Key Threshold", Range(0, 0.2)) = 0.03
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            ZTest Always Cull Off ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _BaseTex;
            sampler2D _LayerTex;
            float _KeyThreshold;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 baseCol = tex2D(_BaseTex, i.uv);
                fixed4 layerCol = tex2D(_LayerTex, i.uv);
                float luma = dot(layerCol.rgb, float3(0.299, 0.587, 0.114));
                float keyAlpha = step(_KeyThreshold, luma);
                float alpha = max(layerCol.a, keyAlpha);
                return lerp(baseCol, layerCol, alpha);
            }
            ENDCG
        }
    }
}
