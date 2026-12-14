using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    // OSM 65644991 is an east-west *foot* tunnel, unlike the long lane
    // at Práce. The only overlap with the through road is the covered part.
    const float GhWest=373.4099f,GhEast=395.1824f,GhEndZ=264.7473f,GhWidth=1.45f;
    const float GhTop=253.76f,GhBottom=GhEndZ-GhWidth,GhRun=.33f;
    const int GhFlight=13;
    const float GhLanding=GhBottom-GhTop-2*GhFlight*GhRun;
    static float GhAxis(float x)=>GhEndZ+Min(0,x-GhEast)*(GhEndZ-262.869f)/(GhEast-GhWest);
    static float GhStair(float z)=>Lerp(398.0088f,397.41f,InverseLerp(GhTop,GhBottom,z));
    static bool AtGahurova(V p)=>p.x>370&&p.x<402&&p.y>252&&p.y<268;
    static bool GhHall(V p,float r=0)=>p.x>=372-r&&p.x<=400+r&&Abs(p.y-GhAxis(p.x))<GhWidth+r;
    static bool GhSteps(V p,float r=0)=>p.y>=GhTop-r&&p.y<=GhBottom+r&&Abs(p.x-GhStair(p.y))<1.4f+r;
    // The survey bake cuts the west wing to x=376, the first intact
    // crest sample. The concrete portal spans the remaining 2.59 m.
    static bool ReplaceGhPaving(V p)=>AtGahurova(p)&&
        (GhSteps(p)||GhHall(p)&&(p.x<376||p.x>GhEast));
    static bool GhOpen(V p,float r=0)=>AtGahurova(p)&&
        (GhSteps(p,r)||GhHall(p,r)&&(p.x<376+r||p.x>GhEast-r));

    static float GhFloor(float x)=>Lerp(-11.05f,-11.55f,InverseLerp(372,GhEast,x));
    static float GhStepY(int riser)=>Lerp(-7.96f,-11.55f,riser/(2f*GhFlight));
    static float GhStepZ(int riser)=>GhTop+riser*GhRun+(riser>GhFlight?GhLanding:0);
    static float GhLow(float x,float z){
        if(z<GhBottom&&x>395.9f&&x<399.6f){
            float d=Max(0,z-GhTop);
            if(d>=GhFlight*GhRun)d=Max(GhFlight*GhRun,d-GhLanding);
            return GhStepY(FloorToInt(d/GhRun+.0001f));
        }
        return GhFloor(x);
    }
    static bool OnGhLevel(V p,bool lower)=>AtGahurova(p)&&
        (lower?GhHall(p)||GhSteps(p):GhOpen(p));

    // No floor selection by X/Z alone. A road crossing over the tunnel
    // must not drop the walker; only a longitudinal threshold crossing can.
    bool GhClear(V p,float radius){
        float margin=radius+.16f;
        bool west=Abs(p.y-GhAxis(372))<GhWidth-margin;
        bool east=Abs(p.y-GhEndZ)<GhWidth-margin;
        bool south=Abs(p.x-GhStair(GhTop))<1.4f-margin;
        if(!below){
            if(!GhOpen(p,margin))return true;
            return foot.x<=372&&west||foot.x>=400&&east||foot.y<=GhTop&&south;
        }
        if(p.x<=372)return west;
        if(p.x>=400)return east;
        if(p.y<=GhTop)return south;
        if(Abs(p.y-GhAxis(p.x))<GhWidth-margin)return true;
        // The turning space at the bottom of 37289446 is part of the hall.
        return p.y<=GhBottom+margin&&Abs(p.x-GhStair(p.y))<1.4f-margin;
    }
}
