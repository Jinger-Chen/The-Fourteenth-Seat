Shader "Rotunda/Open pages" {
 Properties{
  _MainTex("First opening",2D)="white"{}
  _Second("Second opening",2D)="white"{}
  _Color("Binding",Color)=(.17,.09,.03,1)
  _Progress("Page turn",Range(0,1))=0
 }
 SubShader{ Tags{"RenderType"="Opaque"}
 Pass {Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 n:TEXCOORD1;float2 part:TEXCOORD2;};
 sampler2D _MainTex,_Second;
 float4 _Color;float _Progress;
 V vert(appdata_full v){
  V o;o.p=UnityObjectToClipPos(v.vertex);o.n=UnityObjectToWorldNormal(v.normal);
  o.uv=v.texcoord.xy;o.part=v.texcoord1.xy;return o;
 }
 float4 frag(V i, float facing:VFACE):SV_Target{
  float3 n=normalize(i.n);
  float3 light=normalize(float3(-.43,.65,-.96));
  float k=i.part.x;
  if(n.z>0)n=-n;
  float diffuse=saturate(dot(light,n));
  float3 c;
  if(k<.5||k>4.5){
   bool flying=k>4.5;
   float2 uv=i.uv;
   // Back of the lifted paper has the left page of the next opening.
   float second= flying ? (facing<0?1.:0.) : (_Progress>=1 || (_Progress>0 && uv.x>.5)?1.:0.);
   if(flying)uv.x=.5+(.5-second)*uv.x;
   c=lerp(tex2D(_MainTex,uv),tex2D(_Second,uv),second).rgb;
   float edge=abs(uv.x*2-1);
   float crease=1-.40*exp(-edge*22)-.17*exp(-edge*6);
   float cast=1;
   if(!flying && _Progress>0 && _Progress<1){
    float sweep=cos(_Progress*3.14159);
    cast-=.27*exp(-abs(uv.x*2-1-sweep)*5)*sin(_Progress*3.14159);
   }
   c*=crease*cast*(.63+.45*diffuse)*(1-.07*edge);
   c+=float3(.023,.019,.012)*exp(-abs(edge-.23)*11);
  }else if(k<1.5){
   float strata=cos(6.2831853*i.uv.y*21)*saturate(1-fwidth(i.uv.y)*14);
   c=float3(.69,.514,.301)*(.72+.28*diffuse+.105*strata);
   c*=.78+.22*smoothstep(0,.035,i.uv.y);
  }else if(k<2.5)c=_Color.rgb*(.9+.48*diffuse);
  else if(k<3.5)c=float3(.87,.71,.46);
  else c=float3(.47,.087,.024)*(.9+.19*diffuse);
  return half4(saturate(c*i.part.y),1);
 }
 ENDCG
 }}
}
