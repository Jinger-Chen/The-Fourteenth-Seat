Shader "Rotunda/Portal Satin"
{
    Properties {
        _Color ("Base tone",Color)=(1,1,1,1)
        _Metal ("Satin", Range(0,1))=0
        _Lamp ("Diffuser",Range(0,2))=0
        _Height ("Height of spring line",Float)=3.855
        _Warm ("Gallery",Range(0,1))=0
        [HideInInspector] _PanelAxis ("Door axis",Vector)=(0,0,0,0)
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color;
            half _Metal,_Lamp,_Warm;
            float _Height;
            float4 _PanelAxis;
            float _GalleryLighting;
            float3 _GalleryShade, _GalleryLit;
            struct v2f { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; };
            v2f vert(appdata_base v) {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.n=UnityObjectToWorldNormal(v.normal);
                return o;
            }
            half4 frag(v2f i,half face:VFACE):SV_Target {
                clip(.90-abs(dot(float4(i.p,1),_PanelAxis)));
                float3 N=normalize(i.n)*(face>=0?1:-1);
                float3 V=normalize(_WorldSpaceCameraPos-i.p);
                float x=abs(i.p.x), y=i.p.y;
                float t=saturate(y/_Height);
                float3 silver=lerp(float3(.49,.66,1),float3(1,.76,.42),_Warm);
                float grazing=pow(1-saturate(dot(N,V)),3);
                float wash=exp(-2.15*pow(abs(y-2.21),2));
                float wall=wash*smoothstep(.6,1.52,x);
                float ribbon=saturate(.5+.5*cos(4.1*t+1.7*V.y+.66*V.x-2.53));
                float shade=.64+.27*smoothstep(0,.47,t)+.12*wash+.1*smoothstep(.85,1.0,t);
                shade*=.60+.40*abs(N.z)+.64*saturate(N.y);
                float3 col=_Color.rgb*shade*(.90+.15*ribbon);
                col+=silver*(.014*wall+.0025*ribbon+.014*grazing)*(.23+_Metal);
                col+=_Metal*silver*(.038*pow(ribbon,8)+.08*saturate(N.y));
                if (_Warm>.5 && _GalleryLighting>.5)
                {
                    float3 palette=lerp(_GalleryShade,_GalleryLit,.5+.16*wash);
                    col*=lerp(float3(1,1,1),palette,.54);
                    col+=float3(.027,.012,.004)*wash*(.45+.55*x);
                }
                col+=_Lamp*_Color.rgb*(.91+.09*ribbon);
                return half4(col,1);
            }
            ENDCG
        }
    }
}
