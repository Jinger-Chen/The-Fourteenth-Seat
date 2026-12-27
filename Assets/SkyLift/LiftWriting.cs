using UnityEngine;

// The four traces of NoticeHeading in GalleryOpening/Writing/Source/make_houy_script.py.
// Keep the original 12 by 16 grid with its origin at the upper left.
// The dial, keycaps, overhead lamps and prompts share these exact paths.
public static class LiftWriting {
 public static readonly string[] Names={"ribbon","track","hold","strike"};
 public static readonly Vector2[][][] Signs={
  new[]{Path(2,1,5,4,4,8,7,11,11,9),Path(2,12,4,15),Path(8,2,11,4)}, // ribbon
  new[]{Path(1,3,4,6,3,10,6,14,10,13),Path(7,2,11,6,9,9)}, // track
  new[]{Path(3,2,1,7,3,13,8,15,11,11),Path(5,3,8,6,8,9)}, // hold
  new[]{Path(3,1,1,5,4,9,9,9,11,6),Path(6,12,9,15,11,13)}, // strike
 };
 static Vector2[] Path(params int[] xy){
  var result=new Vector2[xy.Length/2];
  for(int i=0;i<result.Length;i++)result[i]=new Vector2(xy[2*i],xy[2*i+1]);
  return result;
 }
 static readonly Texture2D[] sprites=new Texture2D[Signs.Length];
 public static Texture2D Sprite(int index){
  if(sprites[index])return sprites[index];
  const int k=6,w=16*k;
  var tex=new Texture2D(w,w,TextureFormat.RGBA32,true){name="Houyhnhnm "+Names[index],
   wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,hideFlags=HideFlags.HideAndDontSave};
  var pix=new Color32[w*w];
  for(int y=0;y<w;y++)for(int x=0;x<w;x++){
   var p=new Vector2((x+.5f)/k-2,16-(y+.5f)/k);
   float d=20;
   foreach(var stroke in Signs[index])for(int j=1;j<stroke.Length;j++){
    var u=p-stroke[j-1];var v=stroke[j]-stroke[j-1];
    var delta=u-v*Mathf.Clamp01(Vector2.Dot(u,v)/v.sqrMagnitude);
    d=Mathf.Min(d,delta.sqrMagnitude);
   }
   pix[y*w+x]=new Color32(255,255,255,(byte)(255*Mathf.Clamp01((.84f-Mathf.Sqrt(d))*k+.5f)));
  }
  tex.SetPixels32(pix);tex.Apply(true,true);
  return sprites[index]=tex;
 }
}
