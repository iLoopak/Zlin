using UnityEngine;
using V=UnityEngine.Vector2;

// ./check.command kopec 1440 833 -svahy -hillActivity
// Follow the normal driving input, not a row of staged cameras. Projection
// tests framing, NOT occlusion; keep the captures for the visual check.
public partial class District {
    HillProbe hillProbe;
    sealed class HillProbe {
        readonly int[] streak;
        readonly bool[] seen;
        readonly int[] bands=new int[8];
        V previous;
        int frames,busy,walkers,cars,buses,shots;
        float metres,quiet,longest;
        public HillProbe(int actors,V start){
            streak=new int[actors];seen=new bool[actors];previous=start;
        }
        public bool Sample(District d){
            metres+=D(previous,d.car);
            previous=d.car;
            frames++;
            bool any=false,portrait=false;
            for(int i=0;i<streak.Length&&i<d.crowd.Count;i++){
                var a=d.crowd[i];
                // No static parking, queue actors or player car. The ordinary
                // roster stays intact throughout the two driving legs.
                if(D(a.p,d.car)>48){streak[i]=0;continue;}
                var at=d.cam.WorldToViewportPoint(Ground(a.p,.92f));
                if(at.z<d.cam.nearClipPlane||at.z>d.cam.farClipPlane||
                    at.x<.025f||at.x>.975f||at.y<.025f||at.y>.975f){
                    streak[i]=0;continue;
                }
                any=true;
                if(++streak[i]<6)continue; // at least 0.2 s, not a corner flash
                if(!seen[i]){
                    seen[i]=true;
                    if(a.person)walkers++;
                    else if(a.bus)buses++;
                    else cars++;
                }
                if(a.person&&at.x>.16f&&at.x<.84f&&at.y>.18f&&at.y<.82f)portrait=true;
            }
            int band=Mathf.Min(7,(int)(metres/250));
            if(any){busy++;bands[band]++;quiet=0;}
            else {quiet+=3*Step;longest=Mathf.Max(longest,quiet);}
            if(d.stage!=12||!portrait||(shots&(1<<band))!=0)return false;
            shots|=1<<band;
            d.CaptureFrame(System.IO.Path.Combine(d.folder,$"svahy-lide-{band+1}.png"));
            d.delay=4;
            return true;
        }
        public bool Report(bool uphill){
            int active=0;
            foreach(int n in bands)if(n>=15)active++;
            Debug.Log($"SVAHY {(uphill?"up":"down")} at {metres:F1} m: walkers={walkers}, cars={cars}, buses={buses}; "+
                $"projected={busy}/{frames}, longest quiet={longest:F1} s, active sectors={active}/8 ({string.Join(",",bands)})");
            return walkers>=8&&cars>=2&&active>=7&&busy*5>=frames&&longest<36;
        }
    }
}
