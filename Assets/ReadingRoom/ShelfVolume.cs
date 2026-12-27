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
 public static VolumeCatalog Load(){
  string file=Path.Combine(Application.streamingAssetsPath,"ReadingRoom","books.json");
  var c=JsonUtility.FromJson<VolumeCatalog>(File.ReadAllText(file));
  var keys=new HashSet<string>();
  foreach(var b in c.books)
   if(!keys.Add(b.id)||b.pages.Length!=2||b.zh==null||b.zh.pages.Length!=2||
      b.titleSigns.Length!=4||string.IsNullOrWhiteSpace(b.title)||string.IsNullOrWhiteSpace(b.zh.title))throw new InvalidDataException("ReadingRoom: "+b.id);
  return c;
 }
}
public sealed class ShelfVolume : MonoBehaviour {
 public enum Kind {Shelf,Desk,Screen}
 public Kind kind;
 public int order;
 public Vector3 visit;
 public string bookId;
 public Vector3 Outward=>Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized;
 public Vector3 Rest {get;private set;}
 public Vector3 Stand=>kind!=Kind.Shelf?visit:Vector3.ProjectOnPlane(Rest,Vector3.up)+Outward*1.264f;
 void Awake(){Rest=transform.position;binding=GetComponent<MeshRenderer>();label=new MaterialPropertyBlock();}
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
 internal Func<string,Texture2D> screenPrint;
 public bool SelectRecord(string id){
  if(kind!=Kind.Screen)return false;
  var plate=screenPrint?.Invoke(id+"_screen");
  if(!plate)plate=Resources.Load<Texture2D>("Exhibits/"+id+"_crt");
  if(!plate)return false;
  bookId=id;label.SetTexture("_MainTex",plate);binding.SetPropertyBlock(label);
  return true;
 }
 MaterialPropertyBlock label;
 Renderer binding;
 float strength;
}
