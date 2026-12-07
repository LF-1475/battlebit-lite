Shader "BBL/PostFX"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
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
            float _Saturation;
            float _Contrast;
            float _Vignette;
            float _HurtFlash;
            float _Sharpen;

            fixed4 frag (v2f_img i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);

                // 轻微锐化，让低模边缘更清晰
                if (_Sharpen > 0.001)
                {
                    float2 o = _MainTex_TexelSize.xy;
                    fixed4 b = tex2D(_MainTex, i.uv + float2(o.x, 0)) +
                              tex2D(_MainTex, i.uv - float2(o.x, 0)) +
                              tex2D(_MainTex, i.uv + float2(0, o.y)) +
                              tex2D(_MainTex, i.uv - float2(0, o.y));
                    b *= 0.25;
                    c.rgb = lerp(c.rgb, c.rgb + (c.rgb - b.rgb) * 1.4, _Sharpen);
                }

                // 饱和度
                float lum = dot(c.rgb, float3(0.299, 0.587, 0.114));
                c.rgb = lerp(float3(lum, lum, lum), c.rgb, _Saturation);

                // 对比度
                c.rgb = saturate((c.rgb - 0.5) * _Contrast + 0.5);

                // 暗角
                float2 d = i.uv - 0.5;
                float vig = 1.0 - dot(d, d) * _Vignette;
                c.rgb *= vig;

                // 受伤 / 低血量红闪
                c.rgb = lerp(c.rgb, float3(0.62, 0.04, 0.02), _HurtFlash);

                return c;
            }
            ENDCG
        }
    }
    FallBack Off
}
