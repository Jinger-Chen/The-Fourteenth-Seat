#ifndef CABIN_CEL_INCLUDED
#define CABIN_CEL_INCLUDED
#include "Skyline.cginc"
float4 _CabinPivot;
float3 localCabin(float3 p) {
 p-=_CabinPivot.xyz;p.xz*=1-2*_CabinPivot.w;return p;
}
float3 localDir(float3 v) {v.xz*=1-2*_CabinPivot.w;return v;}
float cut(float x,float edge) {
 float w=clamp(.62*fwidth(x),.00035,.09);
 return smoothstep(edge-w,edge+w,x);
}
float stroke(float x,float a,float b){return cut(x,a)-cut(x,b);}
float3 skyInk(){return tri(float3(.67,.74,.785),float3(.494,.631,.621),float3(.520,.565,.729));}
// Compress values only on cabin surfaces, in display space before conversion.
float3 cabinTone(float3 c){
 return lerp(float3(.39,.397,.421),c,.81);
}
float panes(float3 p) {
 float x=p.x-.47*p.z+.24*p.y;
 return saturate(stroke(x,-1.52,-.76)+stroke(x,.09,.94)+.58*stroke(x,1.16,1.58));
}
float3 enamel(float3 c,float3 p,float3 n,float3 v,float metal,float lamp,float timber){
 float key=dot(n,normalize(float3(.452,.687,.582)));
 float sun=panes(p);
 float lit=cut(key+.2*sun,.15);
 float bright=cut(key+.175*sun,.72);
 float3 cold=skyInk();
 float3 ivory=float3(1,.912,.75);
 float3 r=reflect(-v,n);
 float3 color;
 float3 u=abs(p);
 if(lamp>.31){
    float q=.57*n.x+.35*n.y+.18*n.z;
    color=lerp(float3(.695,.589,.475),float3(.935,.837,.695),cut(q,-.32));
    color=lerp(color,float3(1,.953,.833),cut(q,.16));
    return color*(.94+.077*lamp);
 }
 if(metal>.265){
    // Wide bands of reflected window light on brushed brass.
    float g=r.x*.82+r.y*.66+.36*r.z+p.x*.14+p.y*.124+.047*p.z;
    float a=sin(g*3.4+.33);
    float t=length(c)*.577;
    float3 bronze=lerp(float3(.296,.249,.223),float3(.855,.758,.606),saturate(t*1.33));
    color=lerp(float3(.221,.233,.283),bronze,.46+.31*lit+.13*bright);
    color=lerp(color,bronze*.62+float3(.052,.049,.056),.56*(1-cut(a,-.47)));
    color=lerp(color,lerp(bronze,ivory,.246),cut(a,.29)*.69);
    color=lerp(color,float3(.976,.907,.781),cut(a,.805)*.50);
    color*=.69+.31*cut(t,.39);
    if(lamp>.05)color=lerp(color,ivory,.49);
    return saturate(color);
 }
 float facingWall=1-cut(abs(n.y),.68);
 float3 ink=float3(.064,.078,.123);
 float3 base=lerp(c*float3(.818,.917,1.08)+float3(.006,.023,.048),float3(.107,.094,.127)+c*.48,timber);
 float across=abs(p.x)*.5+p.y+.84*p.z;
 float high=stroke(across,.24,1.49);
 float shade=cut(p.y+.8*p.z+.46*u.x,.17);
 float bounce=(1.-cut(u.x+.46*p.y,2.29))*step(.2,p.y);
 float arc=abs(atan2(p.x,p.z));
 float beam=stroke(arc,1.62,2.46)*cut(p.y,1.1)*cut(3.63-p.y,abs(arc-2.042)*2.0)*cut(p.y-1.27,abs(arc-2.042)*2.85);
 float diagonal=cut(p.z+.35*p.y-.25*p.x,1.845);
 color=lerp(ink*.72,base,.44+lit*.426+bright*.15);
 color+=cold*(.058*lit+.033*bright+.056*diagonal+.04*shade);
 color+=float3(.115,.082,.044)*beam;
 color+=high*facingWall*(.04+cold*.025)*(.55+.45*lit);
 // Graphic shadows cast by the sconce, button box and chair backs onto the curved timber.
 float acrossWall=2.3*(arc-2.042);
 float cabinet=cut(length(p.xz),2.25);
 float sconce=1.-cut(max(abs(acrossWall-.083)-.252,abs(p.y-3.043)-.534),.0);
 float console=1.-cut(max(abs(acrossWall-.116)-.681,abs(p.y-1.092)-.835),.0);
 float seat=1.-cut(max(abs(abs(acrossWall-.071)-.66)-.46,p.y-.931+.121*abs(acrossWall)),0);
 float block=max(sconce,p.x>0?console:seat);
 color=lerp(color,ink,cabinet*block*.47);
 // Tapered ray field just behind the moving needle, in panel coordinates.
 float2 dial=float2(dot(p.xz,float2(-.45399,-.89101)),p.y-1.34);
 float dist=length(dial);
 float field=(1.-cut(abs(dot(p.xz,float2(.89101,-.45399))-1.965),.032))*cut(p.x,1.);
 float ringMask=stroke(dist,.243,.421)*cut(dial.y,.008)*field;
 float rays=cos(atan2(dial.y,dial.x)*16.);
 color+=ringMask*(.037+.042*cut(rays,.49))*float3(1,.775,.42);
 color+=.022*bounce;
 color=lerp(color,ink,step(.012,c.r)*(1.-cut(p.y,.16))*.205);
 return color;
}
// Project the two chairs onto the floor in the same local system as the glass.
float chairShade(float2 q){
 float2 h=float2(abs(q.x),q.y);
 float seat=1-cut(max(h.x-.339,abs(h.y-1.74)-.41),0);
 float hoof=1-cut(length(h-float2(.15,1.20)),.125);
 float side=1-cut(max(abs(h.x-.36)-.03,abs(h.y-1.724)-.391),0);
 return saturate(seat*.77+hoof*.88+side);
}
float3 parquet(float3 p,float3 c,float3 v,float3 reflection,float base){
 float2 q=p.xz;
 float radius=length(q);
 float arc=abs(atan2(q.x,q.y));
 float f=cut(q.y+.22*q.x,-.95);
 float pool=cut(q.y-.195*q.x,-.48);
 float beam=panes(p);
 float2 a=mul(float2x2(-.17365,.9848,-.9848,-.17365),q);
 float2 b=mul(float2x2(-.6947,.71934,-.71934,-.6947),q);
 float occl=max(chairShade(a),chairShade(b));
 float shadow=cut(radius,2.076)+1-cut(q.y,-1.655);
 float3 shade=float3(.088,.099,.149);
 float3 tile=lerp(shade,float3(.169,.191,.241),f);
 tile+=.052*pool+beam*(.029+.081*pool)*skyInk();
 float grey=dot(c,float3(.28,.58,.14));
 float3 facet=lerp(c*float3(.871,.875,1.08),c*float3(1.07,.988,.831),cut(grey,.36));
 facet*=.805+.13*pool+.096*beam;
 float3 color=lerp(facet,tile,base);
 float graphic=smoothstep(.133,.235,dot(reflection,float3(.29,.57,.14)));
 color+=base*(.033*graphic+.019*cut(reflection.r,.59))*float3(1,.92,.83);
 float radial=abs(frac(arc*1.90986)-.5);
 color*=1.-base*.19*(1.-cut(radial,.006))*cut(radius,1.34);
 color=lerp(color,float3(.071,.086,.132),.52*saturate(shadow+occl));
 return color;
}
#endif
