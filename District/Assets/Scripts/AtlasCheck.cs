using System.Collections.Generic;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    bool kitBench,atlasRoute,recordAtlas;
    int atlasFrame;
    const int atlasFrames=25*30;

    void ConfigureAtlasCheck(string[] args){
        kitBench=System.Array.IndexOf(args,"-kitBench")>=0;
        recordAtlas=System.Array.IndexOf(args,"-recordAtlas")>=0;
        atlasRoute=recordAtlas||System.Array.IndexOf(args,"-atlasRoute")>=0;
        if(!kitBench&&!atlasRoute)return;
        if((!referenceDistrict&&(!atlasKit||!districtKit))||benchmark||missionTest||(kitBench&&atlasRoute)){
            Debug.LogError("ATLAS missing kit or incompatible check flags");
            Application.Quit(2);return;
        }
        if(kitBench){benchmark=true;return;}
        // Stage the parked crossover and player once, before the first frame.
        // From here on even boarding, steering and braking go through Controls/Sim.
        foot=focus=new(-98,33);facing=168;
        car=new(-90.1f,12.55f);yaw=0;
        Expect(CanWalk(foot)&&CanDrive(car,yaw),"Atlas starting clearance");
        script=AtlasTrial().GetEnumerator();
        if(recordAtlas)Time.captureFramerate=30;
    }

    IEnumerable<Controls> AtlasTrial(){
        foreach(var c in Idle(.8f))yield return c;
        foreach(var c in WalkPath(false,new V(-99.3f,28.1f),new V(-96.9f,24.3f),
                new V(-94.3f,20.2f),new V(-94.3f,17.1f),new V(-88.36f,16.5f),
                new V(-88.36f,12.55f)))yield return c;
        Expect(NearRide()==ride,"crossed on foot to the crossover");
        foreach(var c in Enter())yield return c;
        Expect(driving,"entered car");
        if(!driving)yield break;
        foreach(var c in DriveTo(new(-90.1f,19.7f),4.2f,1))yield return c;
        Expect(car.y>18.6f,"crossed the Atlas approach driving north");
        foreach(var c in DriveTo(new(-85.4f,22.5f),4.5f,1.25f))yield return c;
        foreach(var c in DriveTo(new(-44,22.5f),6.2f,1.5f))yield return c;
        foreach(var c in Leave())yield return c;
        Expect(!driving&&car.x> -46&&collisions==0,"parked and left east of Atlas without impacts");
    }

    void AtlasFrames(){
        if(delay-->0)return;
        if(atlasFrame==atlasFrames){
            Expect(script==null,"Atlas route completed in 25 simulated seconds");
            Debug.Log(failures==0?"ROUTE PASS – Atlas":"ATLAS FAIL");
            Application.Quit(failures==0?0:2);return;
        }
        for(int i=0;i<3;i++){
            if(script!=null&&!script.MoveNext()){script.Dispose();script=null;}
            Sim(script==null?default:script.Current);
        }
        Draw(3*Step);
        bool sampleRoute=atlasFrame%90==0||atlasFrame==atlasFrames-1;
        if(sampleRoute)Debug.Log($"ATLAS frame={atlasFrame} foot={foot} car={car} driving={driving} impacts={collisions}");
        if(recordAtlas||sampleRoute)StartCoroutine(SnapAtEnd(Path.Combine(folder,$"atlas{atlasFrame:D4}.png")));
        atlasFrame++;
    }
}
