Shader "Rotunda/Horse Soft Light"
{
    Properties
    {
        _Color ("Blender base color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        ZWrite On

        Pass
        {
            Name "HORSE_FORWARD"
            Tags { "LightMode"="ForwardBase" }

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex HorseVertex
            #pragma fragment HorseFragment
            #include "UnityCG.cginc"

            half4 _Color;

            struct HorseVaryings
            {
                float4 position : SV_POSITION;
                half3 worldNormal : TEXCOORD0;
                half occlusion : TEXCOORD1;
            };

            HorseVaryings HorseVertex(appdata_full input)
            {
                HorseVaryings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.worldNormal = UnityObjectToWorldNormal(input.normal);
                output.occlusion = clamp(input.color.r, .5h, 1.0h);
                return output;
            }

            half4 HorseFragment(HorseVaryings input, half facing : VFACE) : SV_Target
            {
                half3 normal = normalize(input.worldNormal) * (facing >= 0 ? 1 : -1);
                // Use neutral, world-fixed diffuse fill so the gallery's practicals do not recolor the palette.
                const half3 keyDirection = half3(0.435h, 0.658h, -0.615h);
                const half3 fillDirection = half3(-0.823h, 0.443h, 0.355h);
                half key = smoothstep(-0.12h, 1.0h, dot(normal, keyDirection));
                half fill = saturate(dot(normal, fillDirection));
                half sky = saturate(normal.y * 0.5h + 0.5h);
                half3 ambient = half3(0.532h, 0.493h, 0.453h) + sky * 0.10h;
                half3 diffuse = min(ambient + key * 0.555h + fill * 0.26h, 1.2h);
                // Hold the pale cloth and blaze below the glow of the lamps.
                half cotton = smoothstep(.52h, .78h, _Color.g);
                diffuse *= (1 - .325h * cotton) * input.occlusion;
#ifdef UNITY_COLORSPACE_GAMMA
                return half4(LinearToGammaSpace(GammaToLinearSpace(_Color.rgb) * diffuse), 1.0h);
#else
                return half4(_Color.rgb * diffuse, 1.0h);
#endif
            }
            ENDCG
        }

        Pass
        {
            Name "HORSE_SHADOWCASTER"
            Tags { "LightMode"="ShadowCaster" }
            ZTest LEqual

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"

            struct ShadowVaryings
            {
                V2F_SHADOW_CASTER;
            };

            ShadowVaryings ShadowVertex(appdata_base v)
            {
                ShadowVaryings output;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(output)
                return output;
            }

            float4 ShadowFragment(ShadowVaryings input) : SV_Target
            {
                SHADOW_CASTER_FRAGMENT(input)
            }
            ENDCG
        }
    }

    Fallback Off
}
