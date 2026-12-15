using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector2;
using static UnityEngine.Mathf;

public partial class District {
    bool vrsavaProof;
    V[] walkTrailKeys;
    int trailKey,trailSteps;
    float trailTravel,trailStill;
    void StopTrailProof(string why){
        Debug.LogError("VRŠAVA FAIL – "+why);Application.Quit(2);
    }
    void VrsavaFrames(){
        if(delay-->0)return;
        if(stage==0){
            bool reference=TrailFlag("-vrsavaBase");
            if(reference){
                if(vrsava!=null||CanWalk(new V(2018.2f,1489f))){StopTrailProof("reference opened a detached path");return;}
                Debug.Log("ROUTE PASS – original S2 still ends at X=900.");
                Application.Quit();return;
            }
            if(vrsava==null){StopTrailProof("trail was not loaded");return;}
            var route=new List<V>();
            foreach(var leg in vrsava.legs){
                V a=leg.keys[0];
                if(route.Count==0)route.Add(a);
                for(int i=1;i<leg.keys.Length;i++){
                    var b=leg.keys[i];
                    int n=CeilToInt(D(a,b)/1.52f);
                    for(int j=1;j<=n;j++){
                        V p=V.Lerp(a,b,j/(float)n),q=route[^1];
                        if(!CanWalk(p,.36f)||p.x>903&&StredovaDriveEdge(p)<0&&CanDrive(p,Angle(p-q))){
                            StopTrailProof($"route or car aperture {leg.id} at {p}");return;
                        }
                        if(Abs(Grade(p.x,p.y)-Grade(q.x,q.y))>Max(.16f,D(p,q)*.61f)){
                            StopTrailProof($"height break between {q} and {p}");return;
                        }
                        route.Add(p);
                    }
                    a=b;
                }
            }
            if(CanWalk(new V(2300,1607))||CanDrive(new V(1065.4f,1141.8f),70)){
                StopTrailProof("out-of-route foot or car access");return;
            }
            walkTrailKeys=route.ToArray();
            Debug.Log($"VRŠAVA static: {walkTrailKeys.Length} points, no vehicle aperture on the forest route, contiguous approaches.");
            foot=focus=walkTrailKeys[0];velocity=V.zero;trailKey=1;hideHud=true;
            stage++;return;
        }
        if(stage==1||stage==2){
            int dir=stage==1?1:-1;
            // Real walking integrator, key directions only; unchanged fixed
            // collision and vertical footing. Freeze unrelated cars in this
            // test so proofs of topology cannot depend on traffic timing.
            for(int tick=0;tick<256;tick++){
                V aim=walkTrailKeys[trailKey];
                if(D(foot,aim)<.17f){
                    trailKey+=dir;
                    if(trailKey>=walkTrailKeys.Length||trailKey<0){
                        Debug.Log($"VRŠAVA {(dir>0?"outward":"return")} walked {trailTravel:F1} m in {trailSteps*Step:F1}s.");
                        if(dir>0)trailKey=walkTrailKeys.Length-2;
                        trailTravel=trailStill=0;trailSteps=0;velocity=V.zero;
                        stage++;return;
                    }
                    continue;
                }
                V was=foot;
                MoveOnFoot(new Controls{axes=aim-foot},3.38f);
                float dd=D(was,foot);trailTravel+=dd;trailSteps++;
                trailStill=dd<.001f?trailStill+Step:0;
                if(trailSteps>110000||trailStill>2.65f){StopTrailProof($"walk stalled at {foot}, aim {aim}");return;}
            }
            return;
        }
        if(stage<=7||(stage==8&&TrailFlag("-vrsavaLandingFrame"))){
            var views = new[]{
                ("01-napojs2",vrsava.legs[0].keys[3],285f),
                ("02-prechod",vrsava.legs[3].keys[0],287f),
                ("03-z-parkove-cesty",vrsava.legs[14].keys[0],225f),
                ("04-vstup-do-lesa",vrsava.legs[19].keys[0],241f),
                ("05-les-horni-vrsava",vrsava.legs[^1].keys[^1],66f),
                ("06-navaznost-dlazby",new V(1072f,1161.91f),317f)
            };
            var shot=views[stage-3];foot=focus=shot.Item2;velocity=V.zero;
            magnification=1.03f;orbit=desiredOrbit=shot.Item3;hideHud=true;
            Draw(2);Checkpoint(shot.Item1);return;
        }
        if(TrailFlag("-vrsavaFloraFrames")&&FloraProofViews(stage-(TrailFlag("-vrsavaLandingFrame")?9:8)))return;
        Debug.Log("ROUTE PASS – Vršava foot-only, independent seams, both walking directions.");
        Application.Quit();
    }
}
