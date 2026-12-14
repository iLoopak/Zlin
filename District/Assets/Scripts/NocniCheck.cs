using System.Collections.Generic;
using V=UnityEngine.Vector2;
using NightRun=Zlin.Story.Nocni.Beat;
using Choice=Zlin.Story.Nocni.Receipt;

public partial class District {
    bool serviceCheck;

    IEnumerable<Controls> ServiceAisle(bool forward,float z){
        for(int i=0;i<800&&(forward?serviceLocal.y<z:serviceLocal.y>z);i++)
            yield return new Controls{axes=F(ServiceYaw)*(forward?1:-1)};
    }

    IEnumerable<Controls> ServiceScript(){
        Expect(!StartService(),"night service starts only at the shelter");
        // Test harness places the existing player where -nocni would entry.
        foot=ServiceEntry;facing=185;SnapView();
        Expect(CheckpointReachable(foot)&&ServiceSiteReady(),"curbs, desk and full trolley envelope fit the survey");
        V home=foot;
        var original=ride;
        int cars=rides.Count,agents=crowd.Count;
        for(int run=0;run<3;run++){
            if(!StartService()){Expect(false,"shelter accepts N");yield break;}
            Expect(!TakeoversAllowed&&!PassportAllowed&&!GalleryAllowed&&SaveRestriction()!=null,"reject saves and overlapping jobs");
            Expect(!StartRally(),"no ride/flashback overlap");
            float city=clock;
            Snap("n0"+run+"-stop");yield return default;
            nocni.Skip();
            foreach(var c in Press())yield return c;
            Expect(ServiceAboard&&nocni.Stage==NightRun.Rear,"E boards the cutaway vehicle");
            if(!ServiceAboard)yield break;
            nocni.Skip();
            V deck=serviceLocal;float before=serviceX;
            foreach(var c in Idle(2.2f))yield return c;
            Expect(clock==city&&serviceX<before-.54f&&serviceLocal==deck&&D(foot,home)>2.7f,
                "same city time; stand still inside a moving vehicle");
            if(run==0){
                paused=true;float held=serviceX;
                foreach(var c in Idle(.3f))yield return c;
                paused=false;
                Expect(held==serviceX,"pause holds the moving bus");
                Snap("n10-aisle");yield return default;
                LeaveService(false);
                Expect(!ServiceActive&&foot==home&&!ServiceAboard&&ride==original&&clock==city&&
                    !serviceSet.gameObject.activeSelf&&serviceHidden.Count==0,"abort from the moving deck restores city and actor");
                continue;
            }

            // Recover proof rather than press E prematurely at the cab.
            foreach(var c in Press())yield return c;
            Expect(!nocni.HasCopy&&nocni.Stage==NightRun.Rear,"nothing to present at the cabin yet");
            foreach(var c in ServiceAisle(false,-6.12f))yield return c;
            foreach(var c in Press())yield return c;
            Expect(nocni.HasCopy&&nocni.Stage==NightRun.Cab,"walk the joint to retrieve paper from rear bench");
            if(!nocni.HasCopy)yield break;
            Snap("n2"+run+"-copy");yield return default;
            nocni.Skip();
            foreach(var c in ServiceAisle(true,5.63f))yield return c;
            foreach(var c in Press())yield return c;
            Expect(nocni.Stage==NightRun.Ask,"return to cab for a choice");
            nocni.Skip();
            Expect(ServiceChoose(run==1),"ask about height or show the remembered photo");
            if(run==1){
                while(nocni.Speaking&&!nocni.Current.text.StartsWith("Dáša zaplatila",System.StringComparison.Ordinal))nocni.Next();
                Expect(nocni.Speaking,"one scripted run hears the reveal rather than skipping it");
                Snap("n31-reveal");yield return default;
            }
            nocni.Skip();
            for(int i=0;i<1300&&nocni.Stage==NightRun.Coast;i++)yield return default;
            Expect(nocni.Stage==NightRun.Test,"the real trip coasts to an outage");
            if(nocni.Stage!=NightRun.Test)yield break;
            Snap("n3"+run+"-outage");yield return default;
            nocni.Skip();
            Snap("n5"+run+"-signal");yield return default;
            if(run==1){
                foreach(var c in Press())yield return c;
                Expect(nocni.Misses==1&&nocni.Pulses==0,"missed timing safely retries");
                for(int pulse=1;pulse<=2;pulse++){
                    for(int i=0;i<300&&!(nocni.Needle>=nocni.Left+.015f&&nocni.Needle<=nocni.Right);i++)yield return default;
                    foreach(var c in Press())yield return c;
                    Expect(nocni.Pulses==pulse,"fixed-step confirmation reads the visible light");
                }
            }else Expect(ServiceAssist()&&nocni.Helped,"F offers a real no-timing recovery");
            if(nocni.Stage!=NightRun.Out)yield break;
            nocni.Skip();
            for(int i=0;i<1500&&nocni.Stage==NightRun.Out;i++)yield return default;
            Expect(nocni.Stage==NightRun.Door&&D(ServiceLine(serviceX),ServiceLine(serviceEnd))<.04f,"uninterrupted travel to Atlas");
            nocni.Skip();
            foreach(var c in ServiceAisle(true,6.42f))yield return c;
            foreach(var c in Press())yield return c;
            Expect(!ServiceAboard&&nocni.Stage==NightRun.Handoff,"leave by the correct door");
            if(nocni.Stage!=NightRun.Handoff)yield break;
            foreach(var c in Idle(.81f))yield return c;
            foreach(var c in WalkTo(ServiceDesk,false,.59f,10))yield return c;
            Expect(ServiceChoose(run==2),"elect witnessed handover at the Atlas desk");
            nocni.Skip();
            Snap("n4"+run+"-handoff");yield return default;
            foreach(var c in Press())yield return c;
            Expect(!ServiceActive&&ride==original&&cars==rides.Count&&agents==crowd.Count&&
                D(foot,ServiceDesk)<2.9f&&nocni.LastHandover==(run==1?Choice.ThroughIva:Choice.AtAtlas)&&!serviceSet.gameObject.activeSelf,
                "finish beside Atlas and retain the evidence choice without ghost actors");
            var followup=new Zlin.Story.Kotelna();
            Expect(followup.Begin(nocni.LastHandover)&&followup.Reveal()&&
                followup.Current.text.Contains(run==1?"kartu a klíče jsem sepsala":"potvrzení od vrátné"),
                "each actual Noční handover feeds its own Kotelna opening line");
            Expect(clock>=city&&clock<city+.025f,"live shift time did not advance");
            if(run==1){foot=home;facing=185;SnapView();} // Reposition for the second complete test scenario.
        }
    }
}
