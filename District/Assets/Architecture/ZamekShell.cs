using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector2;
using static UnityEngine.Mathf;
using static Forms;

public partial class District {
    static bool CastleShellRequested()=>Array.IndexOf(Environment.GetCommandLineArgs(),"-zamekShell")>=0;
    LODGroup castleShellView;
    // 33891034, Centre ZL01. The middle east projection is the
    // existing balcony footprint, not the wall or the roof fascia.
    static readonly V[] castleShellSurvey={
        new(455.4116f,218.1636f),new(490.829f,224.9078f),new(492.8759f,214.3042f),
        new(496.3046f,214.9567f),new(500.1106f,195.2059f),new(497.8189f,194.7692f),
        new(499.7501f,184.7389f),new(493.552f,183.5532f),new(493.694f,182.8497f),
        new(462.4706f,176.907f),new(461.0488f,184.2905f),new(459.7571f,184.0406f),
        new(459.1414f,187.2451f),new(460.6502f,187.5279f),new(459.6777f,192.6237f),
        new(455.4105f,191.8155f),new(453.3178f,202.677f),new(458.2132f,203.6052f)
    };
    static readonly V castleShellOrigin=new(498.2076f,205.0813f), shellU=new(.98193475f,.18921986f), shellT=new(.18921986f,-.98193475f);
    static readonly V[] castleCourtSurvey={
        new(-28.9957f,-10.3217f),new(-18.4151f,-10.2668f),new(-18.0183f,-4.6200f),
        new(-16.4156f,-4.5291f),new(-16.5656f,2.6697f),new(-18.0768f,2.5978f),
        new(-18.6513f,7.2243f),new(-29.6443f,6.6931f),new(-30.0711f,3.8684f),new(-29.9640f,-7.5074f)
    };
    static V ShellLocal(V p){var d=p-castleShellOrigin;return new V(V.Dot(d,shellU),V.Dot(d,shellT));}
    static V ShellWorld(V q)=>castleShellOrigin+q.x*shellU+q.y*shellT;
    static Vector3 ShellXYZ(V q,float h)=>P(ShellWorld(q),h);
    static float ShellGrade(V q){var p=ShellWorld(q);return Grade(p.x,p.y);}
    bool InstallCastleShell(V[] ring,float top,float floor){
        if(!CastleShellRequested()||Forms.solid==null||ring.Length!=castleShellSurvey.Length||
           !(Abs(top-9.9f)<.016f&&Abs(floor+8.18351f)<.016f))return false;
        for(int i=0;i<ring.Length;i++)if(!((ring[i]-castleShellSurvey[i]).sqrMagnitude<.000004f))return false;
        if(!(Abs(ShellGrade(new(-.01f,-8.7f))+7.638f)<.17f&&Abs(ShellGrade(new(-.01f,8.7f))+7.335f)<.17f))return false;
        var near=new CastleShellArtist(true);var far=new CastleShellArtist(false);
        near.Make(ring);far.Make(ring);
        if(near.Triangles>12500||far.Triangles>4000||near.Triangles<=far.Triangles){
            Debug.LogWarning($"ZÁMEK SHELL outside the local budget ({near.Triangles}/{far.Triangles}); original retained.");
            return false;
        }
        var root=new GameObject("Zlín / zámek / čtyři křídla").transform;
        root.position=P(castleShellOrigin);
        // Vertex positions are local to the root. RecalculateBounds is done
        // after both meshes are mounted, not for individual props or window rows.
        var n=near.Batch.Finish("Zámek • vstup a mansarda",root).GetComponent<MeshRenderer>();
        var f=far.Batch.Finish("Zámek • silueta a podloubí",root).GetComponent<MeshRenderer>();
        var lod=root.gameObject.AddComponent<LODGroup>();
        lod.fadeMode=LODFadeMode.None;
        lod.SetLODs(new[]{new LOD(.245f,new Renderer[]{n}),new LOD(0,new Renderer[]{f})});
        lod.RecalculateBounds();
        lod.size=21.4f; // Use the facade height, not width, to choose the useful viewing detail.
        if(ParkArtFlag("-zamekShellForceFar"))lod.ForceLOD(1);
        castleShellView=lod;
        Debug.Log($"ZÁMEK SHELL {near.Triangles} near / {far.Triangles} far tris; one active surface; courtyard is visual only.");
        return true;
    }

    sealed partial class CastleShellArtist{
        readonly bool close;
        public readonly Forms Batch=new();
        public int Triangles{get;private set;}
        const float Eave=6.36f,CourtEave=5.96f,Knee=9.14f,Ridge=11.46f,Parapet=-2.50f,Floor=-8.40f;
        const int Lime=0xe6ded0,White=0xf0e9da,Warm=0xceb997,Base=0xc0bdb3,
            Ash=0x545e5d,Steel=0x5e6f6b,Weath=0x6e8178,Glass=0x415055,Dark=0x343b3c;
        // Room-tone variation between the slopes, not a second seam grid.
        // CastleRoof is the matte, vertex-colour finish in District/Dusk.
        const int CastleRoof=28,Shingle=0x5c6e6a,Upper=0x8fa097,InnerUpper=0x84928b,InnerLower=0x596965;
        const float EaveSkinLift=.109f;
        public CastleShellArtist(bool near){close=near;}
        Vector3 Pos(V q,float h){var p=q.x*shellU+q.y*shellT;return new Vector3(p.x,h,p.y);}
        static Vector3 Nrm(V v)=>new(v.x*shellU.x+v.y*shellT.x,0,v.x*shellU.y+v.y*shellT.y);
        void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 n,int ink,int kind){
            var v=Vector3.Cross(b-a,c-a);
            if(v.sqrMagnitude<=1e-14f)return;
            if(Vector3.Dot(v,n)<0)(b,c)=(c,b);
            Batch.Triangle(a,b,c,ink,kind);Triangles++;
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 expected,int ink,int kind){
            Tri(a,b,c,expected,ink,kind);Tri(a,c,d,expected,ink,kind);
        }
        void Span(V a,V b,float bottom,float top,V n,int c,int k){
            if(top-bottom<=.003f||(b-a).sqrMagnitude<=1e-8f)return;
            Quad(Pos(a,bottom),Pos(b,bottom),Pos(b,top),Pos(a,top),Nrm(n),c,k);
        }
        void Plan(V a,V b,V c,V d,float y,int tint,int type,bool up=true)
            =>Quad(Pos(a,y),Pos(b,y),Pos(c,y),Pos(d,y),Vector3.up*(up?1:-1),tint,type);
        void Box(float x0,float v0,float x1,float v1,float low,float top,int ink,int kind,bool lid=true){
            if(x1<=x0||v1<=v0||top<=low)return;
            V a=new(x0,v0),b=new(x1,v0),c=new(x1,v1),d=new(x0,v1);
            Span(a,b,low,top,new V(0,-1),ink,kind);Span(b,c,low,top,new V(1,0),ink,kind);
            Span(c,d,low,top,new V(0,1),ink,kind);Span(d,a,low,top,new V(-1,0),ink,kind);
            if(lid){Plan(a,b,c,d,top,ink,kind);Plan(a,b,c,d,low,ink,kind,false);}
        }
        void RailRect(V a,V b,V n,float d,float low,float high,int ink,int k){
            if(high-low<=.003f)return;
            V c=b+n*d,e=a+n*d;
            Span(e,c,low,high,n,ink,k);
            if(!close)return;
            Plan(a,b,c,e,high,ink,k);
            // Narrow molded strips merge into the wall or adjoining band.
            // Close larger projected blocks still need both visible returns.
            if(d>=.12f){
                Span(a,e,low,high,(a-b).normalized,ink,k);
                Span(c,b,low,high,(b-a).normalized,ink,k);
                Plan(a,b,c,e,low,ink,k,false);
            }
        }
        void Cornice(V a,V b,V n,float h,bool court){
            // Closed lips, visible shadow reveal below on the game camera.
            RailRect(a,b,n,court?.065f:.12f,h-.28f,h-.12f,Warm,Stone);
            RailRect(a,b,n,court?.16f:.24f,h-.12f,h+.035f,White,Stone);
        }
        void RoofLip(V[] ring,float eave,bool court){
            // The dark drip edge and cap are one band adjoining the skin;
            // strips with loose ends used to overlap at these corners.
            int count=ring.Length;
            float facing=court?-1:1,depth=court?.15f:.21f;
            float low=eave+.035f,high=eave+.125f,skin=eave+EaveSkinLift;
            var along=new V[count];var normal=new V[count];
            var enter=new V[count];var exit=new V[count];
            for(int j=0;j<count;j++){
                along[j]=(ring[(j+1)%count]-ring[j]).normalized;
                normal[j]=facing*new V(along[j].y,-along[j].x);
            }
            for(int j=0;j<count;j++){
                int previous=(j+count-1)%count;
                V q=ring[j],p=along[previous],s=along[j];
                V n0=normal[previous],n1=normal[j];
                if(facing*(p.x*s.y-p.y*s.x)>0){
                    // Bevel the widening side, rather than extending a
                    // diagonal miter past the original roof silhouette.
                    enter[j]=q+depth*n0;exit[j]=q+depth*n1;
                    Tri(Pos(q,skin),Pos(enter[j],high),Pos(exit[j],high),Vector3.up,Ash,CastleRoof);
                    Span(enter[j],exit[j],low,high,(n0+n1).normalized,Ash,CastleRoof);
                }else{
                    // The pinching side shares its true offset intersection.
                    enter[j]=exit[j]=q+depth*(n0+n1)/(1+V.Dot(n0,n1));
                }
            }
            for(int j=0;j<count;j++){
                int k=(j+1)%count;V a=exit[j],b=enter[k];
                Span(a,b,low,high,normal[j],Ash,CastleRoof);
                Quad(Pos(ring[j],skin),Pos(ring[k],skin),Pos(b,high),Pos(a,high),Vector3.up,Ash,CastleRoof);
            }
        }
        void Columns(float face,float min,float width,float baseY,float deck,bool east){
            int count=east?6:4,side=close?12:6;
            for(int j=0;j<count;j++){
                float s=Lerp(min+.83f,min+width-.83f,j/(count-1f));
                Box(face-.315f,s-.38f,face+.315f,s+.38f,baseY,baseY+.19f,Base,Stone);
                Box(face-.26f,s-.29f,face+.26f,s+.29f,baseY+.19f,baseY+.29f,White,Stone);
                var radius=close?new[]{.26f,.202f,.206f,.163f,.25f,.245f}:new[]{.21f,.164f,.245f};
                var ys=close?new[]{baseY+.29f,baseY+.39f,baseY+.63f,deck-.43f,deck-.22f,deck-.08f}:
                    new[]{baseY+.29f,deck-.32f,deck-.08f};
                for(int l=1;l<ys.Length;l++)
                for(int g=0;g<side;g++){
                    float a=2*PI*g/side,b=2*PI*(g+1)/side;
                    V mid=new(face,s),u=new(Cos(a),Sin(a)),v=new(Cos(b),Sin(b));
                    Quad(Pos(mid+u*radius[l-1],ys[l-1]),Pos(mid+v*radius[l-1],ys[l-1]),
                         Pos(mid+v*radius[l],ys[l]),Pos(mid+u*radius[l],ys[l]),Nrm(u+v),Lime,Stone);
                }
                Box(face-.28f,s-.31f,face+.28f,s+.31f,deck-.12f,deck,White,Stone);
            }
        }
        void BalconyRail(float front,float back,float lo,float hi,float y,bool east){
            float d=east?-1:1;
            V a=new(front,lo),b=new(front,hi),c=new(back,hi),e=new(back,lo);
            void Belt(V x,V zr,V n){
                RailRect(x,zr,n,.093f,y+.02f,y+.13f,White,Stone);
                RailRect(x,zr,n,.103f,y+.81f,y+.927f,White,Stone);
                V axis=(zr-x).normalized;
                float length=D(x,zr);
                int number=Max(1,FloorToInt(length/(close?.68f:1.04f)));
                for(int j=0;j<number;j++){
                    var p=x+axis*(length*(j+.5f)/number)+n*.035f;
                    if(close)
                        RailRect(p-axis*.036f,p+axis*.036f,n,.056f,y+.125f,y+.82f,Lime,Stone);
                    else
                        Span(p-axis*.040f,p+axis*.040f,y+.125f,y+.82f,n,Lime,Stone);
                }
            }
            Belt(a,b,new(-d,0));
            Belt(b,c,new(0,1));Belt(e,a,new(0,-1));
        }
        void Balcony(bool east){
            float front=east?-.075f:-44.476f,back=east?-3.65f:-39.8f,
                lo=east?-9.88f:-5.94f,hi=east?9.88f:4.77f;
            float deck=east?Parapet:-2.17f;
            float left=Min(back, front),right=Max(back,front);
            float pillar=east?front-.38f:front+.36f;
            // Keep the steps inside the old, still non-enterable plot.
            float baseY=east?-7.035f:-7.47f;
            // Small visual entry deck limited to the old balcony footprint.
            // It does not expose a route or change the ground/collision data.
            Box(left+.035f,lo+.045f,right-.068f,hi-.045f,baseY-.22f,baseY-.004f,Base,Stone);
            for(int i=0;i<3;i++){
                float inset=i*.22f;
                Box(left+(east?0:inset),lo+i*.12f,right-(east?inset:0),hi-i*.12f,
                    baseY-.53f,baseY-.36f+i*.18f,i==0?Base:Lime,Stone);
            }
            Columns(pillar,lo,hi-lo,baseY,deck-.28f,east);
            Box(left,lo,right,hi,deck-.30f,deck-.09f,Warm,Stone);
            Box(left-.045f,lo-.08f,right+.045f,hi+.08f,deck-.09f,deck+.11f,White,Stone);
            Box(left+.035f,lo+.03f,right-.035f,hi-.03f,deck+.11f,deck+.152f,Base,Stone);
            BalconyRail(front+(east?-.13f:.13f),back,lo+.10f,hi-.10f,deck+.14f,east);
        }
        const int Frame=0x76664d;
        void Pocket(V a,V b,V n,float low,float top,int ink,float inset){
            V d=-n*inset,s=(b-a).normalized;
            if(!close){Span(a,b,low,top,n,ink,Window);return;}
            Span(a+d,b+d,low,top,n,ink,Window);
            Span(a,a+d,low,top,s,Base,Stone);
            Span(b+d,b,low,top,-s,Warm,Stone);
            Plan(a,b,b+d,a+d,low,Base,Stone);
            Plan(a,b,b+d,a+d,top,Base,Stone,false);
            if(!close)return;
            var z=(a+b)*.5f+d+n*.017f;
            Span(z-s*.035f,z+s*.035f,low+.02f,top-.026f,n,Frame,Metal);
            RailRect(a+d+n*.018f,b+d+n*.018f,n,.028f,Lerp(low,top,.60f),Lerp(low,top,.60f)+.048f,Frame,Metal);
        }
        void Arch(V a,V b,V n,float low,float spring,float top,float upper,int wall,int ink,bool door){
            V axis=(b-a).normalized;
            float w=D(a,b),depth=close?.21f:.083f;
            int steps=close?8:4;
            if(door){
                // The original route remains blocked. The closed leaf is set
                // within the ornamental head, not an advertised door portal.
                Pocket(a,b,n,low,spring,ink,depth);
                if(close)Span((a+b)*.5f-axis*.028f-n*(depth-.015f),(a+b)*.5f+axis*.028f-n*(depth-.015f),
                    low,spring,n,Frame,Metal);
            }else Pocket(a,b,n,low,spring,ink,depth);
            for(int j=0;j<steps;j++){
                float u0=j/(float)steps,u1=(j+1)/(float)steps;
                V q0=Lerp2(a,b,u0),q1=Lerp2(a,b,u1);
                float y0=spring+(top-spring)*Sqrt(Max(0,1-Pow(2*u0-1,2)));
                float y1=spring+(top-spring)*Sqrt(Max(0,1-Pow(2*u1-1,2)));
                Quad(Pos(q0,y0),Pos(q1,y1),Pos(q1,upper),Pos(q0,upper),Nrm(n),wall,Stone);
                var p0=q0-n*depth;var p1=q1-n*depth;
                Quad(Pos(p0,spring),Pos(p1,spring),Pos(p1,y1),Pos(p0,y0),Nrm(n),ink,Window);
                Quad(Pos(q0,y0),Pos(q1,y1),Pos(p1,y1),Pos(p0,y0),Vector3.down,Base,Stone);
                if(close){
                    var e=n*.027f;
                    Quad(Pos(q0+e,y0),Pos(q1+e,y1),Pos(q1+e,y1+.115f),Pos(q0+e,y0+.115f),Nrm(n),White,Stone);
                }
            }
        }
        static V Lerp2(V a,V b,float t)=>a+(b-a)*t;
        void Exterior(V a,V b,int zone){
            // 1 east main front, 2 west central two door bays; other walls
            // share the construction kit but not the same bay widths.
            var s=(b-a).normalized;float l=D(a,b);V n=new(s.y,-s.x);
            Span(a,b,Floor,-6.84f,n,Base,Stone);
            bool minor=l<3.0f;
            int count=minor?0:zone==1?5:zone==2?2:Max(1,RoundToInt(l/4.5f));
            float bay=count==0?l:l/count;
            int bands=3;
            V At(float u)=>a+s*u;
            for(int j=0;j<bands;j++){
                float h=j==0?-6.84f:j==1?-2.64f:2.08f;
                float high=j==2?Eave:j==1?2.08f:-2.64f;
                if(count==0){Span(a,b,h,high,n,Lime,Stone);continue;}
                bool door=j==0&&zone!=0;
                for(int k=0;k<count;k++){
                    float from=k*bay,to=(k+1)*bay;
                    bool principal=zone==1&&j==1&&k is 1 or 2;
                    bool recessedDoor=door&&(zone==2||k%2==0);
                    float w=recessedDoor?Min(2.06f,bay*.54f):principal?Min(1.48f,bay*.52f):
                        Min(j==0?1.04f:1.26f,bay*.43f);
                    float left=(from+to-w)*.5f,right=left+w;
                    V p=At(left),q=At(right);
                    float sill=recessedDoor?h+.07f:j==0?-5.99f:j==1?-1.90f:3.47f;
                    float top=recessedDoor?high-.48f:j==0?-3.88f:j==1?(principal?1.47f:1.05f):5.30f;
                    Span(At(from),p,h,high,n,Lime,Stone);Span(q,At(to),h,high,n,Lime,Stone);
                    Span(p,q,h,sill,n,Lime,Stone);
                    if(recessedDoor)
                        Arch(p,q,n,sill,top-.88f,top,high,Lime,Dark,true);
                    else{
                        Span(p,q,top,high,n,Lime,Stone);
                        Pocket(p,q,n,sill,top,principal?0x374449:Glass,close?.14f:.074f);
                        RailRect(p-s*.10f,q+s*.10f,n,close?.132f:.075f,sill-.099f,sill-.012f,White,Stone);
                        if(close){
                            RailRect(p-s*.085f,p+s*.01f,n,.069f,sill,top,White,Stone);
                            RailRect(q-s*.01f,q+s*.085f,n,.069f,sill,top,White,Stone);
                            RailRect(p-s*.103f,q+s*.103f,n,.093f,top,top+.138f,White,Stone);
                            if(j==1&&!principal&&zone!=1){
                                V m=(p+q)*.5f+n*.102f;
                                Tri(Pos(p-s*.14f+n*.102f,top+.14f),Pos(q+s*.14f+n*.102f,top+.14f),
                                    Pos(m,top+.35f),Nrm(n),Warm,Stone);
                            }
                        }
                    }
                    if(j>0&&(k>0||l>6.1f)){
                        var pi=At(from+(k==0?.21f:0));
                        var pj=At(from+(k==0?.56f:.38f));
                        RailRect(pi,pj,n,close?.097f:.043f,h+.02f,high-.12f,Warm,Stone);
                    }
                }
            }
            RailRect(a,b,n,.106f,-2.69f,-2.43f,Warm,Stone);
            Cornice(a,b,n,Eave,false);
        }
        void CourtWall(V a,V b){
            var s=(b-a).normalized;V n=new(-s.y,s.x);
            float l=D(a,b);int count=l<2.10f?0:Max(1,RoundToInt(l/2.98f));
            Span(a,b,-7.22f,-2.61f,n,White,Stone);
            if(count==0)Span(a,b,-2.61f,CourtEave,n,White,Stone);
            else for(int row=0;row<2;row++){
                float h=row==0?-2.61f:1.65f,high=row==0?1.65f:CourtEave;
                float w=l/count;
                if(!close&&row==0){Span(a,b,h,high,n,White,Stone);continue;}
                for(int j=0;j<count;j++){
                    var qa=a+s*(j*w);var qb=qa+s*w;
                    float cut=Min(.56f,w*.25f);V p=qa+s*cut,q=qb-s*cut;
                    float sill=h+.56f,head=high-.67f,spring=head-Min(.76f,D(p,q)*.44f);
                    Span(qa,p,h,high,n,White,Stone);Span(q,qb,h,high,n,White,Stone);
                    Span(p,q,h,sill,n,White,Stone);
                    // One arcade tier proved visible in the aerial; the
                    // lower visual wall has deliberately simpler recesses.
                    if(row==1)Arch(p,q,n,sill,spring,head,high,White,0x444843,false);
                    else{
                        Span(p,q,head,high,n,White,Stone);
                        Pocket(p,q,n,sill,head,0x555449,.14f);
                    }
                    RailRect(p,q,n,.05f,sill-.096f,sill,Ash,Stone);
                }
            }
            RailRect(a,b,n,.09f,1.58f,1.75f,Warm,Stone);
            Cornice(a,b,n,CourtEave,true);
        }
        sealed class FoldPath{
            public readonly V[] Points;
            public readonly float[] Knots;
            public FoldPath(V[] p){
                Points=p;Knots=new float[p.Length];
                for(int i=1;i<p.Length;i++)Knots[i]=Knots[i-1]+D(p[i-1],p[i]);
                float length=Knots[^1];
                for(int i=1;i<p.Length;i++)Knots[i]/=length;
            }
            public V At(float t){
                int j=1;while(j<Knots.Length-1&&t>Knots[j])j++;
                return Lerp2(Points[j-1],Points[j],InverseLerp(Knots[j-1],Knots[j],t));
            }
            public V Chord(float t)=>Lerp2(Points[0],Points[^1],t);
        }
        static readonly float[] hipY={Eave+EaveSkinLift,Knee,Ridge,Knee-.95f,CourtEave+EaveSkinLift};
        V SpanHip(FoldPath o,FoldPath i,int level,float t){
            V a=o.At(t),b=i.At(t),os=o.Chord(t),ins=i.Chord(t);
            return level switch{
                0=>a,1=>Lerp2(Lerp2(os,a,.72f),ins,.205f),
                2=>Lerp2(os,ins,.52f),
                3=>Lerp2(os,Lerp2(ins,b,.80f),.795f),
                _=>b
            };
        }
        void Roof(V[] outside,V[] inside){
            var o=new FoldPath(outside);var i=new FoldPath(inside);
            var cuts=new List<float>{0,1};
            foreach(float t in o.Knots)if(t>.0001f&&t<.9999f)cuts.Add(t);
            foreach(float t in i.Knots)if(t>.0001f&&t<.9999f)cuts.Add(t);
            cuts.Sort();
            Vector3 At(int n,float t)=>Pos(SpanHip(o,i,n,t),hipY[n]);
            for(int j=1;j<cuts.Count;j++){
                float a=cuts[j-1],b=cuts[j];
                if(b-a<1e-5f)continue;
                for(int k=0;k<4;k++){
                    int ink=k==0?Shingle:k==1?Upper:k==2?InnerUpper:InnerLower;
                    // Preserve the single skin across each fold. A flat
                    // ribbon above a bent hip crosses it, even with bias.
                    Quad(At(k,a),At(k,b),At(k+1,b),At(k+1,a),Vector3.up,ink,CastleRoof);
                }
            }
        }
        void Eyelet(float z){
            float x=-3.46f, h=8.18f;
            int steps=close?18:8;
            for(int i=0;i<steps;i++){
                float a=2*PI*i/steps,b=2*PI*(i+1)/steps;
                Vector3 At(float bx,float theta,float rx,float ry)=>
                    Pos(new V(bx,z+Cos(theta)*rx),h+Sin(theta)*ry);
                var n=Nrm(new(1,0));
                var p0=At(x,a,.64f,.575f);var p1=At(x,b,.64f,.575f);
                var q0=At(x-.03f,a,.423f,.389f);var q1=At(x-.03f,b,.423f,.389f);
                Quad(p0,p1,q1,q0,n,Weath,Metal);
                var back0=At(-5.46f,a,.66f,.50f);var back1=At(-5.46f,b,.66f,.50f);
                var direction=Vector3.up*(Sin(a)+Sin(b))+Nrm(new V(0,Cos(a)+Cos(b)));
                Quad(p0,p1,back1,back0,direction,Steel,Metal);
                Tri(At(x-.07f,a,.48f,.443f),At(x-.07f,b,.48f,.443f),Pos(new V(x-.07f,z),h),
                    n,Dark,Window);
            }
        }
        void Chimney(float x,float z,float b,float h,float w,float l){
            Box(x-w/2,z-l/2,x+w/2,z+l/2,b,b+h,0xd1caba,Stone);
            Box(x-w/2-.055f,z-l/2-.05f,x+w/2+.055f,z+l/2+.05f,b+h-.11f,b+h+.032f,White,Stone);
            if(close)Box(x-w*.27f,z-l*.29f,x+w*.27f,z+l*.29f,b+h+.031f,b+h+.052f,Dark,Metal);
        }
        public void Make(V[] ring){
            int mark=0;void Mark(string a){if(ParkArtFlag("-zamekShellMeshStats"))Debug.Log(a+"="+(Triangles-mark));mark=Triangles;}
            V[] r=new V[ring.Length];
            for(int s=0;s<r.Length;s++)r[s]=ShellLocal(ring[s]);
            // Replace the two projected balcony front outlines by their
            // actual wall under the roof, keeping the complete original
            // footprint in TownParcel's game authority.
            var main=new[]{r[0],r[1],r[2],r[5],r[6],r[7],r[8],r[9],r[10],r[13],r[14],r[17]};
            for(int i=0;i<main.Length;i++)Exterior(main[i],main[(i+1)%main.Length],i==2?1:i==10?2:0);
            Mark("Facades");var c=castleCourtSurvey;
            for(int i=0;i<c.Length;i++)CourtWall(c[i],c[(i+1)%c.Length]);
            V courtCentre=new(-23.45f,-1.28f);
            for(int i=0;i<c.Length;i++)Tri(Pos(courtCentre,-7.16f),Pos(c[i],-7.16f),Pos(c[(i+1)%c.Length],-7.16f),
                Vector3.up,0xa99f8d,Stone);
            Mark("Court");Roof(new[]{r[0],r[1]},new[]{c[0],c[1]});
            Roof(new[]{r[1],r[2],r[5],r[6]},new[]{c[1],c[2],c[3],c[4],c[5],c[6]});
            Roof(new[]{r[6],r[7],r[8],r[9]},new[]{c[6],c[7]});
            Roof(new[]{r[9],r[10],r[13],r[14],r[17],r[0]},new[]{c[7],c[8],c[9],c[0]});
            RoofLip(main,Eave,false);RoofLip(c,CourtEave,true);
            Mark("Roof");Balcony(true);Balcony(false);
            Eyelet(-2.01f);Eyelet(.57f);
            Chimney(-35.25f,-11.2f,9.43f,2.48f,.68f,.61f);
            Chimney(-34.8f,5.6f,9.55f,2.69f,.88f,.76f);
            Chimney(-24.4f,14.4f,9.95f,1.63f,.85f,.63f);
            Chimney(-21.0f,-15.7f,9.94f,1.84f,.81f,.71f);
            Chimney(-11.4f,-10.16f,10.36f,1.77f,.68f,.68f);
            Chimney(-10.74f,12.42f,10.09f,1.47f,.67f,.60f);Mark("Balconies/chimneys");
        }
    }

    void CastleShellFrames(){
        if(delay-->0)return;
        if(stage==0){
            bool expected=CastleShellRequested()&&!ParkArtFlag("-zamekShellFallbackProof");
            if(expected!=(castleShellView!=null)){
                CastleCanopyFailure("unexpected Zámek shell registration");return;
            }
            if(expected){
                var levels=castleShellView.GetLODs();
                if(levels.Length!=2||castleShellView.fadeMode!=LODFadeMode.None||castleShellView.size!=21.4f||
                   levels[0].renderers.Length!=1||levels[1].renderers.Length!=1||
                   levels[0].screenRelativeTransitionHeight!=.245f||levels[1].screenRelativeTransitionHeight!=0){
                    CastleCanopyFailure("Zámek shell LOD contract");return;
                }
            }
            if(!Solid(ShellWorld(new(-23.4f,-1.1f)),.28f)||!Solid(ShellWorld(new(-2f,0)),.28f)){
                CastleCanopyFailure("ornamental portico or visibly open courtyard became enterable");return;
            }
            if(castlePavingSurfaceProbes==0||castlePavingSurfaceError!=null){
                CastleCanopyFailure(castlePavingSurfaceError??"missing chart sample");return;
            }
            foreach(var p in new V[]{new(502.8404f,201.8149f),new(504.4141f,192.2629f),new(527.4359f,221.571f)}){
                if(Solid(p,.39f)){
                    CastleCanopyFailure("visual shell obstructed measured exterior walkway");return;
                }
            }
            CastleCanopyCamera(new V(518.8f,206.72f),271,false);
            Checkpoint("01-zamek-portikus-od-cesty");return;
        }
        if(stage==1){
            var p=new V(551f,192f);
            foot=focus=new V(537.8f,197.3f);velocity=V.zero;hideHud=true;
            Draw(2);
            var view=Ground(p,59f);
            var aim=Ground(new V(499.1f,204f),7.4f);
            cam.nearClipPlane=.075f;cam.fieldOfView=43;
            cam.transform.SetPositionAndRotation(view,Quaternion.LookRotation(aim-view,Vector3.up));
            Shader.SetGlobalFloat("_Lift",0);Shader.SetGlobalFloat("_Arch",0);
            Checkpoint("02-zamek-stresni-okruh");return;
        }
        Debug.Log("ROUTE PASS – unchanged Zámek obstacle and approaches, shell/LOD optional.");
        Application.Quit();
    }
}
