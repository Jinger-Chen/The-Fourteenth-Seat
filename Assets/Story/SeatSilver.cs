using UnityEngine;

public sealed partial class GalleryReader
{
    // Share the pod's authored finish, including its shader, across scene loads.
    // Surface-095 and Surface-097 use identical settings. Never edit the source.
    static Material officeSilver;
    static Material OfficeSilver(){
        if(officeSilver)return officeSilver;
        var pod=GameObject.Find("旧银珠帘办公舱 · 展开 · 01");
        if(pod){
            foreach(var m in pod.GetComponent<MeshRenderer>().sharedMaterials)
                if(m&&m.name=="Surface-095")return officeSilver=m;
        }
        // Direct entry into a different scene in the editor or a standalone test.
        officeSilver=new Material(Shader.Find("Rotunda/Toon Lit")){name="Surface-095",
            color=new Color(.9063317f,.9063317f,.9063317f,1)};
        officeSilver.SetFloat("_Surface",.42f);
        return officeSilver;
    }
    Texture2D pearlRamp;
    // A single coating per curtain, even when its strands swing separately.
    // The furnishings shader lights each facet. The thin film only shifts the
    // underlying white a little with the viewing angle. No animation timer.
    readonly System.Collections.Generic.Dictionary<Transform,(Material finish,Vector3 center,Vector3 axis)> curtains=new();
    Material Nacre(Transform frame,Vector3 center,Vector3 axis){
        if(curtains.TryGetValue(frame,out var entry))return entry.finish;
        if(!pearlRamp){pearlRamp=PearlFinish.MakeRamp();owned.Add(pearlRamp);}
        var shell=new Material(Shader.Find("Rotunda/Gallery furnishings")){name="贝母",mainTexture=pearlRamp};
        shell.SetFloat("_Metal",.69f);
        shell.SetVector("_GalleryShade",new Vector4(.32f,.38f,.49f,1));
        shell.SetVector("_GalleryLit",new Vector4(.79f,.79f,.82f,1));
        owned.Add(shell);
        curtains.Add(frame,(shell,center,axis));
        return shell;
    }
    void PearlLight(){
        if(curtains.Count==0)return;
        Vector3 eyePos=transform.position;
        foreach(var layer in curtains.Values){
            float incidence=Mathf.Abs(Vector3.Dot(layer.axis,(eyePos-layer.center).normalized));
            layer.finish.SetVector("_Tint",Vector4.Lerp(new Vector4(.56f,.69f,.835f,1),
                new Vector4(.654f,.645f,.774f,1),Mathf.SmoothStep(0,1,incidence)));
        }
    }
    void FitSilver(){
        var finish=OfficeSilver();
        // The gallery normally multiplies every surface by its amber/green wall
        // palette. Let the metal reflect the same cool skylight as the office.
        var daylight=new MaterialPropertyBlock();
        daylight.SetVector("_GalleryShade",new Vector4(.30f,.335f,.405f,1));
        daylight.SetVector("_GalleryLit",new Vector4(.68f,.72f,.77f,1));
        Mesh coatedPod=null;
        foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include)){
            if(r.gameObject.scene!=gameObject.scene)continue;
            var slots=r.sharedMaterials;
            bool table=r.name.StartsWith("圆几 · ",System.StringComparison.Ordinal);
            bool arch=r.name.StartsWith("旧银珠串 ",System.StringComparison.Ordinal);
            bool pod=r.name.StartsWith("旧银珠帘办公舱 · 展开 · ",System.StringComparison.Ordinal);
            Material shell=null;
            bool changed=false;
            for(int i=0;i<slots.Length;i++){
                var m=slots[i];
                if(!m)continue;
                var name=m.name;
                if(arch&&i>0){
                    var frame=r.transform.parent;
                    shell=Nacre(frame,frame.position+Vector3.up*1.21f,frame.forward);
                    slots[i]=shell;
                    changed=true;
                    continue;
                }
                // Merged pod mesh. Keep its silver, seat and desk untouched.
                if(pod&&(name=="Surface-101"||name=="Surface-102"||name=="Surface-103"||name=="Surface-104")){
                    shell=Nacre(r.transform,r.bounds.center,r.transform.right);
                    slots[i]=shell;
                    changed=true;
                    continue;
                }
                if(pod&&(name=="Surface-100"||name=="Surface-105"))m=finish;
                if(m!=finish&&!(table&&i<3)&&name!="镀铬机壳"&&name!="Nickel"&&name!="Pewter"&&
                   !(name.Contains("银")&&!name.Contains("香槟金")&&!name.Contains("玻璃")))continue;
                slots[i]=finish;
                r.SetPropertyBlock(Room==Arcade?daylight:null,i);
                changed=true;
            }
            if(changed)r.sharedMaterials=slots;
            // All three pods share the mesh modified by FitHallPedals.
            if(!pod||!shell||!r.gameObject.activeSelf)continue;
            var filter=r.GetComponent<MeshFilter>();
            if(coatedPod==filter.sharedMesh)continue;
            PearlFinish.Office(filter.sharedMesh,slots,shell);
            coatedPod=filter.sharedMesh;
        }
    }
    void SetSilver(){
        var finish=OfficeSilver();
        // One silver. Only the shadow inside machined cuts varies in depth.
        var cuts=new System.Collections.Generic.Dictionary<string,Material>();
        foreach(var r in pressRoot.GetComponentsInChildren<MeshRenderer>()){
            if(r.transform!=sealKey&&r.name!="Case"&&System.Array.IndexOf(drums,r.transform)<0)continue;
            var slots=r.sharedMaterials;
            for(int i=0;i<slots.Length;i++){
                string key=slots[i].name;
                if(key=="Argent"){slots[i]=finish;continue;}
                if(!cuts.TryGetValue(key,out var cut)){
                    float shadow=key=="Etch"?.135f:key=="Hoof hollow"?.22f:key=="Recess"?.38f:.6f;
                    cut=new Material(finish){name=key,color=Color.Lerp(Color.black,finish.color,shadow)};
                    owned.Add(cut);cuts.Add(key,cut);
                }
                slots[i]=cut;
            }
            r.sharedMaterials=slots;
        }
    }
}
