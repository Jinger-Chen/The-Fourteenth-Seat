Shader "Rotunda/Council Sky"
{
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varyings { float4 vertex: SV_POSITION; float4 paint: COLOR; };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.paint=v.color;
                return o;
            }
            half4 frag(Varyings i): SV_Target { return half4(i.paint.rgb, saturate(i.paint.a)); }
            ENDCG
        }
    }
}
