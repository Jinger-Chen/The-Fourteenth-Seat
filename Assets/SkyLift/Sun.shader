Shader "SkyLift/Stratosphere" {
Properties { _Power ("Sunlight",Range(.1,2))=1 }
SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.5
 #include "UnityCG.cginc"
 #include "Skyline.cginc"
 float _Power;
 struct v2f{float4 pos:SV_POSITION; float3 ray:TEXCOORD0;};
 v2f vert(appdata_base i){v2f o;o.pos=UnityObjectToClipPos(i.vertex);o.ray=i.vertex.xyz;return o;}
 // Sky paint is specified in display RGB. Only the final value is converted to linear light.
 float3 cloud(float3 sky,float2 uv,float2 pos,float width,float depth,float phase,float strength) {
   float x=(uv.x-pos.x)/width;
   float u=max(0,1-x*x);
   float body=pow(u,.62);
   float q=x*10.95+phase, z=uv.y-pos.y;
   float top=body*(.85+.17*sin(q)+.089*sin(1.91*q+phase)+.05*cos(3.7*q+.43)+.022*cos(5.8*q));
   float bottom=body*(-.18+.04*sin(q)+.03*cos(1.93*q));
   float y=z/depth;
   float alpha=smoothstep(0,.002,min(y-bottom,top-y)*depth)*smoothstep(0,.04,u);
   float t=(top-y)/max(.14,top-bottom);
   float3 lapis=lerp(float3(.974,.409,.37),float3(.686,.245,.347),smoothstep(.29,.32,t));
   lapis=lerp(lapis,float3(.355,.185,.318),smoothstep(.79,.82,t));
   float3 ice=lerp(float3(1,.947,.952),float3(.756,.79,.896),smoothstep(.02,.74,t));
   ice+=float3(.01,.023,.043)*sin(x*2+phase);
   float3 jade=lerp(float3(.53,.905,.685),float3(.046,.25,.207),smoothstep(.02,.76,t));
   float edge=1-smoothstep(.03,.25,abs(y-top));
   float3 c=tri(ice,jade+.054*edge,lapis);
   if(_Vista.x>.5){
     float wisp=exp(-pow(abs(4.5*(top-y)),2))*body;
     float veil=exp(-pow(abs(2.2*(y-bottom)),2))*body;
     return sky+strength*(wisp*.40-veil*.155)*float3(.77,1,.78);
   }
   return lerp(sky,c,strength*alpha);
 }
 half4 frag(v2f i):SV_Target {
   float3 ray=normalize(i.ray);
   float2 p=float2(atan2(ray.x,ray.z),asin(clamp(ray.y,-1,1)));
   float h=atan(diskY());
   p.y-=h;
   float r=length(p),a=atan2(p.y,p.x);
   float axial=exp(-abs(p.x)*2.76),ax=abs(p.x),v=p.y;
   float rays=.45+.19*cos(38*a)+.16*sin(66*a)+.14*cos(94*a)+.048*sin(122*a);
   float3 c;
   if(_Vista.y>.5) {
     // Coral cloudbank, with three sharply delineated ribbons against blue dusk.
     float3 low=lerp(float3(.244,.21,.387),float3(.567,.25,.355),smoothstep(-.45,-.154,v));
     float3 dusk=lerp(low,float3(.77,.416,.468),smoothstep(-.195,-.022,v));
     dusk=lerp(dusk,float3(.411,.346,.491),smoothstep(-.014,.129,v));
     dusk=lerp(dusk,float3(.171,.273,.447),smoothstep(.083,.333,v));
     dusk=lerp(dusk,float3(.077,.124,.269),smoothstep(.279,.71,v));
     float core=exp(-r*4.97);
     c=dusk+float3(.237,.136,.106)*core+float3(.11,.09,.05)*exp(-abs(v+.022)*30)*axial;
     c+=float3(.018,.016,.01)*rays*core;
     float s=step(0,p.x);
     c=cloud(c,float2(ax,v),float2(.605,-.008+.009*s),.344,.085,2.47+2.0*s,1);
     c=cloud(c,float2(ax,v),float2(.715,-.084+.008*s),.383,.021,.78+2*s,.78);
     c=cloud(c,float2(ax,v),float2(1.34,.111),.274,.052,.34+s,.76);
     c=lerp(c,float3(1.10,.993,.725),1-smoothstep(.058,.0594,r));
   }else if(_Vista.x>.5){
     // Deep green overhead, pale green light below the horizon, a cinnabar sun.
     c=lerp(float3(.079,.386,.298),float3(.423,.856,.569),smoothstep(-.428,-.09,v));
     c=lerp(c,float3(.128,.542,.377),smoothstep(-.06,.157,v));
     c=lerp(c,float3(.014,.242,.195),smoothstep(.13,.318,v));
     c=lerp(c,float3(.006,.109,.104),smoothstep(.316,.84,v));
     // Flat, pigment-red disc. The sky changes only with elevation, without radial falloff.
     c=lerp(c,float3(.18,.54,.412),.32*(1-smoothstep(-.01,.23,v)));
     float2 w=float2(p.x,v+.002*sin(23*p.x)+.0009*sin(p.x*73));
     c=cloud(c,w,float2(.31,.24),.39,.012,3,.124);
     c=cloud(c,w,float2(-.34,.199),.382,.010,6,.139);
     c=cloud(c,w,float2(.64,.128),.452,.026,4,.179);
     c=cloud(c,w,float2(-.64,.127),.497,.023,2,.204);
     c=cloud(c,w,float2(.38,-.087),.328,.022,4,.084);
     c=cloud(c,w,float2(-.51,-.094),.39,.024,1,.11);
     c*=JADE_VALUE;
     c=lerp(c,float3(.961,.142,.058),1-smoothstep(.074,.0756,r));
   }else{
     c=lerp(float3(.472,.691,.855),float3(.854,.905,.977),smoothstep(-.398,-.129,v));
     c=lerp(c,float3(1,.851,.712),smoothstep(-.133,-.026,v));
     c=lerp(c,float3(1,.968,.899),smoothstep(-.023,.065,v));
     c=lerp(c,float3(.87,.905,1),smoothstep(.06,.17,v));
     c=lerp(c,float3(.488,.858,.992),smoothstep(.133,.312,v));
     c=lerp(c,float3(.198,.674,.908),smoothstep(.338,.764,v));
     float side=step(0,p.x);
     c=cloud(c,float2(ax,v),float2(.468,.076+.019*side),.319,.077,1.46+side*4,.996);
     c=cloud(c,float2(ax,v),float2(.243,-.045+.006*side),.129,.019,2+side,.802);
     c=cloud(c,float2(ax,v),float2(.591,-.079+.012*side),.441,.037,2+side,.839);
     c=cloud(c,float2(ax,v),float2(.867,.235+.007*side),.262,.057,1+side,.792);
     c=cloud(c,float2(ax,v),float2(.39,.19-.035*side),.122,.012,3+side,.91);
     float halo=exp(-r*7.8);
     c=lerp(c,float3(1.23,1.07,.81),halo*(.79+.27*rays));
     float gleam=exp(-500*abs(v+.051))+.83*exp(-520*abs(v+.04))+.46*exp(-490*abs(v-.042));
     c+=float3(.331,.23,.113)*gleam*exp(-6*ax);
     c=lerp(c,float3(1.37,1.31,1.18),1-smoothstep(.083,.0845,r));
   }
   return half4(linearPaint(c)*_Power,1);
 }
 ENDCG
 }
}
}
