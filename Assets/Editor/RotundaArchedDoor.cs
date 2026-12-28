using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class RotundaAuthor
{
    private static readonly Vector3 GalleryEntry = new Vector3(0,1.62f,1.12f);
    private static readonly Vector3 LibraryCurtainApproach = new Vector3(0,1.62f,6.20f);

    private static void AddDoor(bool gallery, Shader toon, string path)
    {
        var root = Group(gallery ? "返回穹顶书库 · 圆拱珠帘" : "通往照片拱廊 · 北侧圆拱珠帘");
        root.position = gallery ? new Vector3(0,0,.03f) : new Vector3(0,0,7.58f);
        root.rotation = Quaternion.Euler(0,gallery ? 0 : 180,0);
        var frame = DoorMaterial("蓝黑色门框", "272D38", .18f);
        var silver = DoorMaterial("凸起旧银条", "BAC4CA", .62f);
        var brass = DoorMaterial("香槟金细饰", "BD9A68", .47f);
        var cords = DoorMaterial("细银丝", "677C91", .4f);
        var pearl = DoorMaterial("贝母珍珠", "DAD7C7", .59f);
        var blue = DoorMaterial("烟蓝玻璃珠", "718B9C", .72f);
        var amber = DoorMaterial("浅琥珀隔珠", "BC966C", .68f);
        var recess = DoorMaterial("拱口后方阴影", "161F2A", 0);
        pearl.SetVector("_EmissionColor",new Vector4(.038f,.035f,.027f,1));
        cords.SetVector("_EmissionColor",new Vector4(.010f,.013f,.017f,1));
        PearlArch.Frame(gallery,frame,silver,brass,recess,cords,Store);
        float sillWidth=PearlArch.SillWidth;
        Box("拱门门槛",root,new Vector3(0,.014f,.012f),new Vector3(sillWidth,.026f,.32f),silver);
        var strands=new Transform[PearlArch.Count];
        for(int i=0;i<strands.Length;i++)
        {
            var strand=Group($"旧银珠串 {i+1:00}",root);
            var mesh=PearlArch.Strand(i,out var position);
            strand.localPosition=position;
            AssetDatabase.CreateAsset(mesh,$"{path}/Meshes/珠帘-{i+1:00}.asset");
            strand.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=strand.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=new[]{cords,pearl,blue,amber};
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=true;
            strands[i]=strand;
        }

        var connect=root.gameObject.AddComponent<LibraryDoor>();
        connect.Configure(strands,
            gallery ? GalleryEntry : LibraryCurtainApproach,
            gallery ? "穹顶书库" : "照片拱廊",
            gallery ? LibraryCurtainApproach : GalleryEntry,
            gallery ? 180 : 0,sillWidth*.5f-.19f,gallery);

        Material DoorMaterial(string name,string color,float metallic)
        {
            var mat=new Material(toon) {name=name};
            mat.SetColor("_Color",Hex(color));
            mat.SetFloat("_Surface",metallic);
            if (gallery)
                mat.SetFloat("_InteriorFill",GalleryNeutralFill);
            AssetDatabase.CreateAsset(mat,$"{path}/Materials/门-{name}.mat");
            return mat;
        }

        void Store(string name,Mesh mesh,Material material)
        {
            AssetDatabase.CreateAsset(mesh,$"{path}/Meshes/门-{name}.asset");
            var obj=Group(name,root).gameObject;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.receiveShadows=true;
        }
    }

}
