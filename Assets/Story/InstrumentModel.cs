using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class GalleryReader
{
    // Narrow GLB profile emitted by Tools/SeatInstruments.py. Meshes have
    // independent pivots, unstrided float positions/normals and 16-bit faces.
    // Read the same portable file in the editor and in the existing Mac player.
    static class InstrumentModel
    {
#pragma warning disable CS0649
        [Serializable] internal class Document {
            public Node[] nodes;
            public Shape[] meshes;
            public Finish[] materials;
            public View[] bufferViews;
            public Accessor[] accessors;
        }
        [Serializable] internal class Node { public string name; public int mesh; public float[] translation; }
        [Serializable] internal class Shape { public Part[] primitives; }
        [Serializable] internal class Part { public int material, indices; public Attributes attributes; }
        [Serializable] internal class Attributes { public int POSITION,NORMAL; }
        [Serializable] internal class Finish { public string name; public Pbr pbrMetallicRoughness; }
        [Serializable] internal class Pbr { public float[] baseColorFactor; public float metallicFactor; }
        [Serializable] internal class View { public int byteOffset,byteLength; }
        [Serializable] internal class Accessor { public int bufferView,componentType,count; public string type; }
#pragma warning restore CS0649

        internal static void Load(Transform root, string path, List<UnityEngine.Object> owned) {
            using var reader = new BinaryReader(File.OpenRead(path));
            var stream = reader.BaseStream;
            if(reader.ReadUInt32()!=0x46546C67 || reader.ReadInt32()!=2 || reader.ReadUInt32()!=stream.Length)
                throw new InvalidDataException(path);
            int length=reader.ReadInt32();
            if(reader.ReadUInt32()!=0x4E4F534A)throw new InvalidDataException("Missing JSON");
            var doc=JsonUtility.FromJson<Document>(System.Text.Encoding.UTF8.GetString(reader.ReadBytes(length)));
            int size=reader.ReadInt32();
            if(reader.ReadUInt32()!=0x004E4942 || stream.Position+size!=stream.Length)
                throw new InvalidDataException("Missing GLB buffer");
            long start=stream.Position;
            int Seek(int id,bool vector){
                var a=doc.accessors[id];var v=doc.bufferViews[a.bufferView];
                if(a.componentType!=(vector?5126:5123)||a.type!=(vector?"VEC3":"SCALAR")||
                    a.count<1||v.byteOffset<0||v.byteLength!=a.count*(vector?12L:2L)||
                    start+v.byteOffset+v.byteLength>stream.Length)
                    throw new InvalidDataException("Unexpected geometry in "+path);
                stream.Position=start+v.byteOffset;
                return a.count;
            }
            void ReadVectors(int id,List<Vector3> dst){
                for(int n=Seek(id,true);n>0;n--)
                    dst.Add(new Vector3(reader.ReadSingle(),reader.ReadSingle(),-reader.ReadSingle()));
            }
            var shader=Shader.Find("Rotunda/Gallery furnishings");
            var surface=Array.ConvertAll(doc.materials,source=>{
                var mat=new Material(shader){name=source.name};
                owned.Add(mat);
                var baseColor=source.pbrMetallicRoughness.baseColorFactor;
                mat.SetVector("_Tint",new Vector4(baseColor[0],baseColor[1],baseColor[2],1));
                mat.SetFloat("_Metal",source.pbrMetallicRoughness.metallicFactor);
                return mat;
            });
            foreach(var node in doc.nodes){
                var parts=doc.meshes[node.mesh].primitives;
                var mesh=new Mesh{name=node.name};
                owned.Add(mesh);
                var points=new List<Vector3>();
                var normals=new List<Vector3>();
                var faces=new int[parts.Length][];
                for(int k=0;k<parts.Length;k++){
                    var p=parts[k];
                    int first=points.Count;
                    ReadVectors(p.attributes.POSITION,points);
                    ReadVectors(p.attributes.NORMAL,normals);
                    int n=Seek(p.indices,false);
                    if(n%3!=0||points.Count!=normals.Count)throw new InvalidDataException(path);
                    var ix=faces[k]=new int[n];
                    for(int i=0;i<n;i+=3){
                        ix[i]=first+reader.ReadUInt16();
                        ix[i+2]=first+reader.ReadUInt16();
                        ix[i+1]=first+reader.ReadUInt16();
                    }
                }
                if(points.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
                mesh.SetVertices(points);mesh.SetNormals(normals);mesh.subMeshCount=parts.Length;
                for(int k=0;k<parts.Length;k++)mesh.SetTriangles(faces[k],k,false);
                mesh.RecalculateBounds();
                var obj=new GameObject(node.name){layer=root.gameObject.layer};
                obj.transform.SetParent(root,false);
                var t=node.translation;
                obj.transform.localPosition=new Vector3(t[0],t[1],-t[2]);
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=obj.AddComponent<MeshRenderer>();
                renderer.sharedMaterials=Array.ConvertAll(parts,p=>surface[p.material]);
                renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
        }
    }
}
