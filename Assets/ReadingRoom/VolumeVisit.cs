using UnityEngine;
using System;
using System.IO;
using System.Collections;
using UnityEngine.SceneManagement;
public sealed partial class VolumeVisit:MonoBehaviour {
 string output;GalleryReader reader;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void StartVisit(){
  var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-books-qa");
  if(i<0&&!GalleryReader.Tour)return;
  var test=new GameObject("Reading route").AddComponent<VolumeVisit>();DontDestroyOnLoad(test.gameObject);
  if(i>=0){test.output=args[i+1];Directory.CreateDirectory(test.output);Application.runInBackground=true;}
  test.StartCoroutine(test.Route());
 }
 public static void Swap(GalleryReader source){
  if(!GalleryReader.Tour||source.Open||LibraryDoor.IsTransitioning||FindAnyObjectByType<VolumeVisit>())return;
  var traveler=new GameObject("Reading tour transfer").AddComponent<VolumeVisit>();
  DontDestroyOnLoad(traveler.gameObject);
  traveler.StartCoroutine(traveler.SwitchRoom(source.gameObject.scene.name=="穹顶书库"));
 }
 IEnumerator SwitchRoom(bool gallery){
  yield return null;
  SceneManager.LoadScene(gallery?"照片拱廊":"穹顶书库");
  for(int n=0;n<6;n++)yield return null;
  var player=FindAnyObjectByType<GalleryReader>();
  if(player&&player.Visit(gallery?9:0))Debug.Log("Reading tour switched rooms");
  if(output==null)Destroy(gameObject);
 }
 IEnumerator Snap(string file){
  for(int n=0;n<3;n++)yield return null;
  yield return new WaitForSecondsRealtime(.43f);
  for(int i=0;reader&&reader.portrait!=null&&reader.Open&&!reader.portrait.Settled&&i<30;i++)yield return null;
  yield return Capture(file);
 }
 IEnumerator Capture(string file){
  yield return new WaitForEndOfFrame();
  var shot=ScreenCapture.CaptureScreenshotAsTexture();
  File.WriteAllBytes(Path.Combine(output,file+".png"),shot.EncodeToPNG());Destroy(shot);
 }
 void Check(bool ok,string msg){if(!ok){Debug.LogError("BOOK FAIL "+msg);Application.Quit(9);throw new Exception(msg);}}
 void PortalView(Vector3 stand,Vector3 look){
  Check(reader.walker.TryPlace(stand,Quaternion.identity),"doorway viewpoint "+stand);
  reader.walker.FacePoint(look);reader.UpdateFocus();
 }
 void CurtainSide(float side){
  PortalView(new Vector3(.36f*side,1.62f,1.44f),new Vector3(2.17f*side,1.47f,.42f));
 }
 IEnumerator PortalCheck(){
  Directory.CreateDirectory(Path.Combine(output,"Doorways"));
  CurtainSide(1);yield return Snap("Doorways/curtain-book");
  CurtainSide(-1);yield return Snap("Doorways/curtain-opposite");
  PortalView(new Vector3(0,1.62f,3.72f),new Vector3(0,1.66f,.03f));
  yield return Snap("Doorways/curtain");
  PortalView(new Vector3(0,1.62f,35.78f),new Vector3(0,1.64f,39.33f));
  yield return Snap("Doorways/lift");
  Directory.CreateDirectory(Path.Combine(output,"Salon"));
  PortalView(new Vector3(0,1.62f,1.28f),new Vector3(0,1.68f,5.90f));
  yield return Snap("Salon/arcade");
  PortalView(new Vector3(.72f,1.62f,9.70f),new Vector3(2.41f,2.34f,10.71f));
  yield return Snap("Salon/vault");
  PortalView(new Vector3(.35f,1.62f,4.6f),new Vector3(-2.38f,1.59f,4.02f));
  yield return Snap("Salon/portraits");
  PortalView(new Vector3(0,1.62f,29.18f),new Vector3(.1f,1.92f,19.07f));
  yield return Snap("Salon/reading");
  PortalView(new Vector3(13.60f,1.62f,37.8f),new Vector3(20.3f,2.04f,37.80f));
  yield return Snap("Salon/east");
  Check(reader.Visit(8)&&reader.FocusId=="BOOK_09","book beside curtain");
  Debug.Log("DOORWAYS PASS both returns and BOOK_09");
 }
 IEnumerator Route(){
  yield return null;SceneManager.LoadScene("照片拱廊");yield return null;yield return null;
  for(int i=0;i<6;i++)yield return null;reader=FindAnyObjectByType<GalleryReader>();Check(reader,"reader");Check(reader.Visit(9),"start desk");
  if(output==null){
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-curtain-view")>=0){
    Check(reader.Visit(8),"ninth book");CurtainSide(1);Debug.Log("CURTAIN VIEW READY");
   }else if(GalleryReader.ArtTour && Array.IndexOf(Environment.GetCommandLineArgs(),"-salon-view")>=0){
    PortalView(new Vector3(0,1.62f,1.28f),new Vector3(0,1.68f,5.90f));
    Debug.Log("SALON VIEW READY");
   }else if(GalleryReader.ArtTour){Check(reader.VisitArtwork(0),"first print");Debug.Log("ART TOUR READY");}
   else Debug.Log("BOOK TOUR READY");
   Destroy(gameObject);yield break;
  }
  Check(GalleryType.Chinese.HasCharacter('骃')&&GalleryType.Chinese.HasCharacter('慧')&&GalleryType.Chinese.HasCharacter('画'),"Huiwen glyphs");
  foreach(char c in "Houyhnhnms [Esc] 9 ←→"){
   Check(GalleryType.Roman.HasCharacter(c)&&GalleryType.Display.HasCharacter(c),"Roman glyph "+c);
  }
  foreach(char c in "Houyhnhnms 0123456789")Check(GalleryType.Folio.HasCharacter(c),"Fell glyph "+c);
  Debug.Log("TYPE PASS "+GalleryType.Chinese.name+" / "+GalleryType.Roman.name+" / "+GalleryType.Display.name+" / "+GalleryType.Folio.name);
  Check(Resources.Load<Shader>("Folio").isSupported,"open page shader");
  for(int col=0;col<5;col++){
   var slot=GalleryReader.Slot(col);
   Check(Mathf.Abs(slot.center.y-GalleryReader.FooterY)<.01f && slot.yMin>310,"command position");
   if(col>0)Check(slot.xMin>GalleryReader.Slot(col-1).xMax,"command spacing");
  }
  Check(Resources.Load<Shader>("Binding").isSupported,"Metal book shader");
  Check(FindObjectsByType<ShelfVolume>().Length==11,"count");
  Check(Shader.Find("Rotunda/Reading desk").isSupported,"desk shader");
  var tmp=Path.Combine(output,"qa-"+DateTime.UtcNow.Ticks);
  yield return PortalCheck();
  yield return ArtCheck(tmp);
  ReadingLog.TestStore(tmp);
  var state=ReadingLog.State;
  for(int desk=0;desk<2;desk++){
   Check(reader.Visit(9+desk),"table position "+desk);
   var station=reader.Interaction;
   Check(station.kind==ShelfVolume.Kind.Desk&&station.bookId==(desk==0?"BOOK_02":"BOOK_07"),"desk title");
   yield return Snap("desk-"+desk);
   Check(reader.ReadAt(new Vector2(Screen.width/2f,Screen.height/2f),false)&&reader.current.id==station.bookId,"desk pick");
   yield return Snap("desk-"+desk+"-reading");
   reader.Back();reader.UpdateFocus();
   Check(!reader.Open&&state.readBooks.Count==0&&station.transform.position==station.Rest,"desk stays put");
  }
  reader.Notebook();yield return Snap("empty");reader.Back();
  for(int i=0;i<9;i++){
   Check(reader.Visit(i),"stand "+i);
   var active=Array.Find(FindObjectsByType<ShelfVolume>(),item=>item.kind==ShelfVolume.Kind.Shelf&&item.bookId==reader.FocusId);
   if(i==0){
    var far=active.Stand+active.Outward*1.47f+Vector3.up*1.62f;
    Check(reader.walker.TryPlace(far,Quaternion.identity),"view from aisle");
    reader.walker.FacePoint(active.Rest);reader.UpdateFocus();yield return Snap("approach");
    Check(reader.FocusId==""&&!reader.Open,"out of reach");
    var corner=active.Stand+Vector3.Cross(active.Outward,Vector3.up)*.91f+Vector3.up*1.62f;
    Check(reader.walker.TryPlace(corner,Quaternion.identity),"diagonal");
    reader.walker.FacePoint(active.Rest);reader.UpdateFocus();yield return Snap("shelf-side");
    Check(reader.Visit(0),"front");
   }
   yield return Snap("shelf"+(i+1));
   Check(Vector3.Distance(active.transform.position,active.Rest)<.001f,"flush "+i);
   Check(!GalleryReader.English && reader.GetSigns(reader.FocusId) && !reader.Open,"sign "+i);
   reader.SwitchLanguage();
   Check(!GalleryReader.English && !reader.ReadAt(new Vector2(5,5),false),"no stray click");
   Check(reader.ReadAt(GalleryReader.PromptArea.center,false),"sign click "+i);
   reader.Back();reader.UpdateFocus();
   Check(reader.ReadAt(new Vector2(Screen.width/2f,Screen.height/2f),false),"spine click "+i);
   reader.Back();reader.UpdateFocus();
   Check(reader.ReadAt(Vector2.zero,true),"mouselook "+i);
   reader.Back();reader.UpdateFocus();
   Check(reader.Read(),"open "+i);
   var book=reader.books[i];
   Check(reader.Page==0&&!state.Read(book.id),"first");
   if(i==0){reader.Back();reader.UpdateFocus();Check(!state.Read(book.id)&&reader.Read(),"cancel");}
   yield return Snap(book.id+"-1");
   if(i==0){
    reader.portrait.Grab(Vector2.zero);reader.portrait.Drag(new Vector2(130,6));
    yield return Snap("study-spine");
    reader.portrait.Drag(new Vector2(129,155));yield return Snap("study-tilt");
    Check(!reader.portrait.Release(new Vector2(129,155)),"drag release");
    Check(!state.Read(book.id)&&reader.Page==0,"inspection does not turn page");
    reader.portrait.Grab(Vector2.zero);Check(reader.portrait.Release(Vector2.zero),"tap");
    reader.Turn(-1);Check(reader.Page==0,"first page bound"); 
   }
   reader.Dispatch(KeyCode.L);Check(GalleryReader.English && reader.Page==0 && !state.Read(book.id),"English p1");
   yield return Snap(book.id+"-1-en");
   reader.Dispatch(KeyCode.RightArrow);
   if(i==0){
    for(int t=0;t<60&&reader.portrait.Progress<.39f;t++)yield return null;
    yield return Capture("study-pages");
   }
   yield return Snap(book.id+"-2-en");
   Check(reader.portrait.Settled && reader.portrait.Progress==1,"leaf landed "+book.id);
   reader.SwitchLanguage();Check(!GalleryReader.English && reader.Page==1,"Chinese p2");
   yield return Snap(book.id+"-2");
   Check(reader.Page==1&&state.Read(book.id),"second");
   reader.Turn(1);Check(reader.Page==1,"last page bound");
   reader.Dispatch(KeyCode.LeftArrow);
   if(i==0){
    for(int t=0;t<90&&!reader.portrait.Settled;t++)yield return null;
    Check(reader.portrait.Progress==0&&reader.Page==0,"leaf returned");
   }
   reader.Turn(1);reader.Back();
   if(i==0){
    reader.UpdateFocus();Check(!reader.Open && reader.FocusId==book.id,"after close");yield return Snap("shelf1-return");
   }
   if(i==3){reader.Notebook();yield return Snap("labor");reader.Revisit();Check(reader.Page==0,"review");reader.Back();reader.Back();}
   Check(!reader.Open&&state.readBooks.Count==i+1,"close");
  }
  Check(!state.Collect("labor_manual") && state.evidence.Count==2 && !state.CanCiteDeliberation(2)&&state.CanCiteDeliberation(3),"evidence");
  reader.UpdateFocus();Check(reader.Read(),"footer trial");
  Check(reader.BindingAt(0)==KeyCode.LeftArrow&&reader.BindingAt(1)==KeyCode.RightArrow&&reader.BindingAt(2)==KeyCode.Tab&&reader.BindingAt(3)==KeyCode.L&&reader.BindingAt(4)==KeyCode.B,"reader keys");
  reader.Dispatch(KeyCode.Tab);
  Check(reader.BindingAt(0)==KeyCode.UpArrow&&reader.BindingAt(1)==KeyCode.DownArrow&&reader.BindingAt(2)==KeyCode.Y,"notes keys");
  reader.Dispatch(KeyCode.UpArrow);reader.Dispatch(KeyCode.Y);Check(reader.current.id=="BOOK_08","previous title");
  reader.Dispatch(KeyCode.Escape);reader.Dispatch(KeyCode.DownArrow);reader.Dispatch(KeyCode.Y);Check(reader.current.id=="BOOK_09","next title");
  reader.Dispatch(KeyCode.Escape);reader.Dispatch(KeyCode.Escape);
  Check(!reader.Open,"return from notes");
  reader.Notebook();yield return Snap("notebook");
  reader.SwitchLanguage();yield return Snap("notebook-en");reader.SwitchLanguage();reader.Back();
  reader.walker.FacePoint(reader.walker.transform.position+Vector3.back);reader.UpdateFocus();Check(!reader.Read(),"angle");
  ReadingLog.TestStore(tmp);
  Check(ReadingLog.State.evidence.Count==2&&ReadingLog.State.readBooks.Count==9,"disk");
  Debug.Log("BOOK save reload OK");
  yield return SwitchRoom(false);
  reader=FindAnyObjectByType<GalleryReader>();
  Check(reader && reader.BrowsingScreen && reader.Interaction.order==0,"tour to office");
  reader.Notebook();yield return Snap("library-log");reader.Back();
  Check(FindObjectsByType<ShelfVolume>().Length==5,"three pods and two tables");
  for(int office=0;office<5;office++){
   Check(reader.Visit(office),"pod position "+office);
   var screen=reader.Interaction;
   Check(screen.kind==ShelfVolume.Kind.Screen,"office type");
   string original=reader.FocusId;
   yield return Snap("terminal-"+office);
   var unique=new System.Collections.Generic.HashSet<string>();
   for(int i=0;i<reader.ReportCount;i++){
    unique.Add(screen.newsId);Check(reader.Browse(1),"scroll");
   }
   Check(unique.Count==reader.ReportCount && original==screen.newsId,"catalog wrap");
   Vector2 offset=new Vector2(225*GalleryReader.DesignScale,0);
   Check(reader.ReadAt(GalleryReader.PromptArea.center+offset,false)&&reader.FocusId!=original&&!reader.Open,"next title");
   Check(reader.ReadAt(GalleryReader.PromptArea.center-offset,false)&&reader.FocusId==original&&!reader.Open,"previous title");
   var edge=reader.GetComponent<Camera>().WorldToScreenPoint(screen.transform.TransformPoint(new Vector3(-.121f,0,0)));
   Check(reader.ReadAt(edge,false)&&reader.ReportId==original,"photo edge opens story");
   reader.Back();reader.UpdateFocus();
   Check(reader.Browse(1),"next report");
   if(office==0)yield return Snap("terminal-next");
   Check(reader.Browse(-1)&&reader.FocusId==original,"backward");
   Check(reader.ReadAt(new Vector2(Screen.width/2f,Screen.height/2f),false)&&reader.ReportId==original,"glass pick");
   if(office==0)yield return Snap("terminal-reading");
   reader.Turn(1);reader.Back();reader.UpdateFocus();
   Check(state.readBooks.Count==9&&state.evidence.Count==2,"no duplicate");
  }
  Debug.Log("DESKS PASS 2 paper, 5 screens, "+reader.ReportCount+" photos per screen");
  yield return SwitchRoom(true);
  reader=FindAnyObjectByType<GalleryReader>();
  Check(reader && reader.Interaction && reader.Interaction.kind==ShelfVolume.Kind.Desk && reader.FocusId=="BOOK_02","tour to writing table");
  Check(reader && reader.Visit(0) && ReadingLog.State.readBooks.Count==9,"return");
  Check(JsonUtility.FromJson<ReadingLog>(JsonUtility.ToJson(state)).evidence.Count==2,"serialization");
  File.WriteAllText(Path.Combine(output,"verified.json"),JsonUtility.ToJson(state,true));
  yield return MixedNotes();
  Debug.Log("FOLIOS PASS 18 openings, turn and return, 5 fixed slots");
  Debug.Log("BINDINGS PASS 9/9, inspection and reach");Debug.Log("SIGNS PASS 9/9 spine, hint, locked click and Y route, 36 localized pages");Debug.Log("BOOK PASS 9/9 18 pages");Application.Quit(0);
 }
}
