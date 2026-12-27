using System.Linq;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
public static partial class SkyLiftAuthor {
 static GameObject SourcePiece(string name,Transform t,int count){
  var a=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Atelier/"+name+".fbx");
  if(!a)throw new System.Exception(name);
  var model=(GameObject)PrefabUtility.InstantiatePrefab(a,t);
  var rr=model.GetComponentsInChildren<MeshRenderer>();
  if(rr.Length!=count)throw new System.Exception(name+" mesh count "+rr.Length);
  var all=rr[0].bounds;foreach(var r in rr)all.Encapsulate(r.bounds);
  Debug.Log("ATELIER "+name+" "+rr.Length+" parts "+all+" "+string.Join(" ",rr.SelectMany(r=>r.sharedMaterials.Select(m=>m.name)).Distinct()));
  return model;
 }
 static void Seating(Transform wall,SkyLift lift){
  var textile=New("原织纹 · 烟灰斑马","Atelier");
  textile.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"Atelier/Zebra.png");
  if(!textile.mainTexture)throw new System.Exception("Missing textile");
  var crystal=New("扶手椅 · 烟晶侧板","SatinGlass");
  var seam=Enamel("扶手椅 · 玻璃磨边","837E71",.57f);
  var chrome=Enamel("扶手椅 · 镀镍","D0CAC0",.83f);
  lift.seats=new Transform[2];
  for(int k=0;k<2;k++){
   float a=SkyLift.SeatAngle(k);
   var anchor=Spoke(wall,k==0?"斑马纹扶手椅  ·  临窗":"斑马纹扶手椅  ·  靠门",a,SkyLift.SeatRadius);
   lift.seats[k]=anchor;
   var seat=SourcePiece("ZebraChair",anchor,71);
   seat.transform.localPosition=Vector3.up*.012f;
   seat.transform.localScale=Vector3.one*SkyLift.ChairScale;
   var rr=seat.GetComponentsInChildren<MeshRenderer>();
   var back=rr.First(q=>q.name.Contains("Zebra back"));
   if(anchor.InverseTransformPoint(back.bounds.center).z<0)seat.transform.localRotation=Quaternion.Euler(0,180,0)*seat.transform.localRotation;
   float qz=anchor.InverseTransformPoint(back.bounds.center).z;
   float y=rr.Min(r=>r.bounds.min.y);
   Debug.Log("ATELIER seated back "+qz+" floor "+y);
   if(qz<.15f||qz>.4f||Abs(y-.012f)>.007f)throw new System.Exception("Seat orientation");
   foreach(var r in rr){
    string id=r.name;
    Material m=id.Contains("Zebra")?textile:id.Contains("glass side")?crystal:id.Contains("Glass edge")?seam:id.Contains("fastener")||id.Contains("hinge")||id.Contains("crossbar")?chrome:id.Contains("Forehoof")&&!id.Contains("pad")?brass:black;
    R(r.transform,m);
   }
   Volume(anchor,"坐垫与侧板",0,.421f,0,.752f,.82f,.798f);
   Volume(anchor,"双蹄托",0,.115f,-.55f,.55f,.157f,.343f);
  }
 }
 static void Pendant(Transform t){
  var model=SourcePiece("PH",t,12);
  model.name="PH  ·  四层吊灯";
  var shell=New("PH · 象牙珐琅","Atelier");shell.SetFloat("_Part",1);
  var inner=New("PH · 反光面","Atelier");inner.SetFloat("_Part",2);
  var diffuser=New("PH · 底部蛋白石","Atelier");diffuser.SetFloat("_Part",3);
  var red=Enamel("PH · 消光环","754A3C",.22f);
  model.transform.localScale=Vector3.one*1.82f;
  var rr=model.GetComponentsInChildren<MeshRenderer>();
  model.transform.localPosition+=Vector3.up*(H-.121f-rr.Max(r=>r.bounds.max.y));
  var low=rr.Min(r=>r.bounds.min.y);
  Debug.Log("ATELIER PH clearance "+low);
  if(low<2.48f||low>2.68f)throw new System.Exception("Check PH import");
  foreach(var r in rr){
   var mm=r.sharedMaterials;
   for(int j=0;j<mm.Length;j++){
    var key=mm[j].name;
    mm[j]=r.name.Contains("diffuser")?diffuser:key.Contains("interior")?inner:key.Contains("white enamel")?shell:key.Contains("red")?red:key.Contains("brass")?ochre:black;
   }
   if(r.name.StartsWith("PH shade ")){
    int tier=r.name[r.name.Length-1]-'0';
    for(int j=0;j<mm.Length;j++){
     var mat=New("PH · 第"+tier+"层"+(mm[j]==shell?"外釉":"内釉"),"Atelier");
     mat.SetFloat("_Part",mm[j]==shell?1:2);mat.SetFloat("_Tier",tier);
     mm[j]=mat;
    }
   }
   R(r.transform,mm[0]);r.sharedMaterials=mm;
  }
  Light(t,"PH · 暖白漫射光",0,low-.052f,0,5.2f,1.28f,C("FFF0D9"));
 }
}
