Shader "Rotunda/Gallery Ink"
{
    Properties
    {
        _MainTex ("Ink coverage", 2D) = "white" {}
        _Color ("Ink color", Color) = (.14, .12, .09, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Back
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Mark
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;

            fixed4 Mark(v2f_img input) : SV_Target
            {
                return fixed4(_Color.rgb, tex2D(_MainTex, input.uv).a * _Color.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
