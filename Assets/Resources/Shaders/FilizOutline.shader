Shader "Filiz/Outline"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _OutlineCol ("Outline Color", Color) = (0.106, 0.094, 0.157, 1)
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
            sampler2D _CameraDepthNormalsTexture;
            fixed4 _OutlineCol;

            void SampleDN(float2 uv, out float depth, out float3 norm)
            {
                DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, uv), depth, norm);
            }

            fixed4 frag (v2f_img i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);
                float d0; float3 n0;
                SampleDN(i.uv, d0, n0);
                if (d0 > 0.99) return col;

                float2 t = _MainTex_TexelSize.xy;
                float dL, dR, dU, dD;
                float3 nL, nR, nU, nD;
                SampleDN(i.uv + float2(-t.x, 0), dL, nL);
                SampleDN(i.uv + float2( t.x, 0), dR, nR);
                SampleDN(i.uv + float2(0,  t.y), dU, nU);
                SampleDN(i.uv + float2(0, -t.y), dD, nD);

                // Silhouette depth jump (only trigger on foreground side where d0 is closer than neighbor)
                float dMax = max(max(dL - d0, dR - d0), max(dU - d0, dD - d0));
                float sil = smoothstep(0.0018, 0.0042, dMax);

                // Crisp normal crease jump (cabin walls, fence rails, pumpkin ribs) without darkening fluffy leaf cards
                float nMin = min(min(dot(n0, nL), dot(n0, nR)), min(dot(n0, nU), dot(n0, nD)));
                float crease = smoothstep(0.60, 0.28, nMin) * 0.32;

                float distFade = 1.0 - smoothstep(0.08, 0.26, d0);
                float edge = saturate(max(sil * 0.72, crease)) * distFade;
                col.rgb = lerp(col.rgb, _OutlineCol.rgb, edge);
                return col;
            }
            ENDCG
        }
    }
}
