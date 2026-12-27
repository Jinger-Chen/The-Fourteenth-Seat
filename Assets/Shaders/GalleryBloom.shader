Shader "Hidden/Rotunda/Gallery Bloom"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _Glow ("Bloom", 2D) = "black" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _Glow;
        float4 _MainTex_TexelSize, _Tap;
        half _Threshold, _Intensity;

        half4 Extract(v2f_img i) : SV_Target
        {
            half3 c = tex2D(_MainTex, i.uv).rgb;
            half brightness = max(c.r, max(c.g, c.b));
            half contribution = smoothstep(_Threshold - .06h, _Threshold + .09h, brightness);
            return half4(c * contribution, 1);
        }

        half4 Blur(v2f_img i) : SV_Target
        {
            float2 tap = _MainTex_TexelSize.xy * _Tap.xy;
            half4 result = tex2D(_MainTex, i.uv) * .227027h;
            result += (tex2D(_MainTex, i.uv + tap * 1.384615) +
                       tex2D(_MainTex, i.uv - tap * 1.384615)) * .316216h;
            result += (tex2D(_MainTex, i.uv + tap * 3.230769) +
                       tex2D(_MainTex, i.uv - tap * 3.230769)) * .070270h;
            return result;
        }

        half4 Composite(v2f_img i) : SV_Target
        {
            half4 base = tex2D(_MainTex, i.uv);
            base.rgb += tex2D(_Glow, i.uv).rgb * _Intensity;
            return base;
        }
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Extract
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Blur
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Composite
            ENDCG
        }
    }
}
