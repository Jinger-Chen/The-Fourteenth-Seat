using UnityEngine;

// The dedicated layer is visible only to the orthographic study camera while painting.
// At rest the last frame is reused, including when the translation language changes.
internal sealed class BookPortrait {
 readonly GameObject model;
 readonly Mesh shape,closed;
 readonly Material jacket;
 public bool Cover{get;private set;}
 readonly Material finish,ink;
 readonly Camera eye;
 readonly RenderTexture view,print;
 readonly MeshRenderer body,leaf;
 readonly OpenVolume.Leaf paper;
 Vector2 pose,goal,grab,initial;
 bool held;
 int target;
 float turning;
 public bool Held=>held;
 public Texture Picture=>print?print:view;
 public bool Settled=>turning==target&&pose==goal;
 public float Progress=>turning;
 public BookPortrait(){
  var stage=new GameObject("Book study lens"){hideFlags=HideFlags.HideAndDontSave};
  stage.transform.position=new Vector3(0,-150,0);
  eye=stage.AddComponent<Camera>();eye.enabled=false;eye.cullingMask=1<<31;
  eye.backgroundColor=Color.clear;eye.clearFlags=CameraClearFlags.SolidColor;
  eye.nearClipPlane=1;eye.farClipPlane=5;eye.orthographic=true;eye.orthographicSize=.67f;eye.allowHDR=false;
  view=new RenderTexture(1512,1296,24,RenderTextureFormat.ARGB32){antiAliasing=2,wrapMode=TextureWrapMode.Clamp};
  eye.targetTexture=view;
  if(QualitySettings.activeColorSpace==ColorSpace.Linear){
   print=new RenderTexture(view.width,view.height,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
   ink=new Material(Resources.Load<Shader>("Ink"));
  }
  model=new GameObject("Open volume"){hideFlags=HideFlags.HideAndDontSave,layer=31};
  model.transform.SetParent(stage.transform,false);model.transform.localPosition=new Vector3(0,.024f,3);
  finish=new Material(Resources.Load<Shader>("Folio"));
  MeshRenderer Section(GameObject go,Mesh m){
   go.AddComponent<MeshFilter>().sharedMesh=m;
   var section=go.AddComponent<MeshRenderer>();section.sharedMaterial=finish;section.enabled=false;
   section.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   return section;
  }
  shape=OpenVolume.Make();body=Section(model,shape);
  closed=BookForm.Make(1,.19f,false);
  jacket=new Material(Resources.Load<Shader>("Binding"));
  var moving=new GameObject("Page turn"){layer=31,hideFlags=HideFlags.HideAndDontSave};
  moving.transform.SetParent(model.transform,false);
  paper=new OpenVolume.Leaf();leaf=Section(moving,paper.mesh);
 }
 public void Show(VolumeInfo b,Material binding){
  jacket.CopyPropertiesFromMaterial(binding);
  jacket.SetFloat("_Display",1);Cover=true;
  ColorUtility.TryParseHtmlString("#"+b.color,out var cloth);finish.color=cloth;
  finish.mainTexture=Resources.Load<Texture2D>("Folios/"+b.id+"_1");
  finish.SetTexture("_Second",Resources.Load<Texture2D>("Folios/"+b.id+"_2"));
  if(!finish.mainTexture||!finish.GetTexture("_Second"))throw new System.IO.InvalidDataException(b.id+" missing spread");
  held=false;turning=target=0;
  pose=new Vector2(-36,-16);Home();Paint();
 }
 void Home(){goal=Cover?new Vector2(-25,-10):new Vector2(-8,14);}
 public void ToggleCover(){
  Cover=!Cover;turning=target;Cancel();Paint();
 }
 public void Page(int n){Cover=false;target=n;Cancel();}
 public void Grab(Vector2 p){held=true;grab=p;initial=pose;goal=pose;}
 public void Drag(Vector2 p){
  if(!held)return;
  Vector2 d=p-grab;
  goal=new Vector2(Mathf.Clamp(initial.x-d.x*.35f,-54,54),Mathf.Clamp(initial.y-d.y*.3f,-35,40));
 }
 // Dragging only inspects the object. Clicking one leaf asks the reader to turn it.
 public bool Release(Vector2 p){
  bool tapped=held && (p-grab).sqrMagnitude<25;
  Cancel();return tapped;
 }
 public void Cancel(){held=false;Home();}
 public void Step(){
  if(Settled)return;
  float dt=Time.unscaledDeltaTime;
  pose=Vector2.Lerp(pose,goal,1-Mathf.Exp(-(held?34:20)*dt));
  if((pose-goal).sqrMagnitude<.006f)pose=goal;
  turning=Mathf.MoveTowards(turning,target,dt/.315f);
  Paint();
 }
 void Paint(){
  model.transform.localRotation=Quaternion.Euler(0,0,Cover?0f:2.8f)*Quaternion.Euler(pose.y,0,0)*Quaternion.Euler(0,pose.x,0);
  float f=Mathf.SmoothStep(0,1,turning);
  body.GetComponent<MeshFilter>().sharedMesh=Cover?closed:shape;
  body.sharedMaterial=Cover?jacket:finish;
  bool lift=!Cover&&f>0&&f<1;
  if(lift)paper.Set(f);
  finish.SetFloat("_Progress",f);
  var rot=model.transform.localRotation;
  Vector3 r=rot*Vector3.right,u=rot*Vector3.up,d=rot*Vector3.forward;
  float extent=(Cover?.35f:.715f)*Mathf.Abs(r.y)+.505f*Mathf.Abs(u.y)+.14f*Mathf.Abs(d.y);
  eye.orthographicSize=Mathf.Max(Cover?.598f:.67f,extent+.032f);
  var old=RenderTexture.active;
  try{
   body.enabled=true;leaf.enabled=lift;
   eye.Render();
   if(print)Graphics.Blit(view,print,ink);
  }finally{body.enabled=leaf.enabled=false;RenderTexture.active=old;}
 }
 public void Dispose(){
  if(eye){eye.targetTexture=null;Object.Destroy(eye.gameObject);}
  Object.Destroy(paper.mesh);Object.Destroy(shape);Object.Destroy(closed);Object.Destroy(jacket);
  Object.Destroy(finish);if(ink)Object.Destroy(ink);
  if(view){view.Release();Object.Destroy(view);}if(print){print.Release();Object.Destroy(print);}
 }
}
