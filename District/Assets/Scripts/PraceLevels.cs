using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // All values here belong to the game. The surveyed pedestrian passage
    // stays where it is; the longer central descent is a fictional play lane.
    const float LowerSouth=-45, StairSouth=-31, LowerNorth=41;
    const float SouthSill=-11, NorthSill=32, MouthWalls=2.96f;
    const float LowLane=1.69f, MouthBore=1.845f;
    static float Axis(float z)=>207.36f-.055f*z;
    static float Across(V p)=>p.x-Axis(p.y);
    static V OnSlot(float side,float z)=>new(Axis(z)+side,z);
    static float Bore(float z)=>z<StairSouth?MouthBore:3;
    static bool Slot(V p,float r=0)=>p.y>=LowerSouth-r&&p.y<=LowerNorth+r&&Abs(Across(p))<Bore(p.y)+r;
    static bool Mouth(V p)=>p.y<SouthSill||p.y>NorthSill;
    static bool StepSide(float x,float z)=>z>StairSouth&&z<SouthSill&&Abs(x-Axis(z))>MouthBore;
    static float Landing(float side,float z)=>Grade(Axis(z)+side,z);
    static float SlopeAt(float side,float z)=>(Landing(side,z+.24f)-Landing(side,z-.24f))/.48f;
    static float CoreFloor(float z)=>Lerp(-2.95f,-2.36f,InverseLerp(NorthSill,SouthSill,z));
    // Ramp with a constant middle grade and short tangent blends at each
    // endpoint. A render point and a tyre point see the exact same profile.
    static float SlopedLink(float first,float last,float a,float b,float startSlope,float endSlope,
                            float easeA,float easeB,float z){
        float len=last-first,q=Clamp(z-first,0,len);
        float m=(b-a-.5f*easeA*startSlope-.5f*easeB*endSlope)/(len-.5f*(easeA+easeB));
        if(q<easeA)return a+q*startSlope+.5f*(m-startSlope)*q*q/easeA;
        if(q>len-easeB){float left=len-q;return b-left*endSlope-.5f*(m-endSlope)*left*left/easeB;}
        return a+.5f*(startSlope+m)*easeA+m*(q-easeA);
    }
    static float LaneGround(float x,float z){
        float side=x-Axis(z);
        if(z<=LowerSouth||z>=LowerNorth)return Grade(x,z);
        const float interiorSlope=-.59f/43;
        if(z<SouthSill)
            return SlopedLink(LowerSouth,SouthSill,Landing(side,LowerSouth),-2.36f,
                SlopeAt(side,LowerSouth),interiorSlope,2.4f,2.6f,z);
        if(z>NorthSill)
            return SlopedLink(NorthSill,LowerNorth,-2.95f,Landing(side,LowerNorth),
                interiorSlope,SlopeAt(side,LowerNorth),1.25f,1.8f,z);
        return CoreFloor(z);
    }
    static float StairTread(float z){
        const int steps=40;
        float u=Clamp((z-StairSouth)/(SouthSill-StairSouth),0,.999999f);
        return StairSouth+(SouthSill-StairSouth)*(FloorToInt(u*steps)+.5f)/steps;
    }
    static float LowLevel(float x,float z){
        if(x>369&&x<403&&z>251&&z<269)return GhLow(x,z);
        if(!StepSide(x,z))return LaneGround(x,z);
        float tread=StairTread(z),side=x-Axis(z);
        return StairHeight(side,tread);
    }
    static float StairHeight(float side,float z)=>Lerp(-2.36f,Landing(side,StairSouth),
        InverseLerp(SouthSill,StairSouth,z));
    bool below;
    static bool WalkingPortal(V p)=>p.y<=LowerSouth||p.y>=LowerNorth||
        p.y<=StairSouth&&Abs(Across(p))>=MouthBore;
    bool PassageClear(V p,float r){
        if(AtGahurova(p))return GhClear(p,r);
        if(below){
            if(WalkingPortal(p))return true;
            if(!Slot(p)||Abs(Across(p))>=Bore(p.y)-.31f-r)return false;
            if(p.y< SouthSill && StepSide(foot.x,foot.y)!=StepSide(p.x,p.y)&&
                Abs(LowLevel(foot.x,foot.y)-LowLevel(p.x,p.y))>.27f)return false;
            return true;
        }
        if(!Mouth(p)||!Slot(p,r))return true;
        // A sideways step off the embankment does not select the other floor.
        return WalkingPortal(foot)&&Abs(Across(p))<Bore(p.y)-.31f-r;
    }

    // Swept body classification. A vehicle approaches a mouth from the
    // outside plaza; crossing over the covered roof cannot set this flag.
    static bool LaneZone(Footprint box){
        if(box.p.y-box.extent.y>LowerNorth||box.p.y+box.extent.y<LowerSouth)return false;
        return Abs(Across(box.p))<3.19f+box.extent.x;
    }
    bool CanApproachLower(Ride r,Footprint box){
        if(!LaneZone(box)||!OpenDrive)return false;
        bool south=r.p.y<=LowerSouth+.027f&&box.p.y<LowerSouth+box.extent.y+.12f;
        bool north=r.p.y>=LowerNorth-.027f&&box.p.y>LowerNorth-box.extent.y-.12f;
        if(!south&&!north)return false;
        return Abs(V.Dot(box.d,new V(-.055f,1).normalized))>.87f&&Abs(Across(box.p))<LowLane;
    }
    bool InLower(Ride r,Footprint box)=>r!=null&&(r.inPracePassage||CanApproachLower(r,box));
    static float FloorAt(V p,bool lower)=>lower?LaneGround(p.x,p.y):Grade(p.x,p.y);
    static float WalkFloorAt(V p,bool lower)=>lower?LowLevel(p.x,p.y):Grade(p.x,p.y);
    static bool SharesFloor(Ride r,V p,bool lower,bool walking=true){
        if(!r.inPracePassage&&!lower)return true;
        float point=walking?WalkFloorAt(p,lower):FloorAt(p,lower);
        return Abs(FloorAt(r.p,r.inPracePassage)-point)<1.33f;
    }
    bool UsePraceLane(Ride r,V near){
        if(r.inPracePassage)return true;
        if(!OpenDrive||Abs(Across(near))>1.91f||Abs(F(r.yaw).y)<.86f)return false;
        float z=r.vel.y;
        float braking=Clamp((r.vel.sqrMagnitude-27f)/39f+2.55f,4.35f,22f);
        return (z<0||Abs(z)<1.2f)&&near.y>=LowerNorth-1.6f&&near.y<=LowerNorth+braking||
               (z>0||Abs(z)<1.2f)&&near.y>=LowerSouth-braking&&near.y<=LowerSouth+1.6f;
    }
    void UpdateLowerLayer(Ride r,bool mayEnter){
        // Keep the flag until the tail clears the last landing. No teleport
        // or ownership change at either threshold.
        r.inPracePassage=(r.inPracePassage||mayEnter)&&LaneZone(CarShape(r));
    }
    bool PlayerUnderpass=>driving?ride!=null&&ride.inPracePassage:below;

    static bool LowerFrameContact(Footprint shape,out V normal){
        normal=V.zero;
        for(int i=0;i<8;i++){
            V q=shape.Corner(i);
            if(q.y<=LowerSouth||q.y>=LowerNorth)continue;
            float side=Across(q);
            if(Abs(side)<=LowLane)continue;
            normal=new V(-Sign(side),-.055f*Sign(side)).normalized;
            return true;
        }
        return false;
    }
    static bool LowerIsolated(Ride self,Footprint pose){
        if(self==null||pose.p.y<SouthSill-6||pose.p.y>NorthSill-.2f)return false;
        // Height overlap is assessed at both bumpers and both doors.
        // On the common apron ordinary cars and people are still solid.
        float required=profiles[self.style].height+.28f;
        for(int j=0;j<8;j++){
            V q=pose.Corner(j);
            if(Grade(q.x,q.y)-LaneGround(q.x,q.y)<required)return false;
        }
        return true;
    }
    static void PlaceLowerRide(Ride r){
        V d=F(r.yaw),side=Right(d);
        var axle=profiles[r.style];
        Vector3 Tire(V p)=>P(p,LaneGround(p.x,p.y)+.109f);
        var basis=Tire(r.p+d*axle.front)-Tire(r.p+d*axle.rear);
        var axleSide=Tire(r.p+side*axle.w)-Tire(r.p-side*axle.w);
        Vector3 center=Tire(r.p);
        // Keep the wheelbase in contact through tangent ramps, not balanced
        // on the midpoint of the mesh with a hanging front axle.
        center.y=Lerp(Tire(r.p+d*axle.rear).y,Tire(r.p+d*axle.front).y,-axle.rear/(axle.front-axle.rear));
        r.model.SetPositionAndRotation(center,Quaternion.LookRotation(basis,Vector3.Cross(basis,axleSide)));
    }
}
