using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    bool brezWalkProof;
    int brezPoint;
    void BrezWalkFrames(){
        if(delay-->0)return;
        void Fail(string why){
            Debug.LogError($"BŘEZNICKÁ WALK {why}; phase {stage}:{brezPoint} at {Target}");
            Application.Quit(2);
        }
        bool active=brezWalk!=null;
        string[] args=stage<3?System.Environment.GetCommandLineArgs():null;
        bool close=args!=null&&System.Array.IndexOf(args,"-brezWalkPavingDetail")>=0;
        if(stage==0){
            bool world=System.Array.IndexOf(args,"-brezWalkWorldStone")>=0;
            bool reference=ClassicMap||System.Array.IndexOf(args,"-brezWalkBase")>=0||
                System.Array.IndexOf(args,"-brezWalkOriginal")>=0;
            if(close&&active&&brezWalk.directionCourses==world){
                Fail("unexpected paving finish (stale layout or ignored reference switch)");return;
            }
            if(active)Debug.Log("BŘEZNICKÁ PAVERS "+(brezWalk.directionCourses?"tangent courses + mitred header":"legacy world grid"));
            V low=new(56.6124f,-92.2548f);
            if(reference==active||(ZoneEdge(low)>0)!=active||DriveZoneEdge(low)>=0||
               (ZoneEdge(new V(-30.8f,-20.3f))<=0)||(ZoneEdge(new V(87.55f,-40.2f))<=0)||
               ZoneEdge(new V(47,-105))>=0||BrezPatchGrade(99,-35,out _)){
                Fail("sheet, original ties, off-route guard or statue grade");return;
            }
        }
        if(stage<3){
            var shot=stage==0?("01-zapadni-styk",new V(-27.9f,-22.3f),130f):
                     stage==1?("02-oblouk-na-svahu",new V(57.7f,-90.7f),332f):
                              ("03-vychodni-navrat",new V(84.6f,-46.1f),26f);
            foot=focus=shot.Item2;orbit=desiredOrbit=facing=shot.Item3;
            magnification=stage==1&&close?.72f:1f;hideHud=true;
            Draw(2);Checkpoint(shot.Item1);return;
        }
        if(!active){Debug.Log("ROUTE PASS – Březnická reference; outside the old boundary stays closed.");Application.Quit();return;}
        V[] route=brezWalk.axis;
        V Point(int i){
            int k=stage==3?i:route.Length-1-i;
            // Start beyond the original street fixture on the far end of
            // the west pavement, still 3.2 m before its old play boundary.
            if(k==0)return V.Lerp(route[0],route[1],.52f);
            return k==route.Length-1?V.Lerp(route[k-1],route[k],.82f):route[k];
        }
        if(brezPoint==0){
            for(int i=1;i<route.Length;i++){
                V a=Point(i-1),b=Point(i);
                int n=Mathf.CeilToInt(D(a,b)/.19f);
                for(int j=0;j<=n;j++){
                    V p=V.Lerp(a,b,(float)j/n);
                    if(Solid(p,.39f)){Fail($"blocked walkway {p}");return;}
                }
            }
            foot=focus=Point(0);velocity=walkMotion=V.zero;
            brezPoint=1;Draw(2);return;
        }
        for(int i=0;i<18;i++){
            if(++ticks>90*430){Fail("movement timeout");return;}
            V aim=Point(brezPoint);
            if(D(foot,aim)<.20f){
                if(++brezPoint==route.Length){
                    if(collisions!=0){Fail("contact");return;}
                    Debug.Log($"BŘEZNICKÁ WALK pass {stage-3}, both original ties crossed, {Target}, no contact");
                    if(stage==4){Debug.Log("ROUTE PASS – Březnická foot loop, both travel directions.");Application.Quit();}
                    else {stage++;brezPoint=0;}
                    return;
                }
                continue;
            }
            Sim(new Controls{axes=aim-foot});
            if(i%3==2)Draw(3*Step);
        }
    }
}
