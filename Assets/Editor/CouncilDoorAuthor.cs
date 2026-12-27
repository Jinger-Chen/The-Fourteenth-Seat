using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class CouncilAuthor
{
    static void ClearDoorWall()
    {
        // These meshes combine both walls of a corner. Keep all 12 portraits on the west wall.
        foreach (string part in new[] {"画芯","画框"})
        {
            var obj=GameObject.Find("Junction art +00_+07 · "+part);
            if (!obj) throw new InvalidOperationException("Could not find the gallery's last wall.");
            var src=AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/GalleryArt/Meshes/{part}-+00_+07.asset");
            var mesh=Object.Instantiate(src);
            mesh.name=part+" · 议事厅侧墙";
            // RoundJunction builds north-facing mounts and then west-facing mounts.
            int start=mesh.vertexCount/2;
            for(int k=0;k<mesh.subMeshCount;k++)
            {
                int[] indices=mesh.GetIndices(k);
                var keep=new List<int>();
                for(int j=0;j<indices.Length;j+=3)
                    if (indices[j]>=start)
                    {
                        keep.Add(indices[j]);keep.Add(indices[j+1]);keep.Add(indices[j+2]);
                    }
                mesh.SetIndices(keep,MeshTopology.Triangles,k);
            }
            obj.GetComponent<MeshFilter>().sharedMesh=SaveMesh(mesh,"Gallery-"+part);
        }
    }

    const string ReturnName="返回画廊 · 通顶双扇门";
    const float HallSpring=3.855f, GallerySpring=2.640f;
    [MenuItem("慧骃国/仅重建画廊和议事厅的通顶门")]
    public static void RenewPortals()
    {
        foreach(bool gallery in new[]{true,false})
        {
            string path=gallery?GalleryPath:HallPath;
            var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path);
            var old=GameObject.Find(gallery?PortalName:ReturnName);
            if(!old) old=GameObject.Find(gallery?"议事厅 · 双扇铜门":"返回画廊 · 双扇铜门");
            if(!old || !old.GetComponent<LibraryDoor>()) throw new InvalidOperationException("Missing doorway in "+path);
            Object.DestroyImmediate(old);
            Portal(gallery,GalleryOpeningAuthor.ReadMark(gallery?"CouncilName":"GalleryName"));
            Save(scene,path);
        }
        AssetDatabase.SaveAssets();
    }

    static void Portal(bool gallery, Texture2D inscription)
    {
        float H=gallery?GallerySpring:HallSpring;
        float motif=gallery?1.29f:1.745f;
        var root=Group(gallery?PortalName:ReturnName);
        root.SetPositionAndRotation(new Vector3(0,0,gallery?39.33f:-10.92f),Quaternion.Euler(0,gallery?180:0,0));
        var frame=Group("拱顶与门柱",root);
        var left=Group("左扇",root);
        var right=Group("右扇",root);
        Material Finish(string name,string hall,string lobby,float metal=0,float glow=0) {
            var mat=Surface((gallery?"Arcade-":"Portal-")+name,"Rotunda/Portal Satin",gallery?lobby:hall,metal,glow);
            mat.SetFloat("_Height",H);
            mat.SetFloat("_Warm",gallery?1:0);
            EditorUtility.SetDirty(mat);
            return mat;
        }
        Material recess=Finish("阴缝","050B20","251E1C");
        Material rim=Finish("细嵌线","637FA9","C3A177",.48f);
        Material accent=Finish("徽纹与菱心","95AFD5","ECC78C",.54f);
        Material metal=Finish("缎面收边","324D80","937451",.31f);
        Material dark=Finish("门框","0C1736","392D28",.06f);
        Material field=Finish("内嵌门板","172C58","414549",.10f);
        Material step=Finish("柱脚与拱肩","192B54","59473A",.11f);
        Material light=Finish("磨砂灯条","A4C6FF","FFDC9F",.04f,gallery?.64f:.52f);
        Material glass=Finish("扇窗","4969A6","D6AF77",.12f,gallery?.43f:.27f);
        string view=gallery ? "IntoCouncil" : "IntoGallery";
        Material behind=Surface(view,"Rotunda/Threshold","FFFFFF");
        behind.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SkyLift/Art/"+(gallery?"Below":"Above")+".png");
        if(!behind.mainTexture)behind.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"/Source/"+view+".jpg");
        if (!behind.mainTexture) throw new InvalidOperationException("Missing door preview.");
        behind.SetFloat("_Opening",H);
        behind.SetFloat("_Pitch",gallery ? .08749f : 0);
        EditorUtility.SetDirty(behind);
        void Box(Transform parent,string label,Material m,float x,float y,float z,float w,float h,float d,float a=0)
        {
            GameObject block=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(block.GetComponent<Collider>());
            block.name=label;
            Transform t=block.transform;
            t.SetParent(parent,false);
            t.localPosition=new Vector3(x,y,z);
            t.localRotation=Quaternion.Euler(0,0,a);
            t.localScale=new Vector3(w,h,d);
            block.GetComponent<Renderer>().sharedMaterial=m;
        }
        void Line(Transform parent,Material m,float x,float y,float z,float x2,float y2,float w)
        {
            Vector2 delta=new Vector2(x2-x,y2-y);
            Box(parent,"嵌线",m,(x+x2)/2,(y+y2)/2,z,delta.magnitude,w,.012f,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
        }
        void Arc(Transform parent,string label,Material m,float center,float inner,float outer,float z,float start=0,float end=180)
        {
            const int n=56;
            var points=new List<Vector3>();
            var indices=new List<int>();
            for(int j=0;j<=n;j++)
            {
                float angle=Mathf.Lerp(start,end,j/(float)n)*Mathf.Deg2Rad;
                float x=Mathf.Cos(angle),y=Mathf.Sin(angle);
                points.Add(new Vector3(x*inner,center+y*inner,z));
                points.Add(new Vector3(x*outer,center+y*outer,z));
                points.Add(new Vector3(x*outer,center+y*outer,z-(outer>1.2f ? .706f : .014f)));
                if (j==0) continue;
                int a=j*3;
                indices.AddRange(new[]{a-3,a-2,a,a,a-2,a+1, a-2,a-1,a+1,a+1,a-1,a+2});
            }
            var mesh=new Mesh {name=label};
            mesh.SetVertices(points);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            var arc=Group(label,parent);
            string path=(gallery?"Arcade-":"Portal-")+parent.name+"-"+label;
            Render(arc,SaveMesh(mesh,path),m);
        }
        // The jambs, apron and cap bridge the gap to the existing wall.
        Box(frame,"门后衬板",dark,0,H*.5f,-.375f,2.405f,H,.51f);
        if (!gallery)
        {
            Box(frame,"拱肩衬底",dark,0,H+.600f,-.272f,2.634f,1.234f,.644f);
            Box(frame,"顶梁收口",step,0,5.071f,-.256f,2.645f,.105f,.776f);
            Box(frame,"檐下镍银线",metal,0,5.024f,.137f,2.608f,.016f,.022f);
            foreach(int s in new[]{-1,1})
            {
                Box(frame,"贴柱侧板",dark,s*1.256f,2.522f,-.259f,.121f,5.044f,.667f);
                Box(frame,"侧板细边",step,s*1.265f,2.524f,.08f,.024f,4.98f,.017f);
                // Picks up the stepped fretwork in the adjacent windows.
                for(int j=0;j<3;j++)
                {
                    float x=1.226f-j*.132f, y=4.568f+j*.147f;
                    Line(frame,metal,s*x,5.012f,.08f,s*x,y,.016f);
                    Line(frame,metal,s*x,y,.08f,s*(x-.265f),y-.189f,.016f);
                }
            }
        }
        if (gallery)
        {
            // The rounded end of the gallery recedes behind the spring of the arch.
            Box(frame,"弧墙咬合",dark,0,H*.5f+.015f,-.668f,2.414f,H+.029f,1.071f);
            Box(frame,"轴线",rim,0,.009f,.567f,.026f,.01f,.697f);
            Box(frame,"菱形镶片",rim,0,.014f,.742f,.108f,.009f,.108f);
            frame.GetChild(frame.childCount-1).localRotation=Quaternion.Euler(0,45,0);
        }
        GameObject viewPlane=GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(viewPlane.GetComponent<Collider>());
        viewPlane.name="门内 · 转场预览";
        viewPlane.transform.SetParent(frame,false);
        viewPlane.transform.localPosition=new Vector3(0,H*.5f,-.046f);
        viewPlane.transform.localRotation=Quaternion.Euler(0,180,0);
        viewPlane.transform.localScale=new Vector3(1.84f,H,1);
        viewPlane.GetComponent<MeshRenderer>().sharedMaterial=behind;
        Box(frame,"槛",step,0,.014f,.04f,2.54f,.025f,.47f);
        Box(frame,"亮边",rim,0,.028f,.18f,2.43f,.008f,.019f);
        Arc(frame,"外圈",dark,H,.001f,1.21f,.095f);
        Arc(frame,"卷边",metal,H,1.141f,1.19f,.115f);
        Arc(frame,"压线",rim,H,1.105f,1.118f,.134f);
        Arc(frame,"乳白光边",light,H,1.029f,1.055f,.136f);
        Arc(frame,"内收边",metal,H,.908f,.938f,.138f);
        Arc(frame,"弧窗",glass,H,.50f,.88f,.106f);
        Arc(frame,"扇窗内圈",rim,H,.472f,.505f,.145f);
        Arc(frame,"扇窗细环",rim,H,.848f,.857f,.127f);
        for(int j=1;j<14;j++)
        {
            float angle=Mathf.PI*j/14f;
            float x=Mathf.Cos(angle),y=Mathf.Sin(angle);
            Line(frame,dark,x*.495f,H+y*.495f,.136f,x*.893f,H+y*.893f,.025f);
            if(j%2==1)
                Box(frame,"窗芯",accent,x*.705f,H+y*.705f,.154f,.068f,.068f,.021f,45);
        }
        Box(frame,"门楣",dark,0,H+.081f,.134f,2.39f,.222f,.088f);
        Box(frame,"门楣边",rim,0,H-.01f,.183f,2.38f,.018f,.024f);
        Box(frame,"匾座",metal,0,H+.181f,.171f,1.11f,.281f,.064f);
        Box(frame,"匾边",rim,0,H+.181f,.201f,1.066f,.246f,.011f);
        Box(frame,"匾心",recess,0,H+.181f,.209f,1.043f,.223f,.011f);
        var sign=GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(sign.GetComponent<Collider>());
        sign.name="目的地 · 慧骃字";
        sign.transform.SetParent(frame,false);
        sign.transform.localPosition=new Vector3(0,H+.181f,.219f);
        sign.transform.localRotation=Quaternion.Euler(0,180,0);
        sign.transform.localScale=new Vector3(.751f,.178f,1);
        Material ink=Surface("Door-"+inscription.name,"Rotunda/Gallery Ink",gallery?"FFE6AE":"B8D0F9");
        ink.mainTexture=inscription;
        EditorUtility.SetDirty(ink);
        sign.GetComponent<Renderer>().sharedMaterial=ink;
        foreach(int s in new[]{-1,1})
        {
            Transform panel=s<0?left:right;
            Box(frame,"方柱",dark,1.049f*s,(H+.031f)*.5f,-.06f,.337f,H+.031f,.47f);
            Box(frame,"柱脚底沿",dark,1.048f*s,.069f,.057f,.439f,.106f,.384f);
            Box(frame,"柱脚",step,1.048f*s,.231f,.064f,.407f,.221f,.349f);
            Box(frame,"柱脚嵌线",metal,1.048f*s,.344f,.065f,.398f,.027f,.35f);
            Box(frame,"柱脚亮沿",rim,1.048f*s,.363f,.075f,.363f,.011f,.344f);
            Box(frame,"柱身内槽",recess,1.046f*s,(H+.28f)*.5f,.176f,.195f,H-.46f,.012f);
            Box(frame,"柱灯",light,1.045f*s,(H+.26f)*.5f,.191f,.026f,H-.883f,.025f);
            foreach(float x in new[]{.948f,1.144f})
                Box(frame,"细柱嵌线",metal,x*s,(H+.235f)*.5f,.197f,.018f,H-.516f,.022f);
            Box(frame,"柱头",step,s*1.047f,H-.041f,.107f,.395f,.122f,.276f);
            Box(frame,"柱头细线",rim,s*1.047f,H-.113f,.119f,.358f,.013f,.262f);
            Box(frame,"柱头压顶",metal,s*1.047f,H+.041f,.112f,.418f,.047f,.289f);
            Box(panel,"门扇",dark,s*.447f,(H+.005f)*.5f,.013f,.894f,H-.005f,.08f);
            Box(panel,"内嵌门板",field,s*.451f,(H+.029f)*.5f,.058f,.774f,H-.166f,.014f);
            foreach(float x in new[]{.029f,.085f,.815f})
                Box(panel,"竖向镶条",x==.029f?rim:metal,s*x,(H+.025f)*.5f,.077f,.012f,H-.137f,.018f);
            foreach(float y in new[]{.142f,.203f,H-.104f})
                Box(panel,"横向镶条",metal,s*.45f,y,.077f,.716f,.024f,.017f);
            float start=s<0?91:-89, end=s<0?269:89;
            Arc(panel,"圆桌纹外圈",rim,motif,.569f,.583f,.095f,start,end);
            Arc(panel,"圆桌纹中圈",metal,motif,.505f,.536f,.096f,start,end);
            Arc(panel,"圆桌纹内圈",rim,motif,.465f,.476f,.097f,start,end);
            for(int j=0;j<4;j++)
            {
                float a=.19f+j*.332f;
                Line(panel,accent,s*.013f,motif-.209f,.113f,s*.411f*Mathf.Sin(a),motif-.091f+.45f*Mathf.Cos(a),.017f);
                float x=s*(.235f+j*.125f);
                Line(panel,metal,x,.216f,.076f,x,motif-.696f+j*.111f,.014f);
                Line(panel,metal,x,H-.118f,.076f,x,motif+.696f-j*.111f,.014f);
            }
            Box(panel,"菱形合页",accent,.062f*s,motif-.235f,.125f,.073f,.073f,.032f,45);
        }
        var door=root.gameObject.AddComponent<LibraryDoor>();
        Vector3 gallerySpawn=new Vector3(0,1.62f,GalleryEntryZ),hallSpawn=new Vector3(0,1.62f,HallEntry);
        door.Configure(Array.Empty<Transform>(),gallery?gallerySpawn:hallSpawn,gallery?Hall:Gallery,
            gallery?hallSpawn:gallerySpawn,gallery?0:180,.86f,false);
        door.SetPanels(left,right,gallery?-5:0);
    }
}
