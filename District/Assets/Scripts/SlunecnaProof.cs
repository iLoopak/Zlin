using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    bool slunecnaProof;
    int slunecnaPoint;
    static readonly V[] slunecnaDriveEast={
        new(641.4f,973.86f),new(655.16f,973.49f),new(662.09f,973.64f),
        new(684.96f,976.27f),new(712.93f,980.18f),new(747.34f,986.46f),new(770.4f,992.88f)
    };
    static readonly V[] slunecnaDriveWest={
        new(770.3f,997.53f),new(746.25f,991.11f),new(712.05f,984.78f),
        new(684.34f,980.86f),new(661.53f,978.22f),new(655.10f,978.11f),new(641.1f,978.48f)
    };
    void SlunecnaFrames(){
        if(delay-->0)return;
        if(stage==0 && slunecnaBlock){
            foreach(var path in new[]{slunecnaFoot,slunecnaDriveEast,slunecnaDriveWest})
                for(int i=1;i<path.Length;i++){
                    int n=Mathf.CeilToInt(D(path[i],path[i-1])/.25f);
                    for(int j=0;j<=n;j++){
                        V p=V.Lerp(path[i-1],path[i],(float)j/n);
                        if(Solid(p,path==slunecnaFoot?.38f:1.04f)){
                            Debug.LogError($"SLUNECNA blocked {p}");Application.Quit(2);return;
                        }
                    }
                }
        }
        if(stage<3){
            var v=(stage==0?("01-spoj",new V(639.1f,987.3f),1f,54f):
                   stage==1?("02-blok",new V(686.6f,1011.5f),1.1f,19f):
                            ("03-silnice",new V(721.4f,995.7f),1f,61f));
            foot=focus=v.Item2;magnification=v.Item3;orbit=desiredOrbit=v.Item4;hideHud=true;
            Draw(2);Checkpoint(v.Item1);return;
        }
        if(!slunecnaBlock){Debug.Log("ROUTE PASS – original Slunečná visual reference.");Application.Quit();return;}
        if(stage==3){
            foot=focus=slunecnaFoot[0];slunecnaPoint=1;magnification=1;orbit=desiredOrbit=0;
            Draw(2);stage++;
            return;
        }
        if(stage==5||stage==7){
            var lane=stage==5?slunecnaDriveEast:slunecnaDriveWest;
            car=focus=lane[0];yaw=Angle(lane[1]-car);foot=car+Right(F(yaw))*1.74f;
            if(driving){ride.vel=V.zero;ride.steer=0;}
            else Sim(new Controls{use=true});
            if(!driving){Debug.LogError("SLUNECNA could not enter test car.");Application.Quit(2);return;}
            Draw(2);slunecnaPoint=1;stage++;return;
        }
        for(int i=0;i<18;i++){
            if(++ticks>90*155){Debug.LogError($"SLUNECNA timed out {stage}/{slunecnaPoint} at {Target}");Application.Quit(2);return;}
            if(stage==4){
                var path=slunecnaFoot;
                int index=slunecnaPoint<path.Length?slunecnaPoint:2*path.Length-2-slunecnaPoint;
                V q=path[index];
                if(D(foot,q)<.19f){
                    if(++slunecnaPoint>=2*path.Length-1){
                        Debug.Log("SLUNECNA route walked in both directions.");stage++;return;
                    }
                    continue;
                }
                Sim(new Controls{axes=q-foot});
            }else{
                var lane=stage==6?slunecnaDriveEast:slunecnaDriveWest;
                V q=lane[slunecnaPoint];
                float gap=D(car,q);
                if(gap<(slunecnaPoint==lane.Length-1?1.3f:3.1f)){
                    if(++slunecnaPoint==lane.Length){
                        if(collisions!=0){Debug.LogError("SLUNECNA impact on the new block.");Application.Quit(2);return;}
                        Debug.Log($"SLUNECNA driven {(stage==6?"east":"west")} to {car} with no impact.");
                        if(stage==8){Debug.Log("ROUTE PASS – Slunečná, both travel directions.");Application.Quit();}
                        else stage++;
                        return;
                    }
                    continue;
                }
                Sim(Drive(q,7.3f));
            }
            if(i%3==2)Draw(Step*3);
        }
    }
}
