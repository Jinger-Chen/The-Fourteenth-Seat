using UnityEngine;
public sealed class GalleryPlaque:MonoBehaviour {
 public int index;
 public Vector2 size;
 public Vector3 Hanging=>transform.position;
 public Vector3 Direction=>Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized;
 public Vector3 Stand=>Hanging+Direction*1.62f;
 public bool Hit(Ray ray){
  if(!new Plane(transform.forward,Hanging).Raycast(ray,out var t))return false;
  var q=transform.InverseTransformPoint(ray.GetPoint(t));
  return Mathf.Abs(q.x)<size.x+.071f && q.y<size.y+.077f && q.y>-(size.y+.205f);
 }
}
