using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    bool sportovniProof;
    int sportovniPoint;
    static readonly V[] sportDriveProof={
        new(641.192f,1100.736f),new(653.89f,1132.1958f),
        new(658.3372f,1143.196f),new(677.1137f,1190.9215f),
        new(681.8631f,1202.3637f),new(689.33f,1220.36f),
        new(692.0031f,1226.812f),new(692.8106f,1235.4954f),
        new(689.7463f,1243.7514f),new(683.2424f,1250.0537f),
        new(680.8804f,1250.9506f),new(668.4523f,1255.6344f),
        new(667.5782f,1255.4092f),new(649.8f,1262.60f),
    };
    static readonly V[] sportWestProof={
        new(641.41f,1094.678f),new(660.8028f,1142.1858f),
        new(658.3372f,1143.196f),new(638.274f,1151.341f),
        new(614.518f,1160.996f),
    };
    static readonly V[] sportStepProof={
        new(662.811f,1257.338f),new(667.69f,1255.51f),
        new(668.4523f,1255.6344f),new(672.9123f,1265.0006f),new(674.35f,1266.08f),
    };

    void SportovniFrames(){
        if(delay-->0)return;
        void Fail(string why){
            Debug.LogError($"SPORTOVNÍ {why}; phase {stage}:{sportovniPoint} at {Target}");
            Application.Quit(2);
        }
        bool active=sportovni!=null;
        if(stage==0){
            bool reference=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-sportovniBase")>=0;
            if(reference==active||!okruzniBlock){Fail("unexpected sheet state");return;}
            if((ZoneEdge(new V(682,1202.7f))>0)!=active||
               (DriveZoneEdge(new V(682,1202.7f))>0)!=active||
               DriveZoneEdge(new V(693.15f,1197.55f))>=0||ZoneEdge(new V(679,1273))>=0||
               ZoneEdge(new V(645,1050))<.8f){
                Fail("main entrance / private-drive / northern park boundary");return;
            }
        }
        if(stage<3){
            var shot=stage==0?("01-spoj-668",new V(666.5f,1160),24f):
                     stage==1?("02-asfalt-1196",new V(682.2f,1200.4f),200f):
                              ("03-schody",new V(671.9f,1264.6f),208f);
            foot=focus=shot.Item2;orbit=desiredOrbit=facing=shot.Item3;magnification=1;hideHud=true;
            Draw(2);Checkpoint(shot.Item1);return;
        }
        if(!active){Debug.Log("ROUTE PASS – Sportovní reference, old limits.");Application.Quit();return;}
        if(stage==3&&sportovniPoint==0){
            float old=float.PositiveInfinity,run=(SportTreadEnd-SportTreadStart)/SportRisers;
            for(int j=0;j<SportRisers;j++){
                V p=SportStairPt(SportTreadStart+(j+.50f)*run,0);
                if(!SportStairFloor(p,out float h)||!HeroCanWalk(p)||j>0&&(old-h<.07f||old-h>.185f)){
                    Fail($"tread {j+1} {p}");return;
                }
                old=h;
            }
            if(SportStairFloor(new V(670.08f,1258.1f),out _)){Fail("the road apron was raised");return;}
        }
        int pass=stage-3;
        bool walking=pass<2,reverse=pass==3;
        V[] path=pass==0?sportWestProof:pass==1?sportStepProof:sportDriveProof;
        V Point(int i)=>path[reverse?path.Length-1-i:i>=path.Length?2*path.Length-2-i:i];
        if(sportovniPoint==0){
            for(int i=1;i<path.Length;i++){
                int n=Mathf.CeilToInt(D(path[i],path[i-1])/.19f);
                for(int j=0;j<=n;j++){
                    V p=V.Lerp(path[i-1],path[i],(float)j/n);
                    if(walking?Solid(p,.36f):DriveZoneEdge(p)<1.07f||Solid(p,1.07f)){
                        Fail($"preflight {p}");return;
                    }
                }
            }
            if(walking){foot=focus=Point(0);velocity=walkMotion=V.zero;}
            else{
                car=focus=Point(0);yaw=Angle(Point(1)-car);
                foot=car+Right(F(yaw))*1.74f;
                ride.vel=V.zero;ride.steer=0;
                if(!driving)Sim(new Controls{use=true});
                if(!driving){Fail("cannot enter test vehicle");return;}
            }
            sportovniPoint=1;Draw(2);return;
        }
        int end=walking?path.Length*2-1:path.Length;
        for(int i=0;i<18;i++){
            if(++ticks>90*520){Fail("route timeout");return;}
            V aim=Point(sportovniPoint);
            if(D(walking?foot:car,aim)<(walking?.19f:sportovniPoint==end-1?1.18f:1.75f)){
                if(++sportovniPoint==end){
                    if(collisions!=0){Fail("contact");return;}
                    Debug.Log($"SPORTOVNÍ pass {pass} complete; at {Target}, no contact");
                    if(pass==3){Debug.Log("ROUTE PASS – Sportovní: two walks and road both ways.");Application.Quit();}
                    else {stage++;sportovniPoint=0;}
                    return;
                }
                continue;
            }
            Sim(walking?new Controls{axes=aim-foot}:Drive(aim,4.95f));
            if(i%3==2)Draw(3*Step);
        }
    }
}
