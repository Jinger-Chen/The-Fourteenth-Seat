using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;

// All geometry in metres. The floor plane and glass facets are also used by the player controller.
public static partial class SkyLiftAuthor {
 static Material wood,glassLight,stone,porcelain,pearl;
 const float H=5.28f;
 static Transform Tube(Transform t,Material m,Vector3 a,Vector3 b,float d,string id){
  var mid=(a+b)*.5f;
  var o=Shape(PrimitiveType.Cylinder,t,m,id,mid.x,mid.y,mid.z,d,(b-a).magnitude*.5f,d);
  o.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);return o;
 }
 static Transform Coin(Transform t,Material m,float x,float y,float z,float r,float depth){
  return Tube(t,m,new Vector3(x,y,z-depth*.5f),new Vector3(x,y,z+depth*.5f),r*2,"车制圆盘");
 }
 static Transform Light(Transform t,string name,float x,float y,float z,float radius,float intensity,Color tint){
  var o=G(name,t,x,y,z);var l=o.gameObject.AddComponent<UnityEngine.Light>();l.type=LightType.Point;l.color=tint;
  l.range=radius;l.intensity=intensity;l.cullingMask=1<<24;l.shadows=LightShadows.None;
  return o;
 }
 static Transform Volume(Transform t,string key,float x,float y,float z,float w,float h,float d,float theta=0){
  var root=G(key,t,x,y,z);root.localRotation=Quaternion.Euler(0,theta,0);
  root.gameObject.AddComponent<BoxCollider>().size=new Vector3(w,h,d);
  return root;
 }
 static Mesh Model(string key,Vector3[] pos,int[] ix){
  var m=new Mesh();m.name=key;m.vertices=pos;m.triangles=ix;m.RecalculateNormals();m.RecalculateBounds();
  string path=Dir+"Art/"+key+".asset";
  var prev=AssetDatabase.LoadAssetAtPath<Mesh>(path);
  if(!prev){AssetDatabase.CreateAsset(m,path);return m;}
  EditorUtility.CopySerialized(m,prev);Object.DestroyImmediate(m);EditorUtility.SetDirty(prev);return prev;
 }
 static Transform Place(Transform t,Mesh mesh,Material m,string key,float y,float angle){
  var q=G(key,t,0,y,0);q.localRotation=Quaternion.Euler(0,angle,0);
  q.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;q.gameObject.AddComponent<MeshRenderer>();R(q,m);return q;
 }
 static Mesh Ring(string id,float r,float w,int n=96){
  var v=new List<Vector3>();var ix=new List<int>();
  for(int j=0;j<=n;j++){
   float a=j*PI*2/n;
   var p=new Vector3(Sin(a),0,Cos(a));
   v.Add(p*r);v.Add(p*(r+w));int b=j*2;
   if(j!=n)ix.AddRange(new[]{b,b+1,b+3,b,b+3,b+2});
  }
  return Model(id,v.ToArray(),ix.ToArray());
 }
 static Transform Cushion(Transform t,string name,Material m,float x,float y,float z,float w,float h,float d,float radius){
  string k="软包-"+name;var v=new List<Vector3>();var ix=new List<int>();
  for(int face=0;face<6;face++){
   Vector3 n=new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back}[face];
   var u=Abs(n.y)>.5f?Vector3.right:Vector3.up;
   var s=Vector3.Cross(n,u);var dim=new Vector3(w,h,d)*.5f;
   float[] span(float bound){
     float b=Abs(bound);float a=b-radius;
     return new[]{-b,-a-radius*.64f,-a-radius*.27f,-a,0,a,a+.27f*radius,a+.64f*radius,b};
   }
   float[] rows=span(Vector3.Dot(s,dim)),cols=span(Vector3.Dot(u,dim));
   for(int p=0;p<9;p++)for(int j=0;j<9;j++){
    Vector3 a=Vector3.Scale(n,dim)+u*cols[j]+s*rows[p],r=dim-Vector3.one*radius;
    var origin=Vector3.Max(-r,Vector3.Min(a,r));int f=v.Count;
    v.Add(origin+(a-origin).normalized*radius);
    if(p<8&&j<8)ix.AddRange(new[]{f,f+1,f+10,f,f+10,f+9});
   }
  }
  var item=Place(t,Model(k,v.ToArray(),ix.ToArray()),m,name,y,0);
  item.localPosition=new Vector3(x,y,z);return item;
 }
 const float Radius=2.30f;
 // All radii are measured to the inside of the glass. Arc meshes are continuous.
 static Transform ArcSurface(Transform t,string name,Material mat,float radius,float lo,float hi,float start=-180,float end=180,float pipe=0){
  int segments=CeilToInt((end-start)/1.5f);
  var points=new List<Vector3>(); var indices=new List<int>(); var tex=new List<Vector2>();
  int count=pipe>0?12:1;
  for(int a=0;a<=segments;a++){
   float u=a/(float)segments,angle=Lerp(start,end,u)*Deg2Rad;
   var n=new Vector3(Sin(angle),0,Cos(angle));
   for(int k=0;k<=count;k++){
    float v=k/(float)count,rad=radius-pipe*Cos(v*2*PI);
    var p=n*rad; p.y=pipe>0?lo+pipe*Sin(v*2*PI):Lerp(lo,hi,v);
    int j=points.Count,b=j+count+1;
    points.Add(p);tex.Add(new Vector2(u,v));
    if(a<segments&&k<count)indices.AddRange(new[]{j,j+1,b+1,j,b+1,b});
   }
  }
  string key="弧面-"+name;
  var m=Model(key,points.ToArray(),indices.ToArray()); m.SetUVs(0,tex);EditorUtility.SetDirty(m);
  return Place(t,m,mat,name,0,0);
 }
 static Transform Spoke(Transform root,string id,float a,float r){
  var p=G(id,root,Sin(a*Deg2Rad)*r,0,Cos(a*Deg2Rad)*r);
  p.localRotation=Quaternion.Euler(0,a,0);return p;
 }
 static void Rotunda(Transform cabin,SkyLift ride){
  var shell=G("环厅  ·  弧形通高观景窗",cabin);
  ArcSurface(shell,"通高热弯玻璃",clear,Radius,.202f,4.614f,-82,82);
  ArcSurface(shell,"窗下圆踢脚",lacquer,2.282f,-.02f,.223f,-83,83);
  ArcSurface(shell,"下窗楣",wood,2.271f,.039f,.174f,-83,83);
  ArcSurface(shell,"下口嵌条",brass,2.27f,.192f,0,-83,83,.011f);
  ArcSurface(shell,"檐下上口",wood,2.285f,4.554f,H);
  ArcSurface(shell,"玻璃上檐",brass,2.268f,4.552f,0,-180,180,.017f);
  ArcSurface(shell,"挑檐弧光",glassLight,2.247f,4.634f,4.663f);
  ArcSurface(shell,"门楣上弧壁",jade,Radius,2.57f,4.58f,152,208);
  var rail=G("悬挑弧形扶手",shell);
  ArcSurface(rail,"弯曲乌木",wood,2.118f,.604f,0,-82,82,.032f);
  ArcSurface(rail,"下沿铜条",brass,2.118f,.58f,0,-82,82,.024f);
  for(int j=0;j<32;j++){
   float theta=-82+(j+.5f)*164/32;
   var at=Spoke(shell,"窗弧",theta,Radius-.04f);
   Volume(at,"水晶玻璃边界",0,2.38f,0,.21f,4.76f,.092f);
  }
  foreach(int s in new[]{-1,1}){
   var side=G(s>0?"东弧 · 机械选层台":"西弧 · 斑马纹候座",cabin);
   var wall=ArcSurface(side,s>0?"东侧弧壁":"西侧弧壁",jade,Radius,-.02f,4.581f,81.6f,154);
   if(s<0)wall.localRotation=Quaternion.Euler(0,-235.6f,0);
   for(int k=0;k<12;k++){
    float angle=(85+6*k)*s;
    var at=Spoke(side,"细肋",angle,2.282f);
    // Keep every collision cell and open up the panelling symmetrically.
    if(k%3!=1){
     B(at,wood,0,2.34f,0,.062f,4.68f,.036f);
     if(k%3==0)B(at,ochre,0,2.27f,-.025f,.010f,4.54f,.009f);
    }
    Volume(at,"背板边界",0,2.22f,.031f,.245f,4.44f,.074f);
   }
   foreach(float a in new[]{41f,82f,151f}){
    bool pier=a>60;
    var p=Spoke(side,pier?"阶形通天立柱":"玻璃拼缝与托架",s*a,2.272f);
    Rod(p,black,0,2.29f,0,4.604f,pier?.153f:.057f,false);
    Rod(p,brass,0,2.29f,pier?-.081f:-.023f,4.602f,pier?.025f:.018f,false);
    if(pier){
     foreach(int v in new[]{-1,1}){
      B(p,ochre,v*.103f,2.286f,0,.048f,4.572f,.097f);
     }
     Rod(p,glassLight,0,2.39f,-.091f,3.632f,.027f,false);
     foreach(float h in new[]{.40f,4.38f}){
      B(p,brass,0,h,-.084f,.141f,.141f,.022f,45);
      B(p,lacquer,0,h,-.104f,.113f,.113f,.017f,45);
     }
    }
    if(a<100){
     Tube(p,ochre,new Vector3(0,.585f,0),new Vector3(0,.585f,-.16f),.029f,"扶手底托");
     Rod(p,brass,0,.603f,-.154f,.078f,.073f);
     foreach(int v in new[]{-1,1}){
      for(int k=0;k<2;k++){
       float w=.175f+.069f*k;
       L(p,k==0?brass:ochre,0,4.535f-w*1.8f,v*w,4.536f,-.046f,.012f);
      }
     }
     Fan(p,0,4.182f,-.061f,.315f,90,51,7);
    }
   }
   var t=Spoke(side,"弧壁中央",s*117,2.231f);
   Lantern(t,0,3.17f,-.135f);
   foreach(int v in new[]{-1,1}){
    const float x=.49f;
    L(t,brass,x*v,2.36f,x*v,3.95f,-.072f,.012f);
    L(t,ochre,x*v,3.95f,0,4.18f,-.072f,.014f);
    L(t,ochre,x*v,2.36f,0,2.15f,-.072f,.014f);
   }
   if(s==1)Dashboard(t,ride);
   else Seating(side,ride);
  }
 }
 static void Crown(Transform cabin){
  var t=G("高穹  ·  同心圆灯槽与 PH 吊灯",cabin);
  Place(t,Ring("圆顶",0,2.36f,192),lacquer,"圆形顶面",H,0);
  for(int j=0;j<4;j++){
   float r=2.258f-.189f*j,h=H-.476f+j*.113f;
   ArcSurface(t,"回光灯槽"+j,wood,r,h,h+.127f);
   Place(t,Ring("顶棚内挑"+j,r-.192f,.2f,192),j%2==0?slate:lacquer,"层叠内檐",h+.116f,0);
   ArcSurface(t,"顶部嵌边"+j,j==0||j==3?cream:brass,r-.021f,h+.034f,0,-180,180,.016f);
  }
  for(int k=0;k<24;k++){
   var p=Spoke(t,"放射嵌线",k*15f,0);
   B(p,k%2==0?brass:ochre,0,H-.028f,.935f,k%2==0?.021f:.014f,.02f,k%2==0?.966f:.74f);
   if(k%2==0)B(p,brass,0,H-.05f,1.245f,.068f,.026f,.068f).localRotation=Quaternion.Euler(0,45,0);
  }
  foreach(float r in new[]{.476f,1.42f})
   ArcSurface(t,"日轮"+RoundToInt(r*100),r==.476f?glassLight:brass,r,H-.055f,0,-180,180,.014f);
  Rod(t,wood,0,H-.043f,0,.074f,.761f,false);
  Rod(t,brass,0,H-.094f,0,.032f,.628f,false);
  Rod(t,lacquer,0,H-.112f,0,.031f,.523f,false);
  Pendant(t);
 }
 static void Compass(Transform cabin){
  var t=G("玄玉地坪 · 放射罗盘镶拼",cabin);
  t.gameObject.layer=25;
  Place(t,Ring("圆形地面",0,2.324f,192),onyx,"烟晶石地面",-.001f,0).gameObject.layer=25;
  Volume(t,"承重地面",0,-.067f,0,4,.13f,4.2f);
  var inlay=G("同心圆嵌线与罗盘",t);
  void ring(float r,float w,Material m,int n=96){
   Place(inlay,Ring("镶嵌圈-"+RoundToInt(r*1000),r,w,n),m,"嵌环",.005f,0);
  }
  ring(1.783f,.034f,stone,180);ring(1.342f,.013f,brass,180);
  ring(.965f,.016f,brass);ring(.905f,.048f,stone);ring(.739f,.019f,brass);ring(.694f,.035f,jade);ring(.154f,.019f,brass);ring(.0f,.15f,jade);
  Place(inlay,Ring("玫瑰中心",.045f,.016f,16),leaf,"中心金环",.011f,0);
  B(inlay,brass,0,.01f,0,.042f,.005f,.042f).localRotation=Quaternion.Euler(0,45,0);
  for(int j=0;j<3;j++){
   float len=new[]{1.165f,.824f,.632f}[j],wid=new[]{.142f,.121f,.051f}[j];
   for(int k=-1;k<=1;k+=2){
    var mesh=Model("风向玫瑰-"+j+"-"+k,new[]{new Vector3(0,0,.15f),new Vector3(k*wid,0,.303f),new Vector3(0,0,len)},new[]{0,1,2});
    for(int a=0;a<(j<2?4:8);a++)Place(inlay,mesh,k==1?(j<2?porcelain:brass):(j==0?ochre:slate),"罗盘尖瓣",.011f-j*.001f,a*(j<2?90:45)+new[]{0,45,22.5f}[j]);
   }
  }
  for(int j=0;j<16;j++){
   float a=j*PI/8;
   B(inlay,brass,.817f*Sin(a),.008f,.817f*Cos(a),.048f,.006f,.048f).localRotation=Quaternion.Euler(0,45+a*Rad2Deg,0);
  }
  foreach(var q in inlay.GetComponentsInChildren<Transform>())q.gameObject.layer=25;
 }
 static void Lantern(Transform t,float x,float y,float z){
  var a=G("束管乳白壁灯",t,x,y,z);
  for(int j=-3;j<=3;j++){
   float w=.062f;float h=.959f-.093f*Abs(j);
   Rod(a,j%2==0?glassLight:pearl,j*.057f,.027f*Abs(j),-.078f,h,w,false);
   Rod(a,brass,j*.057f,h/2+.027f*Abs(j),-.078f,.045f,w+.01f,false);
  }
  for(int j=0;j<4;j++)B(a,j%2==1?ochre:brass,0,-.174f-.069f*j,-.069f,.471f-.078f*j,.062f,.184f);
  B(a,ochre,0,-.464f,-.054f,.112f,.112f,.101f,45);
  Light(a,"壁灯 · 柔白",0,.04f,-.215f,1.34f,1.02f,C("F2E3CF"));
 }
 static void Dashboard(Transform t,SkyLift lift){
  var q=G("大厅层位计 · 三景操纵盘",t,0,0,-.162f);
  Cushion(q,"镶铜仪表座",ochre,0,1.198f,0,1.231f,1.651f,.121f,.058f);
  Cushion(q,"黑漆盘面",black,0,1.198f,-.064f,1.174f,1.594f,.084f,.04f);
  const float y=1.34f;
  B(q,brass,0,y-.032f,-.119f,1.023f,.017f,.029f);
  B(q,brass,0,.49f,-.119f,1.023f,.016f,.029f);
  for(int s=-1;s<=1;s+=2){
   B(q,brass,s*.528f,1.215f,-.119f,.013f,1.454f,.024f);
  }
  Arc(q,brass,0,y,-.143f,.451f,.022f,-3,183);
  Arc(q,brass,0,y,-.144f,.236f,.011f,-3,183);
  for(int j=0;j<=16;j++){
   float a=(18+144f*j/16)*Deg2Rad;
   float g=j%4==0?.383f:.405f;
   L(q,j%4==0?cream:ochre,g*Cos(a),y+g*Sin(a),.428f*Cos(a),y+.428f*Sin(a),-.151f,.014f);
  }
  lift.switches=new Transform[4];lift.indicators=new MeshRenderer[4];lift.lit=cream;lift.dim=tin;lift.needle=G("机械指针",q,0,y,-.18f);
  var arm=lift.needle;
  B(arm,leaf,0,.111f,0,.019f,.265f,.014f);
  B(arm,amber,0,.230f,0,.042f,.042f,.016f,45);
  Coin(q,brass,0,y,-.206f,.064f,.033f); Coin(q,black,0,y,-.228f,.036f,.022f);
  for(int j=0;j<4;j++){
   float x=j<3?(j-1)*.30f:0;
   float h=j<3?1.039f:.692f;
   if(j!=3){
    float a=(162-j*72)*Deg2Rad;
    Inscription(q,j,.319f*Cos(a),y+.319f*Sin(a),-.162f,.103f,cream);
   }
   Coin(q,brass,x,h,-.122f,.128f,.032f);
   Coin(q,black,x,h,-.145f,.108f,.031f);
   var key=G(j==3?"停车与继续":"观景键 · "+LiftWriting.Names[j],q,x,h,-.174f);
   lift.switches[j]=key;
   lift.indicators[j]=Coin(key,tin,0,0,0,.094f,.044f).GetComponent<MeshRenderer>();
   Coin(key,j==3?wood:jade,0,0,-.022f,.074f,.009f);
   Inscription(key,j,0,0,-.0315f,.105f,leaf);
   Volume(key,"按键",0,0,-.025f,.213f,.213f,.081f);
  }
  for(int j=-1;j<=1;j+=2){
   Fan(q,j*.301f,.59f,-.136f,.172f,90,86,5);
  }
  B(q,brass,0,1.89f,-.119f,.42f,.022f,.022f);
  Volume(q,"操纵盘",0,1.21f,-.044f,1.241f,1.708f,.154f);
 }
 static void FitOut(Transform cabin,SkyLift lift){
  var exit=lift.gate;
  B(exit,jade,0,2.371f,.115f,2.144f,.495f,.074f);
  var sun=G("通高门楣 · 日出扇纹",exit,0,2.608f,.122f);
  B(sun,lacquer,0,.857f,-.092f,2.082f,1.924f,.059f);
  foreach(float r in new[]{.47f,.838f})Arc(sun,brass,0,.178f,.022f,r,.012f,0,180,56);
  Fan(sun,0,.176f,.02f,.739f,90,166,13);
  for(int j=-10;j<=10;j+=2){
   float x=.089f*j;
   float rise=.21f+Sqrt(Max(0,.844f*.844f-x*x));
   B(sun,ochre,x,(1.88f+rise)*.5f,.011f,.013f,1.88f-rise,.017f);
  }
  for(int k=-1;k<=1;k+=2){
   foreach(float y in new[]{2.17f,2.588f})B(exit,brass,k*.501f,y,.172f,.992f,.012f,.022f);
   Volume(exit,"门侧立柱",k*1.015f,1.1f,.041f,.22f,2.22f,.206f);
   var leafPanel=k<0?lift.left:lift.right;
   Volume(leafPanel,"滑门板",k*.461f,1,.031f,.926f,2,.122f);
  }
  var compass=G("门楣层显",exit,0,2.358f,.178f);
  compass.localRotation=Quaternion.Euler(0,180,0);
  lift.upper=new MeshRenderer[3];
  lift.lintelSigns=new MeshRenderer[3];lift.darkSign=black;lift.paleSign=leaf;
  for(int j=-1;j<=1;j++){
   float x=.38f*j;
   B(compass,brass,x,0,0,.207f,.207f,.032f,45);
   B(compass,black,x,0,-.021f,.187f,.187f,.031f,45);
   lift.upper[j+1]=B(compass,tin,x,0,-.047f,.127f,.127f,.018f,45).GetComponent<MeshRenderer>();
   lift.lintelSigns[j+1]=Inscription(compass,j+1,x,0,-.0607f,.094f,black);
  }
  B(exit,brass,0,.012f,.025f,1.869f,.026f,.269f);
  foreach(int j in new[]{-1,1})B(exit,black,0,.027f,.025f+.073f*j,1.863f,.008f,.013f);
 }
 static void Interior(Transform cabin,SkyLift lift){
  for(int i=0;i<inlays.Length;i++)inlays[i]=Engrave(i);
  wood=Enamel("黑胡桃木皮","473F38",.095f,0,.17f);
  glassLight=Enamel("磨砂灯罩","CFC3AC",.035f,.77f);
  pearl=Enamel("蛋白石","CBC2B2",.05f,.49f);
  stone=Enamel("香槟色云石","817A6C",.19f,0,.71f);
  porcelain=Enamel("象牙白玉","9F998D",.12f,0,.63f);
  wood.SetFloat("_Finish",1);onyx.SetFloat("_Finish",3);
  Compass(cabin);Crown(cabin);
  Rotunda(cabin,lift);
 }
}
