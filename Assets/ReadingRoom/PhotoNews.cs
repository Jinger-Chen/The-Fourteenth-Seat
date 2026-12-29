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
  [NonSerialized] public RenderTexture preview;
 }
 [Serializable] sealed class NewsText {
  public string section="",headline="",caption="",body="";
  public bool Complete=>section.Length>0&&headline.Length>0&&caption.Length>0&&body.Length>0;
 }
 DispatchPhoto[] reports;
 int reportIndex;
 bool photoZoom;
 internal int ReportCount=>reports?.Length??0;
 internal bool InNews=>mode==Mode.News;
 internal string ReportId=>InNews?reports[reportIndex].id:null;
 void ConnectNews(){
  if(!Array.Exists(shelf,v=>v.kind==ShelfVolume.Kind.Screen))return;
  string folder=Path.Combine(Application.streamingAssetsPath,"ReadingRoom","News");
  reports=JsonUtility.FromJson<Wire>(File.ReadAllText(Path.Combine(folder,"dispatches.json"))).reports;
  if(ReportCount==0)throw new InvalidDataException("Empty photo issue");
  var ids=new System.Collections.Generic.HashSet<string>();
  foreach(var report in reports){
   if(!ids.Add(report.id)||!report.id.StartsWith("NEWS_",StringComparison.Ordinal)||
      report.zh==null||report.en==null||!report.zh.Complete||!report.en.Complete)
    throw new InvalidDataException("News "+report.id);
   var image=new Texture2D(2,2,TextureFormat.RGB24,true,false){name=report.id+"_photo",
    wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
   owned.Add(image);
   if(!image.LoadImage(File.ReadAllBytes(Path.Combine(folder,report.photo+".png")),false))
    throw new InvalidDataException(report.photo);
   ToneNewsPhoto(image);
   report.image=image;
   report.preview=ScreenPreview(report);
  }
  foreach(var device in shelf)if(device.kind==ShelfVolume.Kind.Screen){
   if(device.order<0)throw new InvalidDataException(device.name);
   // An issue can have fewer stories than there are physical screens.
   SelectNews(device,device.order%ReportCount);
  }
 }
 // Grade the decoded sRGB print once, before generating the shared CRT preview.
 // The reader and enlargement use this same texture. Leave the source PNG intact.
 static void ToneNewsPhoto(Texture2D image){
  var pixels=image.GetPixels32();
  uint seed=9173;
  for(int i=0;i<pixels.Length;i++){
   var c=pixels[i];
   // A little less chroma, softer blacks and warm paper whites.
   float grey=.2126f*c.r+.7152f*c.g+.0722f*c.b;
   const float fade=.085f;
   // Fixed, monochrome grain. It won't flicker or consume gameplay randomness.
   seed=unchecked(seed*1664525u+1013904223u);
   float grain=((int)(seed>>24)-(int)((seed>>16)&255))*(4f/255f);
   c.r=(byte)(10.5f+(c.r+(grey-c.r)*fade)*(241f/255f)+grain);
   c.g=(byte)(10.5f+(c.g+(grey-c.g)*fade)*(236f/255f)+grain);
   c.b=(byte)(12.5f+(c.b+(grey-c.b)*fade)*(223f/255f)+grain);
   pixels[i]=c;
  }
  image.SetPixels32(pixels);
  image.Apply(true,true);
 }
 // Keep the full composition on the rounded 4:3 glass. Reuse one small
 // preview per photo across the five screens, never resample the article.
 RenderTexture ScreenPreview(DispatchPhoto article){
  const int w=768,h=576;
  var frame=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32){
   name=article.id+"_screen",useMipMap=true,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp
  };
  owned.Add(frame);
  var prior=RenderTexture.active;
  GL.PushMatrix();
  try{
   RenderTexture.active=frame;
   GL.Clear(false,true,new Color(.005f,.008f,.014f));
   GL.LoadPixelMatrix(0,w,h,0);
   var bounds=FitPicture(article.image,new R(0,0,1,1),w*.5f,h*.5f,h,w);
   Graphics.DrawTexture(bounds,article.image);
  }finally{
   GL.PopMatrix();
   RenderTexture.active=prior;
  }
  return frame;
 }
 void SelectNews(ShelfVolume device,int index){
  var article=reports[index];
  device.DisplayPhoto(article.id,article.preview);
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
  var ink=new R(0,0,1,1);
  var picture=photoZoom?FitPicture(report.image,ink,0,-40,700,1264):FitPicture(report.image,ink,-280,-10,440,704);
  if(Event.current.type==EventType.Repaint)GUI.DrawTextureWithTexCoords(picture,PrintImage(report.image),ink,false);
  Underline(195,picture,picture.x,picture.width,picture.yMax+5);
  if(Click(picture)){photoZoom=!photoZoom;return;}
  if(!photoZoom){
   Write(Local("慧骃国画报","The Houyhnhnm Illustrated"),-632,-305,660,43,true);
   ChapterRule(-632,-257,1254);
   float track=500f/reports.Length;
   for(int i=0;i<reports.Length;i++){
    var tab=new R(122+track*i,-330,track,65);
    var section=English?reports[i].en.section:reports[i].zh.section;
    bool on=i==reportIndex;
    Caption(section,tab.x,tab.center.y,tab.width,24,A.MiddleCenter,on||tab.Contains(mouse)?1:.68f);
    Underline(200+i,tab,tab.x+18,track-36,-271,on);
    if(Click(tab)){BrowseNews(sourceBook,i-reportIndex);return;}
   }
   Caption((reportIndex+1).ToString("00")+"  /  "+reports.Length.ToString("00"),-14,-298,80,20,A.MiddleRight);
   Write(text.headline,122,-190,504,37,true);
   Paragraph(text.body,122,-116,504,420,English?24:26);
   Write(text.caption,-632,picture.yMax+40,704,21);
  }
  if(Command(0,Local("上一则","Previous"))||Command(1,Local("下一则","Next")))return;
  if(Command(2,photoZoom?Local("缩小","Reduce"):Local("放大","Enlarge")))return;
  SharedKeys(photoZoom);
 }
}
