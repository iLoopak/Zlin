using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    bool gahurovaCheck;
    int ghLeg,ghTicks;
    int ghSurfaceShot;
    static readonly bool GhSurfaceFrames=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-gahurovaFabricFrames")>=0;
    static readonly V[] ghWaypoints={
        new(398,253),new(397.7f,GhStepZ(13)+.31f),new(397.41f,GhEndZ),
        new(387.58f,GhAxis(387.58f)),new(369.7f,262.61f),new(397.41f,GhEndZ),
        new(402.09f,GhEndZ),new(397.41f,GhEndZ),new(398,252.91f)
    };
    void GhFail(string why){
        Debug.LogError($"GAHUROVA {why}; leg {ghLeg}, foot {foot}, below={below}");
        Application.Quit(2);
    }
    void GahurovaFrames(){
        if(delay-->0)return;
        if(stage<=1){
            // Player shots registered against corners in the north-up chart.
            driving=true;below=false;ride.inPracePassage=false;
            motionless(stage==0?new(387.58f,261.76f):new(388.17f,368.4f),stage==0?0:127);
            magnification=1;orbit=desiredOrbit=0;
            Draw(2);
            if(stage==1&&Grade(car.x,car.y)-TerrainHeight(car.x,car.y)<7){
                GhFail("lower street not separated");return;
            }
            Checkpoint(stage==0?"01-gahurova":"02-most-travnik");return;
        }
        if(stage==2&&GhSurfaceFrames&&ghSurfaceShot<3){
            var (mark,where,turn,lower)=ghSurfaceShot switch{
                0=>("08-z106-nadrazi",new V(368.95f,262.55f),62f,false),
                1=>("09-z106-vychod",new V(402.24f,264.95f),-110f,false),
                _=>("10-z106-chodba",new V(378.2f,GhAxis(378.2f)),63f,true)
            };
            driving=false;below=lower;foot=focus=where;velocity=walkMotion=V.zero;
            magnification=.76f;orbit=desiredOrbit=turn;Draw(2);
            Debug.Log($"Z106 FABRIC {(GhFabricReference?"reference":"fabric")} {mark}");
            CaptureFrame(Path.Combine(folder,mark+".png"));
            ghSurfaceShot++;delay=4;return;
        }
        if(stage==2){
            below=false; // the lower preview camera never carries the floor into the route
            for(float z=255;z<270;z+=.2f){
                V upper=new(387.58f,z);
                if(DriveLimit(upper)||OnGhLevel(upper,false)||!PassageClear(upper,.35f)){
                    GhFail("upper road blocked or wrong floor");return;
                }
            }
            if(!DriveLimit(new(397.7f,258))||!DriveLimit(new(397.38f,264.5f))){
                GhFail("road vehicle allowed in foot tunnel");return;
            }
            driving=below=false;
            magnification=1;orbit=desiredOrbit=0;
            motionless(ghWaypoints[3],0); // car is on the road directly above the walker
            velocity=walkMotion=V.zero;foot=focus=new(398.02f,251.77f);
            Draw(2);Checkpoint("03-schody-od-zamku");return;
        }
        // Only ordinary walking controls from the first stair until return.
        for(int i=0;i<18;i++){
            if(++ghTicks>90*14){GhFail("walk blocked");return;}
            V delta=ghWaypoints[ghLeg]-foot;
            if(delta.magnitude<.21f){
                bool lower=ghLeg is 1 or 2 or 3 or 5 or 7;
                if(lower!=below){GhFail("wrong floor");return;}
                if(ghLeg==3){
                    if(!HitsRide(foot,.3f)||HitsRide(foot,.3f,belowStreet:true)||NearRide()!=null||
                        !CanWalk(foot)||GhClear(foot+V.up*1.35f,.32f)||Grade(foot.x,foot.y)-LowLevel(foot.x,foot.y)<3){
                        GhFail("deck collision, wall or boarding leak");return;
                    }
                }
                int done=ghLeg++;
                ghTicks=0;
                if(ghLeg==ghWaypoints.Length){
                    Debug.Log("ROUTE PASS – GAHUROVA PASS: 26 steps both ways, three mouths, covered footway under occupied deck, Trávník vertical separation.");
                    Application.Quit();return;
                }
                if(done is 1 or 3 or 4 or 6){
                    Draw(2);
                    Checkpoint(done switch{1=>"04-mezipodesta",3=>"05-pod-ulici",4=>"06-nadrazi",_=>"07-vychod"});
                    return;
                }
                delta=ghWaypoints[ghLeg]-foot;
            }
            Sim(new Controls{axes=delta});
            if(i%3==2)Draw(3*Step);
        }
        void motionless(V p,float heading){car=focus=p;yaw=heading;ride.vel=V.zero;ride.steer=0;}
    }
}
