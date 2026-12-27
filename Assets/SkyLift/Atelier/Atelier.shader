Shader "SkyLift/Atelier"{
 Properties{
  _MainTex("Original weave",2D)="white"{}
  _Part("Surface",Float)=0
  _Tier("Shade",Float)=0
 }
 SubShader{
  Tags {"RenderType"="Opaque"}
  Cull Off
  Pass{
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Part,_Tier;
   #include "../Cel.cginc"
   struct v2f{float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;};
   v2f vert(appdata_base a){
    v2f o;o.pos=UnityObjectToClipPos(a.vertex);o.p=mul(unity_ObjectToWorld,a.vertex).xyz;
    o.n=UnityObjectToWorldNormal(a.normal);o.uv=a.texcoord;return o;
   }
   half4 frag(v2f i):SV_Target{
    float3 n=localDir(normalize(i.n));
    float3 p=localCabin(i.p);
    float3 light=float3(.997,.944,.785);
    if(_Part<.5){
      float q=dot(tex2D(_MainTex,i.uv).rgb,float3(.27,.57,.16));
      float stripe=smoothstep(.105,.224,q);
      float3 cloth=lerp(float3(.194,.195,.235),float3(.833,.788,.693),stripe);
      float h=dot(n,normalize(float3(.6,.75,.44)));
      float x=p.x-.41*p.z-.62*p.y;
      float lit=cut(h,.33);
      float gold=stroke(x,-1.88,-1.36)+stroke(x,-1.10,-.602);
      float shade=1.-cut(p.y-.23*p.z,.90);
      float3 dark=cloth*float3(.613,.671,.752)+float3(.009,.015,.047);
      float3 body=lerp(dark,cloth,.34*lit+.45*gold+.13*cut(h,.78)+.07*(1-shade));
      body=lerp(body,light,.14*cut(h,.64)*gold*stripe);
      return half4(linearPaint(cabinTone(body)),1);
    }
    float r=length(p.xz);
    float extent=_Tier<1.5?.178:_Tier<2.5?.455:_Tier<3.5?.291:.191;
    float u=saturate(r/extent);
    float slope=.056*n.x+.077*n.z;
    float3 col=lerp(float3(.273,.271,.321),float3(.637,.548,.462),cut(u+slope,.558));
    col=lerp(col,float3(.914,.802,.644),cut(u+slope,.764));
    col=lerp(col,light,cut(u,.920));
    if(_Part<1.5){
      col=lerp(float3(.292,.298,.367),float3(.922,.861,.752),cut(dot(n,float3(.513,.731,.461)),.381));
    }
    if(_Part>2.5)col=lerp(float3(1.06,1.02,.892),float3(.937,.839,.66),cut(r,.081));
    return half4(linearPaint(cabinTone(col)),1);
   }
   ENDCG
  }
 }
}
