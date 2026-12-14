using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    bool transitTest;
    void TransitFrames(){
        if(delay-->0)return;
        if(stage==0){
            if(transitStops.Length!=13||transitCovers.Count!=11||transitCovers.Exists(r=>r.stop.id=="16/2")){
                Debug.LogError("TRANSIT missing platform, cover or open-time asymmetry");Application.Quit(2);return;
            }
            var roofNames=new HashSet<string>();
            foreach(var r in transitCovers){
                if(!r.roof||!roofNames.Add(r.roof.name)){
                    Debug.LogError("TRANSIT invalid roof registration");Application.Quit(2);return;
                }
            }
            foreach(var s in transitStops){
                V delta=s.mount-s.node;
                int clear=0;
                for(int i=-6;i<=6;i++)
                    if(!Solid(s.mount+s.along*(i*.4f)-s.back*.83f,.36f))clear++;
                Debug.Log($"TRANSIT {s.id} {s.name}: survey {s.node}, flag {s.mount}, surface {s.mountSurface}, approach {clear}/13");
                if(!s.built||s.mountSurface<0||s.mountSurface==137||delta.magnitude>2.501f||
                   V.Dot(delta,s.back)<-.001f||Mathf.Abs(V.Dot(delta,s.along))>.002f||clear<9){
                    Debug.LogError($"TRANSIT misplaced or blocked {s.id}");Application.Quit(2);return;
                }
            }
        }
        if(stage==8){
            // Pod Babou east, underneath the front edge, before the bench.
            foot=focus=transitCovers[7].p-transitCovers[7].stop.back*.48f;
            Draw(2);
            if(transitCovers[7].roof.enabled||Solid(foot,.38f)){
                Debug.LogError("TRANSIT enclosed shelter or opaque cutaway");Application.Quit(2);return;
            }
            Checkpoint("09-pod-babou-cutaway");
            return;
        }
        if(stage>=9){
            Debug.Log("ROUTE PASS – 13 passenger flags, 11 open shelters, clear approaches & cutaway");
            Application.Quit();
            return;
        }
        var shots=new (string title,V target,float orbit,bool close)[]{
            ("01-prace",new(274,22),0,false),
            ("02-miru",new(584,125),-14,false),
            ("03-u-zamku",new(389,229),11,false),
            ("04-cepkov",new(365,590),55,false),
            ("05-pod-babou",new(87,984),29,true),
            ("06-druzstevni-flag",new(480,1223),85,true),
            ("07-druzstevni-cover",new(514,1287),-85,true),
            ("08-slunecna",new(622,979),-25,false)
        };
        var shot=shots[stage];foot=focus=shot.target;
        Orbit(0,0,true);Orbit(shot.orbit,shot.close?600:0,false);
        Draw(2);
        Checkpoint(shot.title);
    }
}
