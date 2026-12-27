Shader "Rotunda/Plain volume" {
 Properties{_MainTex("Spine",2D)="white"{} _Jacket("Front",2D)="white"{} _Color("Cloth",Color)=(1,1,1,1)
 _Focus("Viewer",Range(0,1))=0 _Display("Study",Float)=0}
 SubShader{Tags{"RenderType"="Opaque"}
 Pass{Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 n:TEXCOORD1;float3 dir:TEXCOORD2;float2 type:TEXCOORD3;};
 sampler2D _MainTex,_Jacket;float4 _Color,_GalleryHaze,_GalleryLit,_GalleryShade;float _Focus,_Display;
 V vert(appdata_full v){
  V o;o.p=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.type=v.texcoord1.xy;
  o.n=UnityObjectToWorldNormal(v.normal);o.dir=_WorldSpaceCameraPos-mul(unity_ObjectToWorld,v.vertex).xyz;return o;
 }
 half4 frag(V i):SV_Target{
  float3 eye=normalize(i.dir),n=normalize(i.n);
  n=dot(n,eye)<0?-n:n;
  if(_Display>.5){eye=float3(0,0,-1);n=dot(n,eye)<0?-n:n;}
  float3 light=(_Display>.5)?normalize(float3(.46,.76,-.68)):normalize(eye+float3(-.22,.95,.08));
  float side=saturate(dot(n,eye)), sun=saturate(dot(n,light));
  float3 tex=_Color.rgb;
  if(i.type.x<.5){
   float frequency=48;
   float striation=cos(i.uv.x*frequency*6.2832)*saturate(1-fwidth(i.uv.x)*frequency);
   float margin=min(i.uv.x,1-i.uv.x);
   tex=float3(.86,.692,.475)*(.88+.071*striation+.025*cos(i.uv.x*44))*(.56+.44*smoothstep(0,.135,margin));
  }else if(i.type.x>2.5)tex=tex2D(_Jacket,i.uv).rgb;
  else if(i.type.x>1.5)tex=tex2D(_MainTex,i.uv).rgb;
  float glint=pow(saturate(dot(n,normalize(light+eye))),22);
  float3 col=tex*(.43+.50*sun+.35*side)*i.type.y;
  col+=float3(.96,.93,.82)*(.042*glint+.018*pow(1-side,3));
  if(_Display>.5){
   if(i.type.x>.5){
    float height=i.type.x>1.5?saturate(i.uv.y):.5;
    float tilt=lerp(.91,1.06,height);
    col=tex*(.40+.71*sun+.21*side)*tilt*i.type.y;
    col+=float3(.94,.92,.85)*(.016*glint+.013*pow(1-side,2));
   }
   return float4(saturate(col),1);
  }
  // The same olive shade and amber key that illuminate the surrounding shelves.
  float3 ambient=saturate(.49*_GalleryLit.rgb+.65*_GalleryShade.rgb);
  float3 room=lerp(float3(.76,.66,.49),ambient,.46);
  col*=room*(.77+.18*_Focus);
  col=min(col,.49);
  col=lerp(col,_GalleryHaze.rgb,saturate((length(i.dir)-2)*_GalleryHaze.a*.72));
  return float4(col,1);
 }
 ENDCG
 }}
}
