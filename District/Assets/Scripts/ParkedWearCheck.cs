using UnityEngine;
using V=UnityEngine.Vector2;

// ./drive.command -parkedWearCheck, with the resolved-contact impact core.
// Only fixture staging uses direct poses. The impacts, both delivery restarts,
// claim confirmation, quit-and-reboard and repair use the regular game paths.
public partial class District {
    void CheckParkedWear(){
        var original=ride;
        var originalMesh=original.model.GetComponent<MeshFilter>().sharedMesh;
        var at=new V(22.5f,31);
        var scenery=Vehicle(5,colors[5]);
        PlaceCar(scenery,at,V.up);
        var intact=scenery.GetComponent<MeshRenderer>();
        var shade=scenery.Find("Contact");
        var shadow=shade.GetComponent<MeshRenderer>();
        var shadowMaterial=shadow.sharedMaterial;
        var shell=scenery.GetComponent<MeshFilter>().sharedMesh;
        Block(at.x,at.y,2*profiles[5].w,2*profiles[5].l);
        RegisterStreetCar(scenery,5,colors[5],at,0,1);
        var waiting=streetCars[^1];
        var bay=waiting.bay;var footprint=bay.footprint[0];
        int wallsBefore=walls.Count;
        int axlesBefore=axles.Count;
        original.p=at-V.up*(CarShape(original).half+CarShape(waiting).half+.017f);
        original.yaw=0;
        clock+=Step;
        AdvanceRide(original,V.up*12,0);
        var dent=bay.damagedBody;
        Expect(original.health<100&&original.wear!=null&&original.model.GetComponent<MeshFilter>().sharedMesh!=originalMesh
            &&waiting.health<100&&waiting.wear!=null,
            "resolved car-to-parked impact marks both distinct vehicles");
        Expect(dent&&dent.parent==scenery.parent&&dent.localPosition==scenery.localPosition&&dent.localRotation==scenery.localRotation
            &&dent.localScale==scenery.localScale&&dent.gameObject.activeInHierarchy&&!intact.enabled&&scenery.childCount==1
            &&dent.childCount==0&&!waiting.model&&!bay.taken&&!rides.Contains(waiting)&&axles.Count==axlesBefore,
            "the parked replacement is a single co-located body, no second collider, wheels rig or shadow");
        var twin=Vehicle(5,colors[5]); // clone the live template while its original body is hidden
        Expect(shadow.enabled&&shade.gameObject.activeInHierarchy&&shadow.sharedMaterial==shadowMaterial
            &&twin.GetComponent<MeshFilter>().sharedMesh==shell&&twin.childCount==1&&twin.GetComponent<MeshRenderer>().enabled
            &&scenery.GetComponent<MeshFilter>().sharedMesh==shell,
            "shadow material and shared pristine template remain intact");
        Destroy(twin.gameObject);

        BuildMission();
        BeginJob(true);
        AbortJob();
        Expect(waiting.health==100&&waiting.wear==null&&!bay.damagedBody&&!waiting.model&&intact.enabled
            &&(!dent||!dent.gameObject.activeSelf)&&scenery.childCount==1&&shadow.enabled&&shadow.sharedMaterial==shadowMaterial
            &&walls.Count>=wallsBefore&&walls.FindAll(w=>w==footprint).Count==1&&parked.FindAll(w=>w==footprint).Count==1,
            "retry repairs even an unclaimed bay, releases its staged body and keeps one parked hull and shadow");
        foot=at+V.right*1.74f;
        Use();Use();
        Expect(driving&&ride==waiting&&bay.taken&&!bay.damagedBody&&!scenery.gameObject.activeSelf&&waiting.health==100
            &&waiting.wear==null&&!walls.Contains(footprint)&&System.Array.TrueForAll(waiting.puffs,p=>!p.gameObject.activeSelf),
            "takeover after restart boards the intact car without duplicate silhouette or smoke");
        if(!driving||ride!=waiting)return;

        RoundBase(at+V.up*(CarShape(waiting).half+.18f+.017f),.18f);
        clock+=Step;
        AdvanceRide(waiting,V.up*11,0);
        float hp=waiting.health;
        var worn=waiting.model.GetComponent<MeshFilter>().sharedMesh;
        var wear=waiting.wear;
        for(int i=0;i<36;i++){clock+=Step;DriveStep(waiting,new Controls{brake=true});}
        PlaceRide(waiting,.9f);
        Expect(hp>0&&hp<45&&wear!=null&&System.Array.Exists(waiting.puffs,p=>p.gameObject.activeSelf),
            "severe cosmetic wear still uses the original health-driven hood smoke");
        Use(); // stop and leave the actual car
        Expect(!driving,"safe voluntary exit after stopping");
        Use(); // re-enter without a repair or new clone
        Expect(driving&&ride==waiting&&waiting.health==hp&&waiting.wear==wear
            &&waiting.model.GetComponent<MeshFilter>().sharedMesh==worn,
            "ordinary exit and re-entry preserve the same dents, condition and rig");
        BeginJob(true);
        Expect(!bay.taken&&!bay.damagedBody&&!waiting.model.gameObject.activeSelf&&intact.enabled&&scenery.gameObject.activeSelf
            &&scenery.childCount==1&&waiting.health==100&&waiting.wear==null&&walls.FindAll(w=>w==footprint).Count==1
            &&System.Array.TrueForAll(waiting.puffs,p=>!p.gameObject.activeSelf),
            "a further retry restores one clean static body and stops the existing smoke");

        // A later strike must still paint the parked view, not a cached
        // dynamic rig which is currently hidden and out of the roster.
        AbortJob();
        var cached=waiting.model;var cachedClean=cached.GetComponent<MeshFilter>().sharedMesh;
        int rigCount=axles.Count;
        original.p=at-V.up*(CarShape(original).half+CarShape(waiting).half+.017f);
        original.yaw=0;clock+=Step;
        AdvanceRide(original,V.up*10.75f,0);
        var latestDent=bay.damagedBody;var latestWear=waiting.wear;
        float latestHealth=waiting.health;
        Expect(latestDent&&!intact.enabled&&!cached.gameObject.activeSelf&&cached.GetComponent<MeshFilter>().sharedMesh==cachedClean,
            "a later strike repaints the parked shell only, not the hidden cached driving rig");
        foot=at+V.right*1.74f;
        Use();Use();
        Expect(ride==waiting&&driving&&cached==waiting.model&&cached.gameObject.activeSelf
            &&cached.GetComponent<MeshFilter>().sharedMesh!=cachedClean&&waiting.wear==latestWear
            &&waiting.health==latestHealth&&!scenery.gameObject.activeSelf&&!bay.damagedBody
            &&(!latestDent||!latestDent.gameObject.activeSelf)&&axles.Count==rigCount,
            "taking a damaged bay transfers the same marks once and removes the static replacement");
        BeginJob(true);
    }
}
