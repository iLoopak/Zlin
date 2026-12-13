using System.Collections.Generic;
using V=UnityEngine.Vector2;
using Fare=Zlin.Story.Odvoz.Client;
using Night=Zlin.Story.Odvoz.Leg;

public partial class District {
    bool odvozCheck;

    // Real Sim, controls, paths, parked cars & traffic. Player actions only;
    // no warping, advancing clocks, closing streets or forcing seat positions.
    IEnumerable<Controls> OdvozScript(){
        int fleet=rides.Count;
        var previous=ride;
        Expect(!StartOdvoz(),"only the café can offer a night shift");
        foreach(var c in WalkPath(false,new V(-7.7f,38),new V(-7.7f,43.6f),new V(-12.6f,44.1f),counter))yield return c;
        Expect(StartOdvoz()&&!RanniExtra()&&job==Job.None,"start Odvoz alone at the counter");
        if(!odvoz.Active)yield break;
        odvoz.Skip();odvoz.Next();
        Expect(odvoz.Invitation&&!odvoz.CoffeeTogether.HasValue,"skipping cannot accept a date");
        Snap("o00-ranni");yield return default;
        odvoz.Reply(false);odvoz.Skip();
        foreach(var c in Press())yield return c;
        Expect(job==Job.None&&!ranni.Active,"no parcel during the night shift");
        EndNight(null);
        Expect(!odvoz.Active&&AtCounter&&rides.Count==fleet&&ride==previous,"abort releases all clients and vehicles");
        Expect(StartOdvoz(),"replay after abort");
        foreach(var c in DriveNightScript(fleet,previous,false))yield return c;
    }

    IEnumerable<Controls> DriveNightScript(int fleet,Ride previous,bool fromParking){
        odvoz.Skip();odvoz.Reply(true);odvoz.Skip();
        if(!fromParking)foreach(var c in WalkPath(true,new V(-7.7f,44),new V(-7.7f,36),new V(-.5f,36),
            new V(-.5f,22.4f),new V(-6,22.4f)))yield return c;

        for(int i=0;i<3;i++){
            Expect(odvoz.Goal==Night.Meet&&FareIndex==i&&rides.Count==fleet+1,$"only client {i+1} reserved");
            if(!odvoz.Active)yield break;
            foreach(var c in WalkTo(clientAt,true,1.18f,18))yield return c;
            Expect(AtClient,$"arrived at {nightCar.label}");
            if(!AtClient)yield break;
            atlasOpen=true;
            foreach(var c in Press())yield return c;
            Expect(!odvoz.Talking&&!driving,"no interaction beneath the atlas");
            atlasOpen=false;
            if(i==2){
                Expect(OdvozExtra()&&odvoz.SawProgramme,"optional Barumka programme");
                odvoz.Skip();
            }
            foreach(var c in Press())yield return c;
            Expect(odvoz.Talking&&odvoz.Goal==Night.Board,"received keys on foot");
            Snap($"o{i+1}1-client");yield return default;
            odvoz.Skip();
            if(!BesideNightCar)foreach(var c in WalkTo(clientAt,false,.75f,5))yield return c;
            foreach(var c in Press())yield return c;
            Expect(driving&&ride==nightCar,"board the right client's car");
            if(!driving)yield break;
            odvoz.Skip();
            V start=car;
            if(i<2){
                for(int n=0;n<45;n++)yield return new Controls{axes=V.up};
                Expect(car==start&&odvoz.Goal==Night.Seat,"no driving without adjusting");
                Snap($"o{i+1}2-seat");yield return default;
                if(i==0){
                    foreach(var c in Press())yield return c;
                    Expect(!odvoz.CanDrive,"only one click");
                    foreach(var c in Press())yield return c;
                }else Expect(!NightPreset(1)&&NightPreset(2),"select driver 2");
            }
            Expect(odvoz.CanDrive&&odvoz.Notch==2,"seat fits the driver");
            if(!odvoz.CanDrive)yield break;
            if(i==0){
                foreach(var c in DrivePath(5,new V(-4.5f,22.2f),new V(-.6f,16),new V(-.6f,7),new V(10,-2.8f)))yield return c;
                foreach(var c in DriveTo(new V(35,-2.6f),7))yield return c;
                foreach(var c in Halt())yield return c;
                foreach(var c in Idle(1.7f,true))yield return c;
                Expect(odvoz.StoppedForVlasta,"a voluntary stop for Vlasta");
                foreach(var c in DrivePath(9,new V(60,-1.2f),new V(89,1.4f)))yield return c;
                foreach(var c in DrivePath(6,new V(100.5f,10),nightDest[i]))yield return c;
            }else if(i==1){
                foreach(var c in DrivePath(6,new V(103,73),new V(111,81.6f),nightDest[i]))yield return c;
            }else{
                foreach(var c in DriveTo(new V(ride.p.x,85f),4,1.4f))yield return c;
                foreach(var c in DriveTo(new V(153,81.9f),5))yield return c;
                foreach(var c in DrivePath(9,new V(179,82),new V(205,82.3f)))yield return c;
                Snap("o33-mirror");yield return default;
                foreach(var c in DrivePath(8,new V(239,82.3f),new V(253,82.4f)))yield return c;
                foreach(var c in DriveTo(nightDest[i],4))yield return c;
            }
            foreach(var c in Halt())yield return c;
            foreach(var c in Idle(1.6f,true))yield return c;
            Expect(AtNightDrop&&odvoz.CanStop&&ride.Alive,$"at stop {i+1}, vehicle viable");
            if(!AtNightDrop||!odvoz.CanStop)yield break;
            foreach(var c in Press())yield return c;
            odvoz.Skip();
            if(i==0)Expect(OdvozExtra()&&odvoz.ReturnedSeat,"restore Vlasta's seat voluntarily");
            if(i==1){
                odvoz.Next();
                Expect(odvoz.Choosing&&!odvoz.Introduced.HasValue&&!NightPreset(1),"the phone call requires a choice");
                Snap("o23-call");yield return default;
                odvoz.Reply(false);odvoz.Skip();
                Expect(NightPreset(1),"restore the original SUV memory");
            }
            foreach(var c in Press())yield return c;
            Expect(!driving,$"returned control {i+1}");
            if(i<2)Expect(NightGoodbye,"keep client in view until goodbye");
            odvoz.Skip();FinishNightTalk();
        }
        foreach(var c in Idle(1.4f))yield return c;
        Expect(odvoz.Goal==Night.Witness&&odvoz.Talking,"Hradil arrives after Patrik takes over");
        if(odvoz.Goal!=Night.Witness)yield break;
        Snap("o34-hradil");yield return default;
        odvoz.Skip();
        foreach(var c in Press())yield return c;
        Expect(driving&&odvoz.Goal==Night.Proof&&odvoz.Notch==4,"knees against steering wheel");
        Snap("o35-proof");yield return default;
        foreach(var c in Press())yield return c;
        Expect(!odvoz.Settled&&OdvozExtra()&&!driving,"F restores a seat, not another fare");
        odvoz.Skip();
        Expect(odvoz.FinalCard&&odvoz.Paid>=750,"two paid fares and one dash");
        Snap("o36-fares");yield return default;
        odvoz.Next();
        FinishNightTalk();
        Expect(!odvoz.Active&&odvoz.Settled&&job==Job.None&&ride==previous&&rides.Count==fleet,"back to free roam");
    }
}
