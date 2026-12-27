Shader "Rotunda/Gallery furnishings" {
 Properties {
 _MainTex("Fabric or ink",2D)="white"{}
 _Tint("Reflectance",Vector)=(1,1,1,1)
 _Mode("Surface",Float)=0
 _Metal("Metal",Float)=0
 _Depth("Depth",Int)=1
 }
 SubShader {
 Tags {"RenderType"="Opaque"}
 Pass {
 Cull Off
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite [_Depth]
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 struct V {float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 wp:TEXCOORD1; float2 uv:TEXCOORD2;};
 float4 _Tint,_GalleryShade,_GalleryLit,_GalleryHaze;
 sampler2D _MainTex;
 float _Metal,_Mode;
 V vert(appdata_base p){
 V v;v.pos=UnityObjectToClipPos(p.vertex);v.n=UnityObjectToWorldNormal(p.normal);v.wp=mul(unity_ObjectToWorld,p.vertex).xyz;v.uv=p.texcoord.xy;return v;
 }
 float4 frag(V v):SV_Target {
 float3 sight=_WorldSpaceCameraPos.xyz-v.wp;
 float3 eye=normalize(sight);
 float3 N=normalize(v.n);if(dot(N,eye)<0) N=-N;
 float4 tx=tex2D(_MainTex,v.uv);
 if(_Mode==2)return float4(_Tint.rgb,tx.a);
 float3 base=_Tint.rgb*tx.rgb;
 float3 L=normalize(float3(.47,.86,-.49));
 float sky=N.y*.5+.5;
 float key=saturate(dot(N,L));
 float3 env=lerp(float3(.46,.41,.36),float3(.76,.73,.65),sky);
 float3 diff=env+key*float3(.44,.365,.275)+saturate(dot(N,float3(-.86,.48,.15)))*.19;
 diff*=lerp(float3(1,1,1),saturate(_GalleryLit.rgb*.76+_GalleryShade.rgb),.29);
 float edge=pow(saturate(1-dot(N,eye)),3);
 float glint=pow(saturate(dot(N,normalize(eye+L))),33);
 float3 R=reflect(-eye,N);
 float band=pow(saturate(1-abs(R.y-.22)),9)+pow(saturate(1-abs(R.y+.38)),13)*.41;
 float3 c=base*diff+(glint*.65+band*.41+edge*.19)*lerp(float3(.038,.033,.027),base+.09,_Metal);
 c*=lerp(.63,1,smoothstep(0,.4,v.wp.y));
 float opacity=1;
 if(_Mode==1){c=float3(.42,.62,.56)*diff+glint*.22+edge*.31;opacity=.25+.44*edge;}
 if(_Mode==3)c=float3(1.85,1.39,.83);
 if(_Mode==4){
  // Ambient light inside the desk falls off under the drawer and at the joints.
  float2 uv=saturate(v.uv);
  float side=min(uv.x,1-uv.x);
  float ao=(1-.30*exp(-side*16))*(1-.48*exp(-(1-uv.y)*6.0))*(1-.27*exp(-uv.y*12));
  float3 bounce=lerp(float3(.80,.80,.80),saturate(.29*_GalleryLit.rgb+_GalleryShade.rgb),.58);
  c=base*bounce*ao*(1.04-.22*uv.y);
 }
 c=lerp(c,_GalleryHaze.rgb,saturate((length(sight)-3)*_GalleryHaze.a*.6));
 return float4(c,opacity);
 }
 ENDCG
 }
 }
}
