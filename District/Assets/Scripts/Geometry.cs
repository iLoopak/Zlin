using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// Collect geometry by district lot or articulated part, keeping transforms only where needed.
sealed partial class Forms {
    readonly List<Vector3> pos=new(),norm=new();
    readonly List<int> indices=new();
    readonly List<Color32> colors=new();
    readonly List<Vector2> props=new();
    public int VertexCount=>pos.Count;
    public static Material solid,soft;
    public const int Road=1,Brick=2,Stone=3,Roof=4,Window=5,Leaf=6,Tile=7,Metal=8,Grass=9,Wood=10,Paint=11;
    public static Color32 Ink(int hex,byte alpha=255)=>new((byte)(hex>>16),(byte)(hex>>8),(byte)hex,alpha);
    public void Drape(System.Func<float,float,float> height){
        for(int i=0;i<pos.Count;i++){var p=pos[i];p.y+=height(p.x,p.z);pos[i]=p;}
    }
    public void Triangle(Vector3 a,Vector3 b,Vector3 c,int color,int kind){
        int n=pos.Count;
        var normal=Vector3.Cross(b-a,c-a).normalized;
        pos.Add(a);pos.Add(b);pos.Add(c);
        for(int i=0;i<3;i++){indices.Add(n+i);norm.Add(normal);colors.Add(Ink(color));props.Add(new(kind,0));}
    }
    public void Facet(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color)=>Face(a,b,c,d,color,0,0);
    void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color,int kind,float glow){
        int n=pos.Count;
        // Vector3.normalized discards nonzero cross products on millimetre-scale facets.
        var normal=Vector3.Cross(b-a,c-a);
        float area=normal.magnitude;
        normal=area>1e-12f?normal/area:Vector3.up;
        pos.Add(a);pos.Add(b);pos.Add(c);pos.Add(d);
        for(int i=0;i<4;i++){norm.Add(normal);colors.Add(Ink(color));props.Add(new(kind,glow));}
        indices.Add(n);indices.Add(n+1);indices.Add(n+2);indices.Add(n);indices.Add(n+2);indices.Add(n+3);
    }
    public void Box(float x,float y,float z,float w,float h,float l,int color,int kind=0,float glow=0,float angle=0,float taper=1,float shift=0){
        Vector3 u=new(Cos(angle*Deg2Rad),0,-Sin(angle*Deg2Rad)),v=new(-u.z,0,u.x);
        Vector3 p=new(x,y-h*.5f,z),q=p+Vector3.up*h+v*shift;
        u*=w*.5f;v*=l*.5f;
        Vector3 a=p-u-v,b=p-u+v,c=p+u+v,d=p+u-v;
        u*=taper;v*=taper;
        Vector3 e=q-u-v,f=q-u+v,g=q+u+v,j=q+u-v;
        Face(e,f,g,j,color,kind,glow);Face(d,c,b,a,color,kind,glow);
        Face(a,b,f,e,color,kind,glow);Face(b,c,g,f,color,kind,glow);
        Face(c,d,j,g,color,kind,glow);Face(d,a,e,j,color,kind,glow);
    }
    public void Rod(Vector3 start,Vector3 end,float r,int color,float glow=0,int sides=8,float ratio=1){
        if(StreetCast)sides=Min(sides,6);
        Vector3 d=(end-start).normalized;
        Vector3 u=Vector3.Cross(d,Abs(d.y)>.9f?Vector3.right:Vector3.up).normalized*r,v=Vector3.Cross(d,u);
        Vector3 a=u;
        for(int i=1;i<=sides;i++){
            float t=2*PI*i/sides;
            Vector3 b=Cos(t)*u+Sin(t)*v;
            Face(start+a,start+b,end+b*ratio,end+a*ratio,color,0,glow);
            Face(end,end+a*ratio,end+b*ratio,end,color,0,glow);
            Face(start,start+b,start+a,start,color,0,glow);
            a=b;
        }
    }
    public void Orb(float x,float y,float z,float w,float h,float l,int color,int kind=0,float glow=0,int sides=9,int rings=6,float jitter=0){
        int first=pos.Count;
        if(jitter==0&&!StreetCast){sides=Max(14,sides);rings=Max(9,rings);}
        var ring=new Vector3[sides+1];var next=new Vector3[sides+1];
        for(int j=0;j<=rings;j++){
            float lat=(j/(float)rings-.5f)*PI;
            for(int i=0;i<sides;i++){
                float lon=(i+.5f*(j%2))*2*PI/sides;
                float r=1+(jitter==0?0:Random.Range(-jitter,jitter));
                next[i]=new Vector3(x+w*Cos(lat)*Sin(lon)*r,y+h*Sin(lat)*r,z+l*Cos(lat)*Cos(lon)*r);
            }
            next[sides]=next[0];
            if(j>0)for(int i=0;i<sides;i++){
                Face(ring[i],ring[i+1],next[i+1],next[i+1],color,kind,glow);
                Face(ring[i],next[i+1],next[i],next[i],color,kind,glow);
            }
            (ring,next)=(next,ring);
        }
        Vector3 center=new(x,y,z);
        for(int i=first;i<pos.Count;i++){
            Vector3 v=pos[i]-center;
            norm[i]=new Vector3(v.x/(w*w),v.y/(h*h),v.z/(l*l)).normalized;
        }
    }
    // Build a continuous shell through successive horizontal rounded-rectangle sections.
    // z0 and z1 let the front glass rake further back than the rear glass.
    public void Loft(int color,int kind,params (float y,float width,float z0,float z1,float radius)[] levels)
        =>LoftStrip(color,kind,0,levels);
    // Keep a few intermediate vertices along the straight body panels. Without
    // them a mid-door impact would only be able to move an entire long face.
    public void LoftStrip(int color,int kind,int straight,params (float y,float width,float z0,float z1,float radius)[] levels){
        int steps=StreetCast?4:9,span=steps+straight,N=span*4;
        int first=pos.Count;
        for(int j=0;j<levels.Length;j++){
            var row=levels[j];float r=Min(row.radius,Min(row.width,(row.z1-row.z0)*.5f)*.999f);
            Vector3 Corner(int k,float u){
                float angle=.5f*PI*(k+u);
                float x=(k<2?1:-1)*(row.width-r)+Sin(angle)*r;
                float z=(k==0||k==3?row.z1-r:row.z0+r)+Cos(angle)*r;
                return new(x,row.y,z);
            }
            for(int i=0;i<N;i++){
                int k=i/span,along=i%span;
                var point=along<steps?Corner(k,along/(steps-1f)):
                    Vector3.Lerp(Corner(k,1),Corner((k+1)%4,0),(along-steps+1f)/(straight+1f));
                pos.Add(point);norm.Add(Vector3.zero);colors.Add(Ink(color));props.Add(new(kind,0));
            }
        }
        int last=pos.Count-N;
        for(int n=first;n<pos.Count;n++){
            int i=(n-first)%N,prev=n+(i==0?N-1:-1),next=n+(i==N-1?1-N:1);
            if(n>=first+N){
                indices.Add(n-N);indices.Add(next-N);indices.Add(next);
                indices.Add(n-N);indices.Add(next);indices.Add(n);
            }
            Vector3 tangent=(pos[n]-pos[prev]).normalized+(pos[next]-pos[n]).normalized;
            Vector3 up=n>=last?Vector3.zero:(pos[n+N]-pos[n]).normalized;
            up+=n<first+N?Vector3.zero:(pos[n]-pos[n-N]).normalized;
            norm[n]=Vector3.Cross(tangent,up).normalized;
            if(n<first+N&&i>0&&i<N-1){
                indices.Add(first);indices.Add(first+i+1);indices.Add(first+i);
                indices.Add(last);indices.Add(last+i);indices.Add(last+i+1);
            }
            if(n>=last)norm[n]=Vector3.Slerp(norm[n],Vector3.up,.65f);
        }
    }
    public void LeafCluster(Vector3 p,int color,float size,float glow){
        for(int i=0;i<17;i++){
            Vector3 mid=p+Random.insideUnitSphere*size*.53f;
            Vector3 dir=Random.onUnitSphere;
            Vector3 u=dir*size*Random.Range(.075f,.18f);
            Vector3 v=Vector3.Cross(dir,Random.onUnitSphere).normalized*size*.085f;
            if(Vector3.Cross(u,v).y<0)v=-v;
            Face(mid-u,mid-v,mid+u,mid+v,color,Leaf,glow);
        }
    }
    // A soft ellipse serves as contact shadow, light pool or halo.
    // Lamp quads expand in view space in Pools. UV magnitude encodes radius in metres.
    public void Halo(Vector3 center,float radius,int color){
        int n=pos.Count;
        for(int i=0;i<4;i++){
            pos.Add(center);norm.Add(Vector3.up);colors.Add(Ink(color,173));
            props.Add(new Vector2(i<2?-radius:radius,i==1||i==2?radius:-radius));
        }
        indices.Add(n);indices.Add(n+1);indices.Add(n+2);indices.Add(n);indices.Add(n+2);indices.Add(n+3);
    }
    public void Spot(float x,float y,float z,float w,float l,int color,float amount,bool vertical=false){
        int n=pos.Count;
        for(int i=0;i<4;i++){
            float a=i<2?-1:1,b=i==1||i==2?1:-1;
            pos.Add(new(x+a*w*.5f,y+(vertical?b*l*.36f:0),z+b*l*(vertical?.35f:.5f)));
            norm.Add(Vector3.up);colors.Add(Ink(color,(byte)(255*Clamp01(amount))));props.Add(new(a,b));
        }
        indices.Add(n);indices.Add(n+1);indices.Add(n+2);indices.Add(n);indices.Add(n+2);indices.Add(n+3);
    }
    public Transform Finish(string name,Transform parent=null,bool transparent=false,bool casts=true,bool readable=false){
        var mesh=new Mesh{name=name,indexFormat=pos.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
        mesh.SetVertices(pos);mesh.SetNormals(norm);mesh.SetColors(colors);mesh.SetUVs(0,props);
        if(roadPaintUv!=null)mesh.SetUVs(1,roadPaintUv);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateBounds();mesh.UploadMeshData(!readable);
        var go=new GameObject(name);go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=transparent?soft:solid;
        if(!casts||transparent)r.shadowCastingMode=ShadowCastingMode.Off;
        return go.transform;
    }
}
