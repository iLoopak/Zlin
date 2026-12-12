using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    bool interiorCheck;
    LandmarkRoom checkRoom;
    IEnumerator<Controls> roomWalk;
    string pendingRoomShot;
    int roomShotHold;

    void ConfigureInteriorCheck(string[] args){
        int i=Array.IndexOf(args,"-interiorCheck");
        if(i<0)return;
        interiorCheck=true;
        string option=i+1<args.Length?args[i+1]:null;
        if(option=="21"||option=="trznice")
            checkRoom=landmarkRooms.Find(room=>room.museum==(option=="21"));
        if(checkRoom==null){
            Debug.LogError("INTERIOR FAIL: use -interiorCheck 21 or -interiorCheck trznice without -referenceDistrict.");
            return;
        }
        // Start each test on the existing forecourt. From here the route
        // only supplies movement controls; the doorway is never scripted.
        foot=checkRoom.At(checkRoom.museum?-3.15f:-4.68f,checkRoom.museum?-5.7f:-5.2f);
        facing=checkRoom.yaw;velocity=V.zero;orbit=desiredOrbit=0;
        SnapView();
    }

    IEnumerable<Controls> StraightWalk(V goal){
        for(float t=0;D(foot,goal)>.13f;t+=Step){
            if(t>8){Expect(false,$"interior path stalled toward {goal} at {foot}");yield break;}
            yield return new Controls{axes=(goal-foot).normalized};
        }
    }

    IEnumerable<Controls> RoomScript(LandmarkRoom s){
        V exterior=s.At(0,-5);
        Expect(Solid(s.At(0,s.depth+.5f),.32f),"rear original parcel is solid");
        Expect(Solid(s.At(s.half+.5f,4.8f),.32f),"side original parcel is solid");
        Expect(Solid(s.At(1.34f,.37f),.32f),"side of opening remains solid");
        Expect(CanWalk(s.At(0,.35f))&&CanWalk(s.stamp),"walking centre and station free");
        // Check the actual collision entry-point, with every drivable body
        // type square to, sideways across and oblique to the gap.
        foreach(var r in rides){
            foreach(float turn in new[]{0f,26f,90f,180f})
                Expect(Blocked(r,s.At(0,.31f),s.yaw+turn,out _)==1,$"no vehicle through {s.Key} ({r.style}/{turn})");
        }
        Expect(atmosphere.shelters.Contains(s.cover),"registered weather shelter");
        Expect(!s.cover.Contains(P(exterior,s.deck+1)),"no rain shadow on public approach");
        foreach(var c in StraightWalk(exterior))yield return c;
        foreach(var c in Idle(.73f))yield return c;
        Expect(!InLandmarkRoom&&s.open<.01f&&s.hull.enabled,"full landmark from public pavement");
        pendingRoomShot="01-pruchod";yield return default;

        foreach(var c in StraightWalk(s.At(0,-.92f)))yield return c;
        foreach(var c in Idle(.48f))yield return c;
        Expect(!driving&&!below&&s.open>.95f&&s.plinth.enabled,"open section on foot at threshold");
        pendingRoomShot="02-prah";yield return default;

        float peak=0,previous=Footing(foot);
        foreach(var c in StraightWalk(s.At(0,4.7f))){
            float next=Footing(foot);peak=Max(peak,Abs(next-previous));previous=next;yield return c;
        }
        Expect(InLandmarkRoom&&peak<.052f,$"seamless threshold in physics steps; largest vertical step {peak*1000:F1} mm");
        var station=s.Local(s.stamp);
        foreach(var c in StraightWalk(s.At(0,station.y)))yield return c;
        foreach(var c in StraightWalk(s.stamp))yield return c;
        foreach(var c in Idle(.56f))yield return c;
        Expect(D(foot,s.stamp)<.3f&&!s.hull.enabled,"reachable stamp and visible room");
        Expect(s.cover.Contains(P(foot,s.deck+2))&&s.cover.Contains(P(foot,s.roofY+2)),"sheltered cutaway all the way above the hull");
        pendingRoomShot="03-u-razitka";yield return default;

        Orbit(180,0,false);
        foreach(var c in Idle(.85f))yield return c;
        Expect(InLandmarkRoom&&s.open>.99f&&!s.hull.enabled,"consistent cutaway from reverse camera");
        pendingRoomShot="04-otoceni";yield return default;
        Orbit(0,0,true);
        foreach(var c in StraightWalk(s.At(0,station.y)))yield return c;
        foreach(var c in StraightWalk(s.At(0,1.35f)))yield return c;
        foreach(var c in StraightWalk(exterior))yield return c;
        foreach(var c in Idle(.89f))yield return c;
        Expect(!InLandmarkRoom&&interior<.17f&&s.hull.enabled&&s.open<.01f&&!s.plinth.enabled,"exit on foot; normal hull returns");
        pendingRoomShot="05-venku";yield return default;
    }

    void InteriorFrames(){
        if(checkRoom==null){Application.Quit(2);return;}
        if(delay-->0)return;
        if(roomShotHold-->0){Draw(0);return;}
        roomWalk??=RoomScript(checkRoom).GetEnumerator();
        int done=0;
        for(;done<7;done++){
            if(!roomWalk.MoveNext()){
                Debug.Log(failures==0?$"ROUTE PASS – {checkRoom.Name} continuous entrance, stamp, shelter and exit":$"INTERIOR FAIL {failures}");
                Application.Quit(failures==0?0:2);enabled=false;return;
            }
            Sim(roomWalk.Current);
            if(pendingRoomShot!=null){done++;break;}
        }
        Draw(done*Step);
        if(pendingRoomShot!=null){
            Debug.Log($"INTERIOR {pendingRoomShot} {checkRoom.Key} foot={foot} floor={Footing(foot):F3} section={checkRoom.open:F2}");
            CaptureFrame(Path.Combine(folder,pendingRoomShot+".png"));pendingRoomShot=null;
            roomShotHold=4;
        }
    }
}
