Shader "Rotunda/Council Stone"
{
    Properties
    {
        _Color ("Stone or metal", Color) = (1,1,1,1)
        _Metal ("Metallic edges", Range(0,1)) = 0
        _Lamp ("Opal glow", Range(0,4)) = 0
        [HideInInspector] _PanelAxis ("Door axis",Vector) = (0,0,0,0)
        [HideInInspector] _Hall ("Cobalt hall", Float) = 0
        _Tile ("Checkerboard", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            struct Varyings {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 n : TEXCOORD1;
                SHADOW_COORDS(2)
            };
            half4 _Color;
            float4 _PanelAxis;
            half _Metal, _Lamp, _Tile, _Hall;
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.n=UnityObjectToWorldNormal(v.normal);
                TRANSFER_SHADOW(o);
                return o;
            }
            half4 frag(Varyings i, half face : VFACE) : SV_Target
            {
                clip(.90-abs(dot(float4(i.world,1),_PanelAxis)));
                float3 N=normalize(i.n)*(face>=0?1:-1);
                float3 V=normalize(_WorldSpaceCameraPos-i.world);
                float r=length(i.world.xz);
                float h=i.world.y;
                float3 sun=normalize(float3(-.52,.81,.35));
                float d=dot(N,sun);
                float light=.57+.16*step(-.2,d)+.12*step(.3,d)+.16*step(.65,d);
                float3 tones=lerp(float3(.74,.83,1.07),float3(1.08,1.005,.88),smoothstep(.12,.98,N.y));
                half3 col=_Color.rgb*tones*light;
                float3 reflection=reflect(-V,N);
                float edge=pow(1-saturate(dot(N,V)),3);
                float glint=pow(saturate(dot(reflection,sun)),26);
                col+=_Metal*(.05*edge+.12*glint+.014*step(.75,reflection.y))*float3(.99,.84,.62);
                if (_Hall<.5) return half4(col+_Lamp*_Color.rgb,1);
                col=_Color.rgb*(.79+.21*light)*float3(.96,.99,1);
                col+=_Metal*(.008*edge+.016*glint)*float3(.45,.65,1);
                if (_Tile>.5)
                {
                    // Window shadows over the original painted checkerboard.
                    half shade=SHADOW_ATTENUATION(i);
                    col*=lerp(1,shade,saturate(_LightColor0.r*1.48));
                    // Soft contact shadow and the diffused edge of the pendant's pool.
                    float lift=.46+.54*(1-smoothstep(6.03,6.19,r));
                    float contact=.10+.90*smoothstep(3.94,4.86,r);
                    col*=lift*contact*(1-.63*smoothstep(8.65,11.2,r));
                }
                if (r<4.16 && h>.896 && h<.912)
                    col*=.66+.34*smoothstep(1.55,1.58,r);
                if (h>2.64 && h<3 && r<3.65)
                    col+=.012*float3(.19,.27,1);
                if (r>10.5 && h>1.65 && h<2.77)
                {
                    float around=abs(cos(12*atan2(i.world.z,i.world.x)));
                    float drop=h-2.21;
                    float glow=exp(-18*drop*drop-16*around*around);
                    col+=float3(.022,.045,.11)*glow;
                }
                if (_Lamp>2.5) return half4(_Color.rgb*(.68+2.17*smoothstep(.08,.92,abs(dot(N,V)))),1);
                if (_Lamp>.2) return half4(_Lamp*_Color.rgb,1);
                return half4(col,1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
