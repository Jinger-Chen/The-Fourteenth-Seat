using UnityEngine;
using System.IO;
using System.Collections;
using System;
using UnityEngine.SceneManagement;

public sealed partial class VolumeVisit {
 IEnumerator ArtCheck(string tmp){
  string shelfOutput=output;
  output=Path.Combine(output,"Art");Directory.CreateDirectory(output);
  ReadingLog.TestStore(tmp+"-art");
  var list=Exhibition.Load();var log=ReadingLog.State;
  var mounted=FindObjectsByType<GalleryPlaque>();
  Check(list.Length==7&&mounted.Length==7,"exhibit inventory");
  Check(Shader.Find("Rotunda/Gallery print").isSupported,"exhibit shader");
  for(int i=0;i<list.Length;i++){
   var label=Array.Find(mounted,o=>o.index==i);var name=list[i].id;
   Check(reader.VisitArtwork(i)&&reader.FocusId==name,"art location "+i);
   var stand=reader.transform.position;
   var far=stand+label.Direction*1.4f;
   Check(reader.walker.TryPlace(far+Vector3.up*.68f,Quaternion.identity),"far "+name);
   reader.walker.FacePoint(label.Hanging);reader.UpdateFocus();
   Check(reader.FocusId!=name,"art reach "+name);
   yield return Snap(name+"-bay");
   Check(reader.VisitArtwork(i)&&!reader.Open,"no popup "+name);
   reader.walker.FacePoint(stand+Vector3.Cross(Vector3.up,label.Direction));reader.UpdateFocus();
   Check(reader.FocusId!=name,"facing "+name);
   Check(reader.VisitArtwork(i)&&!log.viewedArt.Contains(name),"no mark in passing");
   yield return Snap(name+"-wall");
   Check(!reader.ReadAt(Vector2.zero,false),"outside frame");
   Check(reader.ReadAt(new Vector2(Screen.width/2f,Screen.height/2f),false),"click art "+name);
   Check(reader.Inspecting && reader.ViewedId==name && log.viewedArt.Count==i+1,"inspect "+name);
   yield return Snap(name+"-zh");
   reader.Dispatch(KeyCode.Space);Check(reader.Enlarged,"zoom");
   yield return Snap(name+"-detail");
   reader.Dispatch(KeyCode.Escape);Check(reader.Inspecting&&!reader.Enlarged,"leave detail");
   reader.Dispatch(KeyCode.L);Check(GalleryReader.English,"English art");
   yield return Snap(name+"-en");
   reader.Dispatch(KeyCode.L);reader.Dispatch(KeyCode.Tab);
   if(i==6)yield return Snap("art-notes");
   reader.Dispatch(KeyCode.Escape);Check(reader.Inspecting&&reader.ViewedId==name,"back to work");
   reader.Back();reader.UpdateFocus();
   Check(reader.ReadAt(GalleryReader.PromptArea.center,false),"label click");
   reader.Back();reader.UpdateFocus();Check(reader.Read(),"E key path");
   reader.Back();Check(!reader.Open&&log.viewedArt.Count==i+1&&log.readBooks.Count==0&&log.evidence.Count==0,"optional only");
  }
  ReadingLog.TestStore(tmp+"-art");
  Check(ReadingLog.State.viewedArt.Count==7,"saved artwork");
  reader.Notebook();reader.Revisit();Check(reader.ViewedId=="ART_07"&&reader.Inspecting,"art revisit");
  reader.Back();reader.Back();
  File.WriteAllText(Path.Combine(output,"verified.json"),JsonUtility.ToJson(ReadingLog.State,true));
  Debug.Log("ART PASS 7/7 walk, click, bilingual, zoom, notebook and reload");
  output=shelfOutput;
 }
 IEnumerator MixedNotes(){
  for(int i=0;i<7;i++){
   Check(reader.VisitArtwork(i)&&reader.Read(),"mixed visit");
   reader.Back();
  }
  Check(ReadingLog.State.readBooks.Count==9&&ReadingLog.State.viewedArt.Count==7&&ReadingLog.State.evidence.Count==2,"independent collections");
  reader.Notebook();
  yield return Snap("Art/mixed");
  reader.PickNote(1);reader.Revisit();Check(reader.current.id=="BOOK_01"&&!reader.Inspecting,"notes wrap to books");
  reader.Back();reader.PickNote(-1);reader.Revisit();Check(reader.ViewedId=="ART_07"&&reader.Inspecting,"notes wrap to art");
  reader.Back();reader.Back();Debug.Log("MIX PASS 16 entries");
 }
}
