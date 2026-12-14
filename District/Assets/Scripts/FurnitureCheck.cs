using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

// ./check.command furniture 1440 833 -fast -furnitureCheck -batchmode
// Add -furnitureFrames for matched Ranní views; use -benchFrames with
// -benchCheck for the existing Park Komenského wood-seating pair.
public partial class District {
    bool furnitureCheck,furnitureFrames;
    int furnitureStage,furnitureDelay;
    LooseProp furnitureSubject;
    V furnitureStart,furnitureAim;
    bool FindLooseApproach(LooseProp p,Ride r,out V start,out V aim){
        foreach(float yaw in new[]{47f,18,0,65,90,135,180,215,253,270,310,330}){
            V d=F(yaw);
            var border=p.p-d*(BodyShape(r.style,p.p,d).half+p.standing.Radius(-d)+.13f);
            for(float q=0;q<1.6f;q+=.03f){
                V at=border+d*q;
                var hit=ContactAt(r,at,yaw);
                if(hit.kind==0)continue;
                start=at-d*.045f;aim=d;
                if(hit.prop==p&&q>0&&Free(r,start,yaw))return true;
                break;
            }
        }
        start=aim=V.zero;return false;
    }
    LooseProp FindLoose(V p,LooseKind kind){
        foreach(var c in looseCells.Values)foreach(var a in c.props)
            if(a.profile.kind==kind&&(a.p-p).sqrMagnitude<.0016f)return a;
        return null;
    }
    void CheckFurniture(){
        if(furnitureStage>0){FurnitureFrame();return;}
        int n=0,bin=0,binMobile=0,seat=0,seatMobile=0,shopEdge=0;
        var siteTotals=new Dictionary<LooseSite,(int n,int reachable)>();
        bool exactlyOne=true,bounds=true,noDuplicate=true;
        var unique=new HashSet<V>();
        foreach(var cell in looseCells.Values)foreach(var p in cell.props){
            noDuplicate&=unique.Add(p.p);
            int copies=walls.FindAll(w=>w==p.upright).Count;
            exactlyOne&=p.reachable?copies==1&&Solid(p.p,.035f)&&looseByWall[p.upright]==p:copies==0;
            bounds&=p.shift.magnitude<=p.profile.slideMax;
            if(p.site==LooseSite.CentreEdge){shopEdge++;continue;}
            switch(p.profile.kind){
                case LooseKind.ParkBench:
                    n++;siteTotals.TryGetValue(p.site,out var s);
                    siteTotals[p.site]=(s.n+1,s.reachable+(p.reachable?1:0));break;
                case LooseKind.ShelterSeat:
                    seat++;if(p.reachable)seatMobile++;break;
                case LooseKind.LitterBin:
                    bin++;if(p.reachable)binMobile++;break;
            }
        }
        foreach(var row in siteTotals)Note($"PROP AUDIT {row.Key}: park benches {row.Value.reachable}/{row.Value.n} accessible");
        Note($"PROP AUDIT slat seats {seatMobile}/{seat}, bins {binMobile}/{bin}, spatial cells {looseCells.Count}, props {looseByWall.Count} with collision");
        // A commissioned terrain tile brings measured benches along with
        // it, without a second static footprint. Assert each phase, including
        // the original city with both gates to the expanded survey disabled.
        var audited=new List<(LooseSite site,int total,int reach)>{
            (LooseSite.Site,10,10),(LooseSite.North,7,7),(LooseSite.Centre,89,87),
            (LooseSite.Slope,21,slunecnaBlock?13:12),(LooseSite.Backdrop,7,svahySouth?7:slunecnaBlock?6:0),
            (LooseSite.Ranni,1,1)};
        if(slunecnaBlock)audited.Add((LooseSite.SlunecnaRunout,8,okruzniBlock?8:0));
        if(okruzniBlock)audited.Add((LooseSite.OkruzniVista,14,0));
        int expectedTotal=0,expectedReach=0;
        foreach(var (site,total,reach) in audited){
            expectedTotal+=total;expectedReach+=reach;
            Expect(siteTotals.TryGetValue(site,out var s)&&s.n==total&&s.reachable==reach,$"{site}: exact audited survey count and playable bounds");
        }
        Expect(n==expectedTotal&&siteTotals.Count==audited.Count,"all free wood-seat registration paths are represented");
        // The eastern slat seat at the original Slunečná stop is playable
        // once S1 opens; no second seat, flag, or planted approach is added.
        Expect(seat==11&&seatMobile==(slunecnaBlock?11:10)&&bin==5&&binMobile==5,
            "eleven fitted slat seats respect the current play boundary; five loose bins");
        Expect(bounds&&exactlyOne&&noDuplicate&&shopEdge==edgeProps.Count&&n+seat+bin+shopEdge==looseAnchors.Count&&looseByWall.Count==expectedReach+seatMobile+binMobile+shopEdge,
            "each accessible fixture has one upright owner and every background fixture has zero gameplay blockers");
        Expect(looseWalkway.Count>0&&transitCovers.Count==11&&transitStops.Length==13,
            "built walking lanes and the unchanged transit shelters are present");
        var obj=new GameObject("Furniture behavior fixtures");
        var fixture=obj.AddComponent<District>();fixture.enabled=false;
        fixture.LooseFixtures();
        failures+=fixture.failures;Destroy(obj);
        if(furnitureFrames&&failures==0){
            furnitureSubject=FindLoose(authoredBins[0].p,LooseKind.LitterBin);
            if(furnitureSubject!=null&&FindLooseApproach(furnitureSubject,ride,out furnitureStart,out furnitureAim)){
                furnitureStage=1;FurnitureFrame();return;
            }
            Expect(false,"Ranní bin has a clear player-solver approach");
        }
        FinishFurniture();
    }

    void LooseFixtures(){
        var r=new Ride{label="test",style=3,h=crossover};
        ride=r;rides.Add(r);driving=true;alarmAt=100;
        foreach(var (profile,point,wet) in new[]{
            (woodenBench,new V(24,-9),false),(litterBin,new V(45,-8),true),(shelterSeat,new V(47,22),false)}){
            feelWetness=wet?1:0;
            var p=RegisterLoose(profile,point,LooseSite.Street,12);
            var near=RegisterLoose(profile,point+V.right*3.1f,LooseSite.Street,12);
            Block(point.x+3.45f,point.y+2.7f,.45f,.45f);
            var anchored=walls[^1];
            bool placed=FindLooseApproach(p,r,out var start,out var aim);
            Expect(placed,$"{profile.kind}: contact selects this exact upright owner");
            if(!placed)continue;
            r.p=start;r.yaw=Angle(aim);r.health=100;r.vel=V.zero;
            int n=collisions;float damage;
            for(int i=0;i<20;i++){clock+=Step;AdvanceRide(r,aim*2.35f,r.yaw);}
            damage=r.health;
            for(int i=0;i<20;i++){clock+=Step;AdvanceRide(r,aim*2.35f,r.yaw);}
            Expect(!p.detached&&collisions==n+1&&damage==r.health&&r.health>99,
                $"{profile.kind}: gentle touch stays put, one count on held contact");
            r.p-=aim*.85f;AdvanceRide(r,V.zero,r.yaw);r.p=start;r.health=100;r.vel=aim*12;
            n=collisions;
            for(int i=0;i<5&&!p.detached;i++){
                clock+=Step;DriveStep(r,new Controls{axes=V.up});StepLooseProps();
            }
            for(int i=0;i<90;i++){
                clock+=Step;
                if(r.vel!=V.zero)DriveStep(r,default);
                StepLooseProps();
            }
            Expect(p.detached&&!p.moving&&Abs(p.pose.tip)>72&&Abs(DeltaAngle(p.heading,p.pose.heading))>.2f&&D(point,p.pose.origin)>.38f&&
                   r.health>70&&collisions==n+1,
                $"{profile.kind}: strong {(wet?"wet":"dry")} contact rotates and settles without wrecking or scoring twice");
            Expect(!walls.Contains(p.upright)&&!Solid(point,.06f)&&Solid(p.pose.hull.p,.07f)&&!near.detached&&walls.Contains(anchored),
                $"{profile.kind}: old spot released, real resting hull, neighbor and fixed point unchanged");
            // Both car sweeps and autonomous motion ask the same nearby
            // projected hull. Distinct from the old static rectangle.
            var pedestrian=new Agent{person=true,p=p.pose.hull.p,d=V.up};
            var patrolCar=new Agent{patrol=true,p=p.pose.hull.p,d=V.up};
            Expect(!WalkerFits(pedestrian,pedestrian.p,false)&&AgentClips(patrolCar)&&!Solid(point,.06f),
                $"{profile.kind}: walker and patrol respect the current, not original, position");
            var rest=p.pose.hull.p;ResetLooseProps();ResetLooseProps();
            Expect(!p.detached&&walls.FindAll(w=>w==p.upright).Count==1&&!Solid(rest,.06f)&&detachedProps.Count==0&&movingProps.Count==0,
                $"{profile.kind}: double retry clears projected contact & restores one original hull");
        }

        // A genuine empty walking lane can forbid a final pose even when
        // there is no visible walker on that part of it in this frame.
        var q=new V(17,0);var lane=RegisterLoose(litterBin,q,LooseSite.Street);
        for(int i=0;i<3;i++)crowd.Add(new Agent{person=true,route=new[]{new V(12,.53f),new V(22,.53f)},length=10,p=new V(12,.53f),d=V.right});
        BuildLooseWalkway();
        r.p=new(18,-12);r.vel=V.zero;
        Expect(!TipLooseProp(lane,V.up,10)&&!lane.detached&&walls.Contains(lane.upright),
            "strong furniture contact cannot strand pedestrians by occupying their reserved travel lane");
        crowd.Clear();BuildLooseWalkway();
        Expect(TipLooseProp(lane,V.up,10)&&lane.detached,"same fixture gives way once there is a clear landing");
        ResetLooseProps();

        // A parked car or a stationary walker at the candidate landing
        // takes precedence over scenery motion and keeps the occupant safe.
        var wall=new V(30,-3);
        var spare=RegisterLoose(litterBin,wall,LooseSite.Street);
        Block(30,-2.14f,3.8f,1.3f);
        RegisterStreetCar(null,5,0x354858,new V(30,-2.14f),90,1);
        var bay=streetCars[^1];
        var walker=new Agent{person=true,p=new V(31.03f,-2.62f),d=V.up};
        crowd.Add(walker);
        Expect(!TipLooseProp(spare,V.up,10)&&!spare.detached&&bay.health==100&&walker.bump==null&&walls.Contains(spare.upright),
            "an occupied landing does not move debris through a parked car or a person");
    }

    void FurnitureFrame(){
        if(furnitureDelay-->0)return;
        var r=ride;var p=furnitureSubject;
        string name;
        switch(furnitureStage++){
            case 1:
                if(atmosphere){atmosphere.SetTime(12.6666);atmosphere.Refresh();}
                driving=true;r.p=furnitureStart;r.yaw=Angle(furnitureAim);r.vel=V.zero;r.health=100;
                name="01-kos-ranni-pred.png";break;
            case 2:
                r.vel=furnitureAim*12;
                for(int i=0;i<90;i++){
                    clock+=Step;
                    if(i<4&&!p.detached)DriveStep(r,new Controls{axes=V.up});
                    else if(r.vel!=V.zero)DriveStep(r,default);
                    StepLooseProps();
                }
                Expect(p.detached&&!p.moving&&r.Alive&&Solid(p.pose.hull.p,.07f)&&!Solid(p.p,.055f),
                    "authored Ranní bin settles, real floor clears and the driving car survives");
                Expect(!FindBench(new V(-17,32)).detached&&Solid(new V(-22,33),.10f),
                    "adjacent authored wood bench and fixed trunk are unchanged");
                name="02-kos-ranni-po.png";break;
            case 3:
                ResetLooseProps();
                name="03-kos-ranni-znovu.png";break;
            default:FinishFurniture();return;
        }
        Draw(0);
        Vector3 subject=Ground(p.p+new V(-1.16f,-.08f),.47f);
        cam.fieldOfView=38;
        cam.transform.position=subject+new Vector3(-2.2f,14.2f,-11.5f);
        cam.transform.LookAt(subject);
        CaptureFrame(Path.Combine(folder,name));furnitureDelay=4;
    }
    void FinishFurniture(){
        enabled=false;
        if(failures==0)Debug.Log("ROUTE PASS – shared loose furniture");
        else Debug.LogError($"FURNITURE FAIL {failures}");
        Application.Quit(failures==0?0:2);
    }
}
