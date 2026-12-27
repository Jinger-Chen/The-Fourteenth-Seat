#ifndef DECO_SKY
#define DECO_SKY
// x = jade, y = blue hour, z = fixed cloud phase, w = fixed sky reference height
float4 _Vista;
float3 tri(float3 a,float3 b,float3 c) { return lerp(lerp(a,b,_Vista.x),c,_Vista.y); }
float hash21(float2 p) {
    float3 p3=frac(float3(p.xyx)*float3(.1031,.1030,.0973));
    p3+=dot(p3,p3.yzx+33.33);
    return frac((p3.x+p3.y)*p3.z);
}
// Display-space value of green paint, before conversion to linear light.
#define JADE_VALUE 0.90
float diskY() {return (536-_Vista.w)/1222.0-.009*_Vista.y;}
float3 linearPaint(float3 s) {return max(0,s*s*(s*.305+.692)+s*.003);}
float mist(float d) {
    float density=lerp(lerp(.00045,.00109,_Vista.x),.00036,_Vista.y);
    return (1-exp(-max(0,d-132)*density));
}
float3 haze(float3 dir, float h) {
    float v=length(float2(dir.x,dir.y-diskY()*.83));
    float3 cold=tri(float3(.57,.749,.879),float3(.091,.354,.276),float3(.191,.273,.527));
    float3 hot=tri(float3(1,.827,.631),float3(.091,.354,.276),float3(.365,.295,.492));
    return lerp(cold,hot,saturate(exp(-v*4.35)*.97+smoothstep(.11,.5,dir.y)*.25));
}
#endif
