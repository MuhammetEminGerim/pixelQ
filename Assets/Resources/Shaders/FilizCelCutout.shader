Shader "Filiz/CelCutout"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _Tint ("Model Tint", Color) = (1,1,1,1)
        _Emission ("Emission", Color) = (0,0,0,0)
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.38
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off

        CGPROGRAM
        #pragma surface surf CelPixel alphatest:_Cutoff fullforwardshadows addshadow noambient
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _BaseColor;
        fixed4 _Tint;
        fixed4 _Emission;

        half4 LightingCelPixel (SurfaceOutput s, half3 lightDir, half atten)
        {
            half NdotL = abs(dot(s.Normal, lightDir)) * 0.45 + dot(s.Normal, lightDir) * 0.55;
            half step1 = smoothstep(-0.08, 0.18, NdotL);
            half step2 = smoothstep(0.48, 0.74, NdotL);
            half litBand = step1 * 0.72 + step2 * 0.28;
            #ifdef UNITY_PASS_FORWARDADD
                half3 amb = half3(0, 0, 0);
                half3 sunCol = _LightColor0.rgb * (litBand * atten * 0.45);
            #else
                half sh = lerp(0.56, 1.0, atten);
                half3 amb = UNITY_LIGHTMODEL_AMBIENT.rgb * half3(0.44, 0.46, 0.56);
                half3 sunCol = _LightColor0.rgb * (litBand * sh * 0.68);
            #endif
            half4 c;
            c.rgb = s.Albedo * (amb + sunCol);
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
            fixed4 tex = tex2D(_MainTex, IN.uv_MainTex);
            o.Albedo = tex.rgb * IN.color.rgb * _BaseColor.rgb * _Tint.rgb;
            o.Emission = _Emission.rgb;
            o.Alpha = tex.a * _BaseColor.a;
        }
        ENDCG
    }
    FallBack "Transparent/Cutout/Diffuse"
}
