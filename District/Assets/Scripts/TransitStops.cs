using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // OSM passenger-side platforms (not stop_position). Passports, provenance
    // and deviations from the survey are described in Data/Survey/Transit.md.
    sealed class TransitStop {
        public readonly string name,id;
        public readonly V node,along,back;
        public readonly bool wide;
        public V mount;
        public int mountSurface=-1;
        public bool built;
        public TransitStop(string name,string id,float x,float z,float heading,bool wide){
            this.name=name;this.id=id;this.wide=wide;
            node=new(x,z);along=F(heading);back=Right(along);mount=node;
        }
    }
    readonly TransitStop[] transitStops={
        new("Náměstí Práce","57/2",252.72f,-2.77f,98,false),
        new("Náměstí Práce","57/1",293.44f,48.29f,-105.5f,true),
        new("Náměstí Míru","56/1",587.39f,129.01f,-105.6f,true),
        new("U Zámku","112/1",377.23f,210.24f,178.1f,true),
        new("U Zámku","112/2",397.03f,245.51f,-1.9f,true),
        new("Čepkov","24/1",203.05f,663.58f,94.7f,true),
        new("Čepkov","24/2",375.64f,591.42f,-24.7f,true),
        new("Pod Babou","73/1",75.93f,985.43f,-153,false),
        new("Pod Babou","73/2",97.31f,982.21f,28.1f,false),
        new("Družstevní","16/1",520.06f,1287.09f,8.8f,true),
        new("Družstevní","16/2",472.47f,1221.94f,-156.9f,true),
        new("Slunečná","93/1",630.26f,984.66f,-88,true),
        new("Slunečná","93/2",604.34f,974.99f,101.2f,true)
    };
    // Two volumes are intentionally separate: each canopy fades only over its
    // own passenger side, and foot traffic continues between the posts.
    enum StopCover { Glass, Hall }
    readonly List<(TransitStop stop,V p,Renderer roof)> transitCovers=new();
    Material transitGlass;
    const int transitBlue=0x294f82, stopZinc=0x89979b, diagramPaper=0xe6e1d0;
    void TransitStops(){
        foreach(var s in transitStops){
            PutStopFlag(s);
            if(s.built)StopPaving(s);
        }
        // Long bespoke existing Práce and Míru roofs stay in place, as do
        // their collisions and diagnostics. Dress the new platforms only.
        CoverStop(3,new(374.28f,213.69f),180.53f,10.97f,2.26f,5);
        CoverStop(3,new(374.09f,224.97f),182.85f,4.03f,2.1f,2,seat:false);
        CoverStop(4,new(402.66f,242.61f),1.14f,6.57f,1.8f,3);
        CoverStop(5,new(198.9f,659),95.68f,5.56f,2.25f,3);
        CoverStop(6,new(379.91f,592.94f),-19.55f,4.06f,1.61f,3,seat:false);
        CoverStop(6,new(387.59f,573.72f),-19.55f,4.06f,1.61f,3,seat:false);
        // Pod Babou (1) is missing a roof polygon in the survey. Its modern
        // straight four-bay shelter is visible in the DSZO December 2025 record.
        CoverStop(7,new(75.75f,991.47f),-153,5.55f,1.7f,4);
        CoverStop(8,new(99.3f,979.85f),29.2f,4.46f,1.81f,3);
        CoverStop(9,new(522.57f,1284.6f),22.88f,4.94f,2.85f,3);
        // Downhill/uphill directional distinction: Družstevní (2) is a flag
        // and a bin, not another canopy just to fill the opposite side.
        CoverStop(11,new(639.54f,990.35f),-86.81f,42.54f,5.11f,8,StopCover.Hall);
        CoverStop(12,new(598.7f,972.02f),100.81f,23.04f,6.3f,5,StopCover.Hall);
    }

    bool TryStopFlag(TransitStop s,out V p){
        // Keep the real shore of the road. If the metre-scale road mesh or a
        // pre-existing fixture overlaps the point, shift only to the rear of
        // this platform, never along/across the carriageway.
        for(int i=0;i<=10;i++){
            p=s.node+s.back*(i*.25f);
            if(!Solid(p,.42f)&&Surface(p)!=137&&Surface(p-s.back*.21f)!=137)return true;
        }
        p=s.node;return false;
    }

    void TransitName(string name,V at,float height,float yaw,float size){
        var sign=Letter(name,at.x,Grade(at.x,at.y)+height,at.y,size);
        sign.rotation=Quaternion.Euler(0,yaw,0);
    }

    void PutStopFlag(TransitStop s){
        if(!TryStopFlag(s,out var p)){
            Debug.LogWarning($"TRANSIT flag {s.id} too close to the road edge or an existing prop");
            return;
        }
        // The CPU chart is available only while building the streets.
        // BakeChart releases it before any Player check can capture a frame.
        s.mount=p;s.mountSurface=Surface(p);s.built=true;
        float turn=Angle(s.back),w=s.wide?.61f:.43f;
        void Flag(float x,float y,float inset,float width,float height,float depth,int ink){
            V q=p+x*s.along-inset*s.back;
            town.Box(q.x,y,q.y,width,height,depth,ink,Metal,0,turn);
        }
        RoundBase(p,s.wide?.205f:.098f);
        if(s.wide){
            // Two blue uprights and the low blue shoe, rather than a pole
            // with a square smudge. The timetable is independently boxed-in.
            foreach(int i in new[]{-1,1})Flag(i*.272f,1.45f,0,.048f,2.9f,.09f,transitBlue);
            Flag(0,.27f,0,.61f,.48f,.135f,transitBlue);
        }else{
            town.Rod(P(p,.055f),P(p,2.68f),.038f,0x899599,0,6);
            Flag(0,.05f,0,.14f,.085f,.14f,stopZinc);
        }
        Flag(0,2.69f,0,w,.46f,.112f,transitBlue);
        Flag(0,2.69f,.058f,w-.075f,.374f,.016f,diagramPaper);
        // Neutral trolley pictogram and two poles, not a copied DSZO graphic.
        Flag(0,2.665f,.07f,.268f,.109f,.011f,transitBlue);
        Flag(0,2.684f,.08f,.184f,.043f,.009f,0x9ca8a3);
        foreach(float x in new[]{-.086f,.086f})Flag(x,2.607f,.08f,.044f,.037f,.014f,0x25292f);
        foreach(float x in new[]{-.038f,.038f})Flag(x,2.751f,.075f,.026f,.053f,.009f,transitBlue);
        float titleW=Max(w,s.name.Length*.067f+.23f);
        Flag(0,2.29f,.007f,titleW,.239f,.11f,transitBlue);
        TransitName(s.name.ToUpperInvariant(),p-.078f*s.back,2.29f,turn,.152f);
        Flag(0,1.47f,0,w,.63f,.118f,transitBlue);
        Flag(0,1.47f,.064f,w-.072f,.55f,.015f,diagramPaper);
        for(int i=0;i<6;i++)Flag(0,1.284f+i*.064f,.074f,w-.13f,.012f,.009f,0x8e9182);
        // Small silver bin outside the clear walking strip at unroofed Družstevní.
        if(s.id=="16/2"){
            V b=p+s.back*.39f-s.along*.75f;
            if(!Solid(b,.3f)&&Surface(b)!=137){
                town.Box(b.x,.445f,b.y,.298f,.73f,.314f,0x697880,Metal,0,turn);
                town.Box(b.x,.787f,b.y,.303f,.038f,.321f,0x252c31,Metal,0,turn);
                RoundBase(b,.15f);
            }
        }
        // Keep all light changes local and muted; the poles are not lamps.
        Dab(p,.78f,0,.38f);
    }

    void StopPaving(TransitStop s){
        // Keep this a finish, not a lane or physics edit. Use the existing
        // sampled grade and never overlay the carriageway or a building.
        V a=s.along,back=s.back,origin=s.mount;
        bool tactile=s.id is "57/1" or "56/1" or "112/2" or "24/2" or
            "73/1" or "73/2" or "16/1" or "16/2" or "93/1" or "93/2";
        for(int i=-6;i<6;i++)for(int j=-1;j<3;j++){
            V p=origin+a*((i+.5f)*.51f)+back*(j*.365f+.1f);
            V da=a*.248f,db=back*.176f;
            V p0=p-da-db,p1=p-da+db,p2=p+da+db,p3=p+da-db;
            bool IsWalk(V q)=>(Surface(q) is 27 or 54) && ZoneEdge(q)>.12f;
            if(!IsWalk(p0)||!IsWalk(p1)||!IsWalk(p2)||!IsWalk(p3))continue;
            int color=j==-1&&tactile?0xad8271:(i+28+j)%3==0?0xb1aaa0:0xb8b0a4;
            town.Triangle(P(p0,.122f),P(p2,.122f),P(p1,.122f),color,Stone);
            town.Triangle(P(p0,.122f),P(p3,.122f),P(p2,.122f),color,Stone);
        }
    }

    void CoverStop(int index,V p,float heading,float width,float depth,int bays,
                   StopCover kind=StopCover.Glass,bool seat=true){
        var s=transitStops[index];
        V a=F(heading),back=Right(a);
        float turn=Angle(back),half=width*.5f,side=depth*.5f,span=width/bays;
        // Level across each roof (not warped like the ground strip). Its
        // legs and panes meet the surveyed ground individually.
        float y=Grade(p.x,p.y)+(kind==StopCover.Hall?3.16f:2.68f);
        V At(float x,float z)=>p+a*x+back*z;
        for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
            V edge=At(i*half,j*side);
            y=Max(y,Grade(edge.x,edge.y)+2.36f);
        }
        var sheet=new Forms();
        var glazing=new Forms();
        void BoxAt(Forms b,float x,float z,float h,float w,float t,float d,int ink,int material=Metal){
            V q=At(x,z);b.Box(q.x,h,q.y,w,t,d,ink,material,0,turn);
        }
        float bottom=-side*.81f;
        int roofTint=kind==StopCover.Hall?0x777e81:0x98a3a6;
        BoxAt(sheet,0,0,y,width,.106f,depth,roofTint);
        BoxAt(sheet,0,-side+.035f,y-.046f,width,.106f,.075f,0xb4bec0);
        BoxAt(sheet,0,side-.04f,y-.045f,width,.12f,.09f,0x697c84);
        for(int i=0;i<bays;i++){
            float x=-half+span*(i+.5f);
            // Joinery and drip seams survive the overhead camera.
            BoxAt(sheet,x,0,y+.045f,span-.075f,.018f,depth-.22f,i%3==0?0xa9b3b0:roofTint);
            if(i>0)BoxAt(sheet,x-span*.5f,0,y-.105f,.068f,.085f,depth,stopZinc);
        }
        var key=$"{s.id} {RoundToInt(p.x)} {RoundToInt(p.y)}";
        var rr=sheet.Finish($"Přístřešek {s.name} {key}",null,false,false).GetComponent<Renderer>();
        rr.sharedMaterial=new Material(roof);
        canopyList.Add((p,a,new V(half,side),rr));
        transitCovers.Add((s,p,rr));

        // Sloupky are on the back line, so the bus-facing width stays open.
        // On the steep slab shelters, support the uphill edge only.
        float rear=side*.79f,trim=kind==StopCover.Hall?.155f:.064f;
        var frame=new Forms();
        for(int i=0;i<=bays;i++){
            float x=(-half+.1f)+(width-.2f)*i/bays;
            V panel=At(x,rear);
            float baseY=Grade(panel.x,panel.y)+.07f;
            float tall=Max(.3f,y-.105f-baseY);
            BoxAt(frame,x,rear,baseY+tall*.5f,trim,tall,trim,kind==StopCover.Hall?0x6a6e71:stopZinc);
            StopSupport(panel,trim);
        }
        for(int i=0;i<bays;i++){
            float x0=-half+span*i+.11f,x1=x0+span-.22f,mid=(x0+x1)*.5f;
            V g0=At(x0,rear),g1=At(x1,rear),gm=At(mid,rear);
            float h0=Grade(g0.x,g0.y)+.13f,h1=Grade(g1.x,g1.y)+.13f;
            float high=y-.134f;
            if(kind==StopCover.Glass&&high-Max(h0,h1)>.55f){
                // One double-sided pair of faces, not a thick opaque window.
                glazing.Facet(P(g0,h0),P(g1,h1),P(g1,high),P(g0,high),0x92a6ae);
                glazing.Facet(P(g1,h1),P(g0,h0),P(g0,high),P(g1,high),0x92a6ae);
                float midH=(Max(h0,h1)+high)*.5f;
                for(int j=0;j<4;j++)BoxAt(frame,x0+(x1-x0)*(j+.5f)/4,rear-.025f,midH,.024f,.235f,.014f,0xbdc7c7,Paint);
                BoxAt(frame,mid,rear,Max(h0,h1)+.022f,x1-x0,.058f,.047f,stopZinc);
                StopBarrier(g0,g1);
            }
            if(seat&&(kind==StopCover.Glass?i==bays/2:i%3==1)){
                float benchW=Min(1.9f,span*.87f),offset=rear-.43f;
                V q=At(mid,offset);
                float baseY=Grade(q.x,q.y);
                // Outdoor slats and the dark gap before the backing panel.
                foreach(float d in new[]{-.15f,0,.15f})
                    BoxAt(frame,mid,offset+d,baseY+.49f,benchW,.059f,.122f,0x756455,Wood);
                foreach(int pole in new[]{-1,1})
                    BoxAt(frame,mid+pole*benchW*.34f,offset,baseY+.26f,.092f,.43f,.34f,0x4c575c);
                if(!Solid(q,.29f)&&Surface(q)!=137)StopBarrier(At(mid-benchW*.5f,offset),At(mid+benchW*.5f,offset),.16f);
            }
        }
        // Legible venue name from the road, still small enough not to turn
        // every shelter into a billboard. Match the sign material family.
        float badge=Min(width-.28f,Max(1.48f,s.name.Length*.132f+.4f));
        BoxAt(frame,0,bottom,y-.265f,badge,.278f,.09f,transitBlue);
        V t=At(0,bottom-.052f);
        TransitName(s.name.ToUpperInvariant(),t,y-.265f-Grade(t.x,t.y),turn,.231f);
        if(kind==StopCover.Hall||s.id=="24/2"||s.id=="112/2"){
            for(int i=1;i<bays;i+=2){
                V spot=At(span*(i-bays*.5f),0);
                frame.Box(spot.x,y-.135f,spot.y,Min(span*.58f,1.3f),.047f,.106f,0xe2d6bc,0,1.5f,turn);
                if(ZoneEdge(spot)>0)Dab(spot,3.8f,1,.42f);
            }
        }
        frame.Finish($"Mobiliář {s.name} {key}",null,false,false);
        if(glazing.VertexCount>0){
            if(!transitGlass)transitGlass=new Material(Resources.Load<Shader>("Glazing"));
            var glassR=glazing.Finish($"Sklo {key}",null,false,false).GetComponent<Renderer>();
            glassR.sharedMaterial=transitGlass;
        }
    }

    void StopSupport(V p,float t){
        if(ZoneEdge(p)>.2f&&Surface(p)!=137&&!Solid(p,.13f))RoundBase(p,Max(.071f,t*.66f));
    }

    void StopBarrier(V a,V b,float thickness=.041f){
        // Block only the physical panel, never the whole footprint.
        V n=Right((b-a).normalized)*thickness;
        for(int i=0;i<=4;i++)if(Surface(V.Lerp(a,b,i*.25f))==137 || ZoneEdge(V.Lerp(a,b,i*.25f))<.2f)return;
        parcels.Add(new[]{a-n,b-n,b+n,a+n});
    }
}
