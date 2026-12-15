using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    bool svahySouthProof;
    int southPoint;
    // The test starts on the old walk, follows the actual branch past the
    // bench to S1/S2, then traverses the west landing and both cul-de-sacs.
    static readonly V[] southWalk={
        new(633.15f,847.70f),new(659.683f,848.5122f),new(680.9154f,847.2172f),
        new(682.8598f,846.7269f),new(684.1414f,851.6755f),new(686.5609f,861.331f),
        new(688.9787f,867.8852f),new(691.1855f,873.8531f),new(693.356f,879.42f),
        new(696.2183f,887.4934f),new(780.0499f,852.8709f),new(783.3852f,880.3405f),
        new(780.0999f,906.4701f),new(773.5767f,927.9546f)
    };
    static readonly V[] southLanding={
        new(634,899.01f),new(667.61f,897.5953f),new(677.067f,893.7167f),new(696.2183f,887.4934f)
    };
    static readonly V[] southSteps={new(720.60f,890.87f),new(726.2986f,903.8099f),new(730.8287f,914.8607f)};
    static readonly V[] southLower={
        new(632,842.91f),new(651.147f,843.3633f),new(672.4168f,842.8677f),
        new(677.947f,842.3444f),new(681.5309f,841.5815f),new(686.2909f,840.3482f),new(762.2507f,811.7248f)
    };
    static readonly V[] southUpper={
        new(636.18f,902.9f),new(670.6112f,900.9819f),new(680.5854f,900.2978f),new(690.449f,897.7296f),
        new(704.4663f,892.7455f),new(718.9087f,887.0404f),new(731.4232f,882.0825f)
    };

    void SvahySouthFrames(){
        if(delay-->0)return;
        void Fail(string why){
            Debug.LogError($"SVAHY SOUTH {why}; phase {stage}:{southPoint} at {Target}");
            Application.Quit(2);
        }
        if(stage==0){
            bool reference=ClassicMap||System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-svahySouthBase")>=0;
            if(reference==svahySouth||!okruzniBlock){Fail("unexpected survey state");return;}
            if((ZoneEdge(new V(706,833))>0)!=svahySouth||ZoneEdge(new V(799,835))>=0||
               ZoneEdge(new V(700,783))>=0||ZoneEdge(new V(646,976))<1){
                Fail("south aperture or old tie");return;
            }
        }
        if(stage<3){
            var shot=stage==0?("01-spoj",new V(640,848),88f):
                     stage==1?("02-terasy",new V(687.5f,864),275f):
                              ("03-vychod",new V(741.4f,868.8f),104f);
            foot=focus=shot.Item2;orbit=desiredOrbit=facing=shot.Item3;magnification=1;hideHud=true;
            Draw(2);Checkpoint(shot.Item1);return;
        }
        if(!svahySouth){Debug.Log("ROUTE PASS – south reference only; new block closed.");Application.Quit();return;}

        int pass=stage-3;
        bool walking=pass<3,reverse=pass==4||pass==6;
        V[] path=pass==0?southWalk:pass==1?southLanding:pass==2?southSteps:pass<5?southLower:southUpper;
        V Point(int i)=>path[reverse?path.Length-1-i:i>=path.Length?2*path.Length-2-i:i];
        if(southPoint==0){
            // Arrange only the start pose of each independent test. In
            // particular, do not rotate a car around inside a dead end.
            for(int i=1;i<path.Length;i++){
                int n=Mathf.CeilToInt(D(path[i],path[i-1])/.20f);
                for(int j=0;j<=n;j++){
                    V p=V.Lerp(path[i-1],path[i],(float)j/n);
                    if(Solid(p,walking?.38f:1.04f)){Fail($"blocked at {p}");return;}
                }
            }
            if(walking){
                foot=focus=Point(0);velocity=walkMotion=V.zero;
            }else{
                car=focus=Point(0);yaw=Angle(Point(1)-car);
                foot=car+Right(F(yaw))*1.74f;
                ride.vel=V.zero;ride.steer=0;
                if(!driving)Sim(new Controls{use=true});
                if(!driving){Fail("cannot enter test vehicle");return;}
            }
            southPoint=1;Draw(2);return;
        }
        for(int i=0;i<18;i++){
            if(++ticks>90*520){Fail("timeout");return;}
            V aim=Point(southPoint);
            if(D(walking?foot:car,aim)<(walking?.19f:southPoint==path.Length-1?1.20f:2.08f)){
                if(++southPoint==(walking?2*path.Length-1:path.Length)){
                    if(collisions!=0){Fail("contact");return;}
                    Debug.Log($"SVAHY SOUTH pass {pass} complete; at {Target}, no contact");
                    if(pass==6){Debug.Log("ROUTE PASS – Slunečná south, 3 walks and 2 roads both ways.");Application.Quit();}
                    else {stage++;southPoint=0;}
                    return;
                }
                continue;
            }
            Sim(walking?new Controls{axes=aim-foot}:Drive(aim,6.1f));
            if(i%3==2)Draw(3*Step);
        }
    }
}
