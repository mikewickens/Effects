Shader "Hidden/SharedEffectBloom"
{
    Properties
    {
        _MainTex ("Main", 2D) = "white" {}
        _BloomTex ("Bloom", 2D) = "black" {}
        _Threshold ("Threshold", Float) = 1.0
        _Intensity ("Intensity", Float) = 8.0
        _Pass ("Pass", Int) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Threshold;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {

                float2 hs = _MainTex_TexelSize.xy * 0.5;
                float3 c  = tex2D(_MainTex, i.uv + float2(-hs.x, -hs.y)).rgb;
                       c += tex2D(_MainTex, i.uv + float2( hs.x, -hs.y)).rgb;
                       c += tex2D(_MainTex, i.uv + float2(-hs.x,  hs.y)).rgb;
                       c += tex2D(_MainTex, i.uv + float2( hs.x,  hs.y)).rgb;
                c *= 0.25;

                float bright = max(c.r, max(c.g, c.b));
                float contrib = max(0, bright - _Threshold) / max(bright, 0.0001);
                return float4(c * contrib, 1);
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 off = float2(_MainTex_TexelSize.x, 0);
                float3 c = tex2D(_MainTex, i.uv).rgb * 0.227027;
                c += tex2D(_MainTex, i.uv + off * 1.384615).rgb * 0.316216;
                c += tex2D(_MainTex, i.uv - off * 1.384615).rgb * 0.316216;
                c += tex2D(_MainTex, i.uv + off * 3.230769).rgb * 0.070270;
                c += tex2D(_MainTex, i.uv - off * 3.230769).rgb * 0.070270;
                return float4(c, 1);
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 off = float2(0, _MainTex_TexelSize.y);
                float3 c = tex2D(_MainTex, i.uv).rgb * 0.227027;
                c += tex2D(_MainTex, i.uv + off * 1.384615).rgb * 0.316216;
                c += tex2D(_MainTex, i.uv - off * 1.384615).rgb * 0.316216;
                c += tex2D(_MainTex, i.uv + off * 3.230769).rgb * 0.070270;
                c += tex2D(_MainTex, i.uv - off * 3.230769).rgb * 0.070270;
                return float4(c, 1);
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _BloomTex;
            float _Intensity;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 scene = tex2D(_MainTex, i.uv).rgb;
                float3 bloom = tex2D(_BloomTex, i.uv).rgb;
                return float4(scene + bloom * _Intensity, 1);
            }
            ENDCG
        }
    }
}
