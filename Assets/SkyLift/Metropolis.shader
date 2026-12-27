Shader "SkyLift/Metropolis" {
 Properties {
  _Day ("Gilt",Color)=(.2,.28,.4,1)
  _Jade ("Malachite",Color)=(.04,.25,.2,1)
  _Night ("Cobalt",Color)=(.07,.1,.29,1)
  _Mode ("Facade detail",Float)=0
  _Scale ("Brightness",Range(0,3))=1
 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Cull Off
  Pass {
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "Skyline.cginc"
   half4 _Day,_Jade,_Night;
   float _Mode,_Scale;
   struct Var{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;};
   Var vert(appdata_base i){
    Var o;o.pos=UnityObjectToClipPos(i.vertex);o.w=mul(unity_ObjectToWorld,i.vertex).xyz;
    o.n=UnityObjectToWorldNormal(i.normal);return o;
   }
   half4 frag(Var i,half face:VFACE):SV_Target {
    float3 p=i.w;
    float3 dir=p-_WorldSpaceCameraPos.xyz;
    float d=length(dir);
    dir/=d;
    float3 n=normalize(i.n)*(face>=0?1:-1);
    float ax=abs(p.x);
    float inward=saturate(-sign(p.x)*n.x);
    float crown=saturate(n.y);
    float wall=saturate(1-abs(n.y));
    float main=smoothstep(100,45,ax)*smoothstep(1110,1180,p.z);
    float3 paint=LinearToGammaSpace(tri(_Day.rgb,_Jade.rgb,_Night.rgb));
    float3 gold=tri(float3(1.06,.801,.462),float3(.683,.781,.801),float3(1,.68,.337));
    float3 pearl=tri(float3(1.3,1.055,.72),float3(.791,.905,.966),float3(1.365,.945,.533));
    const float3 ember=float3(1.09,.358,.144);
    float height=saturate(p.y/195);
    float glint=pow(saturate(.5+.5*sin(p.x*.083+p.z*.027-p.y*.043)),8);
    float relief=.66+.27*abs(n.z)+.38*crown+.58*inward+.065*height;
    float3 c=paint*relief;
    float night=_Vista.y, greenLook=_Vista.x, day=1.-max(night,greenLook);
    float farSide=smoothstep(240,907,d);
    float glazing=step(.66,inward);
    // Plan distance to the lift shaft, independent of camera height and view direction.
    // Both front towers, the second pair and the street keep their full night detail.
    float quiet=night*smoothstep(470.,865.,length(p.xz));
    float beacon=night*main;
    if(_Mode==0||_Mode==1||_Mode==4||_Mode==5||_Mode==3) {
     c*=lerp(float3(1,1,1),float3(.82,.775,.72),night);
     c+=float3(.0,.008,.034)*night*(1.-glazing);
    }
    float floorIndex=p.y/3.63;
    float y=frac(floorIndex);
    float2 cell=float2(floor((p.x+.37+p.z)/2.94),floor(floorIndex));
    float seed=hash21(cell);
    float coin=hash21(cell+11.73);
    float occ=smoothstep(.69,.81,seed+.15*hash21(floor(cell*.234)));
    if(_Mode==1) { // relief
      c+=gold*(.055+.23*glint+.12*inward+.18*crown)*(1-.965*_Vista.y);
    } else if(_Mode==2) { // lit fanlights
      float3 lamp=pearl*(.91+.15*glint+.09*crown);
      lamp+=night*float3(.08,.098,.167);
      c=lerp(lamp,lerp(lamp*.22,lamp,.68*coin+.38),_Vista.y*.62);
      c+=float3(.12,.09,.05)*main*(1.-greenLook);
      float2 windowUV=float2((abs(n.x)>.5?p.z:p.x)*.59,p.y*.403);
      if(greenLook>.5){
       // Unlit windows retain their mullions. Group adjoining panes in fixed bays.
       float across=abs(n.x)>.5?p.z:ax;
       float2 bay=float2(floor(abs(across)*.59/4.),floor(p.y*.403/5.));
       float occupied=hash21(bay+float2(13.71,47.83));
       float openBay=step(.38,occupied);
       // Cut a broad diagonal reflection across upper arches instead of black rectangles.
       float roof=p.y+.54*abs(across);
       float sweep=frac(roof/86.+.14);
       float fw=min(.04,fwidth(roof/86.));
       float shade=smoothstep(.355-fw,.358+fw,sweep)*(1.-smoothstep(.937-fw,.94+fw,sweep));
       if(p.y>=49.)openBay=shade;
       float3 smoked=lerp(float3(.064,.166,.153),float3(.142,.304,.263),inward);
       float3 paneLight=lerp(smoked,c,.08+.075*glint+.125*step(.30,sweep)*step(sweep,.354));
       c=lerp(paneLight,c,openBay);
      }
      // Keep the tall windows cold. A few individual panes echo the sun.
      float2 pane=floor(windowUV);
      float warmPane=step(.991,hash21(pane+floor((abs(n.x)>.5?p.x:p.z)*.12)*31.67));
      c=lerp(c,ember,greenLook*warmPane*wall*step(51.,p.y)*(1.-smoothstep(200.,420.,d)));
      float2 border=abs(frac(windowUV)-.5);
      float2 mullion=smoothstep(.455,.497,border)*(1.-smoothstep(.17,.64,fwidth(windowUV)));
      c*=1.-.47*max(mullion.x,mullion.y)*wall;
      // At the terminus read the high arches as two broad pools of amber light.
      c=lerp(c,float3(1.18,.843,.505)*(.93+.07*crown),beacon*.85);
      c=lerp(c,c*.104, greenLook*smoothstep(215.,669.,d));
      // Tint each street globe as one piece, without dividing it into facade panes.
      if(greenLook>.5 && abs(ax-19.)<.7 && abs(p.y-7.24)<.74 && p.z>25 && p.z<126){
       float post=floor((p.z-26.)/11.+.5);
       float interval=abs(post-(p.x>0?1.:3.));
       float signal=1.-step(.25,min(interval,abs(interval-5.)));
       c=lerp(pearl,ember,signal)*(.91+.11*n.y);
      }
      float sidePane=smoothstep(.6,.93,abs(n.x));
      c=lerp(c,lerp(float3(.119,.158,.319),c,.51+.24*coin),night*sidePane*.84);
    } else if(_Mode==3) { // long lancet windows
      float active=smoothstep(.015,.062,y)*smoothstep(.985,.93,y);
      float3 glass=c+gold*(.048+.063*glint)*(1.-_Vista.y);
      float3 sun=lerp(gold*.56,pearl,.18+.62*glint+.33*inward);
      float3 bright=lerp(sun,pearl*_Scale*(.55+.59*coin),_Vista.y);
      float level=lerp(.67+.21*active,(.042+.72*occ)*active,_Vista.y);
      // Far lancets are lit in bays. Leave the axial tower mostly blue, with
      // staggered, mirrored strips along the existing recessed windows.
      float wing=step(.83,hash21(floor(cell/float2(2.,3.))+37.1));
      float distantLevel=wing*(.41+.08*glint);
      float inner=1.-smoothstep(6.,8.,ax);
      float outer=smoothstep(8.,9.,ax)*(1.-smoothstep(14.,16.,ax));
      float core=inner*smoothstep(244.,248.,p.y)*(1.-smoothstep(338.,342.,p.y));
      float flanks=outer*smoothstep(263.,267.,p.y)*(1.-smoothstep(317.,321.,p.y));
      distantLevel=lerp(distantLevel,.51*core+.36*flanks,beacon);
      level=lerp(level,distantLevel,quiet);
      bright=lerp(bright,pearl*.89,quiet);
      c=lerp(glass,bright,level);
      float green=lerp(.038,.60,smoothstep(.74,.93,coin)*.53+.47*glint);
      c=lerp(c,lerp(paint*.81,pearl,green),_Vista.x);
    } else if(_Mode==4) { // cut limestone, with lit offices at night
      float2 uv=float2((n.x*n.x>.47?p.z:p.x)/3.32,floorIndex);
      float2 id=floor(uv);float2 f=frac(uv)-.5;
      float2 aa=min(.22,fwidth(uv)*.55);
      float2 window=1-smoothstep(float2(.188,.281)-aa,float2(.188,.281)+aa,abs(f));
      float power=hash21(id+floor(float2(p.x,p.z)*.03)*8);
      float active=window.x*window.y*wall;
      c+=float3(.019,.029,.034)*active*(1.-.7*_Vista.x);
      // No scattered office lights on the central tower or its crown.
      float office=step(.838+.124*quiet,power)*(1.-beacon);
      c=lerp(c,pearl*(.34+coin*.72),active*office*_Vista.y*(1.-.31*quiet));
      // World-space office lights remain fixed when the passenger moves.
      float3 jadeOffice=lerp(pearl*(.48+.26*coin),ember,step(.969,power));
      c=lerp(c,jadeOffice,greenLook*active*step(.912,power)*step(13.,floorIndex)*(1.-smoothstep(260.,620.,d)));
    } else if(_Mode==5) { // small windows
      float litSmall=occ*(.45+.54*coin);
      float cluster=hash21(floor(cell/float2(2.,2.))+23.17);
      litSmall=lerp(litSmall,step(.926,cluster)*.55,quiet);
      c=lerp(c,pearl*lerp(.32+.72*coin,.83,quiet),wall*lerp(lerp(.10+.27*glint,.022+.064*glint,_Vista.x),litSmall,_Vista.y));
    } else if(_Mode==6) { // roadway
      float lane=abs(frac(ax/4.65)-.5);
      float dash=smoothstep(.026,.008,lane)*step(.48,frac(p.z/8));
      c+=dash*gold*.18;
      c+=gold*.14*exp(-ax*.12);
    } else if(_Mode==7) { // glazed sky bridge
      c=lerp(c,lerp(pearl,ember,greenLook*step(.916,seed))*(.47+.59*seed),wall*.91);
    } else if(_Mode==8) {
      c=lerp(gold,ember,greenLook*(1.-step(1.2,p.y)))*(.85+.25*crown+.25*glint);
    } else if(_Mode==9) { // distant traffic
      float headlights=saturate(-n.z)*smoothstep(.45,.58,p.y)*smoothstep(.98,.85,p.y);
      float x01=frac(ax/4.59);
      c=lerp(c,lerp(pearl,ember,greenLook*step(0,p.x)),headlights*(1-smoothstep(22,25,ax))*(.71+.18*cos(x01*12.56)));
    }
    float rad=length(float2(dir.x,dir.y-diskY()));
    float sunpower=lerp(lerp(.225,0.,_Vista.x),.022,_Vista.y);
    float fade=mist(d)*lerp(1.0,.71,main*(1-_Vista.x));
    float3 air=haze(dir,p.y);
    float axial=exp(-abs(dir.x)*4.3);
    float center=exp(-abs(dir.x)*11.);
    float greenMist=greenLook*smoothstep(190,745,d);
    c=lerp(c,float3(.108,.305,.249),greenMist*(.31+.49*center));
    float dayMist=day*farSide*(.31+.37*axial);
    c=lerp(c,lerp(float3(.567,.724,.846),float3(.954,.878,.724),axial),dayMist);
    if(_Mode==6)c+=day*float3(.31,.283,.239)*(.46+.54*axial);
    if(_Mode==3||_Mode==1||_Mode==7)c=lerp(c,c*.61,greenLook*.75);
    if(_Mode==4) c=lerp(c,c*float3(.86,.92,.949),night*glazing);
    if(_Mode==2) c=lerp(c,c*.31,smoothstep(600.,1080.,d)*night*.52);

    if(_Mode==1 && p.y>333 && p.z<480){fade*=.24;c*=.91;}
    c=lerp(c,air,fade*(.86-.265*night));
    c+=gold*(exp(-rad*5.0)+.37*exp(-rad*13.))*sunpower*min(.92,d*.00076);
    c+=gold*sunpower*(.035+.115*glint)*inward*wall*height;
    c*=lerp(.845,1,smoothstep(.09,32,p.y));
    float silhouette=smoothstep(0.12,0.025,abs(dir.x))*smoothstep(1110,1180,p.z)*smoothstep(245,398,p.y);
    c=lerp(c,float3(.103,.299,.228),silhouette*_Vista.x*.93);
    if(_Mode!=2&&_Mode!=3)c*=1-.11*silhouette;
    if(greenLook>.5){
     // A fixed key from the avenue cuts the relief into graphic light and shadow planes.
     float greenMask=smoothstep(.004,.036,min(c.g-c.r,c.g-c.b));
     float body=(_Mode==0||_Mode==3||_Mode==4||_Mode==5)?1.:0.;
     float lit=smoothstep(.57,.70,inward+.86*crown);
     float value=lerp(.716,1.220,lit);
     float distanceMix=1.-smoothstep(245.,740.,d);
     float planes=lerp(1.,value,body*distanceMix);
     c*=lerp(1.,JADE_VALUE*planes,greenMask);
    }
    float3 litCol=linearPaint(c);
    // Preserve cool blue cladding. Only occupied panes carry warm light after sunset.
    return half4(litCol*_Scale,1);
   }
   ENDCG
  }
 }
}
