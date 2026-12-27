Shader "Rotunda/Horse Contact"
{
    Properties { _Color ("Shade", Color) = (0.15,0.08,0.03,0.40) }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy * 2 - 1;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                half f = saturate(1 - dot(i.uv,i.uv));
                return half4(_Color.rgb,_Color.a * f*f);
            }
            ENDCG
        }
    }
}
