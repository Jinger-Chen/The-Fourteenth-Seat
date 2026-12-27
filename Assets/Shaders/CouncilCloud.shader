Shader "Rotunda/Council Cloud"
{
    Properties
    {
        _Color ("Middle", Color) = (1,1,1,1)
        _Dark ("Cloud base", Color) = (0,0,0,1)
        _Bright ("Sky light", Color) = (1,1,1,1)
        _Sun ("Twilight direction", Vector) = (0,1,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Geometry+15" "RenderType"="Opaque" }
        Cull Off
        ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Dark, _Color, _Bright, _Sun;
            struct V { float4 vertex: SV_POSITION; float3 normal: TEXCOORD0; };
            V vert(appdata_base v)
            {
                V o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.normal=UnityObjectToWorldNormal(v.normal);
                return o;
            }
            half4 frag(V i): SV_Target
            {
                float tone=.5+.5*dot(normalize(i.normal),_Sun.xyz);
                return tone<.477 ? _Dark : tone<.766 ? _Color : _Bright;
            }
            ENDCG
        }
    }
}
