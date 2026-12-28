using System;
using System.IO;
using UnityEngine;

public sealed partial class GalleryReader
{
    // The first two use the same head. Only the arm rest pose differs between rooms.
    enum YahooForm { Yahoo07Idle, Yahoo07Action, Yahoo09Action, Yahoo15Idle }
    const float YahooScale=.82f;
    bool[] poseHead;

    void DressYahoo(Transform actor,YahooForm form)
    {
        // The mesh, hand-held paper, shadow and grip transform share the foot origin.
        actor.localScale*=YahooScale;
        bool animated=form==YahooForm.Yahoo07Action||form==YahooForm.Yahoo09Action;
        var filter=actor.GetComponent<MeshFilter>();
        try {
            using var r=new BinaryReader(File.OpenRead(CastFile(form+".bytes")));
            if(r.ReadUInt32()!=0x31484159)throw new InvalidDataException(form.ToString());
            int colors=r.ReadByte(), faces=r.ReadInt32();
            if(colors==0||faces<1||faces>21845||r.BaseStream.Length!=9+3*colors+38*faces)
                throw new InvalidDataException(form.ToString());
            var dye=new Color32[colors];
            for(int i=0;i<colors;i++)dye[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255);
            int count=faces*3;
            var points=new Vector3[count];
            var uv=new Vector2[count];
            var indices=new int[count];
            var head=animated?new bool[count]:null;
            for(int i=0;i<count;i+=3){
                int slot=r.ReadByte();
                if(slot>=colors)throw new InvalidDataException(form.ToString());
                var sample=new Vector2((slot+.5f)/colors,.5f);
                bool onHead=r.ReadByte()!=0;
                for(int k=i;k<i+3;k++){
                    points[k]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    uv[k]=sample;indices[k]=k;
                    if(animated)head[k]=onHead;
                }
            }
            // One atlas and a single draw for each actor. Never modify the shared prototype.
            var mesh=new Mesh{name=form.ToString()};owned.Add(mesh);
            if(animated)mesh.MarkDynamic();
            mesh.vertices=points;mesh.uv=uv;mesh.triangles=indices;
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            var atlas=new Texture2D(colors,1,TextureFormat.RGBA32,false,false){
                name=form+" palette",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            owned.Add(atlas);atlas.SetPixels32(dye);atlas.Apply(false,true);
            var finish=HorseFinish(atlas,form.ToString());
            filter.sharedMesh=mesh;
            actor.GetComponent<MeshRenderer>().sharedMaterials=new[]{finish};
            if(animated){poseHead=head;Rig(actor,true);}
        }catch(Exception e) when(e is IOException||e is InvalidDataException){
            Debug.LogWarning("Missing or invalid Yahoo model "+form+" — "+e.Message);
            if(animated)Rig(actor);
        }
    }
}
