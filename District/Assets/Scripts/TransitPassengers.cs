using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    // Shared with the rigid 12 m Solaris mesh. +X looks out over the kerb.
    const float RearDoor=-4.89f,MiddleDoor=-.02f,FrontDoor=4.721f;
    static readonly string[] outboundStops={"56/1","112/2","24/2","73/2","16/2","93/2"};
    Agent passengerBus;
    readonly List<PassengerBay> passengerBays=new();

    // Two local extras per bay, never traffic agents or story occupants.
    // The person who steps off keeps their identity on the platform after
    // departure. Only the person *behind* the tinted reveal is hidden.
    sealed class PassengerBay {
        public int marker,side;
        public float door,depth,delay;
        public V station,along;
        public Figure waiting,exiting;
        public bool checkedDoor,exchanging;
        public float elapsed,lookAway;
        public V RightSide=>Right(along);
        public V Point(float u,int flank){
            // A short, curved step. Straight through the leaf gap, arc
            // away on the platform. Queue and exit use opposite flanks.
            float outwards=Lerp(.65f,depth,1-(1-u)*(1-u));
            float length=door+flank*(.09f+1.6f*u*u);
            return station+along*length+RightSide*outwards;
        }
        public const float Walk=2.36f,GiveWay=1.22f;
        public float ExitU=>exchanging?Clamp01(elapsed/Walk):0;
        public float BoardU=>exchanging?Clamp01(1-(elapsed-GiveWay)/Walk):1;
    }

    // Before BakeChart releases the CPU survey: validate both flanks,
    // a paved waiting spot and a short kerb step on this exact road side.
    // A wide second strip of carriageway is NOT a pedestrian approach.
    bool PassengerPath(PassengerBay bay,string id){
        for(int sign=-1;sign<=1;sign+=2){
            for(int i=0;i<=16;i++){
                V p=bay.Point(i/16f,sign);
                int surface=Surface(p);
                if(Solid(p,.39f)||surface<0)return false;
                if(V.Dot(p-bay.station,bay.RightSide)>=2.8f&&surface==137)return false;
                // Older survey tiles colour the walkable Slunečná hall as
                // a roof, not a path. Its real supports are in Solid above.
                if(i==16&&surface!=54&&!(id=="93/2"&&surface==80))return false;
            }
        }
        return true;
    }

    void BuildPassengers(){
        passengerBus=crowd.Find(a=>a.hill!=null&&a.bus&&!a.articulated);
        var line=passengerBus?.hill;
        if(line==null||line.stops.Length!=outboundStops.Length)return;
        for(int i=0;i<line.stops.Length;i++){
            var stop=System.Array.Find(transitStops,s=>s.id==outboundStops[i]);
            if(stop==null||!stop.built)continue;
            float marker=line.stops[i];
            V station=line.At(marker),along=line.Direction(marker),flag=stop.mount-station;
            if(V.Dot(along,stop.along)<.98f||V.Dot(flag,Right(along))<1.6f||
                Abs(V.Dot(flag,along)-FrontDoor)>.5f)continue;
            // Keep the flag-side front entrance clear. The two busiest
            // platforms can exchange a second pair at the rear door.
            int count=stop.id is "56/1" or "93/2"?2:1;
            for(int j=0;j<count;j++){
                var bay=new PassengerBay{marker=i,station=station,along=along,
                    side=(i+j)%2==0?1:-1,door=j==0?MiddleDoor:RearDoor,
                    depth=3.23f,delay=.04f*(i%3)+.09f*j};
                if(!PassengerPath(bay,stop.id)){
                    bay.depth=3.96f;
                    if(!PassengerPath(bay,stop.id))continue;
                }
                // Vary coats per stand. Avoid open umbrellas inside the bus.
                int seed=129+8*i+4*j;
                bay.waiting=Pedestrian(seed+i%3);
                bay.exiting=Pedestrian(seed+(i+1+j)%3);
                bay.waiting.root.gameObject.SetActive(false);
                bay.exiting.root.gameObject.SetActive(false);
                passengerBays.Add(bay);
            }
        }
    }

    bool ClearExchange(PassengerBay bay,Agent a){
        if(D(a.p,bay.station)>.14f||V.Dot(a.d,bay.along)<.999f||BusRig.Opening(a)<.99f)return false;
        for(int sign=-1;sign<=1;sign+=2){
            for(int i=0;i<=12;i++){
                V p=bay.Point(i/12f,sign);
                if((!driving&&D(foot,p)<.78f)||HitsRide(p,.46f)||
                    Solid(p,.36f)||Occupied(p,.42f,a))return false;
            }
        }
        return true;
    }

    void StepPassengers(){
        var a=passengerBus;
        if(a==null)return;
        foreach(var b in passengerBays){
            if(b.lookAway>0)b.lookAway-=Step;
            if(a.served!=b.marker||a.dwell<=0||a.doors!=1){
                b.checkedDoor=false;b.exchanging=false;continue;
            }
            if(!b.checkedDoor&&a.dwell<=5.74f-b.delay){
                b.checkedDoor=true;
                // One admission per dwell. If blocked or too late, leave the
                // queue as it is. Never hold the vehicle or alter its clock.
                b.exchanging=a.dwell>1.9f+PassengerBay.Walk+PassengerBay.GiveWay+Step&&ClearExchange(b,a);
                b.elapsed=0;
            }
            if(!b.exchanging)continue;
            b.elapsed+=Step;
            if(b.elapsed<PassengerBay.Walk+PassengerBay.GiveWay)continue;
            (b.waiting,b.exiting)=(b.exiting,b.waiting);
            b.side=-b.side;
            b.lookAway=3.1f+.24f*b.marker;
            b.exchanging=false;
        }
    }

    void DrawPassengers(float dt){
        if(dt<=0)return;
        Vector3 eye=cam.transform.position;
        V cameraAt=new(eye.x,eye.z);
        bool street=!RallyActive&&!ServiceActive&&!KilnActive&&!ArchiveActive;
        float range=cam.farClipPlane+10;
        foreach(var b in passengerBays){
            bool near=street&&(cameraAt-b.station).sqrMagnitude<range*range;
            void Place(Figure f,bool leaving,float u){
                var root=f.root.gameObject;
                bool visible=near&&(!leaving||b.exchanging);
                if(root.activeSelf!=visible){root.SetActive(visible);f.ready=false;}
                if(!visible)return;
                int flank=leaving?-b.side:b.side;
                V p=b.Point(u,flank);
                // After stepping down, look along the platform rather than
                // spinning straight back towards the closing doors.
                V facing=leaving||b.lookAway>0?flank*b.along+.24f*b.RightSide:-b.RightSide-.42f*flank*b.along;
                if(u<1){
                    facing=b.Point(Min(1,u+.02f),flank)-b.Point(Max(0,u-.02f),flank);
                    if(!leaving)facing=-facing;
                }
                float turn=f.ready?MoveTowardsAngle(f.heading,Angle(facing),dt*265):Angle(facing);
                float step=Ramp(2.07f,1.33f,V.Dot(p-b.station,b.RightSide));
                float deck=step>0?step*(passengerBus.rig.body.TransformPoint(1.31f,.28f,b.door).y-Footing(p)):0;
                StepPose(f,p,turn,dt,deck:deck);
            }
            Place(b.waiting,false,b.BoardU);
            Place(b.exiting,true,b.ExitU);
        }
    }
}
