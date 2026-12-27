Shader "Hidden/Rotunda/BookInk" {
 Properties{ _MainTex ("Ink",2D)="white"{} }
 SubShader{ Cull Off ZWrite Off ZTest Always
 Pass{
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 half4 frag(v2f_img v):SV_Target{
  half3 c=tex2D(_MainTex,v.uv).rgb;
  return half4(GammaToLinearSpaceExact(c.r),GammaToLinearSpaceExact(c.g),GammaToLinearSpaceExact(c.b),tex2D(_MainTex,v.uv).a);
 }
 ENDCG
 }
 }
}
