using System.Collections.Generic;
using UnityEngine;

// Gallery side only. Retain the authored opening, live cabin texture, lettering
// and the two slide pivots. All dimensions are metres in the door's local frame.
internal sealed class ArcadeLiftDoor
{
    const float Spring=2.64f, Centre=1.39f;
    readonly List<Vector3> points=new();
    readonly Dictionary<Material,List<int>> sections=new();
    readonly List<Object> owned;
    readonly Material shadow, jade, enamel, silver, edge, lamp;
    int side=1;

    public static void Install(Transform root,Transform[] leaves,List<Object> owned){
        var frame=root.Find("拱顶与门柱");
        if(!frame||!frame.Find("门内 · 转场预览")||!frame.Find("目的地 · 慧骃字"))return;
        var shader=Shader.Find("Rotunda/Portal Satin");
        if(!shader)return;
        var model=new ArcadeLiftDoor(shader,owned);
        model.Surround();
        model.Mount(frame,"银拱 · 放射扇窗");
        for(int i=0;i<2;i++){
            model.side=i==0?-1:1;
            model.Leaf();
            model.Mount(leaves[i],"翡翠嵌银 · 半蹄纹");
        }
    }

    ArcadeLiftDoor(Shader shader,List<Object> resources){
        owned=resources;
        Material Satin(string label,string hex,float metal,float glow=0){
            var m=new Material(shader){name=label};
            owned.Add(m);
            ColorUtility.TryParseHtmlString("#"+hex,out var colour);
            m.color=colour;
            m.SetFloat("_Height",Spring);m.SetFloat("_Metal",metal);
            m.SetFloat("_Lamp",glow);m.SetFloat("_Warm",.26f);
            return m;
        }
        shadow=Satin("深槽","112322",.06f);
        jade=Satin("翡翠漆","18403E",.12f);
        enamel=Satin("釉面","29615B",.23f);
        silver=Satin("拉丝银","94A6A6",.69f);
        edge=Satin("抛光银","D5DEDA",.83f);
        lamp=Satin("乳白灯芯","FFF1D5",.08f,.63f);
    }

    void Mount(Transform pivot,string label){
        var mesh=new Mesh{name=label,subMeshCount=sections.Count};
        mesh.SetVertices(points);
        var finishes=new List<Material>();
        foreach(var pair in sections){
            mesh.SetTriangles(pair.Value,finishes.Count,false);finishes.Add(pair.Key);
        }
        mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);
        // The old backing also seals the joint with the curved wall.
        foreach(Transform t in pivot){
            switch(t.name){
                case "目的地 · 慧骃字":case "门内 · 转场预览":
                case "门后衬板":case "弧墙咬合":break;
                default:t.gameObject.SetActive(false);break;
            }
        }
        var piece=new GameObject(label);
        piece.transform.SetParent(pivot,false);
        piece.AddComponent<MeshFilter>().sharedMesh=mesh;
        piece.AddComponent<MeshRenderer>().sharedMaterials=finishes.ToArray();
        points.Clear();sections.Clear();
    }

    // Independent quads preserve the narrow highlights at each change in slope.
    void Face(Material m,Vector3 a,Vector3 b,Vector3 c,Vector3 d){
        int n=points.Count;
        if(!sections.TryGetValue(m,out var ids))sections[m]=ids=new List<int>();
        Vector3 Mirror(Vector3 p)=>new Vector3(side*p.x,p.y,p.z);
        points.Add(Mirror(a));points.Add(Mirror(side==1?b:d));
        points.Add(Mirror(c));points.Add(Mirror(side==1?d:b));
        ids.Add(n);ids.Add(n+1);ids.Add(n+2);ids.Add(n);ids.Add(n+2);ids.Add(n+3);
    }

    // Sweep a six-sided raised moulding with two sloping shoulders.
    void Rail(Material m,float x,float y,float u,float v,float width,float z,float depth=.004f){
        var a=new Vector3(x,y,z);var b=new Vector3(u,v,z);
        var normal=new Vector3(y-v,u-x,0).normalized*(width*.5f);
        var lift=Vector3.forward*depth;
        var l=normal*.58f;
        Face(m,a-normal,b-normal,b-l+lift,a-l+lift);
        Face(m,a-l+lift,b-l+lift,b+l+lift,a+l+lift);
        Face(m,a+l+lift,b+l+lift,b+normal,a+normal);
        Face(m,a-normal,a-l+lift,a+l+lift,a+normal);
        Face(m,b+normal,b+l+lift,b-l+lift,b-normal);
    }
    void Panel(Material m,float x0,float x1,float y0,float y1,float rear,float z,float bevel){
        Vector3 A(float x,float y)=>new Vector3(x,y,rear);
        Vector3 B(float x,float y)=>new Vector3(x,y,z-bevel);
        var a=B(x0,y0);var b=B(x1,y0);var c=B(x1,y1);var d=B(x0,y1);
        Face(m,A(x0,y0),A(x1,y0),b,a);Face(m,A(x1,y0),A(x1,y1),c,b);
        Face(m,A(x1,y1),A(x0,y1),d,c);Face(m,A(x0,y1),A(x0,y0),a,d);
        var e=a+new Vector3(bevel,bevel,bevel);var f=b+new Vector3(-bevel,bevel,bevel);
        var g=c+new Vector3(-bevel,-bevel,bevel);var h=d+new Vector3(bevel,-bevel,bevel);
        Face(m,a,b,f,e);Face(m,b,c,g,f);Face(m,c,d,h,g);Face(m,d,a,e,h);
        Face(m,e,f,g,h);
    }

    // A revolved profile, from inner radius to outer radius. "fall" makes
    // the rim catch light independently of the inset behind it.
    void Band(Material m,float y,float inner,float outer,float z,float start=0,float end=180,float fall=0){
        int steps=Mathf.CeilToInt((end-start)/3f);
        Vector3 At(float angle,float radius,float front)=>new Vector3(
            radius*Mathf.Cos(angle*Mathf.Deg2Rad),y+radius*Mathf.Sin(angle*Mathf.Deg2Rad),front);
        var a=At(start,inner,z);var b=At(start,outer,z+fall);
        for(int i=1;i<=steps;i++){
            float angle=Mathf.Lerp(start,end,(float)i/steps);
            var c=At(angle,outer,z+fall);var d=At(angle,inner,z);
            Face(m,a,b,c,d);a=d;b=c;
        }
    }

    void Surround(){
        Panel(shadow,-1.23f,1.23f,0,.029f,-.17f,.29f,.006f);
        for(int i=0;i<3;i++){
            float z=.099f+i*.062f;
            Face(silver,new(-1,.03f,z),new(-1,.03f,z+.036f),new(1,.03f,z+.036f),new(1,.03f,z));
        }
        Band(shadow,Spring,0,1.215f,.086f);
        Band(jade,Spring,.39f,1.15f,.104f);
        Band(silver,Spring,1.145f,1.211f,.186f,0,180,-.10f);
        Band(edge,Spring,1.126f,1.145f,.186f);
        Band(silver,Spring,1.065f,1.126f,.144f,0,180,.042f);
        Band(lamp,Spring,1.033f,1.060f,.149f);
        Band(silver,Spring,.941f,1.024f,.192f,0,180,-.048f);
        Band(edge,Spring,.919f,.941f,.192f);
        Band(enamel,Spring,.451f,.889f,.112f);
        Band(silver,Spring,.841f,.854f,.124f);
        Band(edge,Spring,.422f,.451f,.146f,0,180,-.025f);
        for(int i=1;i<18;i++){
            float a=i*10*Mathf.Deg2Rad;
            float x=Mathf.Cos(a),y=Mathf.Sin(a);
            Rail(i%2==0?edge:silver,.448f*x,Spring+.448f*y,.909f*x,Spring+.909f*y,
                 i%2==0?.018f:.011f,.121f,.012f);
            if(i%2==1)Rail(lamp,.682f*x,Spring+.682f*y,.80f*x,Spring+.80f*y,.015f,.135f);
        }
        Panel(jade,-1.16f,1.16f,Spring-.03f,Spring+.116f,.01f,.188f,.021f);
        Panel(silver,-.545f,.545f,Spring+.042f,Spring+.317f,.104f,.207f,.022f);
        Panel(shadow,-.512f,.512f,Spring+.066f,Spring+.293f,.204f,.214f,.007f);
        foreach(int sign in new[]{-1,1}){
            side=sign;
            Panel(shadow,.886f,1.211f,.01f,Spring+.02f,-.34f,.156f,.024f);
            Panel(silver,.893f,.955f,.01f,Spring,.142f,.207f,.017f);
            Panel(jade,.957f,1.15f,.19f,Spring,.153f,.184f,.014f);
            Panel(silver,1.149f,1.213f,.05f,Spring,.131f,.202f,.022f);
            for(int j=-2;j<=2;j++){
                float x=1.053f+.034f*j;
                float delta=.105f*Mathf.Abs(j);
                Rail(j==0?lamp:silver,x,.338f+delta,x,2.502f-delta,j==0?.025f:.011f,.185f,.012f);
            }
            Panel(silver,.876f,1.231f,.015f,.265f,.101f,.231f,.024f);
            Panel(edge,.883f,1.221f,.258f,.282f,.19f,.232f,.007f);
            Panel(silver,.882f,1.222f,2.538f,Spring+.023f,.133f,.228f,.021f);
        }
    }

    void Leaf(){
        Panel(shadow,0,.895f,.005f,Spring,-.027f,.039f,.007f);
        Panel(silver,.005f,.887f,.026f,2.624f,.037f,.056f,.012f);
        Panel(jade,.022f,.857f,.097f,2.598f,.055f,.068f,.012f);
        Panel(enamel,.064f,.812f,.142f,2.554f,.067f,.079f,.011f);
        Panel(jade,.083f,.793f,.161f,2.535f,.078f,.084f,.005f);
        Rail(edge,.033f,.107f,.033f,2.586f,.009f,.069f);
        // The nested lines turn into the rim of a split medallion. Leave
        // the centre joint clear even at grazing angles and during travel.
        for(int i=0;i<5;i++){
            float x=.197f+i*.116f;
            float h=Mathf.Sqrt(.723f*.723f-x*x);
            for(int s=-1;s<=1;s+=2){
                float end=s<0?.192f:2.501f;
                Rail(silver,x,end,x,Centre+s*h,.008f,.085f);
                Rail(edge,x,Centre+s*h,x,Centre+s*(h+.074f),.015f,.09f);
            }
        }
        // Return the cut edge into the leaf so oblique views never see sky
        // between the medallion and the door, even during the slide.
        Panel(shadow,.002f,.025f,Centre-.702f,Centre+.702f,.054f,.089f,.002f);
        Band(shadow,Centre,.009f,.714f,.09f,-89.3f,89.3f);
        Band(silver,Centre,.669f,.706f,.113f,-89.2f,89.2f,-.021f);
        Band(edge,Centre,.654f,.669f,.113f,-89.2f,89.2f);
        Band(jade,Centre,.008f,.651f,.104f,-89.2f,89.2f);
        Band(enamel,Centre,.422f,.594f,.108f,-89,89);
        Band(silver,Centre,.587f,.599f,.115f,-89,89);
        for(int i=-8;i<=8;i++){
            float a=i*10*Mathf.Deg2Rad;
            float x=Mathf.Cos(a),y=Mathf.Sin(a);
            Rail(i%3==0?edge:silver,.428f*x,Centre+.428f*y,.586f*x,Centre+.586f*y,
                 i%3==0?.012f:.006f,.109f,.005f);
        }
        Band(edge,Centre,.409f,.425f,.12f,-88.8f,88.8f,-.008f);
        // A broad toe, straight heels and three nail recesses on each branch.
        Band(silver,Centre,.208f,.295f,.123f,-88.4f,11);
        Band(edge,Centre,.284f,.305f,.127f,-88.4f,11,-.012f);
        Band(edge,Centre,.199f,.215f,.112f,-87.8f,11,.015f);
        Face(silver,new(.204f,Centre+.039f,.1235f),new(.29f,Centre+.055f,.1235f),
             new(.232f,Centre+.273f,.123f),new(.146f,Centre+.254f,.123f));
        Rail(edge,.139f,Centre+.246f,.241f,Centre+.271f,.035f,.122f,.01f);
        for(int i=-2;i<=0;i++){
            float a=i*.49f;float x=.249f*Mathf.Cos(a),y=Centre+.249f*Mathf.Sin(a);
            Rail(shadow,x-.004f,y-.009f,x+.004f,y+.009f,.017f,.124f,.002f);
        }
    }
}
