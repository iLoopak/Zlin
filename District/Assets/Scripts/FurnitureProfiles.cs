using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly LooseProfile shelterSeat=new(){
        kind=LooseKind.ShelterSeat,label="Samostatná lavice",halfWidth=.95f,
        standingHalf=.16f,front=-.213f,back=.213f,sill=.044f,top=.52f,
        tip=83,turn=74,minHit=4.65f,slide=.71f,slideMax=1.18f,settle=.52f,
        hitWeight=.48f,hitCap=5.8f,downWeight=.29f,downCap=3.1f,bounce=.14f,downBounce=.08f,
        shadeWidth=2.62f,shadeDepth=1.20f,shadeOpacity=.44f
    };
    static readonly LooseProfile litterBin=new(){
        kind=LooseKind.LitterBin,label="Odpadkový koš",halfWidth=.207f,
        standingHalf=.172f,front=-.173f,back=.173f,sill=.012f,top=.813f,bevel=.021f,
        tip=87,turn=80,minHit=3.95f,slide=.68f,slideMax=1.15f,settle=.48f,
        hitWeight=.34f,hitCap=4.35f,downWeight=.20f,downCap=2.85f,bounce=.095f,downBounce=.07f,
        shadeWidth=.97f,shadeDepth=.83f,shadeOpacity=.52f
    };

    static void BuildTransitSeat(Forms b,float half){
        for(int i=-1;i<=1;i++)b.Box(0,.49f,i*.15f,2*half,.059f,.122f,0x756455,Wood);
        for(int side=-1;side<=1;side+=2)
            b.Box(side*half*.68f,.26f,0,.092f,.43f,.34f,0x4c575c,Metal);
    }
    static void BuildLitterBin(Forms b,float half){
        // A pressed silver-green body, exposed black rim, recessed openings
        // and narrow foot. No city seal, trademark or position data is implied.
        b.Box(0,.061f,0,2*half-.045f,.097f,.275f,0x343d3a,Metal);
        b.Box(0,.394f,0,2*half-.017f,.625f,.303f,0x788783,Metal,0,0,1.04f);
        b.Box(0,.733f,0,2*half,.161f,.335f,0x4d635c,Metal);
        b.Box(0,.790f,0,2*half,.046f,.344f,0x273c3b,Metal);
        for(int s=-1;s<=1;s+=2){
            b.Box(s*(half-.021f),.379f,0,.029f,.558f,.306f,0x536e65,Metal);
            b.Box(0,.407f,s*.154f,2*half-.079f,.397f,.008f,0x869690,Metal);
            b.Box(0,.725f,s*.169f,2*half-.092f,.073f,.007f,0x151f23);
            b.Box(0,.688f,s*.172f,2*half-.073f,.019f,.009f,0x99a493,Metal);
            for(int i=-1;i<=1;i++)b.Box(i*half*.28f,.35f,s*.158f,.012f,.28f,.005f,0x72817e,Metal);
        }
    }

    static readonly (V p,float yaw)[] authoredBins={
        (new(-14.35f,30.9f),176),    // Ranní forecourt, beside rather than on the route
        (new(551.1f,68f),-24),        // grass behind the curved Komenského bench row
        (new(122.9f,213f),0),         // 14|15 north of the walking line
        (new(74.2f,987.3f),27)        // inside the grass behind Pod Babou
    };
    void StreetLitter(){
        // Authored set dressing, not additional survey nodes. If a later
        // district edit moves a path or tree, leave the site empty rather
        // than quietly putting a new obstacle in the lane.
        foreach(var (p,heading) in authoredBins){
            if(Surface(p) is not (27 or 54)||Solid(p,.48f)){
                Debug.LogWarning($"PROP skipped litter bin at {p}: no free verge");continue;
            }
            RegisterLoose(litterBin,p,LooseSite.Street,heading);
        }
    }
    bool TransitSeatFits(V p,V along,float width){
        if(Solid(p,.29f))return false;
        for(int i=0;i<=4;i++){
            V q=p+along*(width*(i*.25f-.5f));
            if(Surface(q)==137||ZoneEdge(q)<.20f)return false;
        }
        return true;
    }
}
