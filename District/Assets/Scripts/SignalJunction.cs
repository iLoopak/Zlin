using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    // Tomáše Bati × Štefánikova × Březnická. This is a game clock, NOT a
    // reconstruction of Zlín's timings. The same 90 Hz step drives lenses
    // and traffic, including when a mission or the pause menu freezes it.
    const int mainRed=1,mainAmber=2,mainGo=4,sideRed=8,sideAmber=16,sideGo=32,walkRed=64,walkGo=128;
    const int signalHz=90,signalCycle=45*signalHz,amberAt=18*signalHz,stopAt=21*signalHz;
    const float eastBar=108.5f,westBar=141.5f;
    readonly Transform[] signalLights=new Transform[8];
    int signalStep,shownLights;

    static int SignalMask(int tick){
        if(tick<amberAt)return mainGo|sideRed|walkRed;
        if(tick<stopAt)return mainAmber|sideRed|walkRed;
        if(tick>=25*signalHz&&tick<31*signalHz)return mainRed|sideRed|walkGo;
        if(tick>=34*signalHz&&tick<35*signalHz)return mainRed|sideRed|sideAmber|walkRed;
        if(tick>=35*signalHz&&tick<40*signalHz)return mainRed|sideGo|walkRed;
        if(tick>=40*signalHz&&tick<42*signalHz)return mainRed|sideAmber|walkRed;
        if(tick>=44*signalHz)return mainRed|mainAmber|sideRed|walkRed;
        return mainRed|sideRed|walkRed;
    }
    void StepSignals(){
        if(referenceDistrict)return;
        if(++signalStep==signalCycle)signalStep=0;
        int now=SignalMask(signalStep);
        if(now==shownLights)return;
        for(int i=0;i<signalLights.Length;i++){
            int bit=1<<i;
            if(((shownLights^now)&bit)!=0&&signalLights[i])
                signalLights[i].gameObject.SetActive((now&bit)!=0);
        }
        shownLights=now;
    }

    // Only the eastbound *car* path, not the overhead line, bends around
    // the raised separator in Site.bytes (79,3) ... (101,.4). The tangent
    // returns smoothly to the same streets at both ends.
    static float ThroughCarZ(float x)=>EastZ(x)-(x<=68||x>=128?0:3.85f*Ramp(68,99,x)*Ramp(128,101,x));

    static float SignalGap(Agent a){
        // Agent.travel is longitudinal X here. Include the articulated nose
        // and a little clearance for the slant of the painted stop stripe.
        return (a.bus?a.p.x-westBar:eastBar-a.p.x)-a.half-.72f;
    }
    float SignalMove(Agent a,float travel){
        // Only two existing ambient lanes reach this stop. Never stop
        // passers-by, vehicles wrapping off the map, the other
        // boulevard level, line 9, an emergency response or the player.
        if(referenceDistrict||a.person||a.patrol||a.hill!=null||a.row!=0||
           !(a.bus?a.rate<0:a.boulevard&&a.rate>0)||a.p.x<75||a.p.x>182)return travel;
        float gap=SignalGap(a);
        if(gap>22||gap< -15)return travel;
        float speed=Min(Abs(travel)/Step,a.moved+(a.bus?.29f:.4f));
        // A vehicle already committed on amber clears the line. Never
        // restart a stopped queue on red+amber. Occupancy can still veto.
        if(gap>=-.001f&&signalStep>=amberAt){
            float remaining=(stopAt-signalStep)*Step;
            if(remaining<=0||gap>8||gap+.85f>=a.moved*(remaining-.35f)){
                if(gap<.001f)return 0;
                speed=Min(speed,Sqrt((a.bus?5.4f:7.6f)*gap));
                return Sign(travel)*Min(gap,speed*Step);
            }
        }
        return Sign(travel)*speed*Step;
    }
}
