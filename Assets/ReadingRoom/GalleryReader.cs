using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed partial class GalleryReader:MonoBehaviour {
 enum Mode{Walk,Page,Index,Print,Receipt,Story,News}
 Mode mode;
 public bool Open=>mode!=Mode.Walk;
 public static bool Modal {get; private set;}
 public static bool Tour=>ArtTour||Array.IndexOf(Environment.GetCommandLineArgs(),"-reading-tour")>=0;
 public int Page=>page;
 public string FocusId=>InNews?ReportId:BrowsingScreen?focus.newsId:atReceipt?"Receipt":artwork?works[artwork.index].id:focus==null?"":focus.bookId;
 internal LibraryWalker walker;
 GalleryEntry entry;
 ReadingFocus lens;
 ShelfVolume[] shelf;
 public VolumeInfo[] books;
 public VolumeInfo current;
 readonly Dictionary<string,VolumeInfo> catalog=new Dictionary<string,VolumeInfo>();
 ShelfVolume focus,sourceBook;
 float nextRecord;
 public ShelfVolume Interaction=>focus;
 public bool BrowsingScreen=>!Open&&focus&&focus.kind==ShelfVolume.Kind.Screen;
 bool captured,fromIndex,returnToBook;
 int page,selection,tourSlot;

 public static bool English {get;private set;}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
 static void ResetTranslation(){English=false;ResetStory();}
 public void SwitchLanguage(){if(Open)English=!English;}
 static string Local(string zh,string en)=>English?en:zh;
 static string Title(VolumeInfo v)=>Local(v.zh.title,v.title);
 static string Credit(VolumeInfo v)=>Local(v.zh.credit,v.credit);
 static VolumePage[] Pages(VolumeInfo v)=>English?v.pages:v.zh.pages;
 int openedOn=-1;
 Camera eye;
 readonly Dictionary<string,Texture2D> signs=new Dictionary<string,Texture2D>();
 public Texture2D GetSigns(string id){
  if(!signs.TryGetValue(id,out var t))signs[id]=t=IsDome(id)?DomePrint(id+"_sign.png"):Resources.Load<Texture2D>("Signs/"+id);
  return t;
 }
 ReadingLog log=>ReadingLog.State;
 internal BookPortrait portrait;
 void OnDestroy(){if(shade)Destroy(shade);ReleaseStory();propPortrait?.Dispose();portrait?.Dispose();ReleaseProof();}
 void OnApplicationFocus(bool focused){if(!focused){portrait?.Cancel();CancelSigning();dragRing=-1;}}
 public void Setup(LibraryWalker source,Font f){
  walker=source;entry=GetComponent<GalleryEntry>();
  if(f&&f!=GalleryType.Chinese)Debug.LogWarning("Scene font superseded by the current gallery typeface.");
  eye=GetComponent<Camera>();
  lens=GetComponent<ReadingFocus>();if(!lens)lens=gameObject.AddComponent<ReadingFocus>();
  books=VolumeCatalog.Load().books;
  foreach(var b in books)catalog.Add(b.id,b);
  domeBooks=VolumeCatalog.Load("Dome/books.json").books;
  foreach(var b in domeBooks)catalog.Add(b.id,b);
  shelf=Array.Empty<ShelfVolume>();
  Modal=false;
 }
 // Keep one pair of plates per title per scene. The same files are read in
 // the editor and the Mac player. Terminals use a separate photo wire.
 readonly Dictionary<string,Material> bindings=new Dictionary<string,Material>();
 readonly Dictionary<string,Texture2D> prints=new Dictionary<string,Texture2D>();
 Texture2D BindingPlate(string key){
  if(prints.TryGetValue(key,out var prior))return prior;
  if(IsDome(key))return prints[key]=DomePrint(key+".jpg");
  string path=System.IO.Path.Combine(Application.streamingAssetsPath,"Bindings",key+".jpg");
  if(!System.IO.File.Exists(path))return Resources.Load<Texture2D>("Volumes/"+key);
  var tex=new Texture2D(2,2,TextureFormat.RGB24,true,false);
  owned.Add(tex);
  if(!tex.LoadImage(System.IO.File.ReadAllBytes(path),true))throw new System.IO.InvalidDataException(path);
  tex.name=key;tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=4;
  return prints[key]=tex;
 }
 Material Jacket(string id){
  if(bindings.TryGetValue(id,out var existing))return existing;
  var m=new Material(Resources.Load<Shader>("Binding"));owned.Add(m);
  var b=catalog.TryGetValue(id,out var found)?found:new VolumeInfo{color=id=="L01"?"192F50":"642333"};
  BookForm.Dress(m,b,BindingPlate(id+"_spine"),BindingPlate(id));
  bindings.Add(id,m);return m;
 }
 // The reading model has its own printed jacket. In the scene use the
 // same unprinted cloth and lighting response as the surrounding bookcase.
 readonly Dictionary<string,Material> cloth=new Dictionary<string,Material>();
 Material BookCloth(string hex="FFFFFF"){
  if(cloth.TryGetValue(hex,out var prior))return prior;
  ColorUtility.TryParseHtmlString("#"+hex,out var dye);
  // The gallery's toon palette maps every white surface into olive or
  // amber. Its furnishing shader keeps the white paper neutral under lamps.
  bool galleryPaper=Room==Arcade&&hex=="FFFFFF";
  var mat=new Material(Shader.Find(galleryPaper?"Rotunda/Gallery furnishings":"Rotunda/Toon Lit")){name="Cloth "+hex};
  if(galleryPaper){
   mat.SetVector("_Tint",Vector4.one);
   // Neutral diffuse reflectance below the gallery bloom threshold.
   var paper=new Texture2D(1,1,TextureFormat.RGBA32,false,true){name="Uncoated paper"};
   owned.Add(paper);paper.SetPixel(0,0,new Color(.73f,.73f,.73f,1));paper.Apply(false,true);
   mat.mainTexture=paper;
  }
  else mat.color=dye;
  owned.Add(mat);return cloth[hex]=mat;
 }
 void SetOutBooks(){
  foreach(var item in shelf){
   if(item.kind==ShelfVolume.Kind.Screen)continue;
   var filter=item.GetComponent<MeshFilter>();
   if(item.kind==ShelfVolume.Kind.Shelf){
    // ReadingRoomEditor stores the centre of the spine 98 mm in front of
    // its shelf slot. Leave only 4 mm clearance over the original surface.
    var size=filter.sharedMesh.bounds.size;
    var mesh=BookForm.ShelfBlock(size.x,size.y);
    owned.Add(mesh);filter.sharedMesh=mesh;
    item.SetRest(item.Rest-item.transform.forward*.094f);
   }else{
    // Both scenes store the old stand's lowest point at the support surface.
    float surface=item.Rest.y+filter.sharedMesh.bounds.min.y;
    if(item.order==0){
     var spread=BookForm.OnTable(filter.sharedMesh,57,.67f);
     owned.Add(spread);filter.sharedMesh=spread;
     item.SetRest(new Vector3(item.Rest.x+.021f,surface-spread.bounds.min.y,item.Rest.z));
    }else{
     // The tea table already has two pocket editions. Centre a third on top.
     var pocket=BookForm.ShelfBlock(.178f,.037f,.239f,true);
     owned.Add(pocket);filter.sharedMesh=pocket;
     item.transform.Rotate(0,-5,0,Space.Self);
     item.SetRest(new Vector3(item.Rest.x,surface+.0185f,item.Rest.z));
    }
   }
   item.GetComponent<MeshRenderer>().sharedMaterial=BookCloth();
  }
 }
 // Older standalone scenes bake three coloured slots into each hourglass.
 // Reuse the white book finish for both the shelf and the inspection camera.
 void WhiteHourglasses(){
  foreach(var r in FindObjectsByType<MeshRenderer>()){
   if(r.gameObject.scene!=gameObject.scene||!r.name.StartsWith("沙漏 · 书架 · ",StringComparison.Ordinal))continue;
   var slots=r.sharedMaterials;
   for(int i=0;i<slots.Length;i++)slots[i]=BookCloth();
   r.sharedMaterials=slots;
  }
 }
 void Start(){
  shelf=FindObjectsByType<ShelfVolume>();
  SetOutBooks();
  if(Room==Hall){WhiteHourglasses();ConnectNiches();ConnectTableScreen();UpdateHallNameplates();FitHallPedals();}
  if(Room==Arcade)FitGalleryPedals();
  if(Room==Hall)OfficeSilver();
  ConnectNews();
  LocatePaintings();
  receipt=FindAnyObjectByType<ReturnSlip>();
  if(receipt){
   var desk=receipt.GetComponent<MeshRenderer>();
   var materials=desk.sharedMaterials;
   // Change only the paper submesh, keeping both ink and furniture intact.
   int paper=Array.IndexOf(materials,receipt.inks[0]);
   if(paper>=0){materials[paper]=BookCloth();desk.sharedMaterials=materials;}
  }
  var notice=GameObject.Find("公示单");
  if(notice)notice.GetComponent<MeshRenderer>().sharedMaterial=BookCloth();
  EnterStory();
  if(!starting)FitSilver();
  Debug.Log("ReadingRoom "+gameObject.scene.name+" shelves "+shelf.Length+" data "+books.Length+" first "+books[0].id);
 }
 // The two table computers share browsing behaviour, but only the silver
 // cabinet shares its glass geometry with the three office machines.
 void ConnectTableScreen(){
  var example=Array.Find(shelf,v=>v.kind==ShelfVolume.Kind.Screen&&v.order==0);
  var office=GameObject.Find("办公舱 · 白金箔球形电脑 · 01");
  if(!example||!office){Debug.LogWarning("Missing office display template");return;}
  var original=office.transform;
  Attach("银色球形电视 · 马蹄桌 · 01",3,original.InverseTransformPoint(example.Rest));
  Attach("黑漆球形电视 · 马蹄桌 · 02",4,new Vector3(0,.6144f,-.4579f));
  void Attach(string name,int order,Vector3 center){
   var body=GameObject.Find(name);
   if(!body||body.GetComponentInChildren<ShelfVolume>())return;
   var target=body.transform;
   var facing=Quaternion.Inverse(original.rotation)*example.transform.rotation;
   var screen=Instantiate(example,target.TransformPoint(center),target.rotation*facing,target);
   screen.name=order==3?"Table_Reader":"Black_Table_Reader";
   screen.transform.localScale=Vector3.one*(example.transform.lossyScale.x/original.lossyScale.x);
   if(order==4){
    using var input=new System.IO.BinaryReader(System.IO.File.OpenRead(CastFile("BlackDisplay.bytes")));
    if(input.ReadInt32()!=0x31545243)throw new System.IO.InvalidDataException("Black table screen");
    var pts=new Vector3[input.ReadInt32()];var uv=new Vector2[pts.Length];
    var faces=new int[input.ReadInt32()];
    for(int i=0;i<pts.Length;i++){
     pts[i]=new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
     uv[i]=new Vector2(input.ReadSingle(),input.ReadSingle());
    }
    for(int i=0;i<faces.Length;i++)faces[i]=input.ReadUInt16();
    var mesh=new Mesh{name="黑漆球机 · 弧面目录",vertices=pts,uv=uv,triangles=faces};
    mesh.RecalculateNormals();owned.Add(mesh);
    screen.GetComponent<MeshFilter>().sharedMesh=mesh;
    screen.transform.localScale=Vector3.one;
   }
   screen.order=order;
   screen.visit=Vector3.ProjectOnPlane(screen.Rest,Vector3.up)+screen.Outward*1.05f;
   Array.Resize(ref shelf,shelf.Length+1);
   shelf[shelf.Length-1]=screen;
  }
 }
 public bool HasBookPrompt=>!Open && (focus||artwork||atReceipt);
 // Screen framing uses the unzoomed lens for all thresholds, so changing FOV
 // cannot change its own target. Never rotate the player's head or move the body.
 float walkFov, zoomSpeed;
 void RestoreLens(){
  if(walkFov>0&&eye&&!LibraryDoor.IsTransitioning)eye.fieldOfView=walkFov;
  walkFov=zoomSpeed=0;
 }
 void FrameScreen(){
  if(LibraryDoor.IsTransitioning){RestoreLens();return;}
  var monitor=BrowsingScreen?focus:(InNews?sourceBook:null);
  float natural=walkFov>0?walkFov:eye.fieldOfView;
  float target=natural;
  if(monitor&&monitor.kind==ShelfVolume.Kind.Screen){
   Vector3 delta=monitor.Rest-transform.position;
   float d=delta.magnitude;
   float gaze=Vector3.Angle(transform.forward,delta);
   float close=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.02f,1.36f,d));
   float facing=Mathf.SmoothStep(0,1,Mathf.InverseLerp(16f,4f,gaze));
   if(close*facing>0){
    float height=monitor.GetComponent<MeshFilter>().sharedMesh.bounds.size.y*Mathf.Abs(monitor.transform.lossyScale.y);
    float fit=2*Mathf.Rad2Deg*Mathf.Atan(height/(2*d*.61f));
    fit=Mathf.Clamp(fit,Mathf.Max(natural*.41f,2.9f*gaze+9f),natural);
    target=Mathf.Lerp(natural,fit,close*facing);
   }
  }
  if(walkFov==0&&target>=natural)return;
  if(walkFov==0)walkFov=natural;
  eye.fieldOfView=Mathf.SmoothDamp(eye.fieldOfView,target,ref zoomSpeed,
       target<eye.fieldOfView?.17f:.12f,170f,Mathf.Min(Time.unscaledDeltaTime,.05f));
  if(target==natural&&Mathf.Abs(eye.fieldOfView-natural)<.03f)RestoreLens();
 }
 void OnDisable(){EndQuestion();LeaveObject();ReturnToAisle();LeavePress();RestoreLens();if(Open)Close(false);}
 void LateUpdate(){
  PearlLight();
  if(asking)PollQuestion();
  if(campaign&&!starting&&story!=null)StepScene();
  UpdateFocus();FrameScreen();
  lens.SplitView=atPress;
  lens.enabled=(Open&&!KeepView) || (entry && entry.NoticeOpen);
  foreach(var s in shelf)if(s)s.Present(s==focus);
  if(mode==Mode.Page)portrait?.Step();
 }
 public void UpdateFocus(){
  point=null;bool priorSlip=atReceipt;atReceipt=false;
  var lastArt=artwork;artwork=null;var prior=focus;focus=null;float best=-999;
  if(!Open && !LibraryDoor.IsTransitioning && !(entry&&entry.NoticeOpen)){
   if(walker.DoorInReach!=null){FindNiche(new Ray(transform.position,transform.forward),true);return;}
   if(!campaign&&receipt && receipt.Facing(transform,priorSlip)){atReceipt=true;return;}
   foreach(var s in shelf){
    if(!s || !s.isActiveAndEnabled)continue;
    var d=s.Rest-transform.position;
    var dist=d.magnitude;
    float reach=s.kind==ShelfVolume.Kind.Screen?2.18f:2.4f;
    if(dist>reach+(prior==s?.13f:0)||dist<.09f||Vector3.Dot(s.Outward,-d.normalized)<(s.kind==ShelfVolume.Kind.Screen?.45f:.24f))continue;
    float dot=Vector3.Dot(d.normalized,transform.forward);
    Vector3 v=eye.WorldToViewportPoint(s.Rest);
    if(v.z<=0 || v.x<.025f || v.x>.975f || v.y<.045f || v.y>.955f)continue;
    float score=dot-.055f*dist+(s==prior?.04f:0f);
    if(dot>(s==prior?.81f:.845f) && score>best){focus=s;best=score;}
   }
   FindPicture(lastArt,best);
   if(FindNiche(new Ray(transform.position,transform.forward)))return;
   if(campaign&&!starting&&story!=null)FindStop();
  }
 }
 void Uncapture(){
  if(!Open)captured=Cursor.lockState==CursorLockMode.Locked;
  Cursor.lockState=CursorLockMode.None;Cursor.visible=true;Modal=true;
 }
 void Close(bool restore=true){
  portrait?.Cancel();mode=Mode.Walk;Modal=false;fromIndex=returnToBook=false;
  if(restore&&captured&&Application.isFocused)walker.CapturePointer();
  captured=false;
 }
 internal static float DesignScale=>Mathf.Min(Screen.height/900f,Screen.width/1380f);
 internal const float FooterInset=87;
 internal static Rect PromptArea{
  get{
   float k=DesignScale;
   return new Rect(Screen.width*.5f-158*k,(FooterInset-34)*k,322*k,68*k);
  }
 }
 // Coordinates here are in screen pixels, measured from the bottom left just like Input.mousePosition.
 public bool ReadAt(Vector2 point,bool locked){
  if(!HasBookPrompt||LibraryDoor.IsTransitioning)return false;
  if(locked)return Read();
  if(walker.HudVisible){
   if(PromptArea.Contains(point))return Read();
   var p=(point-PromptArea.center)/DesignScale;
   if(BrowsingScreen&&Mathf.Abs(p.y)<34&&Mathf.Abs(Mathf.Abs(p.x)-225)<52)return Browse(p.x>0?1:-1);
  }
  if(!eye)return false;
  if(atReceipt)return receipt.Hit(eye.ScreenPointToRay(point))&&Read();
  if(artwork)return artwork.Hit(eye.ScreenPointToRay(point)) && Read();
  if(focus.kind==ShelfVolume.Kind.Niche)return focus.HitSpines(eye.ScreenPointToRay(point))&&Read();
  var box=focus.GetComponent<MeshFilter>().sharedMesh.bounds;
  // Restrict picking to the front of the book.
  var size=box.size;
  if(focus.kind==ShelfVolume.Kind.Shelf)size.z=Mathf.Min(size.z,.165f);
  box=new Bounds(new Vector3(box.center.x,box.center.y,box.max.z-size.z*.5f),size);
  var ray=eye.ScreenPointToRay(point);
  var obj=focus.transform;
  box.Expand(.025f);
  var local=new Ray(obj.InverseTransformPoint(ray.origin),obj.InverseTransformVector(ray.direction));
  if(!box.IntersectRay(local))return false;
  // The entire photo opens the story. Only the visible footer arrows browse.
  return Read();
 }
 public bool Browse(int direction){
  if(Open||!focus||focus.kind!=ShelfVolume.Kind.Screen)return false;
  return BrowseNews(focus,direction);
 }
 public bool Read(){
  if(BrowsingScreen)return OpenNews();
  if(!Open&&atReceipt&&receipt&&receipt.Facing(transform,true)){
   Uncapture();inspected=null;fromIndex=returnToBook=false;
   mode=Mode.Receipt;openedOn=Time.frameCount;return true;
  }
  if(!Open&&artwork){Look(works[artwork.index],false);return true;}
  if(Open || !focus || !catalog.TryGetValue(focus.bookId,out var b))return false;
  sourceBook=focus;Show(b,false);return true;
 }
 void Show(VolumeInfo b,bool replay){
  Uncapture();inspected=null;current=b;fromIndex=replay;returnToBook=false;
  mode=Mode.Page;page=0;openedOn=Time.frameCount;
  if(portrait==null)portrait=new BookPortrait();portrait.Show(b,Jacket(b.id),Folio(b.id,1),Folio(b.id,2));
 }
 public void Turn(int by){
  if(mode!=Mode.Page)return;
  int n=Mathf.Clamp(page+by,0,1);if(n==page)return;
  page=n;portrait?.Page(n);if(campaign)Sound("paper");
  if(page==1){log.Complete(current);if(campaign)story.Book(current.id);}
 }
 public void Notebook(){
  if(mode==Mode.Index){
   if(returnToBook){mode=inspected!=null?Mode.Print:Mode.Page;returnToBook=false;}
   else Close();
   return;
  }
  Uncapture();
  returnToBook=(mode==Mode.Page||mode==Mode.Print) && !fromIndex;
  portrait?.Cancel();mode=Mode.Index;
  int n=inspected!=null ? log.readBooks.Count+log.viewedArt.IndexOf(inspected.id) : log.readBooks.IndexOf(current?.id??"");
  selection=n<0?Mathf.Max(0,NoteCount-1):n;
 }
 public void Back(){
  if(InNews&&photoZoom){photoZoom=false;return;}
  if(Enlarged){enlarged=false;return;}
  if(campaign&&RestoreJournal())return;
  if((mode==Mode.Page||mode==Mode.Print) && fromIndex){Notebook();return;}
  if(mode==Mode.Index && returnToBook){Notebook();return;}
  Close();
 }
 public void Revisit(){
  if(mode!=Mode.Index||NoteCount==0)return;
  if(IsArt(selection)){Look(NotePicture(selection),true);return;}
  if(catalog.TryGetValue(log.readBooks[selection],out var b))Show(b,true);
 }
 internal void PickNote(int offset){
  int count=NoteCount;
  if(mode==Mode.Index&&count>0)selection=(selection+offset+count)%count;
 }
 // The labels and keyboard handler use the same key map.
 internal KeyCode BindingAt(int slot){
  if(mode==Mode.Receipt&&slot<3)return KeyCode.None;
  if(slot==3)return KeyCode.L;
  if(Inspecting&&slot<3)return slot==0?KeyCode.Space:slot==2?KeyCode.Tab:KeyCode.None;
  if(slot==4)return KeyCode.B;
  if(InNews)return slot==0?KeyCode.LeftArrow:slot==1?KeyCode.RightArrow:KeyCode.Space;
  if(mode==Mode.Page)return slot==0?KeyCode.LeftArrow:slot==1?KeyCode.RightArrow:KeyCode.Tab;
  return slot==0?KeyCode.UpArrow:slot==1?KeyCode.DownArrow:KeyCode.Y;
 }
 internal bool Dispatch(KeyCode key){
  if(!Open)return false;
  if(key==KeyCode.B)key=KeyCode.Escape;
  if(mode==Mode.Receipt&&key!=KeyCode.L&&key!=KeyCode.Escape)return false;
  if(key==KeyCode.Tab){if(campaign)BookJournal();else Notebook();return true;}
  if(key==KeyCode.Escape){Back();return true;}
  if(key==KeyCode.L){SwitchLanguage();return true;}
  if(InNews){
   if(key==KeyCode.Space){photoZoom=!photoZoom;return true;}
   if(key==KeyCode.LeftArrow||key==KeyCode.RightArrow)return BrowseNews(sourceBook,key==KeyCode.LeftArrow?-1:1);
   return false;
  }
  if(Inspecting){if(key!=KeyCode.Space)return false;enlarged=!enlarged;return true;}
  if(mode==Mode.Page){
   if(key==KeyCode.C)portrait.ToggleCover();
   else if(key==KeyCode.LeftArrow)Turn(-1);
   else if(key==KeyCode.RightArrow)Turn(1);
   else return false;
  }else{
   if(NoteCount==0)return false;
   if(key==KeyCode.UpArrow)PickNote(-1);
   else if(key==KeyCode.DownArrow)PickNote(1);
   else if(key==KeyCode.Y)Revisit();
   else return false;
  }
  return true;
 }
 static bool Key(KeyCode c)=>Input.GetKeyDown(c);
 public bool Consume(){
  if(!enabled||LibraryDoor.IsTransitioning||(entry && entry.NoticeOpen))return false;
  if(StoryInput())return true;
  if(campaign&&Open&&Key(KeyCode.Tab)&&mode!=Mode.Index){
   BookJournal();return true;
  }
  if(Key(KeyCode.Tab)&&(!Open||mode==Mode.Index)){Notebook();return true;}
  if(!Open){
   if(Key(KeyCode.F9)&&Tour&&labels.Length>0){VisitArtwork(nextArt);return true;}
   if(Key(KeyCode.F7)&&Tour&&shelf.Length!=0){Visit(tourSlot);return true;}
   if(Key(KeyCode.F8)&&Tour&&shelf.Length!=0){VolumeVisit.Swap(this);return true;}
   if(BrowsingScreen){
    if(Key(KeyCode.LeftArrow)||Key(KeyCode.RightArrow))return Browse(Key(KeyCode.RightArrow)?1:-1);
    float wheel=Input.mouseScrollDelta.y;
    if(Mathf.Abs(wheel)>.1f&&Time.unscaledTime>nextRecord){
     nextRecord=Time.unscaledTime+.22f;Browse(wheel<0?1:-1);
    }
   }
   if(Key(KeyCode.Y)){UpdateFocus();if(Read())return true;}
   if(Input.GetMouseButtonDown(0)){
    UpdateFocus();
    if(ReadAt(Input.mousePosition,Cursor.lockState==CursorLockMode.Locked))return true;
   }
   return false;
  }
  if(Key(KeyCode.Escape)){Back();return true;}
  for(int slot=0;slot<5;slot++){
   var binding=BindingAt(slot);
   if(binding!=KeyCode.None&&Key(binding)){Dispatch(binding);return true;}
  }
  if(InNews){
   float wheel=Input.mouseScrollDelta.y;
   if(Mathf.Abs(wheel)>.1f&&Time.unscaledTime>nextRecord){
    nextRecord=Time.unscaledTime+.22f;BrowseNews(sourceBook,wheel<0?1:-1);
   }
   return true;
  }
  if(Inspecting||mode==Mode.Receipt)return true;
  if(mode==Mode.Page){
   if(Key(KeyCode.C)){Dispatch(KeyCode.C);return true;}
   if(Input.mouseScrollDelta.y>.1f)Turn(-1);
   else if(Input.mouseScrollDelta.y<-.1f)Turn(1);
   else if(Key(KeyCode.Space)||Key(KeyCode.Y)||Key(KeyCode.Return)){if(page==0)Turn(1);else Back();}
  }else{
   if(Key(KeyCode.A)||Key(KeyCode.Return))Revisit();
  }
  return true;
 }
 public bool Visit(int slot){
  if(Open||LibraryDoor.IsTransitioning)return false;
  if(slot<0 || slot>=shelf.Length)return false;
  var target=Array.Find(shelf,b=>b.kind==ShelfVolume.Kind.Shelf?
    (slot<books.Length && b.bookId==books[slot].id):slot==b.order+(b.kind==ShelfVolume.Kind.Desk?books.Length:0));
  if(!target || !walker.TryPlace(target.Stand+Vector3.up*1.62f,Quaternion.identity))return false;
  walker.FacePoint(target.Rest);tourSlot=(slot+1)%shelf.Length;
  UpdateFocus();Debug.Log("VOLUME "+FocusId+" "+walker.transform.position);
  return target==focus;
 }
}
