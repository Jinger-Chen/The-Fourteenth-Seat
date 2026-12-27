Shader "Rotunda/Veined Table"
{
    Properties { _Color ("Stone", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows
        fixed4 _Color;
        struct Input { float3 worldPos; };
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            // The centre inlay has a darker stone finish.
            o.Albedo=_Color.rgb*lerp(.66,1,smoothstep(1.55,1.58,length(i.worldPos.xz)));
            o.Smoothness=.25;
            o.Occlusion=1;
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
