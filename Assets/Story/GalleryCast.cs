using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class GalleryReader
{
    // One shared Silver mesh. Dyes belong to the character, never to the template.
    enum Role { Host, Clerk, Supervisor, Traveller }
    sealed class HorseForm {
        public Mesh mesh;
        public Color32[] dye;
        public Vector3[] hoof=new Vector3[4];
    }
    HorseForm tweedForm,silverForm;
    Material castShadow;
    static string CastFile(string file)=>Path.Combine(Application.streamingAssetsPath,"Story",file);

    HorseForm ReadHorse(string file){
        var form=new HorseForm();
        using var r=new BinaryReader(File.OpenRead(CastFile(file+".bytes")));
        if(r.ReadUInt32()!=0x31535248)throw new InvalidDataException(file);
        form.dye=new Color32[r.ReadInt32()];
        for(int i=0;i<form.dye.Length;i++)
            form.dye[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255);
        for(int i=0;i<4;i++)form.hoof[i]=new Vector3(r.ReadSingle(),0,r.ReadSingle());
        var mesh=new Mesh{name=file};owned.Add(mesh);form.mesh=mesh;
        int n=r.ReadInt32();
        var v=new Vector3[n];var normal=new Vector3[n];var uv=new Vector2[n];
        Vector3 Read3()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        for(int i=0;i<n;i++){
            v[i]=Read3();normal[i]=Read3();uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
        }
        mesh.vertices=v;mesh.normals=normal;mesh.uv=uv;
        mesh.subMeshCount=r.ReadInt32();
        for(int i=0;i<mesh.subMeshCount;i++){
            int[] t=new int[r.ReadInt32()];
            for(int j=0;j<t.Length;j++)t[j]=r.ReadUInt16();
            mesh.SetTriangles(t,i,false);
        }
        mesh.RecalculateBounds();mesh.UploadMeshData(true);
        return form;
    }
    Material HorseFinish(Texture2D texture,string label){
        var m=new Material(Shader.Find("Rotunda/Gallery furnishings")){name=label,mainTexture=texture};
        m.SetVector("_Tint",Vector4.one);
        owned.Add(m);return m;
    }
    Material[] DressHorse(HorseForm form,Role role){
        var dye=(Color32[])form.dye.Clone();
        void Shades(int start,string colors){
            foreach(string code in colors.Split(' ')){
                if(!ColorUtility.TryParseHtmlString("#"+code,out var c))throw new InvalidDataException(code);
                dye[start++]=c;
            }
        }
        // Silver slots 0–6 are coat planes, 29–37 are jacket and cap, 38–39 the cravat.
        // Slot 09 at the council table wears a formal robe in these same chestnut and wine tones.
        if(role==Role.Supervisor){
            Shades(0,"B36A44 AA6440 6F422A 985A3A C17950 D5946D 603F3D");
            Shades(8,"3F2A28 46291B 73442C 301D12");
            Shades(29,"873C4D 722D43 602438 522030 421B2B 9F4E5A 722D43 603042 522030 EBBE7D BD844A");
        }else if(role==Role.Traveller){
            Shades(0,"53515A 45434D 292636 3C3B48 656270 827F88 2F2D37");
            Shades(29,"39678D 2B567D 244668 1E3C57 132D43 507DA0 2D5379 284D6C 193750 CB8048 995135");
        }
        var swatch=new Texture2D(dye.Length,1,TextureFormat.RGBA32,false,false){
            name=role+" palette",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        owned.Add(swatch);swatch.SetPixels32(dye);swatch.Apply(false,true);
        Material coat=HorseFinish(swatch,role.ToString());
        if(role!=Role.Host)return new[]{coat};
        var check=new Texture2D(2,2,TextureFormat.RGBA32,true,false);
        owned.Add(check);
        if(!check.LoadImage(File.ReadAllBytes(CastFile("Glencheck.png")),true))
            throw new InvalidDataException("Glencheck");
        check.name="Glen check";check.wrapMode=TextureWrapMode.Repeat;
        check.filterMode=FilterMode.Trilinear;check.anisoLevel=4;
        return new[]{coat,HorseFinish(check,"格纹呢")};
    }
    void FloorShade(Transform root,Vector3 ground,float width,float depth){
        if(!castShadow){
            castShadow=new Material(Shader.Find("Rotunda/Horse Contact")){
                name="落地阴影",color=new Color(.15f,.085f,.035f,.52f)};
            owned.Add(castShadow);
        }
        var go=GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name="落地阴影";go.GetComponent<Collider>().enabled=false;
        var t=go.transform;t.SetParent(root,false);
        t.localPosition=new Vector3(ground.x,.006f,ground.z);
        t.localRotation=Quaternion.Euler(90,0,0);t.localScale=new Vector3(width,depth,1);
        var r=go.GetComponent<MeshRenderer>();r.shadowCastingMode=ShadowCastingMode.Off;
        r.sharedMaterial=castShadow;
    }
    Transform Horse(Role role,string label,Vector3 pos,float yaw,Transform stand=null){
        if(!stand){stand=Group(label,pos,yaw);posts.Add(stand);}
        else{
            // GalleryEntry owns the original root and its collision box.
            stand.name=label;
            foreach(Transform child in stand)child.gameObject.SetActive(false);
        }
        // Scale at the hooves, including the contact shadows. The supervisor
        // uses the same mesh but keeps the original chestnut proportions.
        if(role==Role.Clerk||role==Role.Traveller)stand.localScale*=1.125f;
        var form=role==Role.Host ? (tweedForm??=ReadHorse("HostTweed")) : (silverForm??=ReadHorse("Silver"));
        var model=new GameObject(role.ToString());
        model.transform.SetParent(stand,false);
        model.AddComponent<MeshFilter>().sharedMesh=form.mesh;
        model.AddComponent<MeshRenderer>().sharedMaterials=DressHorse(form,role);
        FloorShade(stand,Vector3.back*.09f,.92f,1.95f);
        foreach(var h in form.hoof)FloorShade(stand,h,.34f,.38f);
        return stand;
    }
}
