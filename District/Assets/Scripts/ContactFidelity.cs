using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

// ./check.command kontakt 1440 833 -fast -contactFidelity -batchmode
// Uses the real static registries and models. Camera-only batch URP captures
// include the world-space overlay; screenshots do not depend on IMGUI.
public partial class District {
    static readonly CultureInfo auditCulture=CultureInfo.InvariantCulture;
    readonly List<string> contactCsv=new(){"case,source,x,z,from_x,from_z,to_x,to_z,angle_deg,pace_m_s,blocked,contact_code,viewport_u,viewport_v"};
    int auditCase,auditPhoto;
    string auditLabel;
    V auditFocus;
    bool auditFailed;
    const int EvidenceCases=9;
    static string Num(float f)=>f.ToString("0.000",auditCulture);
    void Evidence(string label,string source,V anchor,V from,V to,float angle,float pace,bool block,int code){
        contactProbe.Add((from,to,block));
        var v=cam.WorldToViewportPoint(P(to,Footing(to)+.3f));
        contactCsv.Add(string.Join(",",label,source,Num(anchor.x),Num(anchor.y),Num(from.x),Num(from.y),
            Num(to.x),Num(to.y),Num(angle),Num(pace),block?"1":"0",code.ToString(auditCulture),Num(v.x),Num(v.y)));
        Debug.Log($"FIDELITY {label} {source} anchor=({Num(anchor.x)};{Num(anchor.y)}) approach={Num(angle)} speed={Num(pace)} " +
                  $"stop=({Num(to.x)};{Num(to.y)}) blocked={block} kind={code} uv=({Num(v.x)};{Num(v.y)})");
    }
    void AuditWalk(string label,string source,V p,V from,V to,float angle,float speed){
        V last=from;
        int n=Max(1,CeilToInt(D(from,to)/.031f));
        bool blocked=false;
        for(int i=1;i<=n;i++){
            V q=V.Lerp(from,to,i/(float)n);
            if(!CanWalk(q)){blocked=true;break;}
            last=q;
        }
        Evidence(label,source,p,from,last,angle,speed,blocked,blocked?1:0);
    }
    void Around(string label,string source,V p,float range){
        for(int i=0;i<8;i++){
            float a=i*45;
            V from=p+F(a)*range;
            AuditWalk(label,source,p,from,p,a,i%2==0?3.35f:6.4f);
        }
    }
    void Through(string label,string source,V p,V inward,float width){
        V side=Right(inward);
        foreach(float offset in new[]{-.87f*width,-.46f*width,0,.46f*width,.87f*width})
        foreach(float angle in new[]{-16f,0f,16f}){
            float along=Tan(angle*Deg2Rad);
            V start=p-inward*1.72f+side*(offset-1.72f*along);
            V end=p+inward*2.21f+side*(offset+2.21f*along);
            AuditWalk(label,source,p,start,end,angle,angle==0?3.35f:6.4f);
        }
    }
    void CarAgainst(string label,string source,V p,V outward,float reach,bool front=true){
        // Use the same travelled vector as the fixed step for each speed.
        // The small-footprint compact approaches from three headings.
        foreach(float angle in new[]{-29f,0,29})
        foreach(float speed in new[]{2f,9,16}){
            V n=Turn(outward,angle*Deg2Rad),start=p+n*reach;
            var carProbe=new Ride{label="probe",style=5,h=compact,p=start,yaw=Angle(front?-n:n)};
            Contact last=default;
            for(int i=0;i<600&&D(carProbe.p,p)>.15f;i++){
                var h=SweepRide(carProbe,-n*(speed*Step),carProbe.yaw,out _);
                if(h.kind!=0){last=h;break;}
            }
            Evidence(label,source,p,start,carProbe.p,angle,speed,last.kind!=0,last.kind);
        }
    }
    Ride AuditParked(){
        Ride nearest=null;float gap=float.MaxValue;V seek=new(251,-62);
        foreach(var r in streetCars)if(!r.bay.taken&&Abs(r.yaw%90)>1&&Abs(r.yaw%90)<89){
            float d=(r.p-seek).sqrMagnitude;
            if(d>=gap)continue;
            gap=d;nearest=r;
        }
        return nearest;
    }
    Agent AuditPerson(){
        Agent nearest=null;float gap=float.MaxValue;V seek=new(-12,34);
        foreach(var a in crowd)if(a.person){
            float d=(a.p-seek).sqrMagnitude;
            if(d>=gap)continue;
            gap=d;nearest=a;
        }
        return nearest;
    }
    LandmarkRoom AuditRoom(bool museum)=>landmarkRooms.Find(r=>r.Key==(museum?"tower21-service":"trznice-stall"));
    void SelectFidelity(){
        auditLabel=auditCase switch{
            0=>"01-ranni",1=>"02-zaparkovane-auto",2=>"03-chodec",3=>"04-lampa",
            4=>"05-kvetinac",5=>"06-hala21",6=>"07-trznice",7=>"08-tisk",_=>"09-trolejbus"
        };
        var bus=crowd.Find(a=>a.articulated);
        auditFocus=auditCase switch{
            0=>new(-7.7f,39.85f),
            1=>AuditParked()?.p??new V(250,-62),
            2=>AuditPerson()?.p??new V(-12,34),
            3=>new(5.65f,10.04f),
            4=>new(31,96),
            5=>AuditRoom(true)?.origin??new V(45.53f,39.83f),
            6=>AuditRoom(false)?.origin??new V(243.73f,-53.58f),
            7=>printCentre+2.39f*Right(printAxis),
            _=>bus?.p??new V(48,4)
        };
        // Open the normal cutaways if the chosen site has a safe indoor pose.
        driving=false;below=false;
        foot=auditCase switch{
            0=>auditFocus+V.up*1.42f,5=>AuditRoom(true)?.At(0,1.35f)??auditFocus,
            6=>AuditRoom(false)?.At(0,2.4f)??auditFocus,7=>printCentre-1.55f*(-Right(printAxis)),
            _=>auditFocus+V.down*3.4f
        };
        velocity=V.zero;SnapView();Draw(1);
        cam.orthographic=true;cam.orthographicSize=auditCase==8?13.5f:7.8f;
        cam.transform.SetPositionAndRotation(P(auditFocus,Grade(auditFocus.x,auditFocus.y)+48),Quaternion.Euler(90,0,0));
        Shader.SetGlobalFloat("_Lift",100);
    }
    void CollectFidelity(){
        var p=auditFocus;
        switch(auditCase){
            case 0:
                Through(auditLabel,"Cafe.cs:folded-door",p,V.up,.91f);
                CarAgainst(auditLabel,"Contacts.cs:cafeRoom",p,V.down,4.5f);
                break;
            case 1:
                if(AuditParked() is Ride r){
                    float l=profiles[r.style].l;
                    Debug.Log($"FIDELITY SOURCE parked style={r.style} profile={r.label} heading={Num(r.yaw)} length={Num(l*2)} width={Num(2*profiles[r.style].w)}");
                    Around(auditLabel,"Prace.cs:oblique-bay",p,3.8f);
                    CarAgainst(auditLabel,"Fleet.cs:bumper-profile",p,-F(r.yaw),6.8f);
                }else auditFailed=true;
                break;
            case 2:
                Around(auditLabel,"People.cs:shoulders",p,1.65f);
                CarAgainst(auditLabel,"Contacts.cs:person-stop",p,V.down,4.9f);
                break;
            case 3:
                Around(auditLabel,"StreetFixtures.cs:post-r.2013",p,1.55f);
                CarAgainst(auditLabel,"StreetFixtures.cs:post-not-head",p,V.down,5.1f);
                break;
            case 4:
                Around(auditLabel,"StreetDetail.cs:rim-r.424",p,1.48f);
                CarAgainst(auditLabel,"StreetDetail.cs:raised-planter",p,V.down,5.4f);
                break;
            case 5:case 6:
                var room=AuditRoom(auditCase==5);
                if(room==null){auditFailed=true;break;}
                Through(auditLabel,"LandmarkRooms.cs:door-notch",p,room.into,RoomDoorHalf);
                CarAgainst(auditLabel,"LandmarkRooms.cs:door-notch",p,-room.into,5.4f);
                break;
            case 7:
                if(!printBuilt){auditFailed=true;break;}
                Through(auditLabel,"PrintShop.cs:door-jambs",p,-Right(printAxis),1.10f);
                break;
            default:
                var bus=crowd.Find(a=>a.articulated);
                if(bus==null){auditFailed=true;break;}
                foreach(float l in new[]{-8.8f,-.5f,5.8f,8.8f}){
                    var at=bus.p+bus.d*l;
                    AuditWalk(auditLabel,"Solaris.cs:module-joint",at,at+Right(bus.d)*2.9f,at,90,3.35f);
                    AuditWalk(auditLabel,"Solaris.cs:module-joint",at,at-Right(bus.d)*2.9f,at,-90,6.4f);
                }
                CarAgainst(auditLabel,"Solaris.cs:front-fascia",p,F(Angle(bus.d)),13.2f);
                break;
        }
    }
    void ContactFidelityFrame(){
        if(delay-->0)return;
        if(auditCase>=EvidenceCases){
            File.WriteAllLines(Path.Combine(folder,"probes.csv"),contactCsv);
            Debug.Log($"FIDELITY CAPTURE {contactCsv.Count-1} samples, {auditCase} sites. Sampled approach, not the whole scene.");
            if(auditFailed)Debug.LogError("FIDELITY missing required authored model or public visit.");
            else Debug.Log("ROUTE PASS – contact evidence");
            Application.Quit(auditFailed?2:0);return;
        }
        if(auditPhoto==0){
            contactProbe.Clear();SelectFidelity();CollectFidelity();
            ContactDebugView(auditFocus,clock,true);
            contactDebug.Clear(); // exact camera and scene for the comparison pair
            CaptureFrame(Path.Combine(folder,auditLabel+"-model.png"));
            auditPhoto=1;delay=8;return;
        }
        ContactDebugView(auditFocus,clock,true);
        CaptureFrame(Path.Combine(folder,auditLabel+"-collision.png"));
        auditPhoto=0;auditCase++;delay=8;
    }
}
