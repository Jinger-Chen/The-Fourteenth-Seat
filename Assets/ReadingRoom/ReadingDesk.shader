Shader "Rotunda/Reading desk" {
 Properties { _MainTex ("Spread",2D)="white"{} _Color("Binding",Color)=(.2,.12,.07,1) _Focus("Reader",Range(0,1))=0 }
 SubShader {Tags {"RenderType"="Opaque"}
 Pass { Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 n:TEXCOORD1;float3 dir:TEXCOORD2;float2 part:TEXCOORD3;};
 sampler2D _MainTex;float4 _Color,_GalleryHaze,_GalleryLit,_GalleryShade;float _Focus;
 V vert(appdata_full v){
  V o;o.p=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.part=v.texcoord1.xy;
  o.n=UnityObjectToWorldNormal(v.normal);o.dir=_WorldSpaceCameraPos-mul(unity_ObjectToWorld,v.vertex).xyz;return o;
 }
 float4 frag(V i):SV_Target{
  float3 eye=normalize(i.dir),n=normalize(i.n);
  n=dot(n,eye)<0?-n:n;
  float3 L=normalize(float3(-.48,.91,.28));
  float3 tint=tex2D(_MainTex,i.uv).rgb;
  if(i.part.x>.5)tint=_Color.rgb;
  if(i.part.x>1.5)tint=float3(.51,.34,.179)*(.91+.08*cos(i.uv.y*63));
  if(i.part.x>2.5)tint=float3(.105,.051,.021);
  if(i.part.x>3.5)tint=float3(.49,.26,.082);
  float3 ambient=lerp(float3(.73,.65,.51),saturate(.52*_GalleryLit.rgb+.56*_GalleryShade.rgb),.37);
  float3 col=tint*(.55*ambient+.46*saturate(dot(n,L))+.14*_Focus)*i.part.y;
  if(i.part.x>3.5)col+=.27*pow(saturate(dot(n,normalize(L+eye))),16)*float3(1,.81,.44);
  col=lerp(col,_GalleryHaze.rgb,saturate((length(i.dir)-2)*_GalleryHaze.a*.72));
  return float4(col,1);
 }
 ENDCG
 }}
}
