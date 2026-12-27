Shader "Rotunda/Council Regalia"
{
    Properties
    {
        _Color ("Coat", Color) = (1,1,1,1)
        _Livery ("Embroidery and coat tones", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf StandardSpecular fullforwardshadows addshadow
        sampler2D _Livery;
        half4 _Color;
        struct Input
        {
            float2 uv_Livery;
            float4 color : COLOR;
            float facing : VFACE;
        };
        void surf(Input i, inout SurfaceOutputStandardSpecular o)
        {
            // The mesh stores a swatch index and the polish of each surface in UV0.
            half3 dye=tex2D(_Livery,float2(i.uv_Livery.x,.5)).rgb;
            if(abs(i.uv_Livery.x - 4.5/64)<.003) dye=_Color.rgb;
            o.Albedo=dye;
            o.Occlusion=i.color.r;
            o.Specular=lerp(.025h,.13h,i.uv_Livery.y);
            o.Smoothness=lerp(.23h,.73h,i.uv_Livery.y);
            o.Normal=float3(0,0,i.facing>=0?1:-1);
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
