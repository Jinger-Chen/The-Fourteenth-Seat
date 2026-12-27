Shader "Rotunda/Painted Sky"
{
    Properties
    {
        _HorizonColor ("Horizon", Color) = (0.66, 0.85, 0.90, 1)
        _SkyColor ("Mid sky", Color) = (0.37, 0.65, 0.85, 1)
        _ZenithColor ("Zenith", Color) = (0.25, 0.49, 0.74, 1)
        _CloudColor ("Sunlit cloud", Color) = (1, 0.94, 0.83, 1)
        _CloudShadow ("Cloud underside", Color) = (0.64, 0.76, 0.84, 1)
        _CloudCoverage ("Cloud coverage", Range(0, 1)) = 0.48
        [HDR] _SunColor ("Sun", Color) = (1.15, 1.03, 0.76, 1)
        _SunDirection ("Direction toward the sun", Vector) = (0.4, 0.85, -0.24, 0)
        _SunRadius ("Sun angular radius in degrees", Range(0.1, 8)) = 1.9
        [Enum(Sunny,0,Rain,1,Sunset,2,Night,3)] _Weather ("Weather", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex SkyVertex
            #pragma fragment PaintSky
            #include "UnityCG.cginc"

            half4 _HorizonColor;
            half4 _SkyColor;
            half4 _ZenithColor;
            half4 _CloudColor;
            half4 _CloudShadow;
            half4 _SunColor;
            float4 _SunDirection;
            float _SunRadius;
            float _CloudCoverage;
            float _Weather;

            struct SkyVaryings
            {
                float4 pos : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            SkyVaryings SkyVertex(float4 vertex : POSITION)
            {
                SkyVaryings o;
                o.pos = UnityObjectToClipPos(vertex);
                o.direction = vertex.xyz;
                return o;
            }

            float Hash(float3 cell)
            {
                return frac(sin(dot(cell, float3(127.1, 311.7, 74.7))) * 43758.5453);
            }

            float Noise(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float lo = lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x),
                                lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y);
                float hi = lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x),
                                lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y);
                return lerp(lo, hi, f.z);
            }

            half RainStroke(float2 sky, float frequency, float speed, float seed, float width)
            {
                // Skew both layers in the same direction. The advancing phase makes the
                // strokes travel downwind while staying outside the architecture silhouettes.
                float2 streak = float2(sky.x + sky.y * 0.27, sky.y) * float2(frequency, frequency * 0.145);
                streak.y += _Time.y * speed;
                streak.x += seed;
                float2 cell = floor(streak);
                float variation = Hash(float3(cell, seed));
                float2 position = frac(streak);
                float center = 0.21 + 0.58 * variation;
                float extent = 0.10 + 0.25 * Hash(float3(cell, seed + 5.1));
                float start = 0.12 + variation * 0.39;
                float widthAA = max(fwidth(streak.x) * 0.5, 0.001);
                half stroke = 1.0h - smoothstep(width, width + widthAA, abs(position.x - center));
                half ends = step(start, position.y) * step(position.y, start + extent);
                return stroke * ends * step(0.41h, variation);
            }

            half3 PaintRain(float3 direction, half3 backdrop)
            {
                float3 layers = direction * float3(2.9, 8.3, 2.9) + float3(7.6, 2.2, 4.4);
                float cloud = Noise(layers) * 0.76 + Noise(layers * 2.16) * 0.24;
                half3 color = cloud < 0.40 ? _CloudShadow.rgb :
                              cloud < 0.59 ? backdrop : _CloudColor.rgb;
                float2 angular = float2(atan2(direction.z, direction.x), asin(direction.y));
                // Azimuth converges at the zenith; fade the thinnest strokes there.
                half fade = 1.0h - smoothstep(0.93h, 0.999h, direction.y);
                half farRain = RainStroke(angular, 48.0, 6.1, 12.7, 0.038) * fade;
                half nearRain = RainStroke(angular, 32.0, 8.5, 7.8, 0.027) * fade;
                return lerp(color, half3(0.36h, 0.56h, 0.83h), saturate(farRain * 0.13h + nearRain * 0.31h));
            }

            half Stars(float3 direction)
            {
                float3 field = direction * 122.0 + float3(5.31, 16.88, 27.48);
                float3 cell = floor(field);
                float selection = Hash(cell);
                float3 offset = float3(Hash(cell + 1.37), Hash(cell + 18.23), Hash(cell + 30.83));
                float distanceToStar = length(frac(field) - (0.24 + offset * 0.52));
                float radius = lerp(0.085, 0.187, selection);
                return (1.0h - smoothstep(radius * 0.57, radius, distanceToStar))
                     * step(0.56h, selection) * smoothstep(0.10h, 0.34h, direction.y);
            }

            half4 PaintSky(SkyVaryings i) : SV_Target
            {
                float3 direction = normalize(i.direction);
                float elevation = direction.y;
                half3 blue = elevation < 0.38 ? _HorizonColor.rgb :
                             elevation < 0.80 ? _SkyColor.rgb : _ZenithColor.rgb;
                if (_Weather > 0.5 && _Weather < 1.5)
                    return half4(PaintRain(direction, blue), 1);

                float3 w = direction * float3(3.5, 6.0, 3.6) + float3(8.7, 2.2, 6.2);
                if (_Weather > 1.5)
                    w = direction * float3(2.55, 12.2, 2.55) + float3(3.1, 6.4, 9.5);
                float cloud = Noise(w) * 0.74 + Noise(w * 2.07) * 0.20 + Noise(w * 3.90) * 0.06;
                float contour = 0.74 - _CloudCoverage * 0.36;
                half3 color = blue;
                if (_Weather > 2.5)
                    color += Stars(direction) * half3(0.22h, 0.32h, 0.55h);
                if (elevation > 0.03 && cloud > contour)
                {
                    color = cloud < contour + 0.055 ? _CloudShadow.rgb : _CloudColor.rgb;
                }

                float3 luminary = normalize(_SunDirection.xyz);
                float sunDistance = dot(direction, luminary);
                float sunDisc = cos(radians(_SunRadius));
                float sunHalo = cos(radians(_SunRadius * 1.55));
                if (_Weather > 2.5)
                {
                    // Remove a nearby disc from the pale moon to leave a clean crescent.
                    float3 lunarRight = normalize(cross(float3(0, 1, 0), luminary) + float3(0.0001, 0, 0));
                    float angle = tan(radians(_SunRadius));
                    float3 lunarCutout = normalize(luminary + (lunarRight + float3(0, 0.19, 0)) * angle * 0.64);
                    if (sunDistance > sunDisc && dot(direction, lunarCutout) < sunDisc)
                        color = _SunColor.rgb;
                }
                else if (sunDistance > sunDisc)
                {
                    color = _SunColor.rgb;
                }
                else if (sunDistance > sunHalo)
                {
                    color = lerp(color, _SunColor.rgb, 0.29h);
                }
                return half4(color, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
