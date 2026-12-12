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

        var obj=new GameObject("Contact fixtures");
        var test=obj.AddComponent<District>();
        test.enabled=false;
        test.ContactFixtures();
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
        V nose=F(34),edge=Right(nose)*(r.width+.07f)+nose*(r.half+.06f);
        Expect(Blocked(r,-edge,34,out _)==1,"rotated bumper corner contacts post");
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
        Block(0,0,1.9f,4.2f);parked.Add(walls[^1]);
        Expect(Blocked(r,new(0,-4),0,out _)==2&&!CanWalk(V.zero),"parked car blocks driver and walker");
        walls.Clear();parked.Clear();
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
        Expect(!CanWalk(new(.55f,0))&&Blocked(r,r.p+V.up*.06f,0,out var who)==4&&who==walker,"walker is solid to foot and car");
        AdvanceRide(r,V.up*6,0);
        Expect(r.vel.sqrMagnitude<.01f&&r.health==hp&&walker.detour!=V.zero&&!AgentClips(walker),"contact brakes, no pedestrian damage or overlap");
        for(int i=0;i<60;i++){clock+=Step;StepAside(walker);}
        Expect(Abs(walker.p.x)>r.width+.3f,"walker steps safely aside");
        r.p=new(-7,-6);
        for(int i=0;i<240&&walker.detour!=V.zero;i++){clock+=Step;StepAside(walker);}
        Expect(walker.detour==V.zero&&D(walker.p,walker.At(walker.travel))<.01f,"walker rejoins original route");
    }
}
