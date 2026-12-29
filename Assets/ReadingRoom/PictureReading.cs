using UnityEngine;
using System;
using System.Collections.Generic;
using R=UnityEngine.Rect;
using A=UnityEngine.TextAnchor;

public sealed partial class GalleryReader {
 GalleryPlaque[] labels=Array.Empty<GalleryPlaque>();
 GalleryPlaque artwork;
 ExhibitInfo inspected;
 ExhibitInfo[] works;
 ExhibitionImages paintings;
 internal bool Inspecting=>mode==Mode.Print;
 internal bool Enlarged=>Inspecting&&enlarged;
 internal string ViewedId=>inspected?.id;
 internal bool enlarged;
 internal int nextArt;
 internal static bool ArtTour=>Array.IndexOf(Environment.GetCommandLineArgs(),"-art-tour")>=0;
 // The plaque is a separate mesh below the art. Its caption reuses
 // the original transparent script, with dark ink on the white surface.
 void PaperLabel(GalleryPlaque plate){
  var marker=plate.GetComponent<MeshRenderer>();
  if(!marker)return;
  marker.sharedMaterial=BookCloth();
  var ink=GetSigns(works[plate.index].id);
  if(!ink)return;
  var sign=GameObject.CreatePrimitive(PrimitiveType.Quad);
  sign.GetComponent<Collider>().enabled=false;
  sign.name="画签 · 慧骃文";
  var t=sign.transform;t.SetParent(plate.transform,false);
  t.localPosition=new Vector3(0,-plate.size.y-.132f,.069f);
  t.localScale=new Vector3(.292f,.0695f,1);t.localRotation=Quaternion.Euler(0,180,0);
  var mat=new Material(Shader.Find("Rotunda/Gallery furnishings")){mainTexture=ink,renderQueue=2450};
  mat.SetVector("_Tint",new Vector4(.035f,.029f,.042f,1));mat.SetFloat("_Mode",2);mat.SetInt("_Depth",0);
  owned.Add(mat);sign.GetComponent<MeshRenderer>().sharedMaterial=mat;
 }
 void LocatePaintings(){
  labels=FindObjectsByType<GalleryPlaque>();
  works=Exhibition.Load();
  foreach(var label in labels)PaperLabel(label);
  if(log.viewedArt==null)log.viewedArt=new List<string>();
 }
 void FindPicture(GalleryPlaque previous,float best){
  foreach(var item in labels){
   if(!item||!item.isActiveAndEnabled)continue;
   var delta=item.Hanging-eye.transform.position;
   float r=delta.magnitude;
   if(r<.15f||r>(previous==item?2.38f:2.24f))continue;
   if(Vector3.Dot(-delta.normalized,item.Direction)<.49f)continue;
   var screen=eye.WorldToViewportPoint(item.Hanging);
   if(screen.z<.1f||screen.x<.06f||screen.x>.94f||screen.y<.09f||screen.y>.94f)continue;
   float facing=Vector3.Dot(delta.normalized,transform.forward);
   if(facing<(previous==item?.88f:.92f))continue;
   float score=facing-.055f*r+(previous==item?.034f:0);
   if(score<=best)continue;
   best=score;artwork=item;focus=null;
  }
 }
 internal bool VisitArtwork(int i){
  if(Open||LibraryDoor.IsTransitioning||labels.Length==0)return false;
  var target=Array.Find(labels,a=>a.index==i);
  if(!target||!walker.TryPlace(target.Stand+Vector3.up*(1.62f-target.Stand.y),Quaternion.identity))return false;
  walker.FacePoint(target.Hanging);UpdateFocus();
  nextArt=(i+1)%labels.Length;
  Debug.Log("VIEW "+FocusId+" "+walker.transform.position);
  return artwork==target;
 }
 // IMGUI applies a second colour conversion in a linear player. Match the
 // unlit source once per title using the same proofing pass as the book pages.
 RenderTexture proof;
 Texture2D proofSource;
 Material proofInk;
 void ReleaseProof(){
  if(proof){proof.Release();Destroy(proof);}
  if(proofInk)Destroy(proofInk);
 }
 Texture PrintImage(ExhibitInfo p){
  if(!paintings)paintings=Resources.Load<ExhibitionImages>("ExhibitionImages");
  return PrintImage(paintings.prints[p.image-1]);
 }
 Texture PrintImage(Texture2D original){
  if(QualitySettings.activeColorSpace!=ColorSpace.Linear)return original;
  if(proof&&proof.IsCreated()&&proofSource==original)return proof;
  if(!proofInk)proofInk=new Material(Resources.Load<Shader>("Ink"));
  if(!proof||proof.width!=original.width||proof.height!=original.height){
   if(proof){proof.Release();Destroy(proof);}
   proof=new RenderTexture(original.width,original.height,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear){
    useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp
   };
  }
  var active=RenderTexture.active;
  try{Graphics.Blit(original,proof,proofInk);}finally{RenderTexture.active=active;}
  proofSource=original;
  return proof;
 }
 void Look(ExhibitInfo p,bool replay){
  Uncapture();fromIndex=replay;returnToBook=false;
  inspected=p;enlarged=false;mode=Mode.Print;openedOn=Time.frameCount;
  if(!replay)log.See(p.id);
 }
 string PrintTitle(ExhibitInfo p)=>Local(p.title,p.en);
 string Location(ExhibitInfo p)=>Local(p.room,p.location);
 string Caption(ExhibitInfo p)=>Local(p.caption,p.english);
 static R FitPicture(Texture t,R ink,float cx,float cy,float height,float maxWidth){
  float aspect=t.width*ink.width/(t.height*ink.height);
  float width=Mathf.Min(maxWidth,height*aspect);
  height=width/aspect;
  return new R(cx-width*.5f,cy-height*.5f,width,height);
 }
 void PictureView(){
  var t=PrintImage(inspected);var ink=ExhibitionImages.Ink(inspected.image);
  R pic=enlarged?FitPicture(t,ink,0,-46,Screen.height/DesignScale-202,1110):FitPicture(t,ink,-350,-38,616,520);
  if(Event.current.type==EventType.Repaint)GUI.DrawTextureWithTexCoords(pic,t,ink,false);
  if(Click(pic)){enlarged=!enlarged;return;}
  if(!enlarged){
   const float x=-22,w=592;
   Write(Location(inspected),x,-250,w,22);
   Write(PrintTitle(inspected),x,-183,w,47,true);
   ChapterRule(x,-132,w);
   Paragraph(Caption(inspected),x,-89,w,143,English?29:30);
   Paragraph(Local(inspected.detail,inspected.detailEn),x,69,w,212,English?28:29);
  }
  if(Command(0,enlarged?Local("还原","Fit"):Local("放大","Zoom")))return;
  if(Command(2,Local("调查笔记","Notes")))return;
  SharedKeys(fromIndex||enlarged);
 }
 int NoteCount=>log.readBooks.Count+log.viewedArt.Count;
 bool IsArt(int j)=>j>=log.readBooks.Count;
 ExhibitInfo NotePicture(int j)=>Array.Find(works,p=>p.id==log.viewedArt[j-log.readBooks.Count]);
 void PictureNote(ExhibitInfo info){
  Write(Local("画廊藏品","Gallery collection"),22,-274,526,21);
  Write(PrintTitle(info),22,-204,533,37,true);
  Write(Location(info),22,-149,535,21);
  var t=PrintImage(info);var ink=ExhibitionImages.Ink(info.image);
  var rect=FitPicture(t,ink,125,60,285,211);
  if(Event.current.type==EventType.Repaint)GUI.DrawTextureWithTexCoords(rect,t,ink,false);
  if(Click(rect)){Revisit();return;}
  Paragraph(Caption(info),257,-70,312,302,25);
 }
}
