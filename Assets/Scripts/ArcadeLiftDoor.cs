using System.Collections.Generic;
using UnityEngine;

// Gallery side only. Retain the authored opening, live cabin texture, lettering
// and the two slide pivots. All dimensions are metres in the door's local frame.
internal sealed class ArcadeLiftDoor
{
    const float Spring=2.64f;
    const float Left=.024f, Right=.849f, Base=.114f, Top=2.567f;
    internal const string Crown="银镍门楣 · 棕榈冠饰", Inlay="贝母扇面 · 深色格窗";
    readonly List<Vector3> points=new();
    readonly Dictionary<Material,List<int>> sections=new();
    readonly List<Object> owned;
    readonly Material shadow, glass, bronze, silver, edge, lamp, pearl, shell, opal;
    int side=1;

    public static void Install(Transform root,Transform[] leaves,List<Object> owned){
        var frame=root.Find("拱顶与门柱");
        if(!frame||!frame.Find("门内 · 转场预览")||!frame.Find("目的地 · 慧骃字"))return;
        var shader=Shader.Find("Rotunda/Portal Satin");
        if(!shader)return;
        var model=new ArcadeLiftDoor(shader,owned);
        model.Surround();
        model.Mount(frame,Crown);
        for(int i=0;i<2;i++){
            model.side=i==0?-1:1;
            model.Leaf();
            model.Mount(leaves[i],Inlay);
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
            m.SetFloat("_Lamp",glow);m.SetFloat("_Warm",.49f);
            return m;
        }
        shadow=Satin("嵌缝","241F23",.04f);
        glass=Satin("墨蓝玻璃","0C1426",.09f);
        bronze=Satin("古铜衬边","806A52",.68f);
        silver=Satin("香槟金属","C5AF8B",.79f);
        edge=Satin("高光镍","F1DDBB",.9f);
        lamp=Satin("磨砂灯芯","FFF0D2",.09f,.47f);
        pearl=Satin("贝母","E3D6B9",.31f);
        shell=Satin("暖贝母","D3BFA2",.34f);
        opal=Satin("白贝母","F4E6CF",.23f);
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
        if(a==b||b==c){Triangle(m,a,c,d);return;}
        if(a==d||c==d){Triangle(m,a,b,c);return;}
        int n=points.Count;
        if(!sections.TryGetValue(m,out var ids))sections[m]=ids=new List<int>();
        Vector3 Mirror(Vector3 p)=>new Vector3(side*p.x,p.y,p.z);
        points.Add(Mirror(a));points.Add(Mirror(side==1?b:d));
        points.Add(Mirror(c));points.Add(Mirror(side==1?d:b));
        ids.Add(n);ids.Add(n+1);ids.Add(n+2);ids.Add(n);ids.Add(n+2);ids.Add(n+3);
    }

    // Raised moulding with two sloping shoulders.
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

    void Triangle(Material m,Vector3 a,Vector3 b,Vector3 c){
        if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-17f)return;
        int n=points.Count;
        if(!sections.TryGetValue(m,out var ids))sections[m]=ids=new List<int>();
        a.x*=side;b.x*=side;c.x*=side;
        points.Add(a);points.Add(side>0?b:c);points.Add(side>0?c:b);
        ids.Add(n);ids.Add(n+1);ids.Add(n+2);
    }

    // Running the clipping planes through every tessera, rib and pane keeps
    // both the vertical joint and the moving outline of each leaf clean.
    readonly List<Vector3> workA=new(10),workB=new(10);
    static void Clip(List<Vector3> src,List<Vector3> dst,int axis,float limit,int sign){
        dst.Clear();
        if(src.Count==0)return;
        var last=src[src.Count-1];
        foreach(var p in src){
            bool wasIn=(last[axis]-limit)*sign>=0, inside=(p[axis]-limit)*sign>=0;
            if(wasIn!=inside){
                var hit=Vector3.LerpUnclamped(last,p,(limit-last[axis])/(p[axis]-last[axis]));
                hit[axis]=limit;dst.Add(hit);
            }
            if(inside)dst.Add(p);
            last=p;
        }
    }
    void Tile(Material m,Vector2 a,Vector2 b,Vector2 c,Vector2 d,float z,float slope=0){
        workA.Clear();
        workA.Add(new(a.x,a.y,z));workA.Add(new(b.x,b.y,z+slope));
        workA.Add(new(c.x,c.y,z+slope));
        if(d!=c)workA.Add(new(d.x,d.y,z));
        Clip(workA,workB,0,Left,1);Clip(workB,workA,0,Right,-1);
        Clip(workA,workB,1,Base,1);Clip(workB,workA,1,Top,-1);
        for(int i=2;i<workA.Count;i++)Triangle(m,workA[0],workA[i-1],workA[i]);
    }
    void Fillet(Material m,Vector2 a,Vector2 b,float width,float z,float ridge=.0024f){
        var l=Vector2.Perpendicular(b-a).normalized*(width*.5f);
        Tile(m,a-l,a,b,b-l,z,ridge);
        Tile(m,a,a+l,b+l,b,z+ridge,-ridge);
    }

    // The crown is a row of repoussé leaves. The recessed scrolls disappear
    // behind the blades rather than lying on the front like an applied decal.
    void Petal(float x,float bottom,float w,float height,float z){
        Vector3 prevL=default,prevC=default,prevR=default;
        for(int i=0;i<=10;i++){
            float t=i/10f;
            float half=w*.5f*(1-Mathf.Pow(t,4));
            float y=bottom+height*t;
            var l=new Vector3(x-half,y,z);
            var r=new Vector3(x+half,y,z);
            var c=new Vector3(x,y,z+.028f*(1-t*t));
            if(i>0){
                Face(edge,prevL,prevC,c,l);
                Face(silver,prevC,prevR,r,c);
                Face(bronze,prevR,prevR-Vector3.forward*.029f,r-Vector3.forward*.029f,r);
                Face(bronze,prevL-Vector3.forward*.029f,prevL,l,l-Vector3.forward*.029f);
            }
            prevL=l;prevC=c;prevR=r;
        }
    }
    void Plume(float x,float height){
        const float y=3.012f;
        var prev=new Vector3(x,y,.249f);
        var last=prev+Vector3.right*.033f;
        for(int i=1;i<=16;i++){
            float t=i/16f;
            var a=new Vector3(x+.097f*t*t*t,y+height*t,.249f+.012f*t);
            var b=a+Vector3.right*(.033f*(1-t*t*t));
            Face(edge,prev,last,b,a);
            Face(bronze,last,last-Vector3.forward*.034f,b-Vector3.forward*.034f,b);
            prev=a;last=b;
        }
    }
    void Surround(){
        Panel(bronze,-1.228f,1.228f,0,.029f,-.17f,.29f,.006f);
        for(int i=0;i<3;i++){
            float z=.099f+i*.062f;
            Face(silver,new(-1,.03f,z),new(-1,.03f,z+.036f),new(1,.03f,z+.036f),new(1,.03f,z));
        }
        // Square, deep reveal around the existing opening. Keep the original
        // destination glyphs at z=.219 and a narrow wash of light underneath.
        Panel(shadow,-1.2f,1.2f,Spring-.017f,2.99f,-.31f,.153f,.008f);
        Panel(bronze,-1.125f,1.125f,2.638f,2.985f,.148f,.187f,.011f);
        Panel(silver,-1.13f,1.13f,2.658f,2.964f,.176f,.193f,.009f);
        Panel(bronze,-.505f,.505f,2.705f,2.936f,.19f,.204f,.009f);
        Panel(shadow,-.493f,.493f,2.718f,2.924f,.201f,.214f,.005f);
        Rail(lamp,-.869f,2.646f,.869f,2.646f,.009f,.196f);
        Panel(silver,-1.216f,1.216f,2.968f,3.053f,.113f,.297f,.012f);
        Rail(edge,-1.212f,3.04f,1.212f,3.04f,.013f,.298f);
        Petal(0,3.036f,.22f,.318f,.232f);
        foreach(int sign in new[]{-1,1}){
            side=sign;
            Panel(bronze,.883f,1.215f,.005f,2.983f,-.36f,.17f,.014f);
            Panel(shadow,.883f,.924f,.024f,2.64f,.128f,.195f,.007f);
            Panel(silver,.901f,.963f,.02f,2.671f,.169f,.217f,.012f);
            Panel(edge,.91f,.923f,.03f,2.66f,.207f,.222f,.003f);
            // Recessed, splayed jamb with narrow polished edges.
            Face(bronze,new(.962f,.02f,.195f),new(1.139f,.02f,.275f),
                        new(1.139f,2.984f,.275f),new(.962f,2.984f,.195f));
            Rail(silver,1.009f,.02f,1.009f,2.968f,.007f,.217f);
            Panel(silver,1.129f,1.216f,.012f,2.979f,-.11f,.297f,.013f);
            Rail(edge,1.145f,.023f,1.145f,2.968f,.01f,.298f);
            Panel(bronze,.894f,1.218f,.008f,.113f,.119f,.302f,.009f);
            Panel(silver,.902f,1.21f,.114f,.13f,.163f,.299f,.005f);
            for(int i=0;i<6;i++){
                float x=.224f+.179f*i;
                Petal(x,3.038f,.147f,.152f-.012f*i,.222f);
                Plume(x-.103f,i==0?.418f:i==1?.324f:i==2?.237f:.13f);
                if(i>1)continue;
                Vector2 prev=new(x-.083f,3.097f);
                for(int j=0;j<=30;j++){
                    float t=j/30f,a=Mathf.PI*(1.05f-2.1f*t),r=.085f*(1-.84f*t);
                    var q=new Vector2(x+.005f+r*Mathf.Cos(a),3.186f+r*Mathf.Sin(a));
                    Rail(bronze,prev.x,prev.y,q.x,q.y,.012f,.19f,.006f);
                    prev=q;
                }
            }
            Plume(1.172f,.165f);
        }
    }

    // Successive arcs have different centres so the top fan flattens as it
    // approaches the lintel. All angles here are measured from the vertical.
    static Vector2 Ray(float y,float radius,float a)=>
        new(radius*Mathf.Sin(a),y+radius*Mathf.Cos(a));

    void Arch(float y,float radius,float z){
        const float da=Mathf.PI/96;
        for(int i=0;i<48;i++){
            float a=i*da,b=a+da;
            if((radius-.06f)*Mathf.Sin(a)>Right)break;
            void Strip(Material m,float r,float s,float depth,float tilt=0){
                Tile(m,Ray(y,r,a),Ray(y,r,b),Ray(y,s,b),Ray(y,s,a),depth,tilt);
            }
            Strip(shadow,radius-.049f,radius+.05f,z);
            Strip(edge,radius-.043f,radius-.033f,z+.002f);
            Strip(i%3==1?bronze:silver,radius-.029f,radius+.033f,z+.003f,.002f);
            Strip(edge,radius+.034f,radius+.043f,z+.005f);
            Fillet(bronze,Ray(y,radius-.028f,a),Ray(y,radius+.032f,a),.003f,z+.005f);
        }
    }

    void Window(float y,float r,float angle,float span,float height,float z){
        var a=Ray(y,r,angle-span);
        var b=Ray(y,r,angle+span);
        var tip=Ray(y,r+height,angle);
        Tile(glass,a,b,tip,tip,z);
        // Horizontal muntins, with their ends cut exactly at the two slopes.
        for(int i=1;i<=5;i++){
            float t=i/6f;
            var l=Vector2.Lerp(a,tip,t);var h=Vector2.Lerp(b,tip,t);
            Fillet(edge,l,h,.0075f,z+.002f);
        }
        Fillet(silver,(a+b)*.5f,Vector2.Lerp((a+b)*.5f,tip,.835f),.009f,z+.004f);
        Fillet(bronze,a,tip,.03f,z+.005f,.005f);
        Fillet(bronze,b,tip,.03f,z+.005f,.005f);
        Fillet(edge,a,tip,.012f,z+.011f);
        Fillet(edge,b,tip,.012f,z+.011f);
    }

    void Fan(float y,float radius,float nextCentre,float nextRadius,float spacing,float z,bool stagger=false){
        // Intersect the radiating dividers with the next course rather than
        // extending them behind the neighbouring triangular windows.
        Vector2 Outer(float a){
            float dy=nextCentre-y, offset=dy*Mathf.Sin(a);
            float end=dy*Mathf.Cos(a)+Mathf.Sqrt(nextRadius*nextRadius-offset*offset);
            return Ray(y,end+.016f,a);
        }
        // A dark glass point alternates with a fan of jointed shell slats.
        // Continue the repeat past the edge, then cut it on the stile.
        int repeats=Mathf.CeilToInt(Mathf.Asin(Right/radius)/spacing)+1;
        for(int j=0;j<=repeats;j++){
            float a=(j+(stagger?.5f:0))*spacing;
            var root=Ray(y,radius-.028f,a);
            if(root.x>Right+.24f)break;
            var l=Ray(y,radius-.028f,a-spacing*.5f);
            var h=Ray(y,radius-.028f,a+spacing*.5f);
            var u=Outer(a-spacing*.5f);
            var v=Outer(a+spacing*.5f);
            Tile(shell,l,h,v,u,z);
            // The bottom sixth of each fan is a small, folded lancet.
            var tip=Ray(y,radius+.201f,a);
            Tile(silver,l,root,tip,tip,z+.003f);
            Tile(bronze,root,h,tip,tip,z+.003f);
            const int slats=7;
            for(int i=0;i<slats;i++){
                float t=i/(float)slats,s=(i+1)/(float)slats;
                var p=Outer(a+spacing*(t-.5f));var q=Outer(a+spacing*(s-.5f));
                var foot=Vector2.Lerp(l,h,.5f+(t-.5f)*.19f);
                var heel=Vector2.Lerp(l,h,.5f+(s-.5f)*.19f);
                var first=Vector2.Lerp(foot,p,.05f);var second=Vector2.Lerp(heel,q,.05f);
                for(int k=1;k<=6;k++){
                    float f=k==6?1:(k+(i%2)*.36f)/6;
                    var next=Vector2.Lerp(foot,p,f);var last=Vector2.Lerp(heel,q,f);
                    int tone=(j+2*i+3*k)%7;
                    var colour=tone<2?shell:tone==6?opal:pearl;
                    Tile(colour,first,second,last,next,z+.005f,.002f);
                    Fillet(bronze,next,last,.003f,z+.007f,.0008f);
                    first=next;second=last;
                }
                Fillet(shadow,foot,p,.007f,z+.008f,.001f);
                Fillet(silver,foot,p,.0035f,z+.009f,.001f);
            }
            var left=Ray(y,radius,a-.042f);var right=Ray(y,radius,a+.042f);
            Tile(edge,left,root,tip,tip,z+.011f);
            Tile(bronze,root,right,tip,tip,z+.011f);
        }
        for(int j=0;j<repeats;j++){
            float a=(j+(stagger?0:.5f))*spacing;
            float height=.675f-.11f*Mathf.Sin(a)*Mathf.Sin(a);
            Window(y,radius-.012f,a,spacing*.42f,height,z+.013f);
        }
        Arch(y,radius,z+.029f);
    }

    void Leaf(){
        Panel(shadow,0,.897f,.006f,Spring,-.027f,.036f,.007f);
        Panel(bronze,.004f,.889f,.027f,2.625f,.035f,.049f,.01f);
        // The upper course is cropped by the head rail. The lower courses
        // overlap it like scales, with a single sun behind both kick plates.
        Fan(-.41f,.94f,.15f,1.28f,.447f,.052f);
        Fan(.15f,1.28f,.791f,1.55f,.343f,.061f,true);
        Fan(.791f,1.55f,.791f,2.4f,.292f,.07f);
        for(int i=0;i<39;i++){
            float a=i*Mathf.PI/80,b=(i+1)*Mathf.PI/80;
            var p=Ray(-.41f,.905f,a);var q=Ray(-.41f,.905f,b);
            Tile(pearl,new(0,-.41f),p,q,q,.078f);
        }
        // On the middle stile, the two mirrored escutcheons sit flush.
        Panel(bronze,.005f,.071f,1.17f,1.355f,.076f,.115f,.007f);
        Panel(silver,.011f,.064f,1.18f,1.345f,.114f,.12f,.003f);
        Rail(edge,.039f,1.202f,.039f,1.32f,.006f,.12f);
        // A narrow pair of inlaid heels echo the hoof motif at floor level.
        Panel(glass,.127f,.196f,.113f,.287f,.0915f,.099f,.004f);
        Rail(silver,.129f,.285f,.194f,.285f,.006f,.1f);
        // Deep border covers every cut and returns into the sliding leaf.
        Panel(silver,.004f,.891f,.026f,.121f,.046f,.109f,.007f);
        Panel(silver,.004f,.891f,2.56f,2.63f,.046f,.109f,.006f);
        Panel(bronze,.004f,.031f,.114f,2.564f,.045f,.11f,.004f);
        Panel(bronze,.84f,.891f,.114f,2.564f,.045f,.11f,.006f);
        Rail(edge,.023f,.123f,.023f,2.558f,.007f,.111f);
        Rail(edge,.849f,.123f,.849f,2.558f,.009f,.111f);
        Rail(edge,.027f,.118f,.856f,.118f,.006f,.11f);
        Rail(edge,.027f,2.566f,.856f,2.566f,.006f,.11f);
    }
}
