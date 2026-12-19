Shader "Filiz/VertexColor"
{
    Properties
    {
        _MainTex ("Pixel Tex", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _Tint ("Model Tint", Color) = (1,1,1,1)
        _Emission ("Emission", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf CelPixel fullforwardshadows addshadow noambient
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _BaseColor;
        fixed4 _Tint;
        fixed4 _Emission;

        half4 LightingCelPixel (SurfaceOutput s, half3 lightDir, half atten)
        {
            half NdotL = dot(s.Normal, lightDir);
            half step1 = smoothstep(-0.08, 0.14, NdotL);
            half step2 = smoothstep(0.50, 0.72, NdotL);
            half litBand = step1 * 0.72 + step2 * 0.28;
            #ifdef UNITY_PASS_FORWARDADD
                half3 amb = half3(0, 0, 0);
                half3 sunCol = _LightColor0.rgb * (litBand * atten * 0.45);
            #else
                half sh = lerp(0.52, 1.0, atten);
                half3 amb = UNITY_LIGHTMODEL_AMBIENT.rgb * half3(0.42, 0.44, 0.54);
                half3 sunCol = _LightColor0.rgb * (litBand * sh * 0.72);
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
            fixed3 tex = tex2D(_MainTex, IN.uv_MainTex).rgb;
            o.Albedo = tex * IN.color.rgb * _BaseColor.rgb * _Tint.rgb;
            o.Emission = _Emission.rgb;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
