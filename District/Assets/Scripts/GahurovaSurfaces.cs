using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly bool GhFabricReference=UseGhFabricReference();
    static bool UseGhFabricReference(){
        var args=Environment.GetCommandLineArgs();
        return Array.IndexOf(args,"-streetTest")>=0&&Array.IndexOf(args,"-gahurovaCheck")>=0
            &&Array.IndexOf(args,"-gahurovaFabricBase")>=0;
    }
    const int GhCast=0xa7a294,GhRepair=0xbcb8a8,GhSkirt=0x6d7167,GhZinc=0x929895,GhKiln=0x9b694c;
    const float GhBoreYaw=-4.93f;
    static V GhEdge(float x,float s)=>new(x,GhAxis(x)+s);
    static Vector3 GhFinishPoint(float x,float s,float height)=>P(GhEdge(x,s),GhFloor(x)+height);
    static void GhFinishBand(Forms g,float a,float b,float lo,float hi,float h,int ink,int material=0){
        GhFace(g,GhFinishPoint(a,lo,h),GhFinishPoint(a,hi,h),
            GhFinishPoint(b,hi,h),GhFinishPoint(b,lo,h),ink,material);
    }
    static void GhLowerPanel(Forms g,float a,float b,float s,float lo,float hi,int ink,int material=0){
        if(s>0)(a,b)=(b,a);
        GhFace(g,GhFinishPoint(a,s,lo),GhFinishPoint(b,s,lo),GhFinishPoint(b,s,hi),GhFinishPoint(a,s,hi),ink,material);
    }

    // From the station's broad square flags down to the actual covered
    // asphalt. Both landings re-use the same height as the walk test.
    static void GhStationFlags(Forms g){
        const float at=367.25f,entry=372f;
        const float outerLow=261.23f,outerHigh=263.71f;
        for(int i=0;i<8;i++){
            float a=Lerp(at,entry,i/8f),b=Lerp(at,entry,(i+1f)/8f);
            // The fan follows the existing paving, not the planted island.
            float Outer(float x,float s)=>Lerp(s<0?outerLow:outerHigh,GhAxis(entry)+s*GhWidth,Ramp(369.25f,entry,x));
            V Q(float x,float u)=>new(x,Lerp(Outer(x,-1),Outer(x,1),u));
            void Quad(float x,float end,float u,float v,int col){
                GhDrapedPanel(g,Q(x,u),Q(x,v),Q(end,v),Q(end,u),col,true);
            }
            for(int j=0;j<5;j++){
                float s=j*.2f,t=(j+1)*.2f;
                int col=(i==4&&(j==1||j==2))?0xb5b0a5:(i+j*3)%11==1?0x9c998f:(i+j*2)%7==3?0xa9a59b:0xafaa9e;
                // The four faces per joint meet at identical edges.
                Quad(a,b-.013f,s,t-.0046f,col);
                Quad(a,b-.013f,t-.0046f,t,0x84837b);
                Quad(b-.013f,b,s,t,0x85847b);
            }
        }
        // Iron service access, flush inside the station forecourt.
        V lid=new(370.74f,263.43f);
        void Circle(float r,float h,int color){
            var p=Ground(lid,h);
            for(int k=0;k<14;k++){
                float a=2*PI*k/14,b=2*PI*(k+1)/14;
                g.Triangle(p,Ground(lid+r*new V(Cos(b),Sin(b)),h),Ground(lid+r*new V(Cos(a),Sin(a)),h),color,Metal);
            }
        }
        Circle(.287f,.111f,0x655f57);
        Circle(.256f,.114f,0x8c8172);
    }

    static void GhLandingSurface(Forms g,float a,float b,bool covered,bool west){
        // Physical wet area at the drains only. No yellow paint guiding
        // players as if this were a road, and no cobbles inside the bore.
        if(covered){
            float[] edges={-GhWidth,-1.298f,-1.267f,-1.15f,1.15f,1.267f,1.298f,GhWidth};
            float[] courses={a,a+.9f,a+3.9f,b-4.1f,b-.94f,b};
            for(int i=1;i<courses.Length;i++)for(int j=1;j<edges.Length;j++){
                bool middle=j is 3 or 4 or 5;
                int ink=j switch{1 or 7=>0x77766a,2 or 6=>0x4c5049,3 or 5=>0x6d6c61,_=>i is 1 or 5?0x73706a:0x716f68};
                GhFinishBand(g,courses[i-1],courses[i],edges[j-1],edges[j],.1f,ink,middle?Road:0);
            }
            return;
        }
        int nx=Max(1,CeilToInt((b-a)/(west?.61f:1.24f)));
        for(int i=0;i<nx;i++){
            float x=Lerp(a,b,i/(float)nx),h=Lerp(a,b,(i+1f)/nx);
            for(int j=0;j<5;j++){
                float lo=Lerp(-GhWidth,GhWidth,j/5f),hi=Lerp(-GhWidth,GhWidth,(j+1f)/5f);
                int ink=west?(i*3+j)%7==0?0x9d9a8f:0xafaa9e:
                    j==0||j==4?0x928e84:(i==2?0xa29d90:0xaaa69a);
                GhFinishBand(g,x,h-.013f,lo,hi-.013f,.1f,ink);
                GhFinishBand(g,h-.013f,h,lo,hi,.1f,west?0x85847b:0x716f66);
                GhFinishBand(g,x,h-.013f,hi-.013f,hi,.1f,west?0x84837b:0x857f73);
            }
        }
    }

    static void GhOutsideWall(Forms g,float a,float b,float s,Vector3 c,Vector3 d){
        // Board-formed retaining face. Preserve the terrain-driven crest
        // rather than adding a panel jutting into the walk or a fake ramp.
        int n=Max(1,CeilToInt(Abs(b-a)/1.44f));
        for(int i=0;i<n;i++){
            float f=i/(float)n,h=(i+1f)/n;
            float x=Lerp(a,b,f),y=Lerp(a,b,h);
            var u=Vector3.Lerp(c,d,f);var v=Vector3.Lerp(c,d,h);
            var low=GhFinishPoint(x,s,.08f);var next=GhFinishPoint(y,s,.08f);
            var shoe=Vector3.Lerp(low,u,.24f);var sill=Vector3.Lerp(next,v,.24f);
            GhFace(g,low,next,sill,shoe,GhSkirt,0);
            bool replaced=x>396.7f&&x<398.4f&&s>0;
            GhFace(g,shoe,sill,v,u,replaced?GhRepair:(i%4==0?0xa29b8c:GhCast),Stone);
            float j=1-.013f/Max(.014f,Abs(y-x));var w=Vector3.Lerp(sill,shoe,1-j);
            var t=Vector3.Lerp(v,u,1-j);
            float dZ=-Sign(s)*.003f;
            GhFace(g,new(w.x,w.y,w.z+dZ),new(sill.x,sill.y,sill.z+dZ),
                new(v.x,v.y,v.z+dZ),new(t.x,t.y,t.z+dZ),0x837f73,0);
        }
        g.Rod(c,d,.037f,0xa7a397,0,6);
    }

    static void GhCoveredWall(Forms g,float a,float b,float s){
        // Three matte, coherent strata: damp at the asphalt edge, painted
        // masonry, a raw cast band below the soffit. One replacement
        // pour is brighter towards the newer eastern repair.
        for(int i=0;i<14;i++){
            float lo=Lerp(a,b,i/14f),hi=Lerp(a,b,(i+1f)/14f),u=s>0?hi:lo,v=s>0?lo:hi;
            GhLowerPanel(g,lo,hi,s,.08f,.365f,i==0||i==13?0x686b62:GhSkirt);
            int ink=i==10&&s>0?0xbbb9a9:(i>10?0xb1b1a3:i<4?0xaea698:0xb8b1a1);
            GhLowerPanel(g,lo,hi,s,.365f,1.93f,ink);
            var uTop=P(GhEdge(u,s),-8.28f);var vTop=P(GhEdge(v,s),-8.28f);
            GhFace(g,GhFinishPoint(u,s,1.93f),GhFinishPoint(v,s,1.93f),vTop,uTop,
                i>10?0xa9aa9f:GhCast,Stone);
            GhLowerPanel(g,hi-.018f,hi,s-Sign(s)*.003f,.372f,2.27f,i>10?0x989d91:0x99917e);
        }
        // A thin wall conduit belongs by the lighting, never in the walking
        // or sight line. Clips are only on the wall face outside the shell.
        float off=s*(GhWidth-.018f);
        g.Rod(P(GhEdge(a+.36f,off),-8.91f),P(GhEdge(b-.36f,off),-8.91f),.017f,0x7d8174,0,5);
    }

    // Western bays are blind cladding inside the existing cut, not new
    // accessible rooms or mesh collision changes. No actual shop brand.
    static void GhFormerShop(Forms g,float x,int s,bool shutter){
        const float length=2.40f;
        float z=GhAxis(x)+s*(GhWidth-.018f),floor=GhFloor(x);
        void Panel(float u,float h,float w,float y,int k,float relief=.038f,float face=0,int tag=0){
            g.Box(x+u,floor+h,z-s*(face-.01f)+u*.08627f,w,y,relief,k,tag,0,GhBoreYaw);
        }
        Panel(0,1.38f,length,2.01f,0x777063,.065f);
        Panel(0,1.50f,length-.176f,1.61f,shutter?0x99998e:0xd9d3bb,.075f,.024f);
        Panel(0,.468f,length-.064f,.205f,0x856c54,.072f,.031f);
        Panel(0,2.496f,length+.035f,.221f,0xbc8a68,.063f,.020f);
        Panel(0,2.381f,length+.026f,.034f,0x6e6759,.09f,.046f);
        foreach(int sign in new[]{-1,1})
            Panel(sign*(length*.5f-.072f),1.416f,.078f,1.901f,0xc0ad8e,.082f,.044f);
        if(shutter){
            for(int i=0;i<16;i++){
                float h=.733f+i*.096f;
                Panel(0,h,length-.232f,.018f,i%5==1?0x7b8175:0x858980,.024f,.063f,Metal);
            }
            Panel(.32f,.987f,.205f,.021f,0x6a6b60,.043f,.07f,Metal);
        }else{
            Panel(-.36f,1.476f,1.07f,1.098f,0xc8c5ac,.036f,.065f);
            Panel(.702f,1.68f,.522f,1.17f,0x929889,.050f,.063f);
            Panel(.698f,1.689f,.385f,.974f,0x3e4b46,.026f,.093f);
            Panel(-.129f,1.641f,.54f,.548f,0xc6af78,.011f,.100f);
            Panel(-.133f,1.661f,.488f,.462f,0xe2d6af,.015f,.110f);
            for(int i=0;i<4;i++)Panel(-.14f,1.775f-i*.068f,.365f-i*.038f,.012f,0x7a7760,.008f,.13f);
        }
    }

    static void GhPortalFabric(Forms g,float x,bool west){
        float z=GhAxis(x),sgn=west?-1:1,baseY=GhFloor(x);
        float front=x+sgn*.166f;
        g.Box(x,-7.969f,z,.32f,.742f,3.54f,west?GhCast:0x999c90,Stone);
        g.Box(front,-7.681f,z,.047f,.101f,3.63f,west?GhRepair:0xaeb0a4,Stone);
        g.Box(front+sgn*.012f,-8.245f,z,.064f,.039f,3.56f,0x625e54);
        if(west){
            for(int i=-2;i<=2;i++)
                g.Box(front+sgn*.025f,-7.968f,z+i*.638f,.014f,.459f,.016f,0x867f70);
            g.Box(front+sgn*.025f,-7.924f,z-.875f,.016f,.318f,.449f,0xb7af9a);
        }else{
            // Different repair stock in the east-facing seam. Not a
            // copy of the painting on the real structure.
            g.Box(front+sgn*.015f,-7.96f,z+.586f,.018f,.422f,1.18f,0x888d80);
            g.Box(front+sgn*.026f,-7.936f,z-.336f,.016f,.352f,.58f,0xa8a694);
        }
        foreach(int s in new[]{-1,1}){
            float column=z+s*1.52f;
            g.Box(x,(baseY-8.07f)/2,column,.42f,-8.07f-baseY,.32f,west?0xb7ab98:0xa7a594,Stone);
            g.Box(x+sgn*.214f,baseY+.30f,column,.024f,.47f,.276f,0x6b6c61);
            if(west){
                for(int i=0;i<7;i++)
                    g.Box(x+sgn*.221f,baseY+.70f+i*.181f,column,.025f,.164f,.247f,i==2?0xa47759:GhKiln);
            }
            float lampY=baseY+2.25f;
            g.Box(x+sgn*.24f,lampY,column,.087f,.223f,.136f,0x535b51,Metal);
            g.Box(x+sgn*.29f,lampY,column,.025f,.145f,.086f,west?0xffd497:0xe9e9c7,0,.57f);
        }
        float q=x+sgn*.54f;
        GhFinishBand(g,q-.104f,q+.104f,-1.34f,1.34f,.110f,0x4c4a43,Metal);
        GhFinishBand(g,q-.107f,q-.083f,-1.34f,1.34f,.114f,0x8e8374,Metal);
        GhFinishBand(g,q+.083f,q+.107f,-1.34f,1.34f,.114f,0x8e8374,Metal);
        for(int i=0;i<23;i++){
            float s=-1.31f+i*.119f;
            GhFinishBand(g,q-.083f,q+.083f,s,Min(s+.033f,1.34f),.118f,0x95978b,Metal);
        }
    }

    static void GhDrapedPanel(Forms g,V a,V b,V c,V d,int color,bool lowerFlag=false){
        // Clip each planar overlay to the same 4 m terrain diagonals as
        // Survey. No tessellation seam across the steep abutment slope.
        static List<V> Clip(List<V> ring,Func<V,float> test){
            var draw=new List<V>(8);
            if(ring.Count==0)return draw;
            V p=ring[^1];float old=test(p);
            foreach(V q in ring){
                float next=test(q);
                if((old>=0)!=(next>=0))draw.Add(V.Lerp(p,q,old/(old-next)));
                if(next>=0)draw.Add(q);
                p=q;old=next;
            }
            return draw;
        }
        Vector3 Seat(V p)=>Ground(p,lowerFlag?.108f-.006f*Ramp(371.56f,372f,p.x):.111f);
        var shape=new List<V>{a,b,c,d};
        int x0=FloorToInt(Min(Min(a.x,b.x),Min(c.x,d.x))/4)*4;
        int x1=CeilToInt(Max(Max(a.x,b.x),Max(c.x,d.x))/4)*4;
        int z0=FloorToInt(Min(Min(a.y,b.y),Min(c.y,d.y))/4)*4;
        int z1=CeilToInt(Max(Max(a.y,b.y),Max(c.y,d.y))/4)*4;
        for(int x=x0;x<x1;x+=4)for(int z=z0;z<z1;z+=4){
            var quad=Clip(Clip(Clip(Clip(shape,p=>p.x-x),p=>x+4-p.x),p=>p.y-z),p=>z+4-p.y);
            foreach(int k in new[]{-1,1}){
                var tris=Clip(quad,p=>k*(x+z+4-p.x-p.y));
                for(int n=2;n<tris.Count;n++){
                    var e=tris[n-1]-tris[0];var f=tris[n]-tris[0];
                    if(Abs(e.x*f.y-e.y*f.x)<1e-6f)continue;
                    g.Triangle(Seat(tris[0]),Seat(tris[n-1]),Seat(tris[n]),color,0);
                }
            }
        }
    }

    static void GhStationShoulders(Forms g){
        // Read as one abutment from below and two sloping wings from
        // above. These panels dress the existing bank, not a new wall
        // that would require blocking the walk over the top.
        float[] x={372.48f,373.18f,374.26f,375.43f,376f};
        float[] w={2.75f,3.67f,4.33f,4.64f,4.7f};
        foreach(int s in new[]{-1,1})for(int i=1;i<x.Length;i++){
            float a=x[i-1],b=x[i],h=b-.024f;
            float mid=Lerp(w[i-1],w[i],(h-a)/(b-a));
            void Panel(float left,float right,float lo,float hi,int color){
                V aa=GhEdge(left,s*1.508f),bb=GhEdge(left,s*lo),cc=GhEdge(right,s*hi),dd=GhEdge(right,s*1.508f);
                if(s<0)GhDrapedPanel(g,bb,aa,dd,cc,color);
                else GhDrapedPanel(g,aa,bb,cc,dd,color);
            }
            Panel(a,h,w[i-1],mid,i==1?0x9a9585:i==3&&s<0?0xb7af9a:GhCast);
            Panel(h,b,mid,w[i],0x827d70);
        }
    }

    static void GhEastBank(Forms g){
        // Brambles on the existing bank and nothing in the path. Separate
        // sparse stems, not turf polygons or a procedural field of weeds.
        foreach(var (center,size) in new (V,float)[]{
            (new(396.09f,267.13f),.58f),(new(397.42f,267.18f),.48f),
            (new(399.70f,266.96f),.60f),(new(401.05f,267.11f),.51f),
            (new(402f,262f),.45f),(new(400.8f,262.55f),.42f)}){
            Vector3 foot=Ground(center);
            for(int i=0;i<6;i++){
                float a=i*2.39996f+center.x*.3f;
                var dir=new Vector3(Cos(a),0,Sin(a));
                var side=new Vector3(-dir.z,0,dir.x);
                Vector3 root=foot+dir*(.05f+.022f*i);
                Vector3 mid=root+dir*(size*.20f)+Vector3.up*(size*.55f);
                Vector3 tip=root+dir*(size*.46f)+Vector3.up*(size*(i%3==0?.72f:1.04f));
                g.Rod(root,mid,.016f,0x6d5943,0,4,.72f);
                g.Rod(mid,tip,.010f,0x7d6950,0,4,.47f);
                for(int j=0;j<3;j++){
                    var q=Vector3.Lerp(mid,tip,(j+.44f)/3);
                    int ink=(i+j)%3==0?0x786948:(i%4==1?0x7e704b:0x62683e);
                    float m=(j%2==0?1:-1)*(.087f-j*.014f);
                    var p=q+side*m+Vector3.up*.03f;
                    g.Triangle(q,p,q+dir*.035f+Vector3.up*.047f,ink,Leaf);
                    g.Triangle(q,q+dir*.035f+Vector3.up*.047f,p,ink,Leaf);
                }
            }
        }
    }

    static void GhPicketRail(Forms g,float x,float a,float b,bool west){
        int n=Max(1,RoundToInt((b-a)/.315f));
        // Existing collision line; box sections and raw galvanised
        // pickets are visual only and terminate on the same datum.
        for(int i=0;i<=n;i++){
            float z=Lerp(a,b,i/(float)n);
            bool post=i%5==0||i==n;
            float h=Grade(x,z);
            int ink=west?(i%9==3?0x959489:GhZinc):0x747f7c;
            g.Box(x,h+.70f,z,post?.098f:.033f,post?1.16f:.96f,post?.094f:.035f,ink,Metal);
            if(post)g.Box(x,h+.124f,z,.126f,.068f,.154f,0x666d63,Metal);
        }
        int m=Max(1,CeilToInt((b-a)/1.3f));
        for(int i=0;i<m;i++){
            V p=new(x,Lerp(a,b,i/(float)m)),q=new(x,Lerp(a,b,(i+1f)/m));
            g.Rod(Ground(p,1.187f),Ground(q,1.187f),.034f,west?GhZinc:0x697772,0,4);
            g.Rod(Ground(p,.258f),Ground(q,.258f),.022f,0x727870,0,4);
        }
    }
}
