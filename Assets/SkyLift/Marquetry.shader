Shader "SkyLift/Marquetry" {
 Properties {
  _Color ("Enamel",Color)=(.12,.13,.18,1)
  _Metal ("Polished edges",Range(0,1))=0
  _Lamp ("Luminance",Range(0,5))=0
  _Finish ("Finish",Float)=0
  _Wear ("Veining",Range(0,1))=0
 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Cull Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma target 3.5
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "Cel.cginc"
   float4 _Color;float _Metal,_Lamp,_Wear,_Finish;
   sampler2D _CabinReflection;
   float _MirrorStrength;
   struct Var {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 screen:TEXCOORD2;};
   Var vert(appdata_base v){
    Var o;o.pos=UnityObjectToClipPos(v.vertex);o.screen=ComputeScreenPos(o.pos);o.p=mul(unity_ObjectToWorld,v.vertex).xyz;o.n=UnityObjectToWorldNormal(v.normal);return o;
   }
   float4 frag(Var i,half face:VFACE):SV_Target {
    float3 n=normalize(i.n)*(face>=0?1:-1), v=normalize(_WorldSpaceCameraPos.xyz-i.p);
    float3 p=localCabin(i.p); n=localDir(n);v=localDir(v);
    float3 pigment=LinearToGammaSpace(_Color.rgb);
    float3 result;
    if(_Finish==3||p.y<.021&&abs(n.y)>.85){
      float2 uv=i.screen.xy/i.screen.w;
      float3 refl=tex2Dlod(_CabinReflection,float4(uv,0,1.45)).rgb*_MirrorStrength;
      result=parquet(p,pigment,v,refl,_Finish==3?1:0);
    }else{
      result=enamel(pigment,p,n,v,_Metal,_Lamp,_Finish==1?1:0);
    }
    float luma=dot(result,float3(.295,.59,.115));
    result=lerp(luma.xxx,result,.836);
    // Keep the active switch and the lamps readable.
    result=lerp(cabinTone(result),result,.51*step(.31,_Lamp));
    return half4(linearPaint(result),1);
   }
   ENDCG
  }
 }
}
