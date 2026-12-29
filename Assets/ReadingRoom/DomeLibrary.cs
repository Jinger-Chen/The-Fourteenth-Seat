using System;
using System.IO;
using UnityEngine;

public sealed partial class GalleryReader {
    VolumeInfo[] domeBooks;
    ShelfVolume[] niches=Array.Empty<ShelfVolume>();
    static bool IsDome(string key)=>key.StartsWith("DOME_",StringComparison.Ordinal);

    // The same catalogue is present in every room so the journal can reopen a volume.
    Texture2D DomePrint(string file){
        var path=Path.Combine(Application.streamingAssetsPath,"ReadingRoom","Dome",file);
        var texture=new Texture2D(2,2,TextureFormat.RGBA32,true,false);
        owned.Add(texture);
        if(!texture.LoadImage(File.ReadAllBytes(path),true))throw new InvalidDataException(path);
        texture.name=file;texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Trilinear;
        return texture;
    }
    readonly Texture2D[] leaves=new Texture2D[2];
    Texture2D Folio(string id,int pageNumber){
        string name=id+"_"+pageNumber;
        if(!IsDome(id))return Resources.Load<Texture2D>("Folios/"+name);
        // Keep just the current pair of full-resolution page textures.
        int i=pageNumber-1;
        if(leaves[i]&&leaves[i].name==name+".jpg")return leaves[i];
        if(leaves[i]){owned.Remove(leaves[i]);Destroy(leaves[i]);}
        return leaves[i]=DomePrint(name+".jpg");
    }
    void ConnectNiches(){
        var surfaces=FindObjectsByType<MeshRenderer>();
        niches=new ShelfVolume[domeBooks.Length];
        for(int i=0;i<domeBooks.Length;i++){
            var book=domeBooks[i];
            string name=$"成组书本 · 壁龛 {book.shelf}/{book.slot}.001";
            var group=Array.Find(surfaces,r=>r.name==name);
            if(!group){Debug.LogError("Missing shelf "+name);continue;}
            if(book.shelf==5)group=AboveArch(group,book.slot);
            var item=group.gameObject.AddComponent<ShelfVolume>();
            item.SetNiche(book);niches[i]=item;
        }
    }
    // The north doorway covers both original static batches. Set the two
    // white bindings at the front of the first clear shelf above the arch.
    MeshRenderer AboveArch(MeshRenderer source,int slot){
        source.enabled=false;
        var row=new GameObject(source.name+" · 拱上");
        owned.Add(row);
        row.transform.SetPositionAndRotation(new Vector3(slot==1?-.92f:.92f,2.94f,8.02f),Quaternion.Euler(0,180,0));
        var block=BookForm.ShelfBlock(1,1,1,true);
        var heights=new[]{.225f,.256f,.241f,.259f,.223f};
        var spines=new CombineInstance[heights.Length];
        for(int i=0;i<heights.Length;i++){
            float h=heights[i];
            var pos=new Vector3((i-2)*.066f,(h-.254f)/2,i%2*.006f);
            spines[i]=new CombineInstance{mesh=block,transform=Matrix4x4.TRS(pos,Quaternion.identity,new Vector3(.063f,h,.15f))};
        }
        var mesh=new Mesh{name="White bindings above the arch"};owned.Add(mesh);
        mesh.CombineMeshes(spines);Destroy(block);
        row.AddComponent<MeshFilter>().sharedMesh=mesh;
        var face=row.AddComponent<MeshRenderer>();face.sharedMaterial=source.sharedMaterial;
        return face;
    }
    // A precise hit beats the cone used for nearby props. Door prompts
    // yield only when looking directly at a binding over the arch.
    bool FindNiche(Ray ray,bool exactOnly=false){
        if(niches.Length==0||walker.FloorHeight>.25f)return false;
        float best=.987f;
        foreach(var item in niches){
            if(!item)continue;
            var d=item.Rest-transform.position;
            float reach=catalog[item.bookId].shelf==5?4.65f:3.24f;
            if(d.sqrMagnitude>reach*reach||Vector3.Dot(item.Outward,-d)<.12f)continue;
            if(item.HitSpines(ray)){
                focus=item;artwork=null;point=null;return true;
            }
            if(exactOnly)continue;
            float aim=Vector3.Dot(d.normalized,ray.direction);
            if(aim>best&&(!focus||Vector3.Dot((focus.Rest-transform.position).normalized,ray.direction)<aim)){
                focus=item;artwork=null;best=aim;
            }
        }
        return false;
    }
}
