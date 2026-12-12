using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

// Voluntary SVIT arcade challenge. Its only mutable targets are the bits in
// Gallery.lights. The district, traffic and passers-by are read-only occluders.
public partial class District {
    const int Cells=6,Signs=4,Sets=3;
    const float TargetRadius=.52f,Recharge=.84f;
    enum Flash {None,Empty,Miss,Blocked,Hit}
    sealed class Gallery {
        public readonly V[] markers=new V[Signs];
        public V origin,end;
        public bool active;
        public int count,lights,score,set,charge,spare;
        public float ready,reload,nextSet,flash;
        public Flash result;
        public bool Done=>score==count*Sets||charge+spare==0;
        public bool Lit(int i)=>(lights&(1<<i))!=0;
        public void NewSet(){lights=(1<<count)-1;nextSet=0;set++;}
    }
    readonly Gallery gallery=new();
    bool GalleryAllowed=>!driving&&!below&&!Inside&&!paused&&!atlasOpen
        &&job==Job.None&&!KilnActive&&!ArchiveActive&&!ServiceActive&&!RallyActive&&!ranni.Active&&!odvoz.Active&&!ranni.Talking&&Level==0&&patrol==null&&clock-doorStart>.48f;

    // The thin query uses the exact same rotated hull, round poles, parcel
    // edges, vehicles and walkers as driving. It never calls Impact.
    bool Intercepted(V direction,float length){
        float half=length*.5f;
        return ContactFor(null,new Footprint(foot+direction*half,direction,half,.025f)).kind!=0;
    }
    bool StartGallery(){
        var g=gallery;
        if(!GalleryAllowed||g.active)return false;
        g.count=0;g.origin=foot;
        // Anchor the signs in the world. Try several short arcs so the test
        // also starts beside the café without placing a sign behind a wall.
        for(int i=0;i<28&&g.count<Signs;i++){
            V d=F(orbit+20+i*137.5f);
            float distance=i<10?5.8f:i<20?4.7f:3.6f;
            V p=foot+distance*d;
            if(Solid(p,.58f)||HitsRide(p,.58f)||Occupied(p,.58f)||Intercepted(d,distance))continue;
            bool separate=true;
            for(int j=0;j<g.count;j++)
                if(V.Dot((g.markers[j]-foot).normalized,d)>.86f)separate=false;
            if(separate)g.markers[g.count++]=p;
        }
        if(g.count<2)return false;
        g.active=true;g.charge=Cells;g.spare=2*Cells;g.set=g.score=0;
        g.reload=g.ready=g.flash=0;g.result=Flash.None;
        g.NewSet();
        return true;
    }

    bool RechargeGallery(){
        var g=gallery;
        if(!g.active||!GalleryAllowed||g.reload>0||g.charge>=Cells||g.spare==0||g.Done)return false;
        g.reload=clock+Recharge;
        return true;
    }

    void TickGallery(){
        var g=gallery;
        if(!g.active)return;
        if(!GalleryAllowed){CloseGallery();return;}
        if(D(g.origin,foot)>10){CloseGallery();Warn("Trénink ukončen · mimo dosah terčů");return;}
        if(g.reload>0&&clock>=g.reload){
            int moved=Min(g.spare,Cells-g.charge);
            g.charge+=moved;g.spare-=moved;g.reload=0;
        }
        if(g.nextSet>0&&clock>=g.nextSet)g.NewSet();
    }

    Flash Pulse(V aim){
        var g=gallery;
        if(!g.active||!GalleryAllowed||g.Done||g.nextSet>0||g.reload>0||clock<g.ready||aim.sqrMagnitude<.01f)return Flash.None;
        g.ready=clock+.2f;
        if(g.charge==0)return Flash.Empty;
        g.charge--;
        V d=aim.normalized;
        float reach=17;
        int target=-1;
        for(int i=0;i<g.count;i++){
            if(!g.Lit(i))continue;
            V delta=g.markers[i]-foot;
            float along=V.Dot(delta,d);
            if(along<=0||along>=reach||Abs(V.Dot(delta,Right(d)))>TargetRadius)continue;
            reach=along;target=i;
        }
        if(Intercepted(d,reach)){
            // End the brief light trace at the FIRST obstruction, not at a
            // sign or a vehicle on the far side of the obstruction.
            float lo=0,hi=reach;
            for(int k=0;k<9;k++){
                float mid=(lo+hi)*.5f;
                if(Intercepted(d,mid))hi=mid;else lo=mid;
            }
            reach=Max(0,lo-.12f);g.result=Flash.Blocked;
        }else if(target>=0){
            g.lights&=~(1<<target);g.score++;
            if(g.lights==0&&!g.Done)g.nextSet=clock+.72f;
            g.result=Flash.Hit;
        }else g.result=Flash.Miss;
        g.end=foot+d*reach;g.flash=clock;
        return g.result;
    }
}
