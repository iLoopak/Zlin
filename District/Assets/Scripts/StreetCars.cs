using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    // Opt in only at authored civilian parking rows. Neither active traffic, buses,
    // scenery on roofs, patrols nor mission vehicles ever enter this registry.
    sealed class CivilianBay {
        public Transform scenery,damagedBody;
        public Rect[] footprint;
        public bool taken;
    }
    [Header("Volná jízda · civilní vozy")]
    public Handling hatchback=new(){name="Hatchback",top=16,roamTop=23.5f,accel=8.1f,grip=63,maxYaw=116,steerRate=9,
        engine="compact",enginePitch=1.08f,lightDoors=true};
    public Handling sedan=new(){name="Sedan",top=18.4f,roamTop=27,accel=7.8f,grip=47,maxYaw=100,steerRate=7.6f,
        engine="estate",enginePitch=1.12f,lightDoors=false,gears=new[]{4.8f,9.3f,14.4f}};
    public Handling deliveryVan=new(){name="Dodávka",top=13.8f,roamTop=19.8f,accel=5.5f,brake=12,grip=38,maxYaw=84,steerRate=6.4f,
        engine="estate",enginePitch=.87f,lightDoors=false,gears=new[]{3.4f,6.8f,10.6f},roll=3.8f,redline=4400};

    readonly List<Ride> streetCars=new();
    Ride offer;
    float offerUntil;
    const float confirmWindow=2.5f;
    bool TakeoversAllowed=>!KilnActive&&!ArchiveActive&&!ServiceActive&&!RallyActive&&!driving&&!below&&!Inside&&!paused&&!atlasOpen&&job==Job.None&&!ranni.Active&&!odvoz.Active;

    // Replace the former visual parking proxy with a broad AABB that is
    // never a solid on its own. Both parked and claimed cars use BodyShape.
    void RegisterStreetCar(Transform model,int style,int paint,V p,float heading,int blocks){
        walls.RemoveRange(walls.Count-blocks,blocks);
        var r=new Ride{
            label=profiles[style].name,style=style,paint=paint,
            h=style switch{0=>hatchback,1=>sedan,2=>estate,3=>crossover,4=>deliveryVan,_=>compact},
            p=p,home=p,yaw=heading,homeYaw=heading
        };
        var bounds=CarShape(r).Bounds;
        r.bay=new CivilianBay{scenery=model,footprint=new[]{bounds}};
        parkedBodies[bounds]=r;walls.Add(bounds);parked.Add(bounds);
        streetCars.Add(r);
    }

    Ride NearStreetCar(){
        if(!TakeoversAllowed)return null;
        Ride best=null;float nearest=1.36f*1.36f;
        foreach(var r in streetCars){
            V offset=foot-r.p;
            if(r.bay.taken||offset.sqrMagnitude>25)continue;
            // Distance to the body, not its centre: a van shouldn't lose to a nearby compact.
            V edge=CarShape(r).Nearest(foot);
            float d=(foot-edge).sqrMagnitude;
            if(d>=nearest||!CanWalk(V.Lerp(foot,edge,.5f),.08f))continue;
            best=r;nearest=d;
        }
        return best;
    }
    void CheckCarOffer(){
        if(offer!=null&&(clock>=offerUntil||NearStreetCar()!=offer||NearCar))offer=null;
    }
    void RestoreFootprint(CivilianBay bay){
        walls.AddRange(bay.footprint);parked.AddRange(bay.footprint);
    }
    // Called with this bay's old rectangles removed. Reject a thin wall, lamp
    // or other actor between the player and a nearby car, even if its centre is free.
    bool ClearApproach(Ride r){
        int steps=CeilToInt(D(foot,r.p)/.22f);
        for(int i=1;i<steps;i++)if(!CanWalk(V.Lerp(foot,r.p,(float)i/steps),.13f))return false;
        return true;
    }
    Ride TakeStreetCar(){
        var r=NearStreetCar();
        if(r==null)return null;
        if(offer!=r||clock>=offerUntil){
            offer=r;offerUntil=clock+confirmWindow;
            UiSound("ui.tick");
            return null;
        }
        offer=null;
        var bay=r.bay;
        foreach(var rect in bay.footprint){walls.Remove(rect);parked.Remove(rect);}
        if(!Free(r,r.p,r.yaw)||!ClearApproach(r)){
            RestoreFootprint(bay);
            Warn("Není místo pro výjezd");
            return null;
        }
        // Keep the parked mesh as a template; only claimed cars need a dynamic
        // wheel rig / smoke. Reuse that rig across restarts without adding axles.
        if(!r.model){r.model=Vehicle(r.style,r.paint,true,damageable:true);Smoke(r);}
        PlaceCar(r.model,r.p,F(r.yaw));
        bay.taken=true;
        PaintBodyWear(r);
        DropParkedDamageView(bay);
        bay.scenery.gameObject.SetActive(false);
        r.model.gameObject.SetActive(true);
        rides.Add(r);
        Reckless(alarmAt);
        Warn("Krádež auta · "+r.label);
        Note($"STREETCAR taken {r.label} at {r.p}");
        return r;
    }

    // Beginning a delivery already restores the three original rides. Return
    // each other car to its bay once, without an extra marker, wall or engine.
    void RestoreStreetCars(){
        offer=null;
        foreach(var r in streetCars){
            var bay=r.bay;
            if(!bay.taken){
                // A waiting car can already have received the other half of a
                // collision. Its home pose/hull need no removal or registration.
                if(r.health<100||r.jolt>0||r.wear!=null||bay.damagedBody)Repair(r);
                continue;
            }
            rides.Remove(r);Repair(r);
            r.model.gameObject.SetActive(false);
            if(r.door)r.door.gameObject.SetActive(false);
            bay.scenery.gameObject.SetActive(true);
            RestoreFootprint(bay);bay.taken=false;
        }
    }
}
