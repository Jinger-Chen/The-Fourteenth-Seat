Shader "Rotunda/Gallery print" {
 Properties {
  _MainTex ("Original art",2D)="white"{}
  _Wash("Pigment softening",Range(0,1))=.13
  _Paper("Exposure",Range(.3,1.4))=.95
  _Metal("Metal",Range(0,1))=0
 }
 SubShader {Tags{"RenderType"="Opaque"} Pass {Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _MainTex_TexelSize;
 float _Wash,_Paper,_Metal;
 float4 _GalleryHaze,_GalleryShade,_GalleryLit;
 struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 dir:TEXCOORD1;float3 normal:TEXCOORD2;float4 cell:TEXCOORD3;};
 V vert(appdata_full v){
  V o;o.p=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.cell=v.texcoord1;
  o.dir=_WorldSpaceCameraPos-mul(unity_ObjectToWorld,v.vertex).xyz;
  o.normal=UnityObjectToWorldNormal(v.normal);return o;
 }
 half4 frag(V i):SV_Target{
  float3 n=normalize(i.normal);float3 v=normalize(i.dir);n=dot(n,v)<0?-n:n;
  // Use the original derivatives, before clamping. A distant or grazing
  // view must not pull an adjacent tile into the edge of a print.
  float2 dx=ddx(i.uv),dy=ddy(i.uv);
  float2 uv=i.uv;
  if(i.cell.z>i.cell.x && i.cell.w>i.cell.y){
   float2 extent=(i.cell.zw-i.cell.xy)*_MainTex_TexelSize.zw;
   float span=max(length(dx*_MainTex_TexelSize.zw),length(dy*_MainTex_TexelSize.zw));
   float rate=min(1.,.083*min(extent.x,extent.y)/max(span,.001));
   dx*=rate;dy*=rate;
   float2 guard=max(0.,1.65*span*rate-2.)*_MainTex_TexelSize.xy;
   uv=clamp(uv,i.cell.xy+guard,i.cell.zw-guard);
  }
  float3 tex=tex2Dgrad(_MainTex,uv,dx,dy).rgb;
  float grey=dot(tex,float3(.23,.68,.09));
  float3 ink=lerp(tex,grey*float3(1.12,1.015,.81),_Wash);
  float spot=saturate(dot(n,normalize(float3(-.51,.78,-.35))));
  float3 room=lerp(_GalleryShade.rgb,_GalleryLit.rgb,.32+.46*spot);
  float3 col=ink*_Paper*lerp(room,float3(.91,.84,.73),.4);
  if(_Metal>.5){
   float shine=pow(saturate(dot(reflect(-v,n),normalize(float3(.14,.54,.83)))),10);
   col=tex*(.92+.25*spot)+.11*shine*float3(1,.78,.31);
  }
  float fog=max(0.,length(i.dir)-1.6)*_GalleryHaze.a;
  return float4(lerp(col,_GalleryHaze.rgb,1-exp(-fog*fog)),1);
 }
 ENDCG
 }}
}
