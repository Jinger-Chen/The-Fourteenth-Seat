using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.IO;
public sealed partial class GalleryReader{
 static string probeDir=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","probeDetails"));
 static void Record(string s)=>File.AppendAllText(probeDir+"/probe.log",s+"\n");
 static bool started;
 static void BootProbe(){
  if(started)return; started=true;Directory.CreateDirectory(probeDir);
  Application.logMessageReceived+=(s,b,t)=>{if(t==LogType.Error||t==LogType.Exception){Record(s+b);Application.Quit(1);}};
  Application.runInBackground=true; Application.targetFrameRate=30;
 }
 void BeginProbe(){StartCoroutine(RunDetail());}
 IEnumerator Shot(string id){
   yield return null; yield return new WaitForEndOfFrame();
   var tex=ScreenCapture.CaptureScreenshotAsTexture();
   File.WriteAllBytes(probeDir+"/"+id+".png",tex.EncodeToPNG());Destroy(tex);Record(id);
 }
 IEnumerator RunDetail(){
  yield return null;yield return null;taskUntil=noticeUntil=0;
  void View(Vector3 a,Vector3 b,float fov){
    walker.enabled=false;eye.nearClipPlane=.02f;eye.fieldOfView=fov;
    transform.position=a;transform.LookAt(b);taskUntil=noticeUntil=0;
  }
  if(Room==Hall){
   for(int i=0;i<4;i++){
    var p=At("glass"+i);Record(p.prop+" renderers: "+p.parts.Length);
    if(p.parts.Length==0)throw new Exception("missing hourglass");
    foreach(var r in p.parts){
     if(Array.Exists(r.sharedMaterials,m=>m!=BookCloth()))throw new Exception(p.prop);
     Record(r.name+" "+string.Join(",",Array.ConvertAll(r.sharedMaterials,m=>m.name)));
    }
    if(i==0){UseStop(p);yield return Shot("glass");BackPanel();}
   }
   SceneManager.LoadScene(Arcade);yield break;
  }
  if(Room==Arcade){
   story.S.currentQuest="invest1";story.S.currentChapter=1;story.S.sawPassage=true;story.S.workStatus="working";SyncStops();
   var d=Array.Find(FindObjectsByType<LibraryDoor>(),a=>a.IsPanelDoor);
   var o=d.transform.position;
   if(!d.transform.Find("拱顶与门柱/"+ArcadeLiftDoor.Crown))throw new Exception("missing crown");
   foreach(var name in new[]{"左扇","右扇"}){
    var leaf=d.transform.Find(name+"/"+ArcadeLiftDoor.Inlay);
    if(!leaf)throw new Exception("missing lift mesh");
    var mesh=leaf.GetComponent<MeshFilter>().sharedMesh;
    if(Array.Exists(leaf.GetComponent<MeshRenderer>().sharedMaterials,
        m=>m.shader.name!="Rotunda/Portal Satin"))throw new Exception("unmasked lift material");
    float sign=name=="左扇"?-1:1;
    foreach(var v in mesh.vertices){
     if(!(v.x*sign>=0&&v.x*sign<=.90f&&v.y>=0&&v.y<=2.64f&&v.z<.128f))
      throw new Exception("leaf outside door pocket "+v);
    }
    Record("PASS "+name+" · "+mesh.vertexCount+" vertices inside sliding pocket");
   }
   var light=FindAnyObjectByType<GalleryAtmosphere>();
   var coating=d.transform.Find("左扇/"+ArcadeLiftDoor.Inlay).GetComponent<MeshRenderer>().sharedMaterial;
   var initial=coating.color;
   for(int look=0;look<GalleryAtmosphere.ModeCount;look++){
    story.S.currentChapter=look+1;SyncLight();
    View(o+new Vector3(0,1.95f,-4.26f),o+Vector3.up*1.95f,54);
    yield return Shot("arch"+look);
    if(light.Mode!=look||(look>0&&coating.color==initial))throw new Exception("door look "+look);
    Record("PASS "+light.ModeName+" · "+ColorUtility.ToHtmlStringRGB(coating.color));
   }
   story.S.currentChapter=1;SyncLight();
   if(coating.color!=initial)throw new Exception("return to warm corridor");
   View(o+new Vector3(0,1.36f,-4.2f),o+Vector3.up*1.89f,53);yield return Shot("door");
   View(o+new Vector3(-1.35f,1.32f,-2.2f),o+Vector3.up*1.6f,55);yield return Shot("detail");
   View(new Vector3(-10.42f,1.56f,22.52f),workmate.position+new Vector3(.1f,1.23f,.12f),49);
   yield return Shot("hair");
   View(new Vector3(-9.73f,1.39f,21.68f),workmate.position+new Vector3(.08f,1.23f,0),41);
   yield return Shot("side");
   View(new Vector3(-2.98f,1.34f,20.10f),worker.position+Vector3.up*1.04f,41);
   yield return new WaitForSecondsRealtime(.9f);
   if(Vector3.Distance(wand.TransformPoint(0,WandLength,0),Palm)>.001f)throw new Exception("vacuum");
   story.S.currentQuest="invest2";story.S.currentChapter=2;SyncStops();
   // Only lend this prop to the corridor. The chamber below tests acquiring
   // the original evidence on an otherwise empty test save.
   story.S.collectedEvidence.Add("E06");
   story.S.foundIn.Add(2);
   Talk("show");yield return new WaitForSecondsRealtime(1.05f);
   if(!drawing.gameObject.activeInHierarchy)throw new Exception("sketch");
   yield return Shot("drawing");
   yield return new WaitForSecondsRealtime(1.35f);
   if(drawing.gameObject.activeInHierarchy)throw new Exception("point");
   yield return Shot("point");Advance(0);
   story.S.collectedEvidence.Remove("E06");story.S.foundIn.RemoveAt(story.S.foundIn.Count-1);
   story.S.showedDrawing=false;
   View(o+new Vector3(0,1.32f,-1.91f),o+Vector3.up*1.5f,65);
   if(!d.TryDirect(walker))throw new Exception("direct");
   yield return new WaitForSecondsRealtime(.37f);yield return Shot("slide");yield break;
  }
  if(Room==Chamber){
   story.S.currentChapter=2;story.S.currentQuest="invest2";SyncStops();
   View(new Vector3(.68f,1.74f,-3.08f),visitor.position+new Vector3(0,.95f,0),32);
   yield return new WaitForSecondsRealtime(1.1f);yield return Shot("paper");
   var grip=slipInHand.position;
   View(new Vector3(.38f,grip.y+.11f,-1.56f),grip,19); yield return Shot("hand");
   View(new Vector3(.49f,1.79f,-2.75f),visitor.position+new Vector3(0,.93f,0),39);
   Talk("paper");Advance(0);yield return new WaitForSecondsRealtime(.8f);
   yield return Shot("indicate");Advance(0);Advance(0);yield return new WaitForSecondsRealtime(.8f);
   yield return Shot("offer");Advance(0);yield return null;yield return null;
   if(slipInHand.gameObject.activeSelf||!story.Has("E06"))throw new Exception("transfer");
   Record("PASS drawing, point, paper transfer, direct travel");Record("DONE");Application.Quit();
  }
 }
}
