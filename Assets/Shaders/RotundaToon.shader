Shader "Rotunda/Toon Lit"
{
    Properties
    {
        _Color ("Base color", Color) = (1, 1, 1, 1)
        _MainTex ("Base texture", 2D) = "white" {}
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        _Surface ("Metal highlight", Range(0, 1)) = 0
        _PracticalFill ("Warm wall-light bounce", Range(0, 1)) = 0.55
        _InteriorFill ("Enclosed room bounce", Range(0, 1)) = 0
        _GalleryOpal ("Gallery opal glass", Range(0, 1)) = 0
        _GalleryStrip ("Gallery strip diffuser", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        ZWrite On

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Lighting.cginc"
        #include "AutoLight.cginc"

        sampler2D _MainTex;
        float4 _MainTex_ST;
        half4 _Color;
        half4 _EmissionColor;
        half _Surface;
        half _PracticalFill;
        half _InteriorFill;
        // Set once by the weather controller. Keep the baked base colors intact.
        half3 _RotundaShadowTint;
        half3 _RotundaMidTint;
        half3 _RotundaKeyTint;
        half _RotundaLightMix;
        half _RotundaLampGain;
        half _GalleryLighting;
        half3 _GalleryShade;
        half3 _GalleryLit;
        float4 _GalleryHaze;
        half4 _GalleryHazeLight;
        half _GalleryEmissionGain;
        half _GalleryOpal;
        half3 _GalleryOpalTint;
        half _GalleryStrip;
        half3 _GalleryStripEmission;

        half GalleryHazeAmount(float3 worldPos)
        {
            float distance = max(0.0, length(worldPos - _WorldSpaceCameraPos) - 1.6);
            float opticalDepth = distance * _GalleryHaze.a;
            return _GalleryLighting * (1.0 - exp(-opticalDepth * opticalDepth));
        }

        struct MeshInput
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            float2 uv : TEXCOORD0;
            float2 lightmapUV : TEXCOORD1;
        };

        struct ToonVaryings
        {
            float4 pos : SV_POSITION;
            float3 worldPos : TEXCOORD0;
            half3 worldNormal : TEXCOORD1;
            float2 uv : TEXCOORD2;
            UNITY_LIGHTING_COORDS(3, 4)
            UNITY_FOG_COORDS(5)
        };

        ToonVaryings ToonVertex(MeshInput v)
        {
            ToonVaryings o;
            UNITY_INITIALIZE_OUTPUT(ToonVaryings, o);
            o.pos = UnityObjectToClipPos(v.vertex);
            o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
            o.worldNormal = UnityObjectToWorldNormal(v.normal);
            o.uv = TRANSFORM_TEX(v.uv, _MainTex);
            UNITY_TRANSFER_LIGHTING(o, v.lightmapUV);
            UNITY_TRANSFER_FOG(o, o.pos);
            return o;
        }

        half3 Albedo(ToonVaryings i)
        {
            return tex2D(_MainTex, i.uv).rgb * _Color.rgb;
        }

        half3 ToonNormal(ToonVaryings i, half facing)
        {
            return normalize(i.worldNormal) * (facing >= 0 ? 1 : -1);
        }

        half3 DaylightBands(half exposure)
        {
            if (exposure < 0.38h) return half3(0.43h, 0.51h, 0.66h);
            if (exposure < 0.62h) return half3(0.62h, 0.69h, 0.76h);
            if (exposure < 0.84h) return half3(0.85h, 0.87h, 0.83h);
            return half3(1.04h, 1.00h, 0.92h);
        }

        half3 WeatherBands(half exposure)
        {
            if (exposure < 0.35h) return _RotundaShadowTint;
            if (exposure < 0.50h) return lerp(_RotundaShadowTint, _RotundaMidTint, 0.60h);
            if (exposure < 0.72h) return _RotundaMidTint;
            return _RotundaKeyTint;
        }

        half PerimeterBounce(float3 worldPos)
        {
            // The fixtures repeat every forty-five degrees around the north/south axis.
            float radius = length(worldPos.xz);
            float bearing = atan2(worldPos.z, worldPos.x);
            half facingBay = pow(abs(cos(bearing * 4.0)), 6.0);
            half annulus = saturate(1.0 - abs(radius - 6.95) * 0.62);
            half height = saturate(1.0 - abs(worldPos.y - 2.96) * 0.72);
            half pool = facingBay * annulus * height;
            return (step(0.22h, pool) * 0.12h + step(0.48h, pool) * 0.10h) * _PracticalFill;
        }

        half SunGlint(ToonVaryings i, half3 normal, half3 lightDirection, half sunlight)
        {
            half3 viewDirection = normalize(UnityWorldSpaceViewDir(i.worldPos));
            half3 halfVector = normalize(lightDirection + viewDirection);
            half reflected = saturate(dot(normal, halfVector));
            return _Surface * sunlight * (step(0.92h, reflected) * 0.04h + step(0.98h, reflected) * 0.09h);
        }
        ENDCG

        Pass
        {
            Name "TOON_FORWARD"
            Tags { "LightMode"="ForwardBase" }

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex ToonVertex
            #pragma fragment ToonFragment
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog

            half4 ToonFragment(ToonVaryings i, half facing : VFACE) : SV_Target
            {
                half3 normal = ToonNormal(i, facing);
                half3 lightDirection = normalize(UnityWorldSpaceLightDir(i.worldPos));
                UNITY_LIGHT_ATTENUATION(attenuation, i, i.worldPos);

                half lightEnergy = max(_LightColor0.r, max(_LightColor0.g, _LightColor0.b));
                half3 chroma = lerp(half3(1, 1, 1), _LightColor0.rgb / max(lightEnergy, 0.01h), 0.28h);
                half lambert = saturate(dot(normal, lightDirection));
                // Realtime shadow-map visibility lowers the surface to a cooler cel band.
                half sunlight = step(0.60h, attenuation) * saturate(lightEnergy);
                half bounceOrientation = dot(normal, normalize(half3(-0.48h, 0.64h, 0.32h)));
                half fill = 0.29h + 0.13h * saturate(bounceOrientation);
                half warm = PerimeterBounce(i.worldPos);
                half3 tint = DaylightBands(fill + lambert * sunlight * 0.62h);
                half3 daylight = tint * chroma;
                half lampGain = 1.0h;
                if (_RotundaLightMix > 0.0h)
                {
                    // Cool overhead bounce can still distinguish verticals from flat surfaces
                    // when the sun is largely blocked by clouds or replaced by moonlight.
                    half skyFacing = saturate(normal.y);
                    half exposure = 0.27h + skyFacing * 0.13h
                                  + 0.08h * saturate(bounceOrientation)
                                  + lambert * sunlight * 0.55h;
                    daylight = lerp(daylight, WeatherBands(exposure), _RotundaLightMix);
                    lampGain = lerp(1.0h, max(_RotundaLampGain, 0.0h), _RotundaLightMix);
                }
                half3 albedo = Albedo(i);
                half3 diffuse = albedo * lerp(daylight, half3(.94h,.92h,.88h), _InteriorFill);
                // Keep the enclosed vault in a neutral shadow so the practicals set its color.
                half vault = step(0.01h, _InteriorFill) * smoothstep(2.45h, 3.10h, i.worldPos.y)
                           * smoothstep(0.10h, 0.48h, -normal.y);
                diffuse *= lerp(half3(1, 1, 1), half3(.88h, .88h, .88h), vault);
                diffuse += albedo * half3(1.0h, 0.57h, 0.29h) * warm * lampGain;
                half glint = SunGlint(i, normal, lightDirection, sunlight * step(0.28h, lambert));
                half3 sparkle = glint * lerp(half3(1, 1, 1), albedo, 0.45h);
                half3 emission = _EmissionColor.rgb * lerp(1.0h, lampGain, 0.27h);
                if (_GalleryLighting > 0.0h)
                {
                    half band = smoothstep(.05h, .91h, lambert);
                    band = lerp(band, floor(band * 5.0h + .5h) * .20h, .55h);
                    diffuse = albedo * lerp(_GalleryShade, _GalleryLit, band) * lerp(1.0h, .87h, vault);
                    // The fixture glass follows the selected wall-light color without tinting the trim.
                    half3 opalTint = lerp(half3(1, 1, 1), _GalleryOpalTint, _GalleryOpal);
                    diffuse *= opalTint;
                    emission *= _GalleryEmissionGain * opalTint;
                    emission = lerp(emission, _GalleryStripEmission, _GalleryStrip);
                }
                half3 shaded = diffuse + sparkle + emission;
                half haze = GalleryHazeAmount(i.worldPos);
                // Keep the far glow near eye height and let the lower and upper vault stay dark.
                half height = saturate(1.0h - abs(i.worldPos.y - 1.6h) * .43h);
                half glow = smoothstep(.56h, .97h, haze) * lerp(.24h, .90h, height) * _GalleryHazeLight.a;
                half3 fogColor = lerp(_GalleryHaze.rgb, _GalleryHazeLight.rgb, glow);
                half4 result = half4(lerp(shaded, fogColor, haze), 1);
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }
            ENDCG
        }

        Pass
        {
            Name "TOON_PRACTICALS"
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            ColorMask RGB

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex ToonVertex
            #pragma fragment LocalFragment
            #pragma multi_compile_fwdadd_fullshadows
            #pragma multi_compile_fog

            half4 LocalFragment(ToonVaryings i, half facing : VFACE) : SV_Target
            {
                half3 normal = ToonNormal(i, facing);
                half3 lightDirection = normalize(UnityWorldSpaceLightDir(i.worldPos));
                UNITY_LIGHT_ATTENUATION(attenuation, i, i.worldPos);
                half lambert = saturate(dot(normal, lightDirection));
                half value = attenuation * lambert;
                half lightBand = step(0.085h, value) * 0.17h +
                                 step(0.27h, value) * 0.19h +
                                 step(0.57h, value) * 0.24h;
                if (_GalleryLighting > 0.0h)
                    lightBand = lerp(lightBand, value * .78h, .72h);
                half visibility = 1.0h - GalleryHazeAmount(i.worldPos);
                half4 result = half4(Albedo(i) * _LightColor0.rgb * lightBand * visibility, 0);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, result, half4(0, 0, 0, 0));
                return result;
            }
            ENDCG
        }

        Pass
        {
            Name "TOON_SHADOWCASTER"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_shadowcaster

            struct ShadowVaryings
            {
                V2F_SHADOW_CASTER;
            };

            ShadowVaryings ShadowVertex(appdata_base v)
            {
                ShadowVaryings o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 ShadowFragment(ShadowVaryings i) : SV_Target
            {
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback Off
}
