using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
using Zlin.Story;
using Fare=Zlin.Story.Odvoz.Client;
using Night=Zlin.Story.Odvoz.Leg;

public partial class District {
    readonly Odvoz odvoz=new();
    readonly Ride[] nightCars=new Ride[3];
    Ride nightCar,previousRide;
    V clientAt,nightLast,witnessAt;
    int nightHits;
    float exchangeAt;
    bool StoryTalking=>ranni.Talking||odvoz.Talking;

    // Slice geography, not claims about the off-map Štípa restaurant or villa:
    // Ranní parking aisle → Dvacátá → 12 → Dům kultury service entrance.
    static readonly V[] nightDest={new(102,40),new(137,82),new(263,88)};
    static readonly V[][] nightPickup={
        new V[]{new(-10,22.3f),new(-18,22.3f),new(-32,22.3f),new(-43,22.3f)},
        new V[]{new(103,58),new(103,65),new(102,51),new(103,71)},
        new V[]{new(139.5f,89.3f),new(153.03f,89.3f),new(168.51f,89.3f),new(117.87f,89.3f)}
    };
    static readonly float[] nightYaw={90,0,180};
    int FareIndex=>(int)odvoz.Rider;
    V OdvozGoal=>odvoz.Goal switch {
        Night.Meet=>clientAt,
        Night.Road=>nightDest[FareIndex],
        _=>nightCar?.p??counter
    };
    bool BesideNightCar=>!below&&!driving&&nightCar!=null&&HitsCar(foot,1.52f,nightCar.p,F(nightCar.yaw),nightCar.half,nightCar.width);
    bool AtClient=>!driving&&!below&&D(foot,clientAt)<1.9f;
    bool NightStationary=>driving&&ride.vel.sqrMagnitude<.25f;
    bool AtNightDrop=>driving&&D(car,nightDest[FareIndex])<(odvoz.Rider==Fare.Patrik?7f:6f);

    Ride NightRide(int i){
        if(nightCars[i]!=null)return nightCars[i];
        var (label,style,paint,h)=i switch {
            0=>("Vlastin sedan",1,0x972d37,new Handling{name="Sedan",brake=12,grip=36,roll=3.9f,steerRate=6,enginePitch=.90f}),
            1=>("Bařinovo SUV",3,0x24344a,new Handling{name="SUV",brake=10,grip=50,roll=3.5f,engine="estate",enginePitch=.88f,lightDoors=false}),
            _=>("Patrikovo kombi",2,0xecdfbd,estate)
        };
        var r=new Ride{label=label,style=style,paint=paint,h=h,model=Vehicle(style,paint,true,damageable:true)};
        Smoke(r);
        r.model.gameObject.SetActive(false);
        r.smoke.gameObject.SetActive(false);
        return nightCars[i]=r;
    }

    // Only the active car is present, in the same list as collision/traffic vehicles.
    // Never reset a free-roam car to clear a pickup: try another stand or release.
    bool QueueNightCar(bool retry=false){
        int i=FareIndex;
        Ride r=NightRide(i);
        V d=F(nightYaw[i]);
        foreach(V p in nightPickup[i]){
            if(!Free(r,p,nightYaw[i])||(!retry&&HitsCar(foot,.65f,p,d,r.half,r.width)))continue;
            foreach(V spot in new[]{p+Right(d)*1.8f,p-Right(d)*1.8f,p-d*(r.half+.75f),p+d*(r.half+.75f)}){
                if(!CanWalk(spot,.45f)||(!retry&&D(foot,spot)<.77f))continue;
                V waiting=spot;
                if(retry){
                    waiting=spot+(spot-p).normalized*.90f;
                    if(!CanWalk(waiting,.42f))continue;
                }
                r.home=p;r.homeYaw=nightYaw[i];Repair(r);
                rides.Add(r);nightCar=r;clientAt=spot;
                r.model.gameObject.SetActive(true);
                r.smoke.gameObject.SetActive(true);
                PlaceRide(r,0);
                if(retry){
                    foot=waiting;
                    facing=Angle(p-foot);SnapView();
                }
                Note($"ODVOZ pick up {r.label} at {p}");
                return true;
            }
        }
        EndNight("Odvoz · není volné stání. Zkus to znovu u pultu.");
        return false;
    }

    void ClearNightCar(){
        if(nightCar==null)return;
        if(ride==nightCar){
            // A cancellation can happen in a wreck, during the switch or at speed.
            // Remove the allocation before checking the spot underneath the driver.
            if(driving){foot=car;driving=false;below=false;}
            ride=previousRide;
            doorStart=-10;
            if(carDoor)carDoor.gameObject.SetActive(false);
        }
        rides.Remove(nightCar);
        nightCar.model.gameObject.SetActive(false);
        nightCar.smoke.gameObject.SetActive(false);
        nightCar=null;
        if(!CanWalk(foot,.32f)){foot=counter;below=false;SnapView();}
        velocity=V.zero;
    }

    void EndNight(string message){
        odvoz.Cancel();
        ClearNightCar();
        HideNightCast();
        previousRide=null;
        interact=atlasOpen=false;
        if(message!=null)Warn(message);
    }

    void NightTime(double hour){
        var sky=Zlin.Atmosphere.AtmosphereDirector.Active;
        if(!sky)return;
        if(hour<4&&sky.ClockHour>12)sky.Scrub(24-sky.ClockHour+hour);
        else sky.SetTime(hour);
    }

    bool StartOdvoz(){
        if(odvoz.Active||ranni.Active||!AtCounter||paused||atlasOpen)return false;
        previousRide=ride;
        velocity=V.zero;interact=false;
        odvoz.Start(ranni.Completed?ranni.TookEnvelope:null);
        if(!QueueNightCar())return false;
        NightTime(20+40.0/60);
        Cue("cue.start");
        return true;
    }

    void NightSeatSound()=>Play2D(odvoz.Rider switch {
        Fare.Vlasta=>"seat.rail",Fare.Barina=>"seat.motor",_=>"seat.spring"
    },.72f);

    // Handover lines still belong to the previous client. Keep their vehicle
    // and their side of the street in shot until the last reply has landed.
    bool NightGoodbye=>nightCar!=null&&nightCar!=nightCars[FareIndex];
    void FinishNightTalk(){
        if(odvoz.Talking)return;
        if(!odvoz.Active){EndNight(odvoz.Settled?"Další stopa · Barumka na náměstí Míru (B)":null);return;}
        if(!NightGoodbye)return;
        ClearNightCar();
        if(QueueNightCar())NightTime(odvoz.Rider==Fare.Barina?23+38.0/60:3+2.0/60);
    }

    // G only starts at the counter. Backspace always releases the car and cast.
    bool OdvozInput(Keyboard k){
        if(!odvoz.Active)return k.gKey.wasPressedThisFrame&&StartOdvoz();
        if(k.backspaceKey.wasPressedThisFrame)EndNight("Odvoz · volná jízda");
        else if(atlasOpen)return false;
        else if(odvoz.Choosing){
            bool one=k.digit1Key.wasPressedThisFrame,two=k.digit2Key.wasPressedThisFrame;
            if(one!=two)odvoz.Reply(one);
        }else if(odvoz.Talking){
            if(k.eKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame)odvoz.Next();
            else if(k.spaceKey.wasPressedThisFrame)odvoz.Skip();
            FinishNightTalk();
        }else if(!(k.fKey.wasPressedThisFrame&&OdvozExtra()||
                  k.digit2Key.wasPressedThisFrame&&NightPreset(2)||
                  k.digit1Key.wasPressedThisFrame&&NightPreset(1)||
                  k.gKey.wasPressedThisFrame&&RetryFare()))return false;
        interact=false;
        return true;
    }

    bool RetryFare(){
        if(odvoz.Talking||atlasOpen||!(odvoz.Goal is Night.Wreck or Night.Road or Night.Keys))return false;
        ClearNightCar();
        odvoz.Retry();
        if(QueueNightCar(true))Warn("Odvoz · opakuješ jen tuto jízdu");
        return true;
    }

    bool NightPreset(int n){
        if(odvoz.Talking||atlasOpen||odvoz.Rider!=Fare.Barina)return false;
        if(n==2&&odvoz.Goal==Night.Seat)odvoz.Adjust();
        else if(n==1&&odvoz.Goal==Night.Keys&&odvoz.Notch!=odvoz.Original)odvoz.Restore();
        else return false;
        NightSeatSound();return true;
    }

    bool OdvozExtra(){
        if(odvoz.Talking||atlasOpen)return false;
        if(AtClient&&odvoz.ReadProgramme()){velocity=V.zero;Play2D("parcel.pickup",.64f);}
        else if(odvoz.Goal==Night.Keys&&odvoz.Rider==Fare.Vlasta&&!odvoz.ReturnedSeat){
            odvoz.Restore();NightSeatSound();
        }else if(odvoz.Goal==Night.Proof){
            if(!LeaveCar())return true;
            odvoz.Prove();NightSeatSound();NightTime(3+34.0/60);
        }else return false;
        return true;
    }

    // Consume every E while the shift owns the controls: no unrelated job, car
    // or accidental exit. The real boarding animation, tyre physics and exits apply.
    bool OdvozUse(){
        if(!odvoz.Active)return false;
        if(odvoz.Talking||atlasOpen)return true;
        switch(odvoz.Goal){
            case Night.Meet:
                if(AtClient){velocity=V.zero;odvoz.Meet();Play2D("parcel.pickup",.64f);}
                break;
            case Night.Board:
            case Night.Witness:
                if(!BesideNightCar)break;
                ride=nightCar;
                BeginDoor(foot);driving=true;velocity=V.zero;stride=0;
                if(odvoz.Goal==Night.Board)Boarded(ride);
                odvoz.Board();nightHits=collisions;nightLast=car;
                break;
            case Night.Seat:
                if(odvoz.Rider==Fare.Vlasta){odvoz.Adjust();NightSeatSound();}
                break;
            case Night.Road:
                if(AtNightDrop&&NightStationary&&odvoz.CanStop){
                    ride.vel=V.zero;ride.steer=0;
                    odvoz.Park();
                }else if(!AtNightDrop)Warn("Cestující ještě není v cíli");
                else if(!NightStationary)Warn("Zastav u cíle");
                break;
            case Night.Keys:
                if(!odvoz.CanLeave||!LeaveCar())break;
                Fare paid=odvoz.Rider;
                odvoz.Leave();
                if(paid==Fare.Patrik){
                    exchangeAt=clock;exchangeFrom=nightCar.p;NightSeatSound();
                }else{
                    Play2D("parcel.handoff",.65f);
                    clientAt=FindWitness();
                }
                break;
        }
        return true;
    }

    void OdvozStep(Controls c){
        if(odvoz.Goal==Night.Exchange){
            SwitchDriver();
            if(clock-exchangeAt>=1.15f&&!atlasOpen){
                Shot("impact.minor.1",.64f,Ground(nightCar.p),.45f);
                nightCar.jolt=1.6f;
                witnessAt=FindWitness();
                odvoz.Scrape();
            }
            return;
        }
        if(!odvoz.CanDrive)return;
        if(!ride.Alive){odvoz.Wreck();return;}
        float pace=ride.vel.magnitude;
        float shock=collisions>nightHits?55:0;
        if(pace>3&&(c.brake||ride.accel< -9))shock+=Step*68;
        shock+=Step*Max(0,Abs(ride.yawRate)*pace*Deg2Rad-7)*4;
        odvoz.Drive(Step,D(car,nightLast),NightStationary,shock);
        nightHits=collisions;nightLast=car;
    }
}
