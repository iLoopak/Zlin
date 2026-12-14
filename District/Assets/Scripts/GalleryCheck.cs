using UnityEngine;
using V=UnityEngine.Vector2;

// ./check.command sidearm 1280 720 -fast -sidearmCheck
public partial class District {
    bool galleryCheck;
    void CheckGallery(){
        enabled=false;
        Expect(!gallery.active&&StartGallery()&&gallery.count>=2,"optional arcade opens beside Ranní");
        for(int i=0;i<gallery.count;i++){
            V delta=gallery.markers[i]-foot;
            Expect(!Intercepted(delta.normalized,delta.magnitude),$"sign {i+1}: unobstructed at spawn");
            // Only a player build has a real projection and terrain camera.
            if(cam){
                var pixel=cam.WorldToScreenPoint(Ground(gallery.markers[i],1.2f));
                Expect(pixel.z>0&&D(GalleryAim(new(pixel.x,pixel.y)),delta)<TargetRadius*.5f,$"sign {i+1}: mouse projection");
            }
        }
        CloseGallery();
        var obj=new GameObject("Gallery fixtures");
        var test=obj.AddComponent<District>();
        test.enabled=false;test.GalleryFixtures();
        failures+=test.failures;
        Destroy(obj);
        if(failures==0)Debug.Log("ROUTE PASS – sidearm");
        else Debug.LogError($"SIDEARM FAIL {failures}");
        Application.Quit(failures==0?0:2);
    }

    void GalleryFixtures(){
        foot=V.zero;clock=1;
        job=Job.Active;Expect(!StartGallery(),"cannot start during delivery");job=Job.None;
        ranni.Start();Expect(!StartGallery(),"cannot start during Ranní");ranni.Cancel();
        driving=true;Expect(!StartGallery(),"cannot start in a vehicle");driving=false;
        atlasOpen=true;Expect(!StartGallery(),"cannot start on map");atlasOpen=false;
        paused=true;Expect(!StartGallery(),"cannot start while paused");paused=false;
        var g=gallery;
        Expect(StartGallery()&&g.count==Signs&&g.charge==Cells,"fresh practice starts stocked");
        V aim=g.markers[0]-foot,mid=aim*.5f;
        RoundBase(mid,.145f);
        Expect(Pulse(aim)==Flash.Blocked&&g.score==0&&D(g.end,foot)<mid.magnitude,"pole occludes sign; trace stops in front");
        Expect(Pulse(aim)==Flash.None&&g.charge==Cells-1,"one pulse per tap, no repeat in same frame");
        walls.Clear();roundBases.Clear();
        var person=new Agent{person=true,p=mid};crowd.Add(person);clock+=.25f;
        Expect(Pulse(aim)==Flash.Blocked&&person.p==mid&&person.detour==V.zero&&attention==0,"pedestrians are not targets");
        crowd.Clear();
        var other=new Ride{p=mid,style=5,h=compact};rides.Add(other);clock+=.25f;
        Expect(Pulse(aim)==Flash.Blocked&&other.health==100&&collisions==0,"vehicle blocks light without damage");
        rides.Clear();
        Block(mid.x,mid.y,1,1);
        for(int i=3;i<Cells;i++){clock+=.25f;Pulse(aim);}
        walls.Clear();clock+=.25f;
        Expect(Pulse(aim)==Flash.Empty&&g.charge==0&&g.score==0,"empty cannot score");
        Expect(RechargeGallery()&&!RechargeGallery(),"one reload at a time");
        clock+=Recharge*.5f;TickGallery();
        Expect(Pulse(aim)==Flash.None&&g.charge==0,"cannot fire before reload completes");
        clock+=Recharge;TickGallery();
        Expect(g.charge==Cells&&g.spare==Cells,"reload conserves finite stock");
        for(int set=1;set<=Sets;set++){
            for(int i=0;i<Signs;i++){
                if(g.charge==0){RechargeGallery();clock+=Recharge+.01f;TickGallery();}
                clock+=.25f;
                Expect(Pulse(g.markers[i]-foot)==Flash.Hit&&!g.Lit(i),$"set {set} sign {i+1}: single score");
            }
            clock+=1;TickGallery();
        }
        Expect(g.Done&&g.score==Signs*Sets&&g.charge+g.spare==0&&!RechargeGallery(),"finished, no infinite refill");
        CloseGallery();StartGallery();job=Job.Active;TickGallery();
        Expect(!g.active&&Pulse(aim)==Flash.None,"starting a job cancels practice");
        job=Job.None;StartGallery();foot+=V.right*11;TickGallery();
        Expect(!g.active&&attention==0&&collisions==0,"leaving range clears mode without city effects");
    }
}
