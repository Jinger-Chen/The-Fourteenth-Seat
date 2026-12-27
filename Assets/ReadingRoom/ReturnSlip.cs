using UnityEngine;

// A surface on the existing cabinet. No extra collider or change to navigation.
public sealed class ReturnSlip : MonoBehaviour {
 public Transform mat;
 public Vector3 paperCenter;
 public Quaternion paperRotation;
 public Texture heading;
 public Mesh document;
 public Material[] inks;
 public Vector3 Center=>transform.TransformPoint(paperCenter);
 public bool Facing(Transform eye,bool prior){
  var p=mat.InverseTransformPoint(eye.position);
  // Allow half a step ahead of the mat, as the camera sits below the tray.
  float edge=prior?.065f:0;
  if(Mathf.Abs(p.x)>.725f+edge||p.z<-.52f-edge||p.z>.23f+edge)return false;
  var to=Center-eye.position;
  return Vector3.Dot(eye.forward,to.normalized)>(prior?.905f:.935f);
 }
 public bool Hit(Ray ray){
  var inv=Quaternion.Inverse(transform.rotation*paperRotation);
  var local=new Ray(inv*(ray.origin-Center),inv*ray.direction);
  var bounds=document.bounds;bounds.Expand(.026f);
  return bounds.IntersectRay(local);
 }
 // Keep the physical document on the cabinet. In the reading view use the
 // white, transparent glyph atlases only, without the enamel or paper mesh.
 public void DrawWriting(Rect box){
  if(Event.current.type!=EventType.Repaint)return;
  var old=GUI.color;GUI.color=Color.white;
  Rect Place(float x,float y,float width,float height)=>new Rect(
      box.x+box.width*x,box.y+box.height*y,box.width*width,box.height*height);
  void Mark(int index,float x,float y,float width,float height){
   GUI.DrawTexture(Place(x,y,width,height),inks[index].mainTexture,ScaleMode.StretchToFill,true);
  }
  void Rule(float x,float y,float w,float h)=>GUI.DrawTexture(Place(x,y,w,h),Texture2D.whiteTexture);
  Mark(1,.28f,.075f,.44f,.18f);
  Rule(.09f,.273f,.82f,.004f);
  Mark(2,.10f,.34f,.23f,.145f);
  Mark(3,.10f,.535f,.48f,.081f);
  Mark(4,.10f,.68f,.40f,.069f);
  Mark(6,.727f,.593f,.156f,.106f);
  Rule(.70f,.555f,.21f,.004f); Rule(.70f,.733f,.21f,.004f);
  Rule(.70f,.555f,.003f,.182f); Rule(.907f,.555f,.003f,.182f);
  GUI.color=old;
 }
}
