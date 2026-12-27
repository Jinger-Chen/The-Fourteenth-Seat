Shader "SkyLift/SatinGlass" {
 SubShader {
  Tags {"RenderType"="Transparent" "Queue"="Transparent+9"}
  Cull Back ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass{
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "../Cel.cginc"
   struct v2f{float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;};
   v2f vert(appdata_base a){v2f o;o.pos=UnityObjectToClipPos(a.vertex);o.p=mul(unity_ObjectToWorld,a.vertex).xyz;o.n=UnityObjectToWorldNormal(a.normal);return o;}
   half4 frag(v2f i):SV_Target{
    float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos.xyz-i.p);
    float3 p=localCabin(i.p);
    float3 ray=localDir(reflect(-v,n));
    float q=ray.x*.58+ray.y*1.18+.58*p.y-.48*p.z;
    float glint=stroke(q,.389,.58)+stroke(q,-.238,-.071);
    float3 paint=lerp(float3(.251,.321,.407),float3(.493,.632,.698),cut(ray.y,-.25));
    paint=lerp(paint,float3(.808,.855,.834),glint*.39);
    return half4(linearPaint(paint),.156+glint*.071);
   }
   ENDCG
  }
 }
}
