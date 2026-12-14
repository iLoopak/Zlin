using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    bool pracePassageCheck,passageSeenLow,passageShot,passageSawDeck,passageBoarding,passageSideFit;
    int passageTicks,passageLeg,passageStartContacts;
    const float PassStartNorth=44.04f,PassStartSouth=-49.12f,StairTrack=2.27f;
    static float PassHeading(bool south)=>south?Angle(new V(.055f,-1)):Angle(new V(-.055f,1));
    void PraceFail(string s){Debug.LogError($"PRACE {s} @ {Target}, arm {ride?.inPracePassage}");Application.Quit(2);}
    void StartPassageRide(bool south){
        bool wasDriving=driving;
        ride.p=focus=OnSlot(0,south?PassStartNorth:PassStartSouth);
        yaw=PassHeading(south);
        ride.inPracePassage=false;ride.vel=V.zero;ride.steer=0;below=false;
        foot=car+Right(F(yaw))*1.56f;
        if(!wasDriving)Sim(new Controls{use=true}); // permitted independent test spawn, then ordinary controls
        passageSeenLow=passageShot=passageSawDeck=passageBoarding=passageSideFit=false;passageStartContacts=collisions;passageTicks=0;
        magnification=1;orbit=desiredOrbit=0;
        Draw(2);
    }
    // Optional real camera comparisons before the normal two-way route.
    int gateOneView;
    void GateOneFrames(){
        var view=gateOneView++ switch{
            0=>("01-jednicka",new V(204.20f,52.95f),1f,0f),
            1=>("02-vylohy",new V(204.50f,56.35f),.63f,0f),
            2=>("03-prah",new V(204.50f,60.30f),.73f,0f),
            3=>("04-pruchod",new V(204.50f,68.10f),.73f,0f),
            _=>("05-zavod",new V(204.70f,79.70f),1f,180f)
        };
        foot=focus=view.Item2;magnification=view.Item3;orbit=desiredOrbit=view.Item4;
        Draw(2);
        Debug.Log($"GATE ONE {view.Item1} tilt={tilt:F1} yaw={bearing:F1} distance={zoom:F1}");
        CaptureFrame(System.IO.Path.Combine(folder,view.Item1+".png"));
        delay=4;
    }
    void PracePassageFrames(){
        if(delay-->0)return;
        if(stage==0&&gateOneView<5&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-gateOneFrames")>=0){
            GateOneFrames();return;
        }
        if(stage==0){
            float steep=0,clear=99;
            for(float q=LowerSouth;q<LowerNorth-.12f;q+=.12f){
                float a=LaneGround(Axis(q),q),b=LaneGround(Axis(q+.12f),q+.12f);
                steep=Max(steep,Abs(a-b)/.12f);
                if(q>=SouthSill&&q<=NorthSill)
                    clear=Min(clear,Grade(Axis(q),q)-a);
            }
            if(steep>.25f||clear<4.2f){PraceFail($"ramp grade {steep:F3}, headroom {clear:F2}");return;}
            Debug.Log($"PRACE surveyed play grade {steep:P1} max, {clear:F2}m lowest central deck gap.");
            StartPassageRide(true);
            if(!driving){PraceFail("no entry from the photographed north landing");return;}
            Checkpoint("01-sever-stejny-pohled");return;
        }
        if(stage==3){
            StartPassageRide(false);
            if(!driving){PraceFail("no entry from the south approach");return;}
            Checkpoint("03-jih-rampa");return;
        }
        if(stage==6){
            // The independent walking probe starts on the old upper
            // stair apron, not behind the now-parked test car in the lane.
            driving=false;below=false;Repair(ride);
            foot=focus=OnSlot(StairTrack,StairSouth-1.6f);
            velocity=V.zero;walkMotion=V.zero;passageLeg=0;passageTicks=0;
            passageSeenLow=false;Draw(2);stage++;return;
        }
        if(stage==1||stage==2||stage==4||stage==5){
            bool south=stage<3;
            float aimZ=south?PassStartSouth-1.25f:PassStartNorth+1.25f;
            V aim=OnSlot(0,aimZ);
            for(int i=0;i<18;i++){
                if(++passageTicks>90*38){PraceFail("timed out driving through");return;}
                // Still the ordinary controller and the actual swept chassis.
                bool stopToBoard=south&&passageShot&&!passageBoarding&&car.y>6;
                Sim(stopToBoard?new Controls{brake=true}:Drive(aim,4.65f));
                if(stopToBoard&&Abs(speed)<.05f){
                    V waiting=car;
                    Sim(new Controls{use=true});
                    if(driving||!below||NearRide()!=ride||D(foot,waiting)>3.4f){
                        PraceFail($"could not safely alight underground: {warning}");return;
                    }
                    Sim(new Controls{use=true});
                    if(!driving||!ride.inPracePassage){PraceFail("could not board from lower deck");return;}
                    passageBoarding=true;
                    Debug.Log("PRACE stopped, alighted, and boarded again on the lower deck.");
                }
                if(i%3==2)Draw(3*Step);
                passageSeenLow|=ride.inPracePassage;
                if(car.y>=5&&car.y<=25&&ride.inPracePassage){
                    if(!LowerIsolated(ride,CarShape(ride))){PraceFail("street layer leaked into the tunnel");return;}
                    if(HitsRide(car,.4f)||!HitsRide(car,.4f,belowStreet:true)){
                        PraceFail("same X/Z must only collide with the correct deck");return;
                    }
                    // Ordinary upper ride is not armed merely by crossing
                    // the plan-view slot above the lower passage.
                    V onRoad=OnSlot(0,car.y);
                    if(CanApproachLower(new Ride{style=3,p=onRoad},BodyShape(3,onRoad,V.right))){
                        PraceFail("upper road triggered the lower entry");return;
                    }
                    if(!passageSideFit){
                        var wallSide=BodyShape(ride.style,car+new V(1.05f,0),F(yaw));
                        if(ContactFor(ride,wallSide).kind!=1){PraceFail("lane retaining edge allowed body through");return;}
                        passageSideFit=true;
                    }
                    passageSawDeck=true;
                    if(!passageShot&&Abs(car.y-15)<1.7f){
                        passageShot=true;Draw(1);
                        Checkpoint(south?"02-prujezd-pod-ulici":"04-navrat-pod-ulici");return;
                    }
                }
                if(south?car.y<aimZ+1.8f:car.y>aimZ-1.8f){
                    if(!passageSeenLow||!passageShot||!passageSawDeck||!passageSideFit||south&&!passageBoarding||
                        ride.inPracePassage||collisions!=passageStartContacts){
                        PraceFail($"invalid exit, crossed={passageSeenLow}, body={passageSawDeck}, contacts={collisions-passageStartContacts}");return;
                    }
                    Debug.Log($"PRACE passed {(south?"southbound":"northbound")} on the lower lane, no contacts.");
                    if(south){stage=3;return;}
                    stage=6;return;
                }
            }
            return;
        }
        var goals=new[]{
            OnSlot(StairTrack,SouthSill+1),OnSlot(StairTrack,StairSouth-1.6f),
            OnSlot(StairTrack,SouthSill+1),OnSlot(0,34.9f),OnSlot(0,44.08f),
            // Same plaza path as a player. Step round the through flow
            // before joining the centre of the distinct Building 1 gate.
            new V(206.62f,52.7f),new V(206.62f,57.7f),new V(204.5f,60.1f),
            new V(204.5f,69),new V(204.5f,78.5f),new V(204.5f,61.8f),
            new V(206.62f,57.7f),new V(206.62f,52.7f)
        };
        for(int i=0;i<18;i++){
            if(++passageTicks>90*72){PraceFail($"pedestrians blocked on leg {passageLeg}");return;}
            V aim=goals[passageLeg];
            if(D(foot,aim)<.25f){
                if((passageLeg==0||passageLeg==2||passageLeg==3)&&!below||
                    (passageLeg==1||passageLeg>=4)&&below){PraceFail($"wrong pedestrian layer on leg {passageLeg}");return;}
                if(++passageLeg>=goals.Length){
                    if(!passageSeenLow){PraceFail("stairs not registered");return;}
                    Debug.Log("ROUTE PASS – Podchod by car twice, existing pedestrian stairs and Building 1 walk both ways.");
                    Application.Quit();return;
                }
                passageTicks=0;
                if(passageLeg==9){Draw(2);Checkpoint("05-brana-s-dlazbou");return;}
            }
            V delta=goals[passageLeg]-foot;
            if(passageLeg<=2&&Abs(delta.y)>1f)delta=new((Axis(foot.y)+StairTrack-foot.x)*6,Sign(delta.y));
            if(passageLeg==3&&Abs(delta.y)>1f)delta=new((Axis(foot.y)-foot.x)*2.6f,Sign(delta.y));
            if(passageLeg==4&&Abs(delta.y)>1f)delta=new((Axis(foot.y)-foot.x)*4.3f,Sign(delta.y));
            Sim(new Controls{axes=delta});
            passageSeenLow|=below;
            if(i%3==2)Draw(3*Step);
        }
    }
}
