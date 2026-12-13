using UnityEngine;
using static UnityEngine.Mathf;

// Sewing and sculpting helpers. Author in millimetres, bake into the same coloured
// vertices as the rest of the rig. No extra renderer or update per hair/garment.
sealed partial class Forms {
    // Build one geometry tier per actor. Neither tier rebuilds while posing,
    // zooming or drawing dialogue. Street walkers use the lighter tier too.
    public bool StreetCast { get; }
    public Forms(bool streetCast=false){StreetCast=streetCast;}

    // Reshape soft costume geometry without affecting any animated pivot.
    public void StretchCast(Vector3 scale){
        for(int i=0;i<pos.Count;i++){
            Vector3 p=pos[i],n=norm[i];
            pos[i]=new(p.x*scale.x,p.y*scale.y,p.z*scale.z);
            norm[i]=new Vector3(n.x/scale.x,n.y/scale.y,n.z/scale.z).normalized;
        }
    }

    public void CastGrid(int kind,int columns,int rows,System.Func<int,int,Vector3> at,
            System.Func<int,int,int> pigment,bool wrap=false,bool reverse=false,bool resample=true){
        int sourceColumns=columns,sourceRows=rows;
        if(StreetCast&&resample){
            columns=Max(Min(6,columns),(columns+1)/2);
            rows=Max(Min(5,rows),(rows+1)/2);
        }
        int start=pos.Count,stride=wrap?columns:columns+1;
        for(int j=0;j<=rows;j++)for(int i=0;i<stride;i++){
            // Keep authored sample coordinates, seam closure and boundary points.
            // Grid producers that carry a swept frame reinitialise it at x=0.
            int x=columns==sourceColumns?i:i*sourceColumns/columns;
            int y=rows==sourceRows?j:j*sourceRows/rows;
            pos.Add(at(x,y)*.001f);
            colors.Add(Ink(pigment(x,y)));
            props.Add(new(kind,0));
        }
        for(int j=0;j<=rows;j++)for(int i=0;i<stride;i++){
            int n=start+j*stride+i;
            int left=i>0?n-1:wrap?n+stride-1:n;
            int right=i+1<stride?n+1:wrap?n-stride+1:n;
            var across=pos[right]-pos[left];
            var along=pos[j==rows?n:n+stride]-pos[j==0?n:n-stride];
            var v=Vector3.Cross(across,along);
            float area=v.magnitude;
            norm.Add(area>1e-12f?v*((reverse?-1:1)/area):Vector3.up);
            if(j==rows||right==n)continue;
            int a=reverse?right:n,b=reverse?n:right;
            indices.Add(a);indices.Add(b);indices.Add(b+stride);
            indices.Add(a);indices.Add(b+stride);indices.Add(a+stride);
        }
    }

    // Closed cross-sections swept along a quadratic: locks, eyelids, hems, piping.
    public void Stroke(int colour,int kind,float width,float depth,Vector3 a,Vector3 mid,Vector3 b,
            float end=.08f,float root=.3f,Vector3 normal=default,int segments=6){
        if(normal.magnitude<.01f)normal=Vector3.forward;
        int sides=StreetCast?6:8;
        Vector3 center=default,u=default,v=default;
        Vector3 At(int i,int j){
            if(i==0){
                float t=j/(float)segments;
                var p=Vector3.Lerp(a,mid,t);
                var q=Vector3.Lerp(mid,b,t);
                center=Vector3.Lerp(p,q,t);
                var axis=(q-p).normalized;
                var side=Vector3.Cross(axis,normal);
                if(side.magnitude<.001f)side=Vector3.Cross(axis,Vector3.right);
                side=side.normalized;
                float r=Lerp(root,end,t)+(1-(root+end)*.5f)*Sin(t*PI);
                u=side*(width*r);
                v=Vector3.Cross(axis,side)*(depth*r);
            }
            float angle=i*(2*PI/sides);
            return center+u*Cos(angle)+v*Sin(angle);
        }
        CastGrid(kind,sides,segments,At,(_,_)=>colour,true);
    }

    // Thin cloth seen from both sides at a fold. Alternate left/right edge points.
    public void Piece(int colour,int kind,params Vector3[] edges){
        Vector3 At(int i,int j)=>edges[2*j+i];
        int rows=edges.Length/2-1;
        CastGrid(kind,1,rows,At,(_,_)=>colour);
        CastGrid(kind,1,rows,At,(_,_)=>colour,false,true);
    }
}
