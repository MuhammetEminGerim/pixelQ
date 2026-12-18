Shader "Filiz/SpriteBlend"
{
    Properties
    {
        _MainTex ("Sprite Sheet", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _Emission ("Emission", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 200
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Fog { Mode Off }

        CGPROGRAM
        #pragma surface surf Lambert alpha:blend vertex:vert
        #pragma target 3.0

        sampler2D _MainTex;
        float4 _MainTex_ST;
        fixed4 _BaseColor;
        fixed4 _Emission;

        struct Input
        {
            float2 sliceUV;
            float4 vcolor;
        };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.sliceUV = v.texcoord.xy * _MainTex_ST.xy + _MainTex_ST.zw;
            o.vcolor = v.color;
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.sliceUV) * IN.vcolor * _BaseColor;
            o.Albedo = c.rgb;
            o.Emission = _Emission.rgb;
            o.Alpha = c.a;
        }
        ENDCG
    }
}
