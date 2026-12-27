Shader "Rotunda/Library monitor" {
 Properties{_MainTex("Record",2D)="white"{} _Focus("Reader",Range(0,1))=0}
 SubShader{ Tags{"Queue"="Geometry+5" "RenderType"="Opaque"}
 Pass { Cull Off
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;float _Focus;
 float4 frag(v2f_img f):SV_Target{
  float2 uv=f.uv,p=uv-.5;
  float3 stamp=tex2D(_MainTex,uv).rgb;
  float scan=.98+.02*cos(uv.y*580)*saturate(1-fwidth(uv.y)*88);
  float rim=saturate(1.17-dot(p,p)*1.55);
  float sheen=pow(saturate(1-abs(p.y+.48*p.x-.25)),15);
  return float4(stamp*(.85+.21*_Focus)*scan*rim+sheen*float3(.029,.045,.040),1);
 }
 ENDCG
 }}
}
