using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // Measured rings and roof heights; wall courses, fenestration, plant and
    // lettering are an interpretation. Separate mesh per parcel for frustum culling.
    void SurveyBlock(int id,float top,int levels,V[] ring,V[] triangles){
        var b=new Forms();
        float left=ring[0].x,right=left,low=ring[0].y,high=low,floor=1000;
        foreach(V point in ring){
            left=Min(left,point.x);right=Max(right,point.x);low=Min(low,point.y);high=Max(high,point.y);
            floor=Min(floor,Grade(point.x,point.y));
        }
        if(levels==0){
            // OSM construction polygon. Use the actual footprint as the barrier.
            V prev=ring[^1];
            foreach(V end in ring){
                int pieces=Max(1,CeilToInt(D(prev,end)/2.45f));
                for(int j=0;j<pieces;j++){
                    V p=V.Lerp(prev,end,(j+.5f)/pieces);
                    float yaw=Angle(end-prev);
                    float len=D(prev,end)/pieces;
                    town.Box(p.x,1.05f,p.y,.1f,2.13f,len+.026f,j%4==0?0x727d7b:0x798986,Metal,0,yaw);
                    town.Box(p.x,1.86f,p.y,.12f,.135f,len+.04f,0xe5ac4a,Paint,0,yaw);
                }
                prev=end;
            }
            return;
        }
        // ARCHITECTURE:BEGIN library-identity
        bool museum=id==55729311,library=id==55729309,art=museum||library;
        // ARCHITECTURE:END library-identity
        bool lab=id==159978952,steel=levels==1,warehouse=id==55729304;
        int cladding=lab?0xd4c9b8:steel?0x788586:warehouse?0x914f37:art?0xc97856:0xb65a40;
        int frame=art?0xe1d4bb:lab?0x777e81:0xb7a693;
        // Relative clearance is important north of Vavrečkova, where grade
        // is >10m below the original datum. Include the basement in the wall.
        float rise=Max(3.2f,top-floor);
        Obstacle((left+right)*.5f,(low+high)*.5f,right-left,high-low,rise+1);
        for(int i=0;i<triangles.Length;i+=3)
            b.Triangle(P(triangles[i],top),P(triangles[i+1],top),P(triangles[i+2],top),art?0x847e76:steel?0xa9aea3:0x726f6c,Roof);
        V start=ring[^1];
        foreach(V end in ring){
            float len=D(start,end);
            if(len<.01f){start=end;continue;}
            V axis=(end-start)/len,normal=-Right(axis);
            float turn=-Atan2(axis.y,axis.x)*Rad2Deg;
            void Panel(float x,float y,float inset,float w,float h,float depth,int color,int kind=0,float glow=0){
                V p=start+x*axis+inset*normal;
                b.Box(p.x,y,p.y,w,h,depth,color,kind,glow,turn);
            }
            // ARCHITECTURE:BEGIN library-entry
            // 15 only, platform elevation. Keep the parcel solid. A changed
            // survey or absent kit must leave the entire procedural bay intact.
            bool entry=library&&!referenceDistrict&&levels==6&&Abs(top-16.1f)<.01f
                &&D(start,new V(199.0991f,275.8602f))<.002f&&D(end,new V(106.606f,276.8916f))<.002f
                &&Abs(floor+10.6509f)<.01f&&Abs(Grade(159.01876f,276.30714f)+4.71667f)<.01f
                &&Forms.AppendKit("LibraryEntry",b);
            if(entry){
                civicLibraryInstalled=true;
                float a=len*6/15+.17f,c=len*7/15-.17f;
                void Wall(float l,float r,float bottom,float cap)=>
                    Panel((l+r)/2,(bottom+cap)/2,-.18f,r-l,cap-bottom,.36f,cladding,Brick);
                Wall(-.015f,a,floor-2,top);
                Wall(c,len+.015f,floor-2,top);
                Wall(a,c,-1.35f,top);
                Wall(a,c,floor-2,-5.46f);
            }else Panel(len/2,(floor-2+top)/2,-.18f,len+.03f,rise+2,.36f,cladding,steel?Metal:lab?Stone:Brick);
            // ARCHITECTURE:END library-entry
            Panel(len/2,top+.2f,-.05f,len+.12f,.51f,.31f,frame,Stone);
            Panel(len/2,top+.49f,-.05f,len+.18f,.077f,.4f,iron,Metal);
            if(len>2.65f){
                int bays=Max(1,RoundToInt(len/(steel?8:6.15f)));
                float pitch=len/bays;
                float storey=(rise-.61f)/levels;
                for(int j=0;j<=bays;j++)
                    Panel(j*pitch,(floor+top)/2,.048f,steel?.16f:.34f,rise+.12f,.25f,frame,steel?Metal:Stone);
                for(int j=0;j<bays;j++){
                    float cx=(j+.5f)*pitch;
                    V mid=start+axis*cx;
                    float footLevel=Grade(mid.x,mid.y);
                    if(steel){
                        Panel(cx,footLevel+1.67f,.045f,pitch-.45f,2.64f,.095f,j%3==0?0x516374:0x393e40,Metal);
                        for(int k=0;k<6;k++)Panel(cx,footLevel+.68f+.39f*k,.112f,pitch-.55f,.054f,.045f,0x959b98);
                        continue;
                    }
                    // ARCHITECTURE:BEGIN library-portal
                    bool portal=entry&&j==6;
                    if(!portal)Panel(cx,footLevel+.21f,.068f,pitch,.65f,.14f,0x807569,Stone);
                    // ARCHITECTURE:END library-portal
                    for(int k=0;k<levels;k++){
                        float y=top-.49f-(k+.5f)*storey;
                        float h=Min(storey*(art?.72f:lab?.66f:warehouse?.44f:.54f),2*(y-footLevel-.31f));
                        float w=pitch-(warehouse?1.32f:.48f);
                        if(h<.59f || w<.91f)continue;
                        bool warm=Random.value<(warehouse?.046f:art?.21f:.13f);
                        float glow=warm?R(.34f,.78f):.022f;
                        // Preserve the survey RNG stream and light map even in the replaced bay.
                        if(art&&k>=levels-2&&warm)Dab(mid+normal*.57f,4.52f,1,.43f);
                        // ARCHITECTURE:BEGIN library-windows
                        if(portal&&k>=levels-2)continue;
                        // ARCHITECTURE:END library-windows
                        Panel(cx,y,.028f,w,h,.082f,warm?0xffbe7d:lab?0x576777:0x435768,Window,glow);
                        Panel(cx,y-h*.5f,.116f,w,.11f,.22f,frame,Stone);
                        Panel(cx,y+h*.19f,.095f,w,.076f,.121f,frame);
                        int panes=art||lab?4:3;
                        for(int l=1;l<panes;l++)
                            Panel(cx+w*((float)l/panes-.5f),y,.092f,.094f,h,.12f,frame);
                        if(art&&k>=levels-2)
                            Panel(cx,y+.47f*h,.106f,w,.13f,.176f,iron,Metal);
                    }
                }
            }
            start=end;
        }
        if(art){
            // Paired dark solar fields and pale mechanical housings, visible from the street camera.
            float z=museum?229:290;
            foreach(float x in new[]{124,152,180}){
                b.Box(x,top+.19f,z,18,.39f,10.6f,0x495767,Metal);
                for(int i=0;i<8;i++)for(int j=0;j<4;j++)
                    b.Box(x+(i-3.5f)*2.22f,top+.42f,z+(j-1.5f)*2.59f,2.12f,.14f,2.51f,0x253f54,Metal);
            }
            foreach(float x in new[]{111,194}){
                b.Box(x,top+.75f,z,5.6f,1.49f,6.1f,0xa9a594,Stone);
                for(int j=0;j<5;j++)b.Box(x,top+.24f+j*.22f,z-3.08f,4.8f,.097f,.1f,iron,Metal);
            }
            float face=museum?217.47f:276.4f;
            float anchor=museum?120:122;
            b.Box(anchor,top-3.5f,face,6.14f,6,.22f,0x973d29,Metal);
            Letter(museum?"14":"15",anchor,top-3.5f,face-.18f,3.54f);
        }
        if(id==55729299 || id==55729282){
            float x=id==55729299?20:126;
            b.Box(x,top-2.8f,150.98f,5.2f,4.5f,.24f,0x393b40,Metal);
            Letter(id==55729299?"23":"13",x,top-2.8f,150.8f,2.47f);
        }
        b.Finish("Zlín / "+id);
    }
}
