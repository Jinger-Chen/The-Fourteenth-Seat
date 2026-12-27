Shader "SkyLift/Crystal" {
 Properties { _Sheen ("Reflection strength",Range(0,2))=1 }
 SubShader {
  Tags {"Queue"="Transparent+5" "RenderType"="Transparent"}
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "Skyline.cginc"
   float _Sheen;
   struct Var {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float2 uv:TEXCOORD1;};
   Var vert(appdata_base v){Var o;o.pos=UnityObjectToClipPos(v.vertex);o.p=mul(unity_ObjectToWorld,v.vertex).xyz;o.uv=v.texcoord;return o;}
   half4 frag(Var i):SV_Target {
     float3 ray=normalize(i.p-_WorldSpaceCameraPos.xyz);
     float h=i.uv.x-i.uv.y*.225+ray.x*.08;
     float band=smoothstep(.125,.21,h)*(1-step(.212,h))+.51*step(.222,h)*(1-smoothstep(.222,.251,h))+.28*step(.724,h)*(1-smoothstep(.724,.83,h));
     float lamp=exp(-98*abs(abs(ray.x)-.581))*smoothstep(.18,.21,i.uv.y)*(1-smoothstep(.7,.82,i.uv.y));
     float f=.007+.070*band+.12*lamp;
     float3 c=lerp(float3(.396,.69,.858),float3(1,.77,.411),saturate(lamp*3+.12*band));
     return half4(c,f*_Sheen*lerp(.88,.50,_Vista.y));
   }
   ENDCG
  }
 }
}
