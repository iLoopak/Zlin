using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static void GhFace(Forms g,Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color,int kind){
        g.Triangle(a,b,c,color,kind);g.Triangle(a,c,d,color,kind);
    }
    void BuildGahurovaPassage(){
        var g=new Forms();
        bool renewed=!GhFabricReference;
        const int teal=0x32616a,cream=0xe6daba,metal=0xa9b8b4,cement=0x9a958c;
        const float stairLeft=397.41f-1.4f,stairRight=397.41f+1.4f;
        V Edge(float x,float side)=>new(x,GhAxis(x)+side);
        Vector3 Floor(float x,float side,float up=.1f)=>P(Edge(x,side),GhFloor(x)+up);
        // The level landing takes the same finish as the steps, the covered
        // lane keeps its surveyed asphalt. No surface at street height over
        // either open entry well.
        void Band(float a,float b,float lo,float hi,float h,int color,int material){
            GhFace(g,Floor(a,lo,h),Floor(a,hi,h),Floor(b,hi,h),Floor(b,lo,h),color,material);
        }
        foreach(var (a,b) in new[]{(372f,GhWest),(GhWest,GhEast),(GhEast,400f)}){
            bool under=a==GhWest;
            if(renewed)GhLandingSurface(g,a,b,under,b==GhWest);
            else Band(a,b,-GhWidth,GhWidth,.1f,under?0x716e69:0xbbafa0,under?Road:Stone);
            foreach(int s in new[]{-1,1}){
                float off=s*GhWidth;
                // A contrasting plinth, porcelain course and exposed
                // concrete wing walls, opened at the stair T junction.
                void Wall(float x,float y){
                    if(under&&renewed){GhCoveredWall(g,x,y,off);return;}
                    if(s==1)(x,y)=(y,x);
                    Vector3 Top(float u)=>under?P(Edge(u,off),-8.28f):Ground(Edge(u,off),.26f);
                    Vector3 L(float u,float h)=>Floor(u,off,h);
                    var t=Top(x);var v=Top(y);
                    if(!under){
                        t.y=Max(t.y,GhFloor(x)+.37f);v.y=Max(v.y,GhFloor(y)+.37f);
                        if(renewed)GhOutsideWall(g,x,y,off,t,v);
                        else{
                            GhFace(g,L(x,.08f),L(y,.08f),v,t,cement,Stone);
                            g.Rod(t,v,.068f,cement,0,6);
                        }
                        return;
                    }
                    GhFace(g,L(x,.08f),L(y,.08f),L(y,.46f),L(x,.46f),0x6a6d69,Stone);
                    GhFace(g,L(x,.46f),L(y,.46f),L(y,1.43f),L(x,1.43f),cream,Tile);
                    GhFace(g,L(x,1.43f),L(y,1.43f),L(y,1.73f),L(x,1.73f),teal,Tile);
                    GhFace(g,L(x,1.73f),L(y,1.73f),v,t,0xc0bbb0,Stone);
                    float d=s*1.14f;
                    Band(a,b,d-.055f,d+.055f,.112f,0xe2c186,Paint);
                }
                if(s==-1&&a==GhEast){Wall(a,stairLeft);Wall(stairRight,b);}
                else if(a==GhEast){Wall(a,396);Wall(396,400);}
                else Wall(a,b);
            }
        }
        if(renewed){
            GhStationFlags(g);
            GhStationShoulders(g);
            GhEastBank(g);
            GhFormerShop(g,GhWest+2.10f,1,true);
            GhFormerShop(g,GhWest+2.72f,-1,false);
        }
        // Short roof return to the west crest. The upper survey remains
        // continuous from x=376 across both footways and the arterial.
        Vector3 Crest(float x,float z)=>x==376?Ground(new(x,z)):new(x,-7.59f,z);
        foreach(int s in new[]{-1,1}){
            float wa=GhAxis(GhWest)+s*GhWidth,wb=GhAxis(376)+s*GhWidth;
            float a=s<0?wa:264,b=s<0?264:wa,c=s<0?wb:264,d=s<0?264:wb;
            GhFace(g,Crest(GhWest,a),Crest(GhWest,b),Crest(376,d),Crest(376,c),cement,Stone);
            var p=Crest(GhWest,wa);var q=Crest(376,wb);
            if(s==-1)(p,q)=(q,p);
            // Outside of the wing faces the exposed bank, inside faces
            // the stair hall. Keep both faces down to the physical apron.
            GhFace(g,q,p,new(p.x,-11.09f,p.z),new(q.x,-11.09f,q.z),cement,Stone);
        }
        GhFace(g,P(Edge(GhWest,-GhWidth),-8.32f),P(Edge(GhEast,-GhWidth),-8.32f),
            P(Edge(GhEast,GhWidth),-8.32f),P(Edge(GhWest,GhWidth),-8.32f),0xb3ada1,Stone);
        foreach(float x in new[]{GhWest,GhEast}){
            if(renewed){GhPortalFabric(g,x,x==GhWest);continue;}
            float z=GhAxis(x),sgn=x==GhWest?-1:1;
            g.Box(x,-7.97f,z,.32f,.74f,3.54f,cement,Stone);
            g.Box(x+sgn*.17f,-7.91f,z,.04f,.33f,3.22f,teal,Metal);
            for(int s=-1;s<=1;s+=2){
                float h=GhFloor(x);
                g.Box(x,(h-8.07f)/2,z+s*1.52f,.42f,-8.07f-h,.32f,0xc7c0b1,Stone);
                g.Box(x+sgn*.22f,h+1.83f,z+s*1.52f,.04f,.78f,.11f,0xffdc90,Metal,.56f);
            }
            // Cross drains in front of both portals, not in the asphalt above.
            float q=x+sgn*.54f;
            Band(q-.10f,q+.10f,-1.34f,1.34f,.117f,0x444745,Metal);
            for(float w=-1.31f;w<=1.31f;w+=.11f)
                g.Box(q,GhFloor(q)+.126f,GhAxis(q)+w,.19f,.017f,.045f,metal,Metal,0,-4.93f);
        }
        for(int i=0;i<5;i++){
            float x=Lerp(GhWest,GhEast,(i+.5f)/5);
            for(int s=-1;s<=1;s+=2){
                float z=GhAxis(x)+s*1.31f;
                g.Box(x,-9.08f,z,1.44f,.14f,.22f,renewed?0x676f61:teal,Metal,0,-4.93f);
                g.Box(x,-9.04f,z-s*.07f,1.22f,.09f,.14f,renewed&&i>=3?0xefead0:0xffebbc,Metal,.79f,-4.93f);
                if(renewed)for(int j=-1;j<=1;j+=2)
                    g.Box(x+j*.57f,-9.083f,z-s*.076f,.028f,.098f,.155f,0x899083,Metal,0,-4.93f);
            }
        }
        // Two flights, one landing. Both collision and visible edges use
        // the same 26 surveyed risers, no independent collision ramp.
        V Side(float z,float dx)=>new(GhStair(z)+dx,z);
        for(int i=0;i<2*GhFlight;i++){
            float a=GhStepZ(i),b=GhStepZ(i+1),h=GhStepY(i)+.1f,k=GhStepY(i+1)+.1f;
            Vector3 Corner(float z,float x,float y)=>P(Side(z,x),y);
            GhFace(g,Corner(a,-1.4f,h),Corner(b,-1.4f,h),Corner(b,1.4f,h),Corner(a,1.4f,h),renewed?(i==13?0xc1bba8:i<8?0xb4afa0:0xa7a496):0xc7bdac,renewed?0:Stone);
            GhFace(g,Corner(b,-1.4f,h),Corner(b,-1.4f,k),Corner(b,1.4f,k),Corner(b,1.4f,h),renewed&&i==13?0x948f82:0x817c76,Stone);
            bool warning=i%GhFlight==0||i%GhFlight==GhFlight-1;
            g.Box(GhStair(b),h+.005f,b-.028f,2.77f,.013f,.055f,warning?(renewed?0xcaab74:0xecaf53):0x877e71,Metal);
            for(int s=-1;s<=1;s+=2){
                float offset=s*1.4f;
                var m=Ground(Side(a,offset),.27f);var n=Ground(Side(b,offset),.27f);
                m.y=Max(m.y,h+.2f);n.y=Max(n.y,k+.2f);
                var p=Corner(a,offset,h-.17f);var q=Corner(b,offset,k-.17f);
                if(s<0)GhFace(g,p,m,n,q,cement,Stone);
                else GhFace(g,q,n,m,p,cement,Stone);
                g.Rod(m,n,.055f,renewed?GhCast:teal,0,6);
                float r=s*1.25f;
                var u=Corner(a,r,h+1f);var v=Corner(b,r,k+1f);
                g.Rod(u,v,.038f,metal,0,8);
                if(i%4==0||i==13)g.Rod(Corner(a,r,h),u,.041f,renewed?0x827b6e:teal,0,6);
                if(i==25)g.Rod(Corner(b,r,k),v,.041f,renewed?0x827b6e:teal,0,6);
            }
        }
        void Fence(float x,float a,float b){
            Block(x,(a+b)*.5f,.14f,b-a);
            if(renewed){GhPicketRail(g,x,a,b,x==376);return;}
            V q=new(x,a);
            for(int i=0;i<=6;i++){
                V p=new(x,Lerp(a,b,i/6f));
                g.Rod(Ground(p),Ground(p,1.19f),.055f,teal,0,6);
                if(i>0){
                    g.Rod(Ground(q,1.18f),Ground(p,1.18f),.052f,teal);
                    for(int j=0;j<3;j++)g.Rod(Ground(q,.43f+j*.23f),Ground(p,.43f+j*.23f),.024f,metal,0,6);
                }
                q=p;
            }
        }
        Fence(376,258.35f,269.15f);Fence(395.03f,259.4f,269.5f);
        g.Finish("Gahurova • podchod k nádraží");
    }
}
