using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Zlin.Atmosphere;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // Built into two surveyed footprints, not spawned as separate levels.
    // The doorway is narrower than the smallest car's collision footprint.
    const float RoomDoorHalf=.755f,RoomThroat=.78f;
    sealed class LandmarkRoom {
        public readonly bool museum;
        public readonly int edge;
        public readonly V origin,side,into;
        public readonly float along,yaw,half,depth,deck,roofY;
        public V[] parcel;
        public V stamp;
        public int firstObstacle,lastObstacle;
        public Renderer hull,plinth;
        public Transform group,hullSign;
        public Material fade;
        public Shelter cover;
        public float open;
        public bool section;
        public string Name=>museum?"Hala 21":"Tržnice";
        public string Key=>museum?"tower21-service":"trznice-stall";
        public LandmarkRoom(bool museum,int edge,V a,V b,float roofY){
            this.museum=museum;this.edge=edge;this.roofY=roofY;
            side=(a-b).normalized;into=-Right(side);yaw=Angle(into);
            along=D(a,b)*(museum?.5f:.56f);origin=a-side*along;
            half=museum?6.33f:6.62f;depth=museum?8.7f:9.25f;
            var entry=At(0,0);
            deck=Grade(entry.x,entry.y)+(museum?.143f:.51f);
        }
        public V At(float x,float z)=>origin+side*x+into*z;
        public V Local(V p){V q=p-origin;return new(V.Dot(q,side),V.Dot(q,into));}
        public Vector3 Point(float x,float y,float z)=>P(At(x,z),y);
        public float Surface(V p){
            V q=Local(p);float g=Grade(p.x,p.y);
            // A level raised deck above the surveyed slope. Tržnice has
            // a longer continuous ramp to clear the high end of its façade.
            float run=museum?1.18f:4.7f;
            float threshold=g+Lerp(.101f,.135f,Ramp(-.64f,-.04f,q.y));
            return Lerp(threshold,Max(g+.135f,deck),Ramp(-.11f,run,q.y));
        }
        public bool Access(V p){
            V q=Local(p);
            return q.y>=-.64f&&q.y<=depth+.025f&&
                Abs(q.x)<(q.y<=RoomThroat?RoomDoorHalf+.035f:half+.025f);
        }
        public float ViewDepth(V p){
            V q=Local(p);
            if(q.y<0)return Min(q.y,1.9f-Abs(q.x));
            if(Abs(q.x)>half+.22f||q.y>depth+.23f)return -10;
            if(q.y<RoomThroat&&Abs(q.x)>RoomDoorHalf+.78f)return -10;
            return Min(3.2f,q.y+.12f);
        }
    }

    readonly List<LandmarkRoom> landmarkRooms=new(2);
    LandmarkRoom viewedRoom;
    Material roomGlass;
    LandmarkRoom LandmarkAccessAt(V p){
        foreach(var room in landmarkRooms)if(room.Access(p))return room;
        return null;
    }
    bool InLandmarkRoom=>!driving&&!below&&LandmarkAccessAt(foot)!=null;

    LandmarkRoom PlanLandmarkRoom(int id,V[] ring,float roofY){
        bool museum=id==34334173;
        if(referenceDistrict||(!museum&&id!=33903934))return null;
        // Only the south wall of 21 and the western section of the south
        // façade of Tržnice. Refuse a changed footprint, not an arbitrary wall.
        for(int i=0;i<ring.Length;i++){
            V a=ring[(i+ring.Length-1)%ring.Length],b=ring[i];
            var axis=(b-a).normalized;
            if(axis.x>-.95f||D(a,b)<(museum?70:32)||(!museum&&a.x>275))continue;
            var s=new LandmarkRoom(museum,i,a,b,roofY);
            if(Abs(s.origin.x-(museum?45.53f:243.73f))>1.25f
               ||Abs(s.origin.y-(museum?39.83f:-53.58f))>1.25f
               ||roofY-s.deck<5||Min(s.along,D(a,b)-s.along)<s.half+.8f)continue;
            // Ensure the notch, including side walls and the rear, is
            // strictly inside the source footprint before changing it.
            bool fits=true;
            for(float z=.06f;z<=s.depth+.48f;z+=.18f)
            for(float x=-s.half-.27f;x<=s.half+.28f;x+=.19f)
                if(!Touches(s.At(x,z),0,ring))fits=false;
            if(!fits)continue;
            var outline=new List<V>(ring.Length+8);
            for(int j=0;j<ring.Length;j++){
                if(j==i){
                    outline.Add(s.At(RoomDoorHalf,0));outline.Add(s.At(RoomDoorHalf,RoomThroat));
                    outline.Add(s.At(s.half,RoomThroat));outline.Add(s.At(s.half,s.depth));
                    outline.Add(s.At(-s.half,s.depth));outline.Add(s.At(-s.half,RoomThroat));
                    outline.Add(s.At(-RoomDoorHalf,RoomThroat));outline.Add(s.At(-RoomDoorHalf,0));
                }
                outline.Add(ring[j]);
            }
            s.parcel=outline.ToArray();return s;
        }
        Debug.LogWarning($"LANDMARK {id}: footprint changed; preserving the closed façade.");
        return null;
    }

    // Real, surveyed edge lengths are kept across the whole façade. These
    // surfaces add a frame and folded door leaves recessed in open pockets.
    void LandmarkEntry(Forms b,LandmarkRoom s){
        float y=s.Surface(s.origin);
        int frame=s.museum?0xb3a99a:0x366257;
        int jamb=s.museum?0x655546:0x88816b;
        void Panel(float x,float h,float z,float w,float height,float l,int col,int kind=0,float glow=0){
            V p=s.At(x,z);b.Box(p.x,y+h,p.y,w,height,l,col,kind,glow,s.yaw);
        }
        foreach(float side in new[]{-1f,1f}){
            Panel(side*(RoomDoorHalf+.068f),1.31f,-.015f,.132f,2.53f,.52f,frame,Metal,.12f);
            Panel(side*(RoomDoorHalf+.155f),1.22f,-.217f,.083f,2.34f,.11f,jamb,Metal);
            Panel(side*(RoomDoorHalf+.375f),.202f,-.33f,.585f,.187f,.232f,jamb,Stone);
            Panel(side*(RoomDoorHalf+.438f),1.23f,-.22f,.64f,2.1f,.041f,s.museum?0x7d8f8a:0x6a8c91,Window,.31f);
            Panel(side*(RoomDoorHalf+.414f),1.11f,-.258f,.053f,.32f,.048f,0xcab281,Metal);
        }
        Panel(0,2.542f,-.045f,3.01f,.134f,.61f,frame,Metal,.11f);
        Panel(0,2.604f,-.379f,2.25f,.047f,.077f,lit,0,1.9f);
    }

    void FitLandmarkRoom(LandmarkRoom s,Transform exterior,int firstObstacle,Transform sign){
        s.firstObstacle=firstObstacle;s.lastObstacle=blocks.Count;
        s.hull=exterior.GetComponent<Renderer>();
        s.fade=new Material(roof){name=s.Name+" · řez"};
        s.group=new GameObject(s.Name+" · herní interiér").transform;
        s.group.SetPositionAndRotation(s.Point(0,0,0),Quaternion.Euler(0,s.yaw,0));
        var b=new Forms();var spots=new Forms();var glasswork=new Forms();var plinth=new Forms();
        int floor=s.museum?0x717e6e:0xd9ccb3;
        for(int j=0;j<20;j++){
            float z=Lerp(-.64f,s.depth,j/20f),front=Lerp(-.64f,s.depth,(j+1)/20f);
            for(int i=0;i<24;i++){
                float a=Lerp(-s.half,s.half,i/24f),c=Lerp(-s.half,s.half,(i+1)/24f);
                // Split the vestibule at the same two lines as collision.
                if(front<=RoomThroat&&(a>=RoomDoorHalf||c<=-RoomDoorHalf))continue;
                SectionFloor(b,s,Max(z,RoomThroat),front,a,c,floor);
                if(z<RoomThroat)SectionFloor(b,s,z,Min(front,RoomThroat),Max(a,-RoomDoorHalf),Min(c,RoomDoorHalf),floor);
            }
        }
        int wallsInk=s.museum?0xbba78c:0xe9dbc6;
        int baseInk=s.museum?0x343e38:0x5e7972;
        void SectionWall(float x,float z,float w,float l,float top){
            float topY=s.deck+top;
            // The terrain falls more than 2 m under the 21 deck. Continue
            // the cut wall down to grade rather than floating the floor.
            V p=s.At(x,z);float g=Min(s.deck-.11f,Grade(p.x,p.y)-.45f);
            plinth.Box(x,(g+topY)*.5f,z,w,topY-g,l,baseInk,0,.13f);
            plinth.Box(x,topY,z,w+.041f,.097f,l+.052f,wallsInk,Stone,.14f);
        }
        SectionWall(0,s.depth+.10f,2*s.half+.41f,.21f,1.62f);
        foreach(float side in new[]{-1f,1f}){
            SectionWall(side*(s.half+.1f),(s.depth+RoomThroat)*.5f,.213f,s.depth-RoomThroat+.23f,1.16f);
            SectionWall(side*(s.half+RoomDoorHalf)*.5f,RoomThroat-.08f,s.half-RoomDoorHalf,.175f,.68f);
        }
        float deck=s.deck;
        void Mark(float x,float z,float w,float l,int col){
            float y=s.Surface(s.At(x,z));
            b.Box(x,y+.008f,z,w,.012f,l,col,0,.2f);
        }
        Mark(0,.08f,1.49f,.11f,0xb99b6f);
        Mark(0,.44f,1.47f,.36f,s.museum?0x3e5449:0x6b3930);
        for(int i=-5;i<=5;i++){
            float x=i*.119f;
            Mark(x,.43f,.021f,.329f,0x93998a);
        }
        if(s.museum)LiftExhibit(s,b,spots,glasswork);
        else ProduceHall(s,b,spots);
        // A contrasting brass station and its own legible name, independent
        // of both the delivery loop and its E/F interactions.
        V station=s.museum?new(-2.48f,7.29f):new(1.58f,7.41f);
        b.Box(station.x,deck+.48f,station.y,.83f,.96f,.71f,baseInk,Wood,.11f);
        b.Box(station.x,deck+.984f,station.y,.93f,.11f,.79f,0xcfac71,Metal,.31f);
        b.Box(station.x+.065f,deck+1.062f,station.y-.075f,.33f,.052f,.34f,0xf5dfaa,0,.36f);
        b.Rod(new(station.x-.23f,deck+1.04f,station.y+.095f),new(station.x-.23f,deck+1.31f,station.y+.095f),.068f,0xb78a58,.23f,8,.78f);
        b.Rod(new(station.x-.23f,deck+1.29f,station.y+.095f),new(station.x-.23f,deck+1.42f,station.y+.095f),.098f,0x69403b,.23f,8);
        RoomSolid(s,station.x,station.y,.97f,.84f);
        s.stamp=s.At(station.x,station.y-1.10f);
        RoomLetter(s,station.x,deck+1.236f,station.y+.381f,"OTISK",.164f);
        b.Finish(s.Name+" · vnitřek",s.group);
        spots.Finish(s.Name+" · světlo",s.group,true);
        s.plinth=plinth.Finish(s.Name+" · sokl řezu",s.group,false,false).GetComponent<Renderer>();
        if(s.museum){
            if(!roomGlass)roomGlass=new Material(Resources.Load<Shader>("Glazing"));
            glasswork.Finish("Skleněný kryt modelu",s.group,false,false).GetComponent<Renderer>().sharedMaterial=roomGlass;
        }
        s.plinth.enabled=false;
        var center=s.At(0,(s.depth+RoomThroat)*.5f);
        s.cover=new Shelter{
            name=s.Name,min=P(center-new V(s.half,.5f*(s.depth-RoomThroat)),deck-.9f),
            max=P(center+new V(s.half,.5f*(s.depth-RoomThroat)),s.roofY+.6f),
            yaw=s.yaw,roofObject=exterior.name
        };
        s.hullSign=sign;
        landmarkRooms.Add(s);
        RegisterDiscovery(s.Key,s.stamp,s.Name);
    }

    static void SectionFloor(Forms b,LandmarkRoom s,float z,float f,float x,float r,int colour){
        if(f<=z||r<=x)return;
        Vector3 Point(float u,float v)=>new(u,s.Surface(s.At(u,v)),v);
        var a=Point(x,z);var c=Point(x,f);var d=Point(r,f);var e=Point(r,z);
        b.Triangle(a,c,d,colour,0);b.Triangle(a,d,e,colour,0);
    }
    void RoomSolid(LandmarkRoom s,float x,float z,float w,float l){
        parcels.Add(new[]{s.At(x-w*.5f,z-l*.5f),s.At(x-w*.5f,z+l*.5f),
            s.At(x+w*.5f,z+l*.5f),s.At(x+w*.5f,z-l*.5f)});
    }
    Transform RoomLetter(LandmarkRoom s,float x,float y,float z,string text,float size){
        var go=Letter(text,x,y,z,size);
        go.SetParent(s.group,false);
        return go;
    }

    // The passport module/map can provide this when the streams are merged.

    void RegisterLandmarkWeather(){
        foreach(var room in landmarkRooms)if(!atmosphere.shelters.Contains(room.cover))atmosphere.shelters.Add(room.cover);
    }
    float LandmarkView(float dt){
        viewedRoom=null;float depth=-90;
        foreach(var room in landmarkRooms){
            var local=room.Local(Target);
            bool near=local.sqrMagnitude<35*35;
            if(room.group.gameObject.activeSelf!=near)room.group.gameObject.SetActive(near);
            float amount=!driving&&!below&&local.y> -3.25f&&local.y<room.depth+.15f
                &&Abs(local.x)<(local.y<=RoomThroat?2.36f:room.half+.11f)?1:0;
            room.open=MoveTowards(room.open,amount,dt*(amount>room.open?4.6f:3.3f));
            bool section=room.open>.002f;
            if(section!=room.section){
                room.section=section;room.hull.sharedMaterial=section?room.fade:solid;
                room.hull.shadowCastingMode=section?ShadowCastingMode.Off:ShadowCastingMode.On;
                room.plinth.enabled=section;
            }
            if(section)room.fade.SetFloat("_Opacity",1-SmoothStep(0,1,room.open));
            room.hull.enabled=room.open<.999f;
            if(room.hullSign&&room.hullSign.gameObject.activeSelf!=(room.open<.57f))
                room.hullSign.gameObject.SetActive(room.open<.57f);
            if(!driving&&!below&&amount>0){
                depth=Max(depth,room.ViewDepth(Target));viewedRoom=room;
            }
        }
        return depth;
    }
}
