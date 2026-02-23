Shader "DemoSystem/SharedEffect"
{

    Properties
    {
        _Color      ("Albedo Color",    Color) = (1,1,1,1)
        _EmissionColor ("Emission Color", Color) = (0,0,0,1)
        _Glossiness ("Smoothness",      Range(0,1)) = 0.25
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM

        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        fixed4 _Color;
        fixed4 _EmissionColor;
        half   _Glossiness;

        struct Input
        {
            float3 worldPos;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            o.Albedo     = _Color.rgb;
            o.Metallic   = 0;
            o.Smoothness = _Glossiness;
            o.Emission   = _EmissionColor.rgb;
            o.Alpha      = 1;
        }
        ENDCG
    }

    Fallback "Mobile/Diffuse"
}
