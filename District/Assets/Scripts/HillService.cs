using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    const int CastleFitMarker=1;
    const float CastleFitStart=-31,CastleFitFlatIn=-4.5f,CastleFitFlatOut=3,CastleFitEnd=30,CastleFitSide=2.20f;
    // Positive stationing in metres. The other services still use westbound
    // x, but x is ambiguous on the hairpin and almost constant on the bridge.
    sealed class HillLine {
        readonly V[] path;
        readonly float[] distances;
        public readonly float[] stops;
        public float Length=>distances[^1];
        bool podDock,cepkovDock;
        public bool CastleDock {get; private set;}
        public HillLine(V[] points,V[] flags){
            path=points;
            distances=new float[path.Length];
            for(int i=1;i<path.Length;i++)
                distances[i]=distances[i-1]+D(path[i],path[i-1]);
            stops=new float[flags.Length];
            // Align the front door, not the rear of the trolleybus.
            for(int k=0;k<flags.Length;k++)stops[k]=StationAt(flags[k])-4.7f;
        }
        public float StationAt(V point){
            float along=0,best=float.MaxValue;
            for(int i=1;i<path.Length;i++){
                V edge=path[i]-path[i-1];
                float t=Clamp01(V.Dot(point-path[i-1],edge)/edge.sqrMagnitude);
                float r=(point-path[i-1]-edge*t).sqrMagnitude;
                if(r>=best)continue;
                best=r;
                along=Lerp(distances[i-1],distances[i],t);
            }
            return along;
        }
        // Keep the entire front and both poles together past each off-map
        // portal. Only the centre station wraps, never an axle or a shoe.
        // A small lateral fit at one station. Keep the six original markers,
        // station-clock, polyline lengths, traffic arcs and wire path intact.
        public void EnablePodDock()=>podDock=true;
        public void EnableCepkovDock()=>cepkovDock=true;
        public void EnableCastleDock()=>CastleDock=true;
        public float DockShift(float s){
            if(CastleDock){
                float q=s-stops[CastleFitMarker];
                if(q>CastleFitStart&&q<CastleFitEnd)
                    return CastleFitSide*Ramp(CastleFitStart,CastleFitFlatIn,q)*Ramp(CastleFitEnd,CastleFitFlatOut,q);
            }
            if(cepkovDock){
                float q=s-stops[CepkovBayMarker];
                if(q> -28f&&q<27.6f)return 5.28f*Ramp(-28,-7.2f,q)*Ramp(27.6f,6.8f,q);
            }
            return PodShift(s);
        }
        public float PodShift(float s){
            if(!podDock)return 0;
            float q=s-stops[PodBayMarker];
            return 3.08f*Ramp(-22,-5.80f,q)*Ramp(PodReturnEnd,4.40f,q);
        }
        public V WireAt(float s){
            int i=System.Array.BinarySearch(distances,s);
            if(i>=0)return path[i];
            i=Max(1,Min(~i,path.Length-1));
            return path[i-1]+(path[i]-path[i-1])*((s-distances[i-1])/(distances[i]-distances[i-1]));
        }
        public V WireDirection(float s)=>(WireAt(s+3.4f)-WireAt(s-3.4f)).normalized;
        public V At(float s){
            float d=DockShift(s);
            return WireAt(s)+(d>0?Right(WireDirection(s))*d:V.zero);
        }
        public V Direction(float s)=>(At(s+3.4f)-At(s-3.4f)).normalized;
    }

    void AddHillService(){
        // Osvoboditelů, třída Tomáše Bati and Gahurova: continuous fragment
        // of OSM relation 3862529. Off-map joins, lane offsets and bends are
        // authored so a rigid 12 m vehicle can follow both city corners.
        var route=new List<V>{
            new(778.8f,-241.1f),new(777.8f,-232),new(772.3f,-181.2f),new(771.8f,-176),
            new(772.3f,-168),new(773.5f,-160.9f),new(787.6f,-112.8f),new(798.4f,-80.7f),
            new(801.7f,-70.7f),new(816.4f,-29.3f),new(820.1f,-20.9f),new(824.7f,-9.6f),
            new(826.6f,-5.5f),new(840.9f,23.1f),new(843.5f,29.3f)
        };
        void Bend(V corner,V target){
            V first=route[^1];
            for(int k=1;k<=10;k++){
                float t=k*.1f;
                route.Add(V.Lerp(V.Lerp(first,corner,t),V.Lerp(corner,target,t),t));
            }
        }
        Bend(new(849.1f,42.4f),new(834,BusZ(834)));
        int shared=route.Count-1;
        for(int i=westStreet.Length-1;i>=0;i--)
            if(westStreet[i].x<834&&westStreet[i].x>=415)route.Add(westStreet[i]);
        int turn=route.Count-1;
        Bend(new(398.7f,74.3f),new(397.3f,91));
        int turned=route.Count-1;
        route.AddRange(new V[]{new(396.47f,98.2f),new(394,145.7f),
            new(392.87f,168.8f),new(390.17f,251.36f),new(388.87f,286.3f),
            new(388.67f,301.76f),new(387.37f,335.7f)});
        int joint=route.Count;
        for(int i=0;i<hillAxis.Length;i++){
            V a=hillAxis[Max(0,i-1)],b=hillAxis[Min(hillAxis.Length-1,i+1)];
            V p=hillAxis[i];
            float offset=p.x<=140&&p.y>=682&&p.y<=1066.4f?1.37f:2.37f;
            route.Add(p+Right((b-a).normalized)*offset);
        }
        int exit=route.Count-1;
        route.AddRange(new V[]{new(685,976.2f),new(712.8f,980.2f),new(747.3f,986.4f)});
        if(slunecnaBlock)route.AddRange(new V[]{new(782.3f,996.13f),new(831.1f,1011.99f),
            new(875.3f,1029.95f),new(910.8f,1046.38f)});
        ExtendOkruzniService(route);
        ExtendVrsavaRunout(route);
        var line=new HillLine(route.ToArray(),new V[]{
            new(587.4f,129),new(397,245.5f),hillStops[0],hillStops[2],hillStops[5],hillStops[6]
        });
        // A short southern exit beyond the survey. The eastern exit already
        // follows the larger non-playable terrain tile at Slunečná.
        var apron=new Forms();
        void Runout(int first,int last){
            V Edge(int i){
                V a=route[Max(first,i-1)],b=route[Min(last,i+1)];
                return Right((b-a).normalized);
            }
            Vector3 On(int i,float side,float h) =>Ground(route[i]+Edge(i)*side,h);
            for(int j=first;j<last;j++){
                var a=On(j,2.4f,.12f);var b=On(j,-6.8f,.12f);
                var c=On(j+1,-6.8f,.12f);var d=On(j+1,2.4f,.12f);
                apron.Triangle(a,b,c,0x53515a,Forms.Road);
                apron.Triangle(a,c,d,0x53515a,Forms.Road);
                foreach(float n in new[]{-.39f,.39f})
                    apron.Rod(On(j,n,5.1f),On(j+1,n,5.1f),.028f,0x493e38,0,5);
            }
        }
        Runout(0,3);
        apron.Finish("Linka 9 • průjezdy za okraj",null,false,false);
        // The avenue and hill already have paired wires. Add only the
        // two missing links. Short chords follow the same draped terrain.
        for(int i=1;i<route.Count;i++){
            if((i>shared&&i<=turn)||(i>joint&&i<=exit))continue;
            V a=route[i-1],b=route[i];
            V n=Right((b-a).normalized)*.39f;
            int count=CeilToInt(D(a,b)/3.2f);
            for(int j=0;j<count;j++){
                V start=V.Lerp(a,b,(float)j/count),end=V.Lerp(a,b,(j+1f)/count);
                if(start.y< -176)continue;
                town.Rod(P(start+n,5.1f),P(end+n,5.1f),.028f,0x493e38,0,5);
                town.Rod(P(start-n,5.1f),P(end-n,5.1f),.028f,0x493e38,0,5);
            }
        }
        // Append after the old cast. No random phase, no change to the
        // timetable, type or indexing of the original 6 and 55.
        // U Zámku already has a usable kerb and walk. Only the boarding
        // vehicle fits its body laterally within the existing uphill lane.
        line.EnableCastleDock();
        if(HasPodBay)line.EnablePodDock();
        if(HasCepkovBay)line.EnableCepkovDock();
        var service=new Agent{hill=line,bus=true,rate=8.6f,travel=line.stops[1]-32};
        service.Place();
        crowd.Add(service);
        HillActivity(route,turn,turned,exit);
    }
}
