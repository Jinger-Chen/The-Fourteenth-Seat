Shader "Hidden/Rotunda/ReadingLens" {
 Properties { _MainTex ("Camera",2D)="white"{} }
 SubShader { Cull Off ZWrite Off ZTest Always
 CGINCLUDE
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _MainTex_TexelSize;
 half3 sampleLens(float2 uv, float2 d) {
  half3 c=tex2D(_MainTex,uv).rgb*4;
  c+=2*(tex2D(_MainTex,uv+d.xy).rgb+tex2D(_MainTex,uv-d.xy).rgb);
  c+=2*(tex2D(_MainTex,uv+float2(d.x,-d.y)).rgb+tex2D(_MainTex,uv+float2(-d.x,d.y)).rgb);
  c+=tex2D(_MainTex,uv+float2(2*d.x,0)).rgb+tex2D(_MainTex,uv-float2(2*d.x,0)).rgb;
  c+=tex2D(_MainTex,uv+float2(0,2*d.y)).rgb+tex2D(_MainTex,uv-float2(0,2*d.y)).rgb;
  return c/16;
 }
 half4 down(v2f_img v):SV_Target {return half4(sampleLens(v.uv,_MainTex_TexelSize.xy*1.3),1);}
 half4 lens(v2f_img v):SV_Target {
  half3 c=sampleLens(v.uv,_MainTex_TexelSize.xy*1.23);
  c*=.6/(1+3.2*max(c.r,max(c.g,c.b)));
  return half4(c,1);
 }
 ENDCG
 Pass{
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment down
 ENDCG
 }
 Pass{
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment lens
 ENDCG
 }
 }
}
