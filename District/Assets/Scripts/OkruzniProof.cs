using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    bool okruzniProof;
    int okruzniPoint;
    static readonly V[] okruzniSouthWalk={
        new(763.6f,982.61f),new(778.54f,986.5f),new(788.5f,982.29f),
        new(805.81f,974.97f),new(810.33f,973.03f),new(831.08f,964.07f),
        new(836.66f,976.82f),new(840.84f,986.36f)
    };
    static readonly V[] okruzniNorthWalk={
        new(769.7f,1007.0f),new(779.38f,1009.81f),new(787.38f,1012.31f),
        new(815.95f,1021.59f),new(836.3f,1029.12f),new(863.84f,1039.32f),
        new(871.08f,1041.8f),new(886.18f,1049.36f),new(894.51f,1053.53f)
    };
    static readonly V[] okruzniEastDrive={
        new(764.1f,991.11f),new(782.3f,996.13f),new(831.1f,1011.99f),
        new(875.3f,1029.95f),new(893.4f,1038.39f)
    };
    static readonly V[] okruzniWestDrive={
        new(891.41f,1042.76f),new(873.6f,1034.37f),new(829.53f,1016.47f),
        new(780.93f,1000.73f),new(763.26f,995.7f)
    };
    void OkruzniFrames(){
        if(delay-->0)return;
        if(stage==0){
            bool intendedBase=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-okruzniBase")>=0;
            if(intendedBase==okruzniBlock){
                Debug.LogError($"OKRUZNI wrong tile state: installed={okruzniBlock}, expected reference={intendedBase}");
                Application.Quit(2);return;
            }
        }
        if(stage<4){
            var v=(stage==0?("01-prijezd",new V(836.8f,976.92f),1.28f,151f):
                   stage==1?("02-vstup",new V(831.86f,966.24f),1.21f,155f):
                   stage==2?("03-nad-hristem",new V(842.1f,930.78f),1.3f,324f):
                   ("04-spoj-boku",new V(891.34f,1041.4f),.88f,70f));
            foot=focus=v.Item2;magnification=v.Item3;orbit=desiredOrbit=v.Item4;hideHud=true;
            Draw(2);Checkpoint(v.Item1);return;
        }
        if(!okruzniBlock){
            Debug.Log("ROUTE PASS – original S1 reference, no playable S2 traversal.");
            Application.Quit();return;
        }
        V[] Route(int phase)=>phase<=5?okruzniSouthWalk:phase<=7?okruzniNorthWalk:phase<=9?okruzniEastDrive:okruzniWestDrive;
        var path=Route(stage);
        bool walking=stage<=7;
        if(stage%2==0){
            for(int i=1;i<path.Length;i++){
                int n=Mathf.CeilToInt(D(path[i],path[i-1])/.225f);
                for(int j=0;j<=n;j++){
                    V p=V.Lerp(path[i-1],path[i],(float)j/n);
                    if(Solid(p,walking?.34f:1.04f)){
                        Debug.LogError($"OKRUZNI blocked route={stage} at {p}");
                        Application.Quit(2);return;
                    }
                }
            }
            okruzniPoint=1;magnification=1;orbit=desiredOrbit=0;
            if(walking)foot=focus=path[0];
            else{
                car=focus=path[0];yaw=Angle(path[1]-car);foot=car+Right(F(yaw))*1.74f;
                if(driving){ride.vel=V.zero;ride.steer=0;}
                else Sim(new Controls{use=true});
                if(!driving){Debug.LogError("OKRUZNI cannot enter test ride.");Application.Quit(2);return;}
            }
            Draw(2);stage++;return;
        }
        for(int i=0;i<18;i++){
            if(++ticks>90*230){
                Debug.LogError($"OKRUZNI timed out {stage}/{okruzniPoint} at {Target}");
                Application.Quit(2);return;
            }
            int index=walking&&okruzniPoint>=path.Length?2*path.Length-2-okruzniPoint:okruzniPoint;
            V aim=path[index];
            float gap=D(walking?foot:car,aim);
            if(gap<(walking?.19f:okruzniPoint==path.Length-1?1.37f:3.1f)){
                if(++okruzniPoint==(walking?2*path.Length-1:path.Length)){
                    if(walking)Debug.Log($"OKRUZNI walked route {(stage==5?"south forecourt":"north path")} in both directions.");
                    else{
                        if(collisions!=0){Debug.LogError("OKRUZNI unexpected impact.");Application.Quit(2);return;}
                        Debug.Log($"OKRUZNI driven {(stage==9?"east":"west")} to {car} with no impact.");
                    }
                    if(stage==11){Debug.Log("ROUTE PASS – Okružní, both feet and wheels.");Application.Quit();}
                    else stage++;
                    return;
                }
                continue;
            }
            if(walking)Sim(new Controls{axes=aim-foot});
            else Sim(Drive(aim,7.3f));
            if(i%3==2)Draw(Step*3);
        }
    }
}
