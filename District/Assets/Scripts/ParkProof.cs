using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    bool parkProof;
    int parkWaypoint;
    static readonly V[] parkWalk={
        new(459.5f,53),new(464.9f,56.9f),new(470,60.9f),new(474,63),
        new(482,66.45f),new(488,68.6f),new(493,70),new(503,72.05f),
        new(510,72.25f),new(517,71.67f),new(522,71.1f),new(529.2f,69.65f),
        new(535,72.15f),new(541,76.65f),new(549,80.25f),new(559,82.4f),
        new(568,82.9f),new(578,82.6f)
    };
    void ParkGroveFrames(){
        if(delay-->0)return;
        if(ParkArtFlag("-castleTreeProof")){CastleCanopyFrames();return;}
        if(stage==0){
            float len=0;
            for(int i=1;i<parkWalk.Length;i++){
                V a=parkWalk[i-1],b=parkWalk[i];float l=D(a,b);len+=l;
                int n=Mathf.CeilToInt(l/.20f);
                for(int j=0;j<=n;j++){
                    V p=V.Lerp(a,b,j/(float)n);
                    if(Solid(p,.39f)){
                        Debug.LogError($"PARK route obstruction {p}");Application.Quit(2);return;
                    }
                }
            }
            Debug.Log($"PARK clear path and crossings: {len:F1} m");
        }
        if(stage<4){
            var v=(stage==0?("01-alej",parkWalk[6],1f,0f):
                   stage==1?("02-krizeni",parkWalk[12],1f,0f):
                   stage==2?("03-pod-korunami",parkWalk[15],.79f,-24f):
                   ("04-lavicky",new V(543.2f,65.0f),1f,0f));
            foot=focus=v.Item2;magnification=v.Item3;orbit=desiredOrbit=v.Item4;hideHud=true;
            Draw(2);Checkpoint(v.Item1);return;
        }
        if(stage==4){
            foot=focus=parkWalk[0];magnification=1;orbit=desiredOrbit=0;parkWaypoint=1;
            Draw(2);stage++;return;
        }
        for(int i=0;i<18;i++){
            if(++ticks>90*72){Debug.LogError($"PARK timed out at {parkWaypoint}/{foot}");Application.Quit(2);return;}
            V aim=parkWalk[parkWaypoint];
            if(D(foot,aim)<.18f){
                if(++parkWaypoint==parkWalk.Length){
                    Debug.Log("ROUTE PASS – Park Komenského walk, surveyed path and crossing.");
                    Application.Quit();return;
                }
                aim=parkWalk[parkWaypoint];
            }
            Sim(new Controls{axes=aim-foot});
            if(i%3==2)Draw(Step*3);
        }
    }
}
