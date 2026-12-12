using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

// ./check.command contacts 1280 720 -fast -contactCheck
// First check the built map. Then run stress cases in a separate, disabled
// component: no fixture, warp, list mutation or trigger survives in free roam.
public partial class District {
    bool contactCheck;
    void CheckContacts(){
        contactCheck=false;enabled=false;
        Expect(rides.TrueForAll(r=>Free(r,r.p,r.yaw)),"spawn bays clear for all three profiles");
        Expect(CanWalk(new(-7.7f,39.85f))&&!CanDrive(new(-7.7f,39.85f),0),"café entrance remains foot-only");
        Expect(!CanWalk(new(-27,31.7f))&&!CanWalk(new(-17,32))&&!CanWalk(new(-22,33)),"lamp, bench and trunk are solid");
        Expect(!CanWalk(new(31.62f,96)),"raised planter rim is solid beyond the pole");
        Expect(!CanDrive(new(207,36),0)&&CanWalk(new(-13.4f,36.1f)),"no driving down the underpass; pedestrian spawn clear");

        Expect(Solid(new(-8.68f,40.39f),.035f)&&!Solid(new(-7.7f,40.39f),.32f),
            "Ranní folded door leaf is solid, centre is not");
        Expect(Solid(new(5.65f,10.225f),.008f),"road lamp collision reaches the visible lower collar");
        var water=new V(760.1f,118.4f);
        Expect(Solid(water+2.75f*V.up,.07f)&&!Solid(water+3.32f*F(45),.07f),"fountain follows the round basin, not its old square corners");
        foreach(var room in landmarkRooms){
            Expect(!Solid(room.At(0,-.12f),.32f)&&!Solid(room.At(0,.61f),.32f)&&
                Solid(room.At(RoomDoorHalf+.06f,-.21f),.06f),$"{room.Key}: open on foot but the projecting jamb is solid");
        }
        var printIn=-Right(printAxis);var printDoor=printCentre-printIn*2.39f;
        Expect(!Solid(printDoor,.32f)&&!Solid(printDoor+printIn*.43f,.32f)&&Solid(printDoor+printAxis*1.14f,.07f),
            "print-shop open door and real jamb");

        var obj=new GameObject("Contact fixtures");
        var test=obj.AddComponent<District>();
        test.enabled=false;
        test.ContactFixtures();
        var hillBus=crowd.Find(a=>a.hill!=null);
        Expect(hillBus!=null,"real central bus route used");
        if(hillBus!=null)test.BusYieldFixtures(hillBus.hill);
        failures+=test.failures;
        Destroy(obj);
        if(failures==0)Debug.Log("ROUTE PASS – contacts");
        else Debug.LogError($"CONTACT FAIL {failures}");
        Application.Quit(failures==0?0:2);
    }

    void ContactFixtures(){
        var r=new Ride{label="test",style=5,h=compact,p=new(-7,-6)};
        ride=r;rides.Add(r);driving=true;alarmAt=100;
        RoundBase(V.zero,.145f);
        Expect(!CanWalk(new(.45f,0))&&CanWalk(new(.34f,.34f)),"circular lamp foot, no square corner snag");
        Expect(Free(r,new(r.width+.16f,0),0)&&!Free(r,new(r.width+.13f,0),0),"compact has its real side clearance");

        V nose=F(34),edge=Right(nose)*(r.width+.039f)+nose*(r.half+.026f);
        Expect(Blocked(r,-edge,34,out _)==1,"rotated bumper corner contacts post");
        var rounded=BodyShape(0,V.zero,V.up);
        var angular=BodyShape(5,V.zero,V.up);
        Expect(!rounded.Meets(new V(rounded.width-.018f,rounded.half-.018f),.067f,out _)&&
            angular.Meets(new V(angular.width-.018f,angular.half-.018f),.067f,out _),
            "curved hatchback and square compact do not have the same corners");
        r.p=new(0,-6);
        var hit=SweepRide(r,V.up*12,0,out float used);
        Expect(hit.kind==1&&hit.normal.y<-.99f&&used<.5f&&Free(r,r.p,r.yaw),"long motion stops before a thin pole");
        r.p=new(0,-r.half-.16f);
        AdvanceRide(r,V.up*7,0);
        float hp=r.health;
        Expect(r.vel.y<0&&hp<100&&collisions==1,"impact rebounds and applies damage");
        for(int i=0;i<180;i++){clock+=Step;AdvanceRide(r,V.up*7,0);}
        Expect(collisions==1&&r.health==hp,"sustained same contact cannot repeat damage");
        for(int i=0;i<6;i++)AdvanceRide(r,V.down*4,0);
        for(int i=0;i<6;i++)AdvanceRide(r,V.up*7,0);
        Expect(collisions==2&&r.health<hp,"separating then returning rearms impact");

        walls.Clear();roundBases.Clear();

        Block(0,0,2,4.4f);RegisterStreetCar(null,0,whiteTest, V.zero,27,1);
        var bay=streetCars[^1];var hull=CarShape(bay);
        V headOn=bay.p-F(bay.yaw)*(hull.half+r.half-.18f);
        Expect(Blocked(r,headOn,bay.yaw,out _)==2&&!CanWalk(V.zero),"oblique parked car blocks driver and walker");
        V ghost=new(hull.Bounds.xMax-.11f,hull.Bounds.yMin+.11f);
        Expect(CanWalk(ghost,.22f),"empty diagonal of parked broad-phase AABB is truly walkable");
        Expect(SameParkedShape(r,bay),"parked or claimed uses identical hull");
        walls.Clear();parked.Clear();parkedBodies.Clear();streetCars.Clear();
        var other=new Ride{style=2,h=estate,yaw=90};
        rides.Add(other);
        Expect(Blocked(r,new(0,-2.8f),0,out _)==5&&Free(r,new(0,-3.1f),0),"crosswise drivable car");
        rides.Remove(other);

        var traffic=new Agent{route=new V[]{new(-10,0),new(10,0)},length=20,rate=1200,travel=4};
        traffic.Place();crowd.Add(traffic);r.p=V.zero;
        AdvanceAgent(traffic);
        Expect(traffic.p.x< -r.width-traffic.half&&Free(r,r.p,0),"fast crossing traffic cannot pass through the player");
        traffic.p=V.zero;traffic.d=V.down;traffic.motion=V.down*3;
        r.p=new(0,-r.half-traffic.half-.02f);clock+=1;
        AdvanceRide(r,V.up*4,0);
        Expect(Abs(r.lastImpact-7)<.01f&&r.vel.y<0&&Free(r,r.p,0),"head-on impact uses relative velocity");
        driving=false;foot=new(traffic.width+.2f,traffic.half-.02f);r.p=new(-10,5);
        Expect(AgentClips(traffic),"traffic tail cannot clip the player on foot");
        crowd.Clear();

        var walker=new Agent{person=true,route=new V[]{new(-5,0),new(5,0)},length=10,travel=5,rate=1.2f};
        walker.Place();crowd.Add(walker);
        driving=true;r.p=new(0,-r.half-.34f);clock+=1;hp=r.health;
        Expect(CanWalk(new(.55f,0))&&!CanWalk(new(0,.55f))&&Blocked(r,r.p+V.up*.06f,0,out var who)==4&&who==walker,
            "can slip in front of the torso but shoulders remain solid to foot and car");
        AdvanceRide(r,V.up*6,0);
        Expect(r.vel.sqrMagnitude<.01f&&r.health==hp&&walker.detour!=V.zero&&!AgentClips(walker),"contact brakes, no pedestrian damage or overlap");
        for(int i=0;i<60;i++){clock+=Step;StepAside(walker);}
        Expect(Abs(walker.p.x)>r.width+.3f,"walker steps safely aside");
        r.p=new(-7,-6);
        for(int i=0;i<240&&walker.detour!=V.zero;i++){clock+=Step;StepAside(walker);}
        Expect(walker.detour==V.zero&&D(walker.p,walker.At(walker.travel))<.01f,"walker rejoins original route");
        DoorwayPassBy(walker);

        // At an authored corner the bus is not one giant rectangle from
        // mirror to trolley pole. Both solid modules must still cover wheels.
        var articulated=new Agent{bus=true,articulated=true,p=new(68,BusZ(68)),d=V.left,half=9,width=1.32f};
        int modules=TrafficModules(articulated,out var lead,out var following);
        Expect(modules==2&&D(lead.d,following.d)<.34f&&HitsTraffic(lead.p,.031f,articulated)&&
            HitsTraffic(following.p,.031f,articulated),"trolleybus: front and rear both solid on their own frames");
        Expect(!HitsTraffic(lead.p+Right(lead.d)*1.75f,.07f,articulated),"mirror and collector do not widen trolleybus at floor level");
        Expect(HitsTraffic(following.Corner(2)-following.side*.23f,.16f,articulated),"curved rear still protects its painted body");

    }

    void BusYieldFixtures(HillLine line){
        driving=false;below=false;
        crowd.Clear();
        var bus=new Agent{hill=line,bus=true,rate=6.4f,half=6,width=1.32f};
        crowd.Add(bus);
        void Stage(V approximate,V player,string name){
            float nearest=.05f,dist=float.MaxValue;
            for(float q=.05f;q<line.Length;q+=.10f){
                float d=(line.At(q)-approximate).sqrMagnitude;
                if(d<dist){dist=d;nearest=q;}
            }
            bus.travel=nearest;bus.Place();bus.moved=bus.dwell=0;bus.served=-1;bus.since=9;
            foot=player;velocity=walkMotion=V.zero;
            V start=bus.p;
            var ahead=bus.At(bus.travel+bus.half-.16f);
            Expect(dist<.055f&&!HitsTraffic(foot,.32f,bus)&&D(ahead,foot)<bus.width+.53f
                &&!BusYieldToHero(bus),name+": true shape clears the old phantom stop");
            for(int i=0;i<100;i++)Sim(default);
            Expect(D(start,bus.p)>2f&&!HitsTraffic(foot,.32f,bus),name+": bus moves past stationary shoulder without touching");
        }
        Stage(new(772.18f,75.36f),new(766.11f,76.01f),"central avenue");
        Stage(new(772.28f,-168.38f),new(774.95f,-162.81f),"Osvoboditelů");
        bus.hill=new HillLine(new[]{new V(30,40),new V(60,40),new V(60,60),new V(95,60)},System.Array.Empty<V>());
        bus.travel=10;bus.Place();
        foot=new(47.75f,38.04f);walkMotion=V.zero;
        Expect(!BusYieldToHero(bus),"stationary safe shoulder still lets test bus pass");
        walkMotion=V.up*3.35f;
        Expect(!HitsTraffic(foot,.32f,bus)&&BusYieldToHero(bus),"walking toward the actual front sweep yields before contact");
        walkMotion=V.zero;foot=new(47.6f,39.95f);
        V hold=bus.p;
        for(int i=0;i<70;i++)Sim(default);
        Expect(D(hold,bus.p)<.02f&&!HitsTraffic(foot,.32f,bus),"stationary person in path stops the bus, without overlap");
        // Stage a corner where the rear alone can reach empty pavement.
        // Look for a representative corner of its future module; reject
        // points already in the current bus or in the front module.
        bus.articulated=true;bus.half=9;
        bool testedRear=false;
        for(float t=25;t<37&&!testedRear;t+=.43f){
            bus.travel=t+2.15f;bus.Place();
            TrafficModules(bus,out var front,out var rear);
            for(int i=0;i<8;i++){
                V outside=V.Lerp(rear.Corner(i),rear.p,.025f);
                if(front.Meets(outside,.32f,out _)||!rear.Meets(outside,.32f,out _))continue;
                bus.travel=t;bus.Place();
                foot=outside;walkMotion=V.zero;
                if(HitsTraffic(foot,.32f,bus))continue;
                testedRear=BusYieldToHero(bus);
                if(testedRear)break;
            }
        }
        Expect(testedRear,"articulated rear sweep independently detects a future crossing point");
    }

    const int whiteTest=0xc8c8c0;
    bool SameParkedShape(Ride r,Ride bay){
        // The bay's broad bound must not imply a second collider once taken.
        var shape=CarShape(bay);V p=shape.p;
        int parkedKind=ContactAt(r,p,bay.yaw).kind;
        bay.bay.taken=true;rides.Add(bay);
        int ownedKind=ContactAt(r,p,bay.yaw).kind;
        rides.Remove(bay);bay.bay.taken=false;
        return parkedKind==2&&ownedKind==5;
    }
    void DoorwayPassBy(Agent walker){
        driving=false;foot=new(-1.26f,0);velocity=V.zero;
        walker.route=new V[]{new(4.4f,0),new(-4.4f,0)};walker.length=8.8f;walker.travel=4.14f;walker.Place();
        // Preferred side has a real obstruction. The walker must pick the
        // alternate gap without teleporting or permitting a shoulder overlap.
        Block(0,-.66f,4,.36f);
        float biggest=0;bool overlap=false;
        for(int i=0;i<165;i++){
            Sim(new Controls{axes=V.right});
            overlap|=PedestrianBody(walker,walker.p).Meets(foot,.313f,out _);
            biggest=Max(biggest,walker.p.y);
        }
        Expect(foot.x>.75f&&biggest>.45f&&!overlap,"head-on sidewalk passing yields to a real alternate gap");
    }
}
