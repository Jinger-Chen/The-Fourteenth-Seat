using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

public static partial class SkyLiftAuthor {
 const string Dir="Assets/SkyLift/", Lift="Assets/Scenes/观景电梯.unity", FBX="Assets/HouyhnhnmTwinTowers/TwinTowers.fbx";
 static readonly string[] Route={"Assets/Scenes/议事厅.unity",Lift,"Assets/Scenes/照片拱廊.unity","Assets/Scenes/穹顶书库.unity"};
 static readonly Dictionary<string,Material> palette=new Dictionary<string,Material>();
 static Material black,jade,lacquer,tin,ochre,brass,leaf,cream,amber,onyx,slate,opal,clear;
 static Transform G(string name,Transform parent=null,float x=0,float y=0,float z=0) {
  var t=new GameObject(name).transform;
  if(parent)t.SetParent(parent,false);
  t.localPosition=new Vector3(x,y,z);return t;
 }
 static Renderer R(Transform t,Material m){
  var r=t.GetComponent<MeshRenderer>(); r.sharedMaterial=m;
  r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
  return r;
 }
 static Transform Shape(PrimitiveType kind,Transform t,Material m,string key,float x,float y,float z,float w,float h,float d,float angle=0){
  var obj=GameObject.CreatePrimitive(kind);Object.DestroyImmediate(obj.GetComponent<Collider>());
  obj.name=key;var o=obj.transform;o.SetParent(t,false);
  o.localPosition=new Vector3(x,y,z);o.localRotation=Quaternion.Euler(0,0,angle);o.localScale=new Vector3(w,h,d);R(o,m);return o;
 }
 static Transform B(Transform t,Material m,float x,float y,float z,float w,float h,float d,float angle=0,string key=null){
  return Shape(PrimitiveType.Cube,t,m,key??m.name,x,y,z,w,h,d,angle);
 }
 static void L(Transform t,Material m,float x,float y,float u,float v,float z,float w,float d=.007f){
  B(t,m,(x+u)/2,(y+v)/2,z,Sqrt((u-x)*(u-x)+(v-y)*(v-y)),w,d,Atan2(v-y,u-x)*Rad2Deg);
 }
 static void Rod(Transform t,Material m,float x,float y,float z,float length,float diameter,bool horizontal=true,string key=null){
  Shape(PrimitiveType.Cylinder,t,m,key??m.name,x,y,z,diameter,length*.5f,diameter,horizontal?90:0);
 }
 static void Arc(Transform t,Material m,float x,float y,float z,float radius,float w,float from,float to,int n=24){
  float px=0,py=0;
  for(int j=0;j<=n;j++){
   float a=Lerp(from,to,(float)j/n)*Deg2Rad, X=x+radius*Cos(a),Y=y+radius*Sin(a);
   if(j>0)L(t,m,px,py,X,Y,z,w);
   px=X;py=Y;
  }
 }
 static Material New(string name,string sh){
  var path=Dir+"Materials/"+name+".mat";var s=Shader.Find("SkyLift/"+sh);if(!s)throw new Exception(sh);
  Material m=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!m){m=new Material(s);AssetDatabase.CreateAsset(m,path);}
  m.shader=s;m.name=name;EditorUtility.SetDirty(m);palette[name]=m;return m;
 }
 static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var color);return color;}
 static Material Enamel(string name,string hex,float metal=0,float lamp=0,float wear=0){
  var m=New(name,"Marquetry");m.color=C(hex);m.SetFloat("_Metal",metal);m.SetFloat("_Lamp",lamp);m.SetFloat("_Wear",wear);return m;
 }
 static Material Town(string name,string day,string green,string blue,int mode=0,float power=1){
  var m=New(name,"Metropolis");
  m.SetColor("_Day",C(day));m.SetColor("_Jade",C(green));m.SetColor("_Night",C(blue));
  m.SetFloat("_Mode",mode);m.SetFloat("_Scale",power);return m;
 }
 static void CabinPalette(){
  palette.Clear();
  black=Enamel("黑曜石","111315");
  jade=Enamel("孔雀石嵌板","343638",.06f,0,.59f);
  lacquer=Enamel("蓝黑大漆","222526",.065f);
  slate=Enamel("青珐琅","454644",.04f);
  tin=Enamel("古铜暗线","4C463F",.35f);
  ochre=Enamel("黄铜折面","84796C",.58f);
  brass=Enamel("缎面鎏金","B4AA97",.71f);
  leaf=Enamel("金箔高光","DACFBC",.67f,.18f);
  cream=Enamel("雪花玻璃","DACFB6",.03f,.65f);
  amber=Enamel("琥珀灯","E5C291",.09f,1.14f);
  onyx=Enamel("玄玉地面","27292A",.14f,0,.65f);
  opal=Enamel("绿玉指示灯","D5C9B2",.13f,.5f);
  clear=New("水晶玻璃","Crystal");clear.SetFloat("_Sheen",.29f);
 }
 static void Materials(){
  CabinPalette();
  RenderSettings.skybox=New("天幕与霞光","Stratosphere");
  Town("主体","29425C","073831","151F50",4);
  Town("冠层","4F6983","155643","273F7E",4);
  Town("石阶","788997","39745C","354F89");
  Town("玻璃","263955","062520","0B1439",5);
  Town("阴线","142541","031E21","090F2E");
  Town("浮雕","BC9857","8E9895","3F568F",1);
  Town("肋条","EBBC76","B4C7C6","334E7C",1);
  Town("亮窗","EFB668","C9E7F6","F6CF7B",2,1.065f);
  Town("竖窗","29415B","0E483D","142960",3);
  Town("塔座","223D61","0B4035","142857",4);
  Town("远城","526B8E","15493D","182A5C",4);
  Town("夜窗","284059","133D37","172553",5);
  Town("路面","676766","164437","162247",6);
  Town("车流","344657","0C342D","121936",9);
  Town("桥灯","E4B866","C1D8DD","F8AB69",7);
  Town("刃金","EBAC4C","B9C8C8","FFCD84",8,1.43f);
  Town("镀金","C79249","A2B5B6","E0AF82",1);
 }
 static Material Paint(string part,string mat){
  bool ways=part.Contains("拱桥")||part.Contains("双轨");
  bool broad=part.Contains("行道树");
  bool tower=mat.Contains("T0")||mat.Contains("T10");
  string k;
  if(tower){
   k=mat.Contains("T01")?"主体":mat.Contains("T02")?"冠层":mat.Contains("T03")?"浮雕":mat.Contains("T04")?"竖窗":mat.Contains("T05")?"亮窗":mat.Contains("T06")?"阴线":mat.Contains("T07")?"塔座":mat.Contains("T08")?"阴线":mat.Contains("T09")?"肋条":"石阶";
   if(part.Contains("针尖")||part.Contains("灯笼")||part.Contains("塔尖")) k=k=="肋条"||k=="亮窗"||k=="浮雕"?"刃金":k;
  } else if(part.Contains("大道")||part.Contains("车道")) k="路面";
  else if(broad)k="车流";
  else if(ways)k=mat.StartsWith("04")?"桥灯":mat.StartsWith("03")?"肋条":mat.StartsWith("01")?"主体":"冠层";
  else k=mat.StartsWith("03")?"石阶":mat.StartsWith("04")?"夜窗":mat.StartsWith("02")?"冠层":mat.StartsWith("05")?"塔座":"远城";
  return palette[k];
 }
 static void City(SkyLift ride) {
  var city=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FBX));
  city.name="中景  ·  墨绿中轴   |   穗冠双塔与日冕塔";
  PrefabUtility.UnpackPrefabInstance(city,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
  var rs=city.GetComponentsInChildren<MeshRenderer>();
  if(rs.OrderByDescending(r=>r.bounds.max.y).First().bounds.center.z<0) city.transform.rotation=Quaternion.Euler(0,180,0);
  if(rs.Length!=752)throw new Exception("Unexpected city revision");
  foreach(var r in rs){
   r.sharedMaterials=r.sharedMaterials.Select(m=>Paint(r.name,m.name)).ToArray();
   r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
   r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
  }
  Transform copy(string key,Transform root,float x,float z,float yTop,float scaleX=1,float yaw=0,float baseY=0){
   var model=rs.First(r=>r.name==key);
   var t=Object.Instantiate(model.gameObject,root).transform;
   t.rotation=model.transform.rotation;t.localScale=model.transform.lossyScale;
   var r=t.GetComponent<Renderer>();
   float h=(yTop-baseY)/r.bounds.size.y;
   t.localScale*=h*scaleX;
   t.localScale=new Vector3(t.localScale.x,t.localScale.y/scaleX,t.localScale.z);
   t.rotation=Quaternion.Euler(0,yaw,0)*t.rotation;
   var b=r.bounds;t.position+=new Vector3(x-b.center.x,baseY-b.min.y,z-b.center.z);
   return t;
  }
  // Recompose complete architectural assemblies in world space, with the street as datum.
  // Keep all trim in each building's local coordinates so the sets are editable together.
  var precinct=G("近景  ·  云门双塔与环街");
  void SetBlock(string name,Vector3 origin,Vector3 target,Vector3 scale,Func<Renderer,bool> pick,int count){
   var block=G(name,precinct);block.position=origin;
   var pieces=rs.Where(r=>pick(r)).ToArray();
   if(pieces.Length!=count)throw new Exception(name+" unexpected pieces: "+pieces.Length);
   foreach(var r in pieces)r.transform.SetParent(block,true);
   block.localScale=scale;block.position=target;
   var bounds=pieces.First().bounds;foreach(var r in pieces)bounds.Encapsulate(r.bounds);
   Debug.Log("SKYLIFT skyline "+name+" "+pieces.Length+" "+bounds.min+" to "+bounds.max);
  }
  SetBlock("日冕塔",new Vector3(0,0,1222),new Vector3(0,0,1222),new Vector3(1.46f,1.09f,1.04f),
   r=>Abs(r.bounds.center.x)<65 && Abs(r.bounds.center.z-1222)<65 && r.bounds.size.z<180,55);
  foreach(int sign in new[]{-1,1}){
   string prefix=sign>0?"东":"西";
   SetBlock(prefix+"塔",new Vector3(sign*88.15f,0,210.95f),new Vector3(sign*110,0,181),
    new Vector3(1.71f,1.72f,1.68f),r=>r.name.StartsWith(prefix+"塔"),26);
   SetBlock(prefix+"长窗塔",new Vector3(sign*86,0,487.9f),new Vector3(sign*96,0,488),
    new Vector3(1.47f,1.51f,1.43f),r=>r.name==prefix+" · 长窗大厦 01",1);
   SetBlock(prefix+"穗冠塔",new Vector3(sign*82.6f,0,364),new Vector3(sign*82,0,364),
    new Vector3(1.62f,1.88f,1.61f),r=>r.name==prefix+" · 穗冠大厦 08",1);
   foreach(var r in rs.Where(r=>r.name.StartsWith(prefix+" · ") && r.bounds.center.z<202 && r.bounds.center.z>125 && Abs(r.bounds.center.x)>59))
    r.transform.position+=new Vector3(sign*105,0,0);
  }
  var sky=G("高景  ·  流金晴光   |   高塔群");
  var avenue=G("低景  ·  蓝夜星灯   |   拱桥与街角");
  foreach(int s in new[]{-1,1}){
   var side=s>0?"东":"西";
   copy(side+" · 短尖顶 04",sky,s*277,541,337,1,8*s);
   copy(side+" · 阶冠 15",sky,s*319,747,289,1,-8*s);
   copy(side+" · 穗冠大厦 08",sky,s*430,707,415,1.07f);
   copy(side+" · 短尖顶 18",sky,s*542,911,363);
   copy(side+" · 长窗大厦 01",sky,s*695,957,416);
   copy(side+" · 阶冠 13",sky,s*653,1162,314);
   copy(side+" · 短尖顶 05",sky,s*187,822,314);
   copy(side+" · 平冠 03",sky,s*201,291,192);
   for(int j=0;j<4;j++){
    float height=new[]{51f,48f,38f,47f}[j];
    copy(side+" · 街角楼 01",avenue,s*(32+j*2),56+j*24,height,.51f,s*3);
   }
   copy(side+" · 长窗大厦 01",precinct,s*89,73,358,.81f);
   copy(side+" · 穗冠大厦 08",precinct,s*90,4,316,.91f);
   copy(side+" · 阶冠 15",precinct,s*77,-54,322,.71f);
   copy(side+" · 短尖顶 04",precinct,s*157,260,350,.9f);
   copy(side+" · 平冠 03",avenue,s*38,24,83,1.15f);
   copy(side+" · 穗冠大厦 02",avenue,s*37,237,183,.61f);
   for(int j=0;j<10;j++) {
    float x=19*s,z=26+11*j;
    Rod(avenue,palette["阴线"],x,3.3f,z,6.6f,.17f,false);
    Rod(avenue,palette["镀金"],x,6.57f,z,.42f,.54f,false);
    Rod(avenue,palette["镀金"],x,.86f,z,1.5f,.55f,false);
    Shape(PrimitiveType.Sphere,avenue,palette["亮窗"],"白玉路灯",x,7.24f,z,1.08f,1.37f,1.08f);
    Rod(avenue,palette["镀金"],x,7.95f,z,.16f,.41f,false);
   }
  }
  var wings=G("侧景  ·  弧形街区");
  var rng=new System.Random(542);
  foreach(int side in new[]{-1,1}){
   string[] styles={"短尖顶 04","穗冠大厦 08","平冠 03","阶冠 13","长窗大厦 01","短尖顶 05","阶冠 15"};
   for(int i=0;i<7;i++)for(int j=0;j<15;j++){
    float theta=(45+i%2*3+8*j)*Deg2Rad;
    float d=230+131*i+rng.Next(0,41);
    float height=66+rng.Next(5,125)+28*i+(j%3==0?91:0);
    var building=copy((side>0?"东":"西")+" · "+styles[rng.Next(styles.Length)],wings,side*d*Sin(theta),d*Cos(theta),height,.92f,side*theta*Rad2Deg);
   }
   for(int j=0;j<8;j++){
    if(j<6){rng.Next(9);rng.Next(97);continue;}
    copy((side>0?"东":"西")+" · 街角楼 01",wings,side*85,62-27*j,30+rng.Next(9),.79f,90);
    copy((side>0?"东":"西")+" · 短尖顶 09",wings,side*140,118-52*j,77+rng.Next(97),1.08f,side*50);
   }
  }
  B(wings,palette["路面"],0,-1,-466,3500,.34f,960);
  copy("拱桥 292",avenue,0,94,33,1.03f);
  ride.traffic=new Transform[14];
  for(int j=0;j<ride.traffic.Length;j++){
   int s=(j%2==0?1:-1);
   var c=G("长街车灯 "+(j+1),avenue,s*(5+(j%3)*4.6f),.33f,0);
   ride.traffic[j]=c;
   B(c,palette["阴线"],0,.45f,0,2,.82f,4);
   B(c,palette["冠层"],0,.99f,.3f,1.72f,.58f,1.96f);
   foreach(int k in new[]{-1,1})B(c,palette[s>0?"亮窗":"刃金"],k*.69f,.49f,-2.02f,.34f,.24f,.055f);
  }
 }

 // Matching fan inlays on the front glass, side sconces and sliding cabin doors.
 static void Fan(Transform t,float x,float y,float z,float r,float center,float spread,int count){
  for(int j=0;j<count;j++){
   float q=j/(float)(count-1);
   float a=(center+spread*(q-.5f))*Deg2Rad;
   float len=r*(1-.3f*Abs(q*2-1))*(j%2==1?.84f:1f);
   float dx=Cos(a)*len,dy=Sin(a)*len;
   L(t,j%2==0?brass:ochre,x+dx*.1f,y+dy*.1f,x+dx,y+dy,z,.019f*r+.002f);
   if(j%2==0)B(t,leaf,x+dx,y+dy,z,.04f*r,.04f*r,.012f,45);
  }
  B(t,leaf,x,y,z,.116f*r,.116f*r,.012f,45);
 }
 static void Rear(Transform cabin,SkyLift ride) {
  var gate=G("抵达  ·  内扇门与灯号",cabin,0,0,-2.05f);
  ride.gate=gate;
  B(gate,black,0,2.374f,0,2.177f,.668f,.16f);
  B(gate,brass,0,2.066f,.11f,2.071f,.016f,.022f);
  B(gate,ochre,0,2.107f,.117f,2.089f,.038f,.026f);
  for(int s=-1;s<=1;s+=2){
   B(gate,lacquer,s*1.015f,1.326f,-.018f,.211f,2.662f,.22f);
   B(gate,brass,s*.944f,1.065f,.095f,.048f,2.127f,.068f);
   B(gate,ochre,s*1.06f,1.25f,.122f,.028f,2.45f,.057f);
   B(gate,cream,s*1.015f,1.105f,.126f,.023f,1.777f,.029f);
   var panel=G(s<0?"左扇":"右扇",gate,0,0,-.099f);
   if(s<0)ride.left=panel;else ride.right=panel;
   B(panel,lacquer,s*.466f,1.033f,0,.934f,2.084f,.091f);
   B(panel,jade,s*.462f,1.03f,.047f,.797f,1.924f,.021f);
   foreach(float x in new[]{.025f,.864f})B(panel,x<.03f?brass:ochre,s*x,1.026f,.077f,.013f,2.038f,.029f);
   B(panel,brass,s*.463f,1.974f,.079f,.8f,.012f,.022f);
   B(panel,brass,s*.463f,.087f,.079f,.8f,.012f,.022f);
   float a=s<0?90.8f:-89.2f;
   // Twin inlaid circles surround the sunrise on the paired doors.
   foreach(float r in new[]{.413f,.478f})
    Arc(panel,brass,0,1.13f,.081f,r,r<.45f?.008f:.014f,a,a+178.4f,38);
   for(int j=0;j<5;j++){
    float x=j*.14f+.16f;
    float k=Sqrt(Max(.004f,.267f-x*x));
    if(j%2==0){
     B(panel,ochre,x*s,(1.13f-k+.1f)/2,.072f,.010f,1.03f-k,.013f);
     B(panel,ochre,x*s,(1.13f+k+1.959f)/2,.072f,.010f,.829f-k,.013f);
    }
    float u=.105f+.214f*j;
    L(panel,leaf,.017f*s,.955f,s*(.018f+.374f*Sin(u)),1.044f+.391f*Cos(u),.109f,.013f);
   }
   B(panel,leaf,s*.049f,.947f,.108f,.057f,.057f,.026f,45);
  }
 }
 [MenuItem("慧骃国/观景电梯/重建观景电梯")]
 public static void Generate(){
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  RenderSettings.fog=false; RenderSettings.ambientMode=AmbientMode.Flat;
  Materials();
  var cabin=G("观景电梯  ·  轿厢");
  var ride=cabin.gameObject.AddComponent<SkyLift>();
  ride.signFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/Typography/Resources/Press/HuiwenMinchoGBK.ttf");
  City(ride);
  ride.AnchorCity();
  Interior(cabin,ride);
  Rear(cabin,ride);
  FitOut(cabin,ride);
  ride.roots=scene.GetRootGameObjects().Where(r=>r!=cabin.gameObject).ToArray();
  foreach(var t in scene.GetRootGameObjects())
   foreach(var n in t.GetComponentsInChildren<Transform>())if(n.gameObject.layer==0)n.gameObject.layer=t==cabin.gameObject?24:23;

  var cam=G("乘客视角  ·  舱内",cabin,0,.94f,0).gameObject.AddComponent<Camera>();
  cam.clearFlags=CameraClearFlags.Skybox;cam.nearClipPlane=.041f;cam.farClipPlane=3600;
  cam.fieldOfView=68;cam.allowHDR=true;cam.allowMSAA=true;cam.tag="MainCamera";
  cam.gameObject.AddComponent<AudioListener>();
  cam.gameObject.AddComponent<GalleryBloom>().Configure(Shader.Find("Hidden/Rotunda/Gallery Bloom"));
  cam.cullingMask=(1<<23)|(1<<24)|(1<<25);
  cam.gameObject.AddComponent<Skybox>().material=RenderSettings.skybox;
  cam.gameObject.AddComponent<CabinMirror>();
  ride.view=cam;ride.PlaceForEditor(.508f);
  EditorSceneManager.MarkSceneDirty(scene);
  if(!EditorSceneManager.SaveScene(scene,Lift))throw new Exception("Save failed");
  EditorBuildSettings.scenes=Route.Select(q=>new EditorBuildSettingsScene(q,true)).ToArray();
  AssetDatabase.SaveAssets();
  Debug.Log("SKYLIFT ready | 752 city meshes, camera and doors installed");
 }
 [MenuItem("慧骃国/观景电梯/构建四场景 Mac 试玩")]
 public static void Build(){

  string name="The Fourteenth Seat";
  // Keep the version maintained in ProjectSettings when rebuilding the player.
  PlayerSettings.productName=name;
  PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"studio.rotunda.visitorgallery");
  PlayerSettings.defaultScreenWidth=1440;PlayerSettings.defaultScreenHeight=900;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
  EditorUserBuildSettings.SetPlatformSettings("Standalone","Architecture","arm64");
  var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-liftOutput");
  string path=Path.GetFullPath(i>=0?args[i+1]:"Builds/"+name+".app");
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
    scenes=Route,locationPathName=path,target=BuildTarget.StandaloneOSX,options=BuildOptions.None});
  if(result.summary.result!=BuildResult.Succeeded)throw new Exception(result.summary.result.ToString());
  Debug.Log("SKYLIFT built "+path+" "+result.summary.totalSize);
 }
 public static void BakeAndBuild(){Generate();Build();}
}
