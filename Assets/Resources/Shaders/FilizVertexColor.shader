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
            half step1 = smoothstep(-0.08, 0.14, NdotL);
            half step2 = smoothstep(0.50, 0.72, NdotL);
            half litBand = step1 * 0.72 + step2 * 0.28;
            half sh = lerp(0.52, 1.0, atten);
            half lightAmt = litBand * sh;
            half3 coolShadow = half3(0.46, 0.48, 0.62);
            half3 warmLight = _LightColor0.rgb * half3(1.04, 1.02, 0.96);
            half3 totalLight = lerp(coolShadow, warmLight, lightAmt);
            half4 c;
            c.rgb = s.Albedo * totalLight;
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
