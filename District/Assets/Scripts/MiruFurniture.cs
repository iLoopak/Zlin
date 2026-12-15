using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // DSZO notice surface 11; 42 cm inward from the catalogue point so
    // the whole shoe fits inside the original landscaping margin.
    static readonly V MiruColumn=new(574.18f,153.80f), MiruBoard=new(576.2f,155.15f),
        MiruBin=new(571.2f,153), MiruLamp=new(568.25f,154.10f);
    const float MiruColumnRadius=.545f,MiruBoardRadius=.29f;
    bool miruFurnitureCheck,miruFurnitureWanted,miruNotices,miruLampBuilt;
    LooseProp miruBasket;
    bool miruRoadSurfaceClear;

    bool MiruLawn(V p,float radius){
        if(Surface(p)!=27 || ZoneEdge(p)<radius || Solid(p,radius+.12f))return false;
        for(int i=0;i<8;i++)if(Surface(p+F(i*45)*(radius+.19f))!=27)return false;
        return true;
    }

    void BuildMiruFurniture(){
        var args=System.Environment.GetCommandLineArgs();
        bool fixture=System.Array.IndexOf(args,"-streetTest")>=0;
        miruFurnitureWanted=!fixture||System.Array.IndexOf(args,"-miruFurnitureBaseline")<0;
        miruFurnitureCheck=fixture&&System.Array.IndexOf(args,"-miruFurnitureCheck")>=0;
        if(!miruFurnitureWanted)return;
        // Don't shift a missing/occupied site out onto a route. Existing
        // apron, guides, furniture, trees and light strength stay as built.
        if(!MiruLawn(MiruColumn,MiruColumnRadius)||!MiruLawn(MiruBoard,MiruBoardRadius)||
            !Forms.LoadKit("MiruNotices")){
            Debug.LogWarning("MÍRU: original conditions permit no freestanding notices. Using original scene.");
            return;
        }
        RoundBase(MiruColumn,MiruColumnRadius);
        RoundBase(MiruBoard,MiruBoardRadius);
        Dab(MiruColumn,1.34f,0,.49f);
        miruNotices=true;

        if(MiruLawn(MiruBin,.33f))miruBasket=RegisterLoose(litterBin,MiruBin,LooseSite.Miru,122);
        // Only one new ordinary pedestrian globe, inside the existing lawn.
        // Another fixture on a newer survey wins; don't double the light.
        bool enoughRoom=MiruLawn(MiruLamp,.23f);
        foreach(var old in lampsByBase.Values)
            if(D(old.p,MiruLamp)<8)enoughRoom=false;
        if(enoughRoom){Lamp(MiruLamp.x,MiruLamp.y);miruLampBuilt=true;}
        Debug.Log($"MÍRU furniture: notices={miruNotices}, bin={miruBasket!=null}, lawn lamp={miruLampBuilt}");
    }

    static void BuildMiruBin(Forms b,float half){
        // Pressed lid over spaced wooden boards, as a cosmetic skin on
        // the existing litterBin dimensions and movement profile.
        b.Box(0,.086f,0,2*half-.061f,.147f,.260f,0x3f4541,Metal);
        b.Box(0,.413f,0,2*half-.061f,.604f,.299f,0x353d3c,Metal);
        for(int s=-1;s<=1;s+=2){
            for(int i=-4;i<=4;i++)
                b.Box(i*.0415f,.407f,s*.154f,.037f,.572f,.018f,i%3==0?0xb08b60:0xa5845b,Wood);
            for(int i=-3;i<=3;i++)
                b.Box(s*(half-.014f),.407f,i*.0412f,.020f,.572f,.038f,i%2==0?0x9b7b52:0xb49369,Wood);
        }
        b.Box(0,.716f,0,2*half,.084f,.345f,0x2d3b3e,Metal);
        b.Box(0,.773f,0,2*half-.025f,.061f,.313f,0x536161,Metal,0,0,.93f);
        b.Box(0,.806f,0,2*half-.083f,.009f,.173f,0x1b2628,Metal);
    }

    bool MiruKeepClear(){
        // Real two-door passenger arcs (both directions on the fan), not
        // an arbitrary ring at the flag. Keep the existing flag face legible.
        var stop=System.Array.Find(transitStops,s=>s.id=="56/1");
        if(stop==null||!stop.built||D(stop.mount,new V(587.39f,129.01f))>.26f)return false;
        int checkedBays=0;
        foreach(var bay in passengerBays){
            if(bay.marker!=0)continue;
            checkedBays++;
            for(int direction=-1;direction<=1;direction+=2)
            for(int i=0;i<=24;i++)if(Solid(bay.Point(i/24f,direction),.39f))return false;
        }
        if(checkedBays!=2)return false;
        // Compare the side of the panel actually read from the platform,
        // without changing flag, sign, shelter or their native captures.
        for(int i=1;i<=12;i++){
            V p=stop.mount+stop.back*(.56f+i*.155f);
            if(D(MiruColumn,p)<1.07f||D(MiruBoard,p)<.65f||D(MiruBin,p)<.72f)return false;
        }
        return true;
    }

    void CaptureMiruRoadSurface(){
        // BakeChart releases the uncompressed atlas. Capture only the road
        // witness after passenger paths exist and while its bytes still live.
        if(!miruFurnitureCheck||chartBytes==null)return;
        var h=passengerBus?.hill;
        if(h==null||h.stops.Length==0)return;
        for(int i=0;i<=88;i++)
            if(Surface(h.At(h.stops[0]-24+i*.5f))!=137)return;
        miruRoadSurfaceClear=true;
    }

    bool MiruApproachesClear(){
        // Existing pedestrian passage in front of the lawn and the parallel
        // open lawn edge behind the props. No new route or collision sampling
        // is installed in normal play.
        foreach(float z in new[]{149f,156.85f})
        for(int i=0;i<=56;i++)
            if(!CanWalk(new V(570.75f+i*.25f,z),.32f))return false;
        // Exact bus route centerline outside the collision seam. Use the
        // player's normal contact hull across the whole 44 m of roadway.
        var h=passengerBus?.hill;
        if(!miruRoadSurfaceClear||h==null||h.stops.Length==0)return false;
        for(int i=0;i<=88;i++){
            float s=h.stops[0]-24+i*.5f;
            V p=h.At(s);
            if(!CanDrive(p,Angle(h.Direction(s))))return false;
        }
        return true;
    }

    void MiruFurnitureFrames(){
        if(delay-->0)return;
        if(stage==0){
            bool fixedFoot=miruNotices ? Solid(MiruColumn,.08f)&&
                Solid(MiruColumn+V.right*.56f,.03f)&&!Solid(MiruColumn+new V(.49f,.49f),.03f) : !Solid(MiruColumn,.10f);
            bool accessories=miruFurnitureWanted ? miruBasket!=null&&miruLampBuilt : miruBasket==null&&!miruLampBuilt;
            bool clear=MiruKeepClear(),approach=MiruApproachesClear();
            Debug.Log($"MÍRU check art={miruNotices} round={fixedFoot} accessories={accessories} boarding={clear} approach={approach}");
            if(miruNotices!=miruFurnitureWanted||!fixedFoot||!accessories||!clear||!approach){
                Debug.LogError("MÍRU furniture: support, street approach or passenger-side check failed.");
                Application.Quit(2);return;
            }
        }
        if(stage>=3){
            Debug.Log("ROUTE PASS – Míru furniture, circular base, two walk paths, road and both boarding paths");
            Application.Quit();return;
        }
        var (label,eye,aim,height,fov)=stage switch{
            0=>("01-od-zastavky",new V(583.55f,141.65f),new V(574.45f,153.7f),2.29f,52f),
            1=>("02-vylep",new V(578.65f,151.05f),new V(574.7f,154.01f),1.74f,53f),
            _=>("03-panel",new V(586.758f,131.273f),new V(587.39f,129.01f),1.78f,49f)
        };
        foot=focus=eye;Draw(2);Shader.SetGlobalFloat("_Lift",0);
        cam.transform.position=Ground(eye,height);
        cam.transform.LookAt(Ground(aim,stage==2?1.86f:1.55f));cam.fieldOfView=fov;
        if(atmosphere){
            atmosphere.RainSurfaceHeight=Grade(eye.x,eye.y);
            atmosphere.RainAnimationTime=7.2f;atmosphere.Refresh();
        }
        Checkpoint(label);
    }
}
