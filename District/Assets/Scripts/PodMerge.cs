using static UnityEngine.Mathf;

public partial class District {
    // Give uphill through traffic precedence before the long rear corners
    // enter its lane. At +7m of the rejoining taper the ordinary collision
    // guards can already hold both actors, even without any body overlap.
    // Wait outside the lane, after the normal doors have closed; don't
    // change the path, stop clock, opposite direction or motion of the car.
    const float PodReturnEnd=20.40f,PodMergeHold=.12f;
    HillLine podMergeLane,podMergeService;
    float podMergeStation;

    void BindPodMergeLane(HillLine uphill){
        var service=crowd.Find(a=>a.bus&&a.hill!=null);
        podMergeLane=podMergeService=null;
        if(!HasPodBay||service==null)return;
        podMergeLane=uphill;podMergeService=service.hill;
        podMergeStation=uphill.StationAt(service.hill.WireAt(service.hill.stops[PodBayMarker]));
    }

    bool PodMergeWait(Agent bus){
        if(podMergeLane==null||bus.hill!=podMergeService||bus.served!=PodBayMarker)return false;
        float q=Repeat(bus.travel,bus.Span)-bus.hill.stops[PodBayMarker];
        if(q<-.25f||q>PodMergeHold)return false;
        float cruise=Max(.1f,bus.rate);
        foreach(var through in crowd){
            if(through.hill!=podMergeLane||through.bus||through.person)continue;
            float relative=Repeat(through.travel,through.Span)-podMergeStation;
            float clearance=bus.half+through.half+1.05f;
            // Worst catch-up while the bus accelerates out of the bay.
            // Pace ramps .25 → 1 over the first 2.25 s; beyond the taper
            // and rear clearance the ordinary same-lane follow rule wins.
            float horizon=(PodReturnEnd+bus.half+1-q)/cruise+1.08f;
            float time=through.rate>cruise?horizon:Min(horizon,Max(0,3*(through.rate/cruise-.25f)));
            float rise=Min(time,2.25f);
            float reach=through.rate*time-cruise*(.25f*rise+rise*rise/6+time-rise);
            if(relative>=q-clearance-Max(0,reach)&&relative<=PodReturnEnd+clearance)return true;
        }
        return false;
    }

}
