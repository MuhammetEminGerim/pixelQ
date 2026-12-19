Shader "Filiz/Water"
{
    Properties
    {
        _MainTex ("Water Sheet", 2D) = "white" {}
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
            float4 sliceXZ;
        };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
            o.sliceXZ = float4(v.texcoord.xy * _MainTex_ST.xy + _MainTex_ST.zw, wp.x, wp.z);
        }

        float hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.sliceXZ.xy) * _BaseColor;
            float2 wxz = IN.sliceXZ.zw;
            float t = _Time.y;
            float3 rgb = c.rgb;
            float3 em = _Emission.rgb;

            // Only animate water/foam pixels (keep sandy bank and dark grass rim rock-solid)
            if (c.a > 0.5 && c.b > c.r * 1.15)
            {
                // Snap to crisp pixel grid (~20 px/m) so ripples stay sharp and pixel-art
                float2 p = floor(wxz * 20.0) / 20.0;
                bool isFoam = (c.g > 0.72 && c.b > 0.80);

                if (isFoam)
                {
                    // Gentle lapping shoreline foam breath
                    float lap = 0.5 + 0.5 * sin(t * 2.4 + p.x * 1.35 + p.y * 0.95);
                    rgb *= lerp(0.90, 1.12, lap);
                    em += fixed3(0.06, 0.11, 0.14) * lap;
                }
                else
                {
                    // Gentle drifting pixel wave bands (crisp thin horizontal strokes, no blotchy ovals)
                    float rowIdx = floor(wxz.y * 2.8);
                    float speed = (fmod(abs(rowIdx), 2.0) < 0.5 ? 1.0 : -1.0) * 0.28;
                    float waveY = sin((wxz.x + t * speed * 1.4) * 1.6 + rowIdx * 2.1) * 0.08;
                    float ry = frac((wxz.y + waveY) * 2.8);
                    float streakRow = step(0.76, ry) * step(ry, 0.90);

                    float segPos = (wxz.x + t * speed) * 0.72 + rowIdx * 0.37;
                    float seg = floor(segPos);
                    float fx = frac(segPos);
                    float h = hash21(float2(seg, rowIdx));
                    float len = 0.28 + 0.18 * (0.5 + 0.5 * sin(t * 1.5 + h * 15.0));
                    float streak = streakRow * step(0.56, h) * step(0.15, fx) * step(fx, 0.15 + len);

                    // Secondary slower fine ripple layer
                    float r2Idx = floor(wxz.y * 4.5 + 0.4);
                    float sp2 = (fmod(abs(r2Idx), 2.0) < 0.5 ? -0.18 : 0.22);
                    float ry2 = frac((wxz.y + 0.09) * 4.5);
                    float sr2 = step(0.84, ry2);
                    float sp2Pos = (wxz.x + t * sp2) * 1.15 + r2Idx * 0.61;
                    float h2 = hash21(float2(floor(sp2Pos), r2Idx + 17.0));
                    float fx2 = frac(sp2Pos);
                    float streak2 = sr2 * step(0.74, h2) * step(0.25, fx2) * step(fx2, 0.52);

                    // Soft rolling depth caustic swell
                    float swell = 0.5 + 0.5 * sin(p.x * 0.75 + p.y * 0.65 + t * 0.85);
                    rgb *= lerp(0.96, 1.05, swell);

                    // Tiny crisp sunlit pixel sparkles (no large flat squares)
                    float2 gp = floor((wxz + float2(t * 0.05, 0.0)) * 14.0);
                    float gh = hash21(gp);
                    float glint = step(0.992, gh) * step(0.65, sin(t * 3.5 + gh * 80.0));

                    rgb += fixed3(0.09, 0.15, 0.19) * max(streak * 0.92, streak2 * 0.65);
                    rgb += fixed3(0.28, 0.36, 0.40) * glint;
                    em += fixed3(0.025, 0.055, 0.075) * max(streak * 0.8, streak2 * 0.5) + fixed3(0.12, 0.16, 0.18) * glint;
                }
            }

            o.Albedo = rgb;
            o.Emission = em;
            o.Alpha = c.a;
        }
        ENDCG
    }
}
