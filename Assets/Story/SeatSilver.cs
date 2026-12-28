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
    // A silk-white reflection over cool shadow and a thin blush at the edge.
    // Index the ramp by facet orientation, so adjacent faces of one pearl can
    // catch different colours without colouring entire rows of beads.
    Texture2D PearlRamp(){
        if(pearlRamp)return pearlRamp;
        pearlRamp=new Texture2D(8,1,TextureFormat.RGBA32,false,true){
            name="贝母光泽",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        pearlRamp.SetPixels(new[]{
            new Color(.79f,.78f,.97f),new Color(.91f,.78f,.90f),
            new Color(.73f,.93f,1),new Color(.83f,.98f,.98f),
            new Color(.98f,.87f,.95f),new Color(.94f,.94f,1),
            new Color(.78f,.96f,.98f),new Color(1,.93f,.88f)});
        pearlRamp.Apply(false,true);
        owned.Add(pearlRamp);
        return pearlRamp;
    }
    void CoatFacets(MeshFilter filter,Material[] slots,Material pearl){
        var mesh=filter.sharedMesh;
        // The gate and the fitted office mesh are already private instances.
        if(!owned.Contains(mesh)){
            mesh=Instantiate(mesh);
            filter.sharedMesh=mesh;
            owned.Add(mesh);
        }
        var normals=mesh.normals;
        var uv=mesh.uv;
        if(uv.Length==0)uv=new Vector2[normals.Length];
        for(int i=0;i<slots.Length;i++){
            if(slots[i]!=pearl)continue;
            foreach(int v in mesh.GetTriangles(i)){
                var n=normals[v];
                uv[v]=new Vector2(.5f+.44f*n.y+.21f*n.x,.5f);
            }
        }
        mesh.uv=uv;
    }
    // A single coating per curtain, even when its strands swing separately.
    // The furnishings shader lights each facet. The thin film only shifts the
    // underlying white a little with the viewing angle. No animation timer.
    readonly System.Collections.Generic.Dictionary<Transform,(Material finish,Vector3 center,Vector3 axis)> curtains=new();
    Material Nacre(Transform frame,Vector3 center,Vector3 axis){
        if(curtains.TryGetValue(frame,out var entry))return entry.finish;
        var shell=new Material(Shader.Find("Rotunda/Gallery furnishings")){name="贝母",mainTexture=PearlRamp()};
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
            if(!shell||!r.gameObject.activeSelf)continue;
            var filter=r.GetComponent<MeshFilter>();
            if(pod&&coatedPod==filter.sharedMesh)continue;
            CoatFacets(filter,slots,shell);
            if(pod)coatedPod=filter.sharedMesh;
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
