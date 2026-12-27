using UnityEngine;
using System;
using System.IO;
[Serializable] public class ExhibitInfo {
 public string id,title,en,room,location,caption,english,detail,detailEn;
 public int image;
 public string[] signs;
}
[Serializable] public class Exhibition {
 public ExhibitInfo[] works;
 public static ExhibitInfo[] Load(){
  string file=Path.Combine(Application.streamingAssetsPath,"ReadingRoom","paintings.json");
  return JsonUtility.FromJson<Exhibition>(File.ReadAllText(file)).works;
 }
}
public sealed class ExhibitionImages:ScriptableObject {
 public Texture2D[] prints;
 // Bounds of the pigment, in UV coordinates. The untouched files include
 // paper above and below these two works. Leave a few pixels for filtering.
 public static Rect Ink(int image){
  if(image==4)return Rect.MinMaxRect(0,146f/1683f,1,1-145f/1683f);
  if(image==7)return Rect.MinMaxRect(0,248f/1798f,1,1-248f/1798f);
  return new Rect(0,0,1,1);
 }
}
