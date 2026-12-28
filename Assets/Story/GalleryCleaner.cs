using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine.Rendering;

public sealed partial class GalleryReader
{
    Transform canister, wand, nozzle, hoseOutlet;
    CorrugatedHose hose;
    float dock, sweep, lean, asideBlend;
    const float WandLength=1.235f, JointHeight=.069f;
    static readonly Vector3 shoulderPivot=new Vector3(.12f,1.35f,0);
    static readonly Vector3 gripCentre=new Vector3(-.404f,1.468f,.161f);
    static readonly Vector3 parkedJoint=new Vector3(-2.403f,JointHeight,21.74f);
    static readonly Vector3 parkedOffset=new Vector3(-.358f,0,.177f);

    // The original Mac hall uses static batching. Each prop still has its
    // own renderer and transform, but the vertex buffer belongs to the room.
    void UpdateHallNameplates(){
        foreach(string suffix in new[]{"02","03"}){
            var go=GameObject.Find("复古筒式吸尘器 · 马蹄桌 · "+suffix);
            if(!go||!go.TryGetComponent<MeshFilter>(out var filter)||
               !go.TryGetComponent<MeshRenderer>(out var original))continue;
            var old=filter.sharedMesh;
            if(!old||!original.enabled||go.transform.Find("慧骃文机身"))continue;
            var finishes=original.sharedMaterials;
            if(finishes.Length!=5)continue;
            // Keep the enlarged tread and both runners on each curved desktop.
            // Move the entire appliance so its short pedal linkage stays intact.
            bool small=suffix=="02";
            go.transform.Translate(small?new Vector3(.33f,0,.06f):new Vector3(.02f,0,-.07f),Space.Self);
            go.transform.Rotate(Vector3.up,small?138:-12,Space.Self);
            var replacement=ReadCanister(null,go.transform.lossyScale.x);
            if(!original.isPartOfStaticBatch && old.subMeshCount==5){
                filter.sharedMesh=replacement;
                continue;
            }
            var body=new GameObject("慧骃文机身"){layer=go.layer};
            body.transform.SetParent(go.transform,false);
            body.AddComponent<MeshFilter>().sharedMesh=replacement;
            var visible=body.AddComponent<MeshRenderer>();
            visible.sharedMaterials=finishes;
            visible.shadowCastingMode=original.shadowCastingMode;
            visible.receiveShadows=original.receiveShadows;
            visible.lightProbeUsage=original.lightProbeUsage;
            visible.reflectionProbeUsage=original.reflectionProbeUsage;
            visible.enabled=original.enabled;
            original.enabled=false;
        }
    }

    // Both rooms can be loaded independently on resume.
    Mesh ReadCanister(Material[] materials,float scale){
        var model=new Mesh{name="复古筒式吸尘器 · 慧骃文铭牌"};
        owned.Add(model);
        var positions=new List<Vector3>();var normals=new List<Vector3>();
        var layers=new int[5][];
        var names=new[]{"黑色上盖","镀铬机壳","橡胶","马蹄踏板","红色搪瓷铭牌"};
        var metal=new[]{.045f,.84f,.02f,.58f,.1f};
        using(var input=new BinaryReader(File.OpenRead(Path.Combine(Application.streamingAssetsPath,"Story","Canister.bytes")))){
            if(input.ReadInt32()!=0x31434756)throw new InvalidDataException("Canister mesh header");
            Vector3 V()=>new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
            for(int m=0;m<5;m++){
                int n=input.ReadInt32(),count=input.ReadInt32(),first=positions.Count;
                var tint=V();
                if(materials!=null){
                    var mat=new Material(Shader.Find("Rotunda/Gallery furnishings")){name=names[m]};
                    mat.SetVector("_Tint",new Vector4(tint.x,tint.y,tint.z,1));
                    mat.SetFloat("_Metal",metal[m]);
                    materials[m]=mat;owned.Add(mat);
                }
                for(int j=0;j<n;j++){positions.Add(V());normals.Add(V());}
                layers[m]=new int[count];
                for(int j=0;j<count;j++)layers[m][j]=first+input.ReadUInt16();
            }
        }
        model.SetVertices(positions);model.SetNormals(normals);model.subMeshCount=5;
        for(int k=0;k<5;k++)model.SetTriangles(layers[k],k,false);
        HoofPedals.Fit(model,scale,s=>s.Canister());
        return model;
    }
    Material[] PlaceCanister(){
        var materials=new Material[5];
        canister=Group("公共清洁装置 · 第三型",new Vector3(-2.85f,.002f,21.69f),-4);
        canister.localScale=Vector3.one*.89f;
        var model=ReadCanister(materials,canister.lossyScale.x);
        canister.gameObject.AddComponent<MeshFilter>().sharedMesh=model;
        var skin=canister.gameObject.AddComponent<MeshRenderer>();
        skin.sharedMaterials=materials;skin.shadowCastingMode=ShadowCastingMode.Off;
        return materials;
    }

    // Cylinders are authored on their local Y axis. End points share the
    // same origin as the floor swivel, including while the tool is parked.
    Transform Fitting(Transform root,string name,Vector3 a,Vector3 b,float radius,Material finish){
        var t=Part(root,name,(a+b)*.5f,new Vector3(radius*2,(b-a).magnitude*.5f,radius*2),"302828",PrimitiveType.Cylinder);
        t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
        t.GetComponent<Renderer>().sharedMaterial=finish;
        return t;
    }
    void ToolShadow(Transform root,Vector3 origin,float width,float depth){
        var src=worker.Find("落地阴影");
        if(!src)return;
        var shade=Instantiate(src,root,false);shade.localPosition=origin;
        shade.localScale=new Vector3(width,depth,1);
    }
    void BuildCleaner(){
        var materials=PlaceCanister();
        var nickel=materials[1];var rubber=materials[2];var red=materials[4];
        ToolShadow(canister,new Vector3(0,.007f,.068f),1.12f,.60f);
        Vector3 inlet=new Vector3(-.40425f,.199f,.068f);
        Fitting(canister,"进气口",inlet+Vector3.right*.009f,inlet-Vector3.right*.062f,.046f,rubber);
        Fitting(canister,"接管卡环",inlet-Vector3.right*.048f,inlet-Vector3.right*.069f,.041f,nickel);
        hoseOutlet=Group("软管接口",Vector3.zero);hoseOutlet.SetParent(canister,false);
        hoseOutlet.localPosition=inlet-Vector3.right*.065f;
        // A small spring clip receives the wand when Y-09 shows the register.
        Vector3 clip=canister.InverseTransformPoint(parkedJoint+AtHeight(parkedOffset)*.105f);
        Fitting(canister,"收管卡座",new Vector3(.349f,.196f,.068f),clip,.019f,nickel);
        Fitting(canister,"收管扣",clip-Vector3.up*.023f,clip+Vector3.up*.023f,.033f,rubber);

        nozzle=Group("地刷 · 转接头",parkedJoint);
        ToolShadow(nozzle,new Vector3(0,.006f-JointHeight,0),.48f,.229f);
        // A low, tapered pressed-metal floor shoe with an inset rubber skirt.
        Vector3[] corners={
            new Vector3(-.156f,0,-.092f),new Vector3(.156f,0,-.092f),new Vector3(.173f,0,-.074f),
            new Vector3(.169f,0,.031f),new Vector3(.143f,0,.051f),new Vector3(-.143f,0,.051f),
            new Vector3(-.169f,0,.031f),new Vector3(-.173f,0,-.074f)};
        var profile=new[]{new Vector2(.98f,.003f),new Vector2(1,.018f),new Vector2(1,.025f),
            new Vector2(.96f,.033f),new Vector2(.89f,.046f),new Vector2(.78f,.050f)};
        var verts=new List<Vector3>();var indices=new List<int>[] {new List<int>(),new List<int>(),new List<int>()};
        var sections=new[]{0,1,1,2,2};
        for(int h=0;h<profile.Length;h++){
            foreach(var p in corners)verts.Add(p*profile[h].x+Vector3.up*(profile[h].y-JointHeight));
            if(h==0)continue;
            for(int i=0;i<8;i++){
                int a=(h-1)*8+i,b=(h-1)*8+(i+1)%8;
                indices[sections[h-1]].AddRange(new[]{a,a+8,b,b,a+8,b+8});
            }
        }
        for(int i=1;i<=6;i++){
            indices[0].AddRange(new[]{0,i,i+1});indices[2].AddRange(new[]{40,41+i,40+i});
        }
        var sole=new Mesh{name="地刷 · 镀铬包边"};owned.Add(sole);
        sole.SetVertices(verts);sole.subMeshCount=3;
        for(int i=0;i<3;i++)sole.SetTriangles(indices[i],i);
        sole.RecalculateNormals();sole.RecalculateBounds();
        nozzle.gameObject.AddComponent<MeshFilter>().sharedMesh=sole;
        nozzle.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{rubber,nickel,materials[0]};
        Part(nozzle,"地刷铭条",new Vector3(0,-.018f,-.054f),new Vector3(.134f,.005f,.012f),"71251B").GetComponent<Renderer>().sharedMaterial=red;
        Fitting(nozzle,"铰轴",Vector3.left*.055f,Vector3.right*.055f,.033f,nickel);
        foreach(int sign in new[]{-1,1}){
            var p=new Vector3(sign*.113f,-.043f,.048f);
            Fitting(nozzle,"滚轮",p-Vector3.right*.013f,p+Vector3.right*.013f,.025f,rubber);
            Fitting(nozzle,"轴套",Vector3.right*(.046f*sign),Vector3.right*(.056f*sign),.035f,rubber);
        }
        wand=Group("镀铬伸缩管",Vector3.zero);
        void Ring(string label,float a,float b,float radius,Material mat){
            Fitting(wand,label,Vector3.up*a,Vector3.up*b,radius,mat);
        }
        Ring("万向节",0,.097f,.032f,rubber);
        Ring("锁紧环",.079f,.115f,.031f,nickel);
        Ring("下管",.11f,.625f,.019f,nickel);
        Ring("接头",.59f,.66f,.023f,rubber);
        Ring("红环",.631f,.641f,.024f,red);
        Ring("上管",.66f,WandLength-.083f,.016f,nickel);
        Ring("握把",WandLength-.092f,WandLength+.064f,.023f,rubber);
        Ring("握把卡环",WandLength-.091f,WandLength-.077f,.024f,nickel);
        Ring("弯头",WandLength+.056f,WandLength+.087f,.025f,nickel);
        var tube=new Mesh{name="吸尘软管"};owned.Add(tube);
        hose=new CorrugatedHose(tube);
        var tubeObject=Group("波纹软管",Vector3.zero);
        tubeObject.gameObject.AddComponent<MeshFilter>().sharedMesh=tube;
        var renderer=tubeObject.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=rubber;renderer.shadowCastingMode=ShadowCastingMode.Off;
        armAngle=39;
        worker.rotation=Quaternion.Euler(0,-87,0);
        MoveCleaner(false,false,0,0);
    }

    // Duplicate the same canister, fittings, grip and shoe used by Y-09.
    // The hose is generated once in the parked position, not shared with the moving hand.
    Transform ParkCleaner(Vector3 floor){
        var sled=Instantiate(canister,canister.parent);
        sled.name="西廊工位 · 公共清洁装置";
        Vector3 delta=floor+Vector3.up*.002f-canister.position;
        sled.position=canister.position+delta;
        var shoe=Instantiate(nozzle,nozzle.parent);
        var grip=Instantiate(wand,wand.parent);
        grip.position=shoe.position=parkedJoint+delta;
        grip.up=AtHeight(parkedOffset).normalized;
        shoe.rotation=Quaternion.Euler(0,-11,0);
        var pipe=new Mesh{name="西廊 · 收拢的软管"};owned.Add(pipe);
        new CorrugatedHose(pipe).Route(hoseOutlet.position,-canister.right,
            parkedJoint+grip.up*(WandLength+.082f),grip.up);
        var loop=Group("西廊 · 软管",delta);
        loop.gameObject.AddComponent<MeshFilter>().sharedMesh=pipe;
        var renderer=loop.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=canister.GetComponent<MeshRenderer>().sharedMaterials[2];
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        foreach(var item in new[]{shoe,grip,loop})item.SetParent(sled,true);
        return sled;
    }
    // Only the stationary sled blocks walking. Let the player step over the hose.
    static bool BlocksSled(Transform sled,Vector2 from,Vector2 to){
        if(!sled)return false;
        float DistanceSq(Vector2 p){
            Vector3 local=sled.InverseTransformPoint(new Vector3(p.x,0,p.y));
            float dx=local.x-Mathf.Clamp(local.x,-.295f,.295f),dz=local.z-.068f;
            return dx*dx+dz*dz;
        }
        float d=DistanceSq(to);
        return d<.32f*.32f&&d<DistanceSq(from);
    }
    static Vector3 AtHeight(Vector3 horizontal){
        horizontal.y=Mathf.Sqrt(Mathf.Max(0,WandLength*WandLength-horizontal.sqrMagnitude));
        return horizontal;
    }
    Vector3 Palm=>worker.TransformPoint(Vector3.right*lean+shoulderPivot+Quaternion.Euler(0,0,armAngle)*(gripCentre-shoulderPivot));
    void MoveCleaner(bool putAway,bool aside,float swing,float dt){
        dock=Mathf.MoveTowards(dock,putAway?1:0,dt*3.25f);
        float parked=Mathf.SmoothStep(0,1,dock);
        var hand=Palm;
        float height=Mathf.Min(hand.y-JointHeight,WandLength);
        float run=Mathf.Sqrt(Mathf.Max(0,WandLength*WandLength-height*height));
        asideBlend=Mathf.MoveTowards(asideBlend,aside?1:0,dt*3.2f);
        Vector3 forward=Vector3.Lerp(new Vector3(.12f*swing,0,-1),new Vector3(.56f,0,-.48f),Mathf.SmoothStep(0,1,asideBlend));
        var freeOffset=Vector3.up*height-forward.normalized*run;
        // Interpolate unit directions rather than stretching the telescopic shaft.
        var shaft=Vector3.Slerp(freeOffset,AtHeight(parkedOffset),parked).normalized*WandLength;
        var joint=Vector3.Lerp(hand-freeOffset,parkedJoint,parked);
        joint.y=JointHeight;
        nozzle.position=wand.position=joint;
        nozzle.rotation=Quaternion.Euler(0,Mathf.Lerp(-swing*8,-11,parked),0);
        wand.up=shaft.normalized;
        hose.Route(hoseOutlet.position,-canister.right,joint+wand.up*(WandLength+.082f),wand.up);
    }

    // A fixed-size dynamic mesh. Parallel transport keeps the small ridges
    // continuous as the wrist moves and avoids allocating per-frame objects.
    sealed class CorrugatedHose {
        const int Rings=193,Sides=10;
        readonly Vector3[] v=new Vector3[Rings*Sides], normals=new Vector3[Rings*Sides];
        readonly Vector2[] section=new Vector2[Sides];
        public readonly Mesh mesh;
        public CorrugatedHose(Mesh m){
            mesh=m;mesh.MarkDynamic();
            var triangles=new int[(Rings-1)*Sides*6];
            for(int j=0;j<Sides;j++){
                float a=2*Mathf.PI*j/Sides;
                section[j]=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            }
            int k=0;
            for(int i=0;i<Rings-1;i++)for(int j=0;j<Sides;j++){
                int a=i*Sides+j,b=i*Sides+(j+1)%Sides;
                triangles[k++]=a;triangles[k++]=b;triangles[k++]=a+Sides;
                triangles[k++]=b;triangles[k++]=b+Sides;triangles[k++]=a+Sides;
            }
            mesh.vertices=v;mesh.triangles=triangles;
        }
        Vector3 lastFinish, lastUp;
        public void Route(Vector3 start,Vector3 outward,Vector3 finish,Vector3 up){
            if((finish-lastFinish).sqrMagnitude<1e-8f&&(up-lastUp).sqrMagnitude<1e-8f)return;
            lastFinish=finish;lastUp=up;
            // Pull the loop away from the nameplate, keeping it behind the
            // sled. Turn smoothly into the grip above the operator's hand.
            Vector3 bend=new Vector3(-3.36f,.37f,22.018f);
            Vector3 tangent=new Vector3(.227f,.151f,.047f);
            var axis=Vector3.up;
            for(int i=0;i<Rings;i++){
                float u=i/(float)(Rings-1);
                bool lower=u<.34f;
                float t=lower?u/.34f:(u-.34f)/.66f;
                var a=lower?start:bend;
                var b=lower?start+outward*.365f:bend+tangent;
                var c=lower?bend-tangent:finish+up*.32f+Vector3.left*.065f;
                var d=lower?bend:finish;
                float s=1-t;
                Vector3 centre=a*(s*s*s)+b*(3*s*s*t)+c*(3*s*t*t)+d*(t*t*t);
                Vector3 dir=((b-a)*(s*s)+(c-b)*(2*s*t)+(d-c)*(t*t)).normalized;
                axis=Vector3.ProjectOnPlane(axis,dir).normalized;
                Vector3 cross=Vector3.Cross(dir,axis);
                float radius=(i%2==0?.024f:.0205f)*Mathf.Lerp(1.19f,1,Mathf.Min(1,u*10));
                for(int j=0;j<Sides;j++){
                    var n=axis*section[j].x+cross*section[j].y;
                    v[i*Sides+j]=centre+n*radius;
                    normals[i*Sides+j]=(n+dir*(i%2==0?.18f:-.28f)).normalized;
                }
            }
            mesh.vertices=v;mesh.normals=normals;mesh.RecalculateBounds();
        }
    }
}
