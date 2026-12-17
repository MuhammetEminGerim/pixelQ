Shader "Filiz/PixelBlit"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Levels ("Levels", Float) = 16
        _Dither ("Dither", Float) = 0.14
        _Vignette ("Vignette", Float) = 0.22
        _Saturation ("Saturation", Float) = 1.1
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Levels;
            float _Dither;
            float _Vignette;
            float _Saturation;

            static const float BAYER[16] = {
                0.0,  8.0,  2.0, 10.0,
               12.0,  4.0, 14.0,  6.0,
                3.0, 11.0,  1.0,  9.0,
               15.0,  7.0, 13.0,  5.0
            };

            fixed4 frag (v2f_img i) : SV_Target
            {
                fixed4 src = tex2D(_MainTex, i.uv);
                float3 c = src.rgb;

                float l = dot(c, float3(0.299, 0.587, 0.114));
                c = lerp(float3(l, l, l), c, _Saturation);

                float2 px = i.uv * _MainTex_TexelSize.zw;
                int bx = ((int)floor(px.x)) & 3;
                int by = ((int)floor(px.y)) & 3;
                float b = BAYER[by * 4 + bx] / 16.0;
                float d = (b - 0.5) * _Dither / _Levels;

                c = floor((c + d) * _Levels + 0.5) / _Levels;

                float2 v = i.uv - 0.5;
                c *= 1.0 - _Vignette * dot(v, v) * 1.4;

                return fixed4(saturate(c), 1);
            }
            ENDCG
        }
    }
}
