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
        #pragma surface surf CelPixel fullforwardshadows addshadow
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _BaseColor;
        fixed4 _Emission;

        half4 LightingCelPixel (SurfaceOutput s, half3 lightDir, half atten)
        {
            half NdotL = dot(s.Normal, lightDir);
            half step1 = smoothstep(-0.06, 0.16, NdotL);
            half step2 = smoothstep(0.54, 0.72, NdotL);
            half shade = lerp(0.56, 1.0, step1 * 0.74 + step2 * 0.26);
            half sh = lerp(0.48, 1.0, atten);
            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * (shade * sh);
            c.a = s.Alpha;
            return c;
        }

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
