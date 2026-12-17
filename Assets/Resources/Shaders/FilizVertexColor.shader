Shader "Filiz/VertexColor"
{
    Properties
    {
        _MainTex ("Pixel Tex", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _Emission ("Emission", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Lambert fullforwardshadows addshadow
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _BaseColor;
        fixed4 _Emission;

        struct Input
        {
            float4 color : COLOR;
            float2 uv_MainTex;
        };

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed3 tex = tex2D(_MainTex, IN.uv_MainTex).rgb;
            o.Albedo = tex * IN.color.rgb * _BaseColor.rgb;
            o.Emission = _Emission.rgb;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
