using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;

[Serializable] public class VolumePage {public string heading,text;}
[Serializable] public class Translation {
 public string title,credit,note,zone;
 public VolumePage[] pages;
}
[Serializable] public class VolumeInfo {
 public Translation zh;
 public string[] titleSigns,imprintSigns;
 public string id,title,en,credit,binding,color,zone,evidence,note;
 public int shelf,slot,axis,side;
 public VolumePage[] pages;
}
[Serializable] public class VolumeCatalog {
 public VolumeInfo[] books;
 public static VolumeCatalog Load(string filename="books.json"){
  string file=Path.Combine(Application.streamingAssetsPath,"ReadingRoom",filename);
  var c=JsonUtility.FromJson<VolumeCatalog>(File.ReadAllText(file));
  var keys=new HashSet<string>();
  foreach(var b in c.books)
   if(!keys.Add(b.id)||b.pages.Length!=2||b.zh==null||b.zh.pages.Length!=2||
      b.titleSigns.Length!=4||string.IsNullOrWhiteSpace(b.title)||string.IsNullOrWhiteSpace(b.zh.title))throw new InvalidDataException("ReadingRoom: "+b.id);
  return c;
 }
}
public sealed class ShelfVolume : MonoBehaviour {
 public enum Kind {Shelf,Desk,Screen,Niche}
 public Kind kind;
 public int order;
 public Vector3 visit;
 public string bookId;
 public Vector3 Outward=>Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized;
 public Vector3 Rest {get;private set;}
 public Vector3 Stand=>kind!=Kind.Shelf?visit:Vector3.ProjectOnPlane(Rest,Vector3.up)+Outward*1.264f;
 void Awake(){Rest=transform.position;binding=GetComponent<MeshRenderer>();label=new MaterialPropertyBlock();}
 internal void SetNiche(VolumeInfo book){
  bookId=book.id;kind=Kind.Niche;
  // The source mesh can share a static batch. Bounds on the renderer
  // still describe just the white spines, in world space.
  Rest=binding.bounds.center+Outward*.085f;
 }
 internal bool HitSpines(Ray ray){
  var box=binding.bounds;box.Expand(.034f);
  return box.IntersectRay(ray);
 }
 internal void SetRest(Vector3 position){transform.position=Rest=position;}
 public void Present(bool focus){
  if(kind!=Kind.Screen)return;
  float limit=focus?1:0;
  float next=Mathf.MoveTowards(strength,limit,Time.unscaledDeltaTime*(focus?4.5f:5.5f));
  if(next==strength)return;
  strength=next;
  float eased=Mathf.SmoothStep(0,1,strength);
  label.SetFloat("_Focus",eased);binding.SetPropertyBlock(label);
 }
 public string newsId {get;private set;}
 internal void DisplayPhoto(string id,Texture photo){
  if(kind!=Kind.Screen)throw new InvalidOperationException("Photo requires a terminal");
  bookId=null;newsId=id;
  label.SetTexture("_MainTex",photo);binding.SetPropertyBlock(label);
 }
 MaterialPropertyBlock label;
 Renderer binding;
 float strength;
}
