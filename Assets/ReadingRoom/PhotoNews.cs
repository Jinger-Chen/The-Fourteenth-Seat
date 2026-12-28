using System;
using System.IO;
using UnityEngine;
using A=UnityEngine.TextAnchor;
using R=UnityEngine.Rect;

// A terminal is a photo wire, separate from both book progress and case evidence.
public sealed partial class GalleryReader {
 [Serializable] sealed class Wire {public DispatchPhoto[] reports=null;}
 [Serializable] sealed class DispatchPhoto {
  public string id="",photo="";
  public NewsText zh=null,en=null;
  [NonSerialized] public Texture2D image;
 }
 [Serializable] sealed class NewsText {
  public string section="",headline="",caption="",body="";
  public bool Complete=>section.Length>0&&headline.Length>0&&caption.Length>0&&body.Length>0;
 }
 DispatchPhoto[] reports;
 int reportIndex;
 bool photoZoom;
 internal bool InNews=>mode==Mode.News;
 internal string ReportId=>InNews?reports[reportIndex].id:null;
 void ConnectNews(){
  if(!Array.Exists(shelf,v=>v.kind==ShelfVolume.Kind.Screen))return;
  string folder=Path.Combine(Application.streamingAssetsPath,"ReadingRoom","News");
  reports=JsonUtility.FromJson<Wire>(File.ReadAllText(Path.Combine(folder,"dispatches.json"))).reports;
  var ids=new System.Collections.Generic.HashSet<string>();
  foreach(var report in reports){
   if(!ids.Add(report.id)||!report.id.StartsWith("NEWS_",StringComparison.Ordinal)||
      report.zh==null||report.en==null||!report.zh.Complete||!report.en.Complete)
    throw new InvalidDataException("News "+report.id);
   var image=new Texture2D(2,2,TextureFormat.RGB24,true,false){name=report.id+"_screen",
    wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
   owned.Add(image);
   if(!image.LoadImage(File.ReadAllBytes(Path.Combine(folder,report.photo+".png")),true))
    throw new InvalidDataException(report.photo);
   report.image=image;
  }
  foreach(var device in shelf)if(device.kind==ShelfVolume.Kind.Screen){
   if(device.order<0||device.order>=reports.Length)throw new InvalidDataException(device.name);
   SelectNews(device,device.order);
  }
 }
 void SelectNews(ShelfVolume device,int index){
  var article=reports[index];
  device.DisplayPhoto(article.id,article.image);
 }
 bool BrowseNews(ShelfVolume target,int offset){
  int index=Array.FindIndex(reports,r=>r.id==target.newsId);
  if(index<0)return false;
  index=(index+offset%reports.Length+reports.Length)%reports.Length;
  SelectNews(target,index);
  if(InNews)reportIndex=index;
  return true;
 }
 bool OpenNews(){
  reportIndex=Array.FindIndex(reports,r=>r.id==focus.newsId);
  if(reportIndex<0)return false;
  sourceBook=focus;current=null;inspected=null;fromIndex=returnToBook=photoZoom=false;
  Uncapture();mode=Mode.News;openedOn=Time.frameCount;
  return true;
 }
 void PaintNews(){
  var report=reports[reportIndex];
  var text=English?report.en:report.zh;
  var picture=photoZoom?new R(-560,-390,1120,700):new R(-632,-213,704,440);
  if(Event.current.type==EventType.Repaint)GUI.DrawTexture(picture,report.image,ScaleMode.ScaleToFit);
  if(Click(picture)){photoZoom=!photoZoom;return;}
  if(!photoZoom){
   Write(Local("慧骃国画报","The Houyhnhnm Illustrated"),-632,-305,660,43,true);
   Write(text.section+"       "+(reportIndex+1).ToString("00")+"  /  "+reports.Length.ToString("00"),
          124,-302,498,23,false,A.MiddleRight);
   if(Event.current.type==EventType.Repaint)GUI.DrawTexture(new R(-632,-257,1254,1.5f),Texture2D.whiteTexture);
   Write(text.headline,122,-176,504,37,true);
   Paragraph(text.body,122,-89,504,338,English?24:26);
   Write(text.caption,-632,264,704,21);
  }
  if(Command(0,Local("上一则","Previous"))||Command(1,Local("下一则","Next")))return;
  if(Command(2,photoZoom?Local("缩小","Reduce"):Local("放大","Enlarge")))return;
  SharedKeys(photoZoom);
 }
}
