using UnityEngine;
using V=UnityEngine.Vector2;
using static UnityEngine.Mathf;
using static Forms;

public partial class District {
    // All four legs already exist in Centre's survey; these tests add no
    // park gates or footway. OSM 37289444 → 38286768.
    static readonly V[] castleCanopyWalk={new(482,175.826f),new(500,178.668f),new(506.134f,179.646f),
        new(509.851f,177.609f),new(514.317f,176.756f),new(530.109f,176.052f),new(546.777f,175.306f)};
    int castleWalkIndex,castleWalkTicks;
    float castleStall,castleTravel;

    void CastleCanopyCamera(V p,float yaw,bool high){
        foot=focus=p;velocity=V.zero;hideHud=true;
        Draw(2);
        // Same 57° unzoomed arms and collision retract as the desktop
        // rigs, without changing exploration state or the active camera.
        float a=high?QuarterPitch:StreetPitch;
        float rot=(a+(high?QuarterLift:0))*Deg2Rad;
        float arm=high?QuarterArm:StreetArm;
        V direction=F(yaw);
        V delta=Right(direction)*(high?QuarterSide:.59f)-direction*(Cos(rot)*arm);
        float rise=Sin(rot)*arm;
        float grade=HeroFooting(p);
        float clip=ShoulderClearance(delta,rise,grade);
        float fraction=clip/delta.magnitude;
        float pivot=Lerp(ClosePivot,StreetPivot,Ramp(.48f,1.65f,clip));
        cam.nearClipPlane=.075f;cam.fieldOfView=57;
        cam.transform.SetPositionAndRotation(P(p+delta*fraction,grade+pivot+rise*fraction),Quaternion.Euler(a,yaw,0));
        Shader.SetGlobalFloat("_Lift",0);Shader.SetGlobalFloat("_Arch",0);
        Debug.Log($"CASTLE CANOPY shot {(high?"quarter":"shoulder")} visible boom {fraction:F3}, p={p}, yaw={yaw:F1}");
    }

    void CastleCanopyFailure(string reason){
        Debug.LogError("CASTLE CANOPY FAIL – "+reason);Application.Quit(2);
    }

    bool castleSurfaceClear;
    void CaptureCastleCanopySurface(){
        if(!ParkArtFlag("-castleTreeProof")||chartBytes==null)return;
        for(int i=1;i<castleCanopyWalk.Length;i++){
            V a=castleCanopyWalk[i-1],b=castleCanopyWalk[i];
            int n=CeilToInt(D(a,b)/.19f);
            for(int j=0;j<=n;j++)
                if(Surface(V.Lerp(a,b,j/(float)n))!=54)return;
        }
        castleSurfaceClear=true;
    }

    void CastleCanopyFrames(){
        if(stage==0){
            bool expected=CastleCanopyRequested()&&!ParkArtFlag("-castleTreeFallbackProof");
            if(castleCanopyViews.Count!=(expected?2:0)){
                CastleCanopyFailure("castle canopies were not loaded in the expected mode");return;
            }
            foreach(var group in castleCanopyViews){
                var levels=group.GetLODs();
                if(levels.Length!=2||group.fadeMode!=LODFadeMode.None||levels[0].renderers.Length!=1||
                   levels[1].renderers.Length!=1||levels[0].screenRelativeTransitionHeight!=.39f||
                   levels[1].screenRelativeTransitionHeight!=0){
                    CastleCanopyFailure("castle crowns are not two bounded cell LODs");return;
                }
                group.ForceLOD(ParkArtFlag("-castleTreeForceMid")?1:0);
            }
            if(ParkArtFlag("-sadCatalogProof")){
                bool catalog=SadCatalogRequested()&&!ParkArtFlag("-sadCatalogFallbackProof");
                if(sadCatalogViews.Count!=(catalog?3:0)){
                    CastleCanopyFailure("unexpected number of catalogue renderers");return;
                }
                foreach(var group in sadCatalogViews){
                    var levels=group.GetLODs();
                    if(levels.Length!=2||group.fadeMode!=LODFadeMode.None||levels[0].renderers.Length!=1||
                       levels[1].renderers.Length!=1||levels[0].screenRelativeTransitionHeight!=.39f||levels[1].screenRelativeTransitionHeight!=0){
                        CastleCanopyFailure("catalogue LOD is not a two-level single renderer");return;
                    }
                    group.ForceLOD(ParkArtFlag("-sadCatalogForceMid")?1:0);
                }
            }
            foreach(var root in castleCanopyRoots){
                if(!Solid(root,.1f)){
                    CastleCanopyFailure($"existing castle trunk missing collision at {root}");return;
                }
            }
            if(!castleSurfaceClear){
                CastleCanopyFailure("castle footway surface check failed");return;
            }
            int samples=0;float len=0;
            for(int i=1;i<castleCanopyWalk.Length;i++){
                V a=castleCanopyWalk[i-1],b=castleCanopyWalk[i];float l=D(a,b);len+=l;
                int n=CeilToInt(l/.19f);
                for(int j=0;j<=n;j++){
                    V p=V.Lerp(a,b,j/(float)n);samples++;
                    if(Solid(p,.39f)){
                        CastleCanopyFailure($"castle footway clearance failed at {p}");return;
                    }
                }
            }
            Debug.Log($"CASTLE CANOPY {samples} clearance probes along {len:F2} m of existing walkway; all 9 trunk collisions kept.");
        }
        if(stage<3){
            var eye=new V(493.25f,177.62f);
            var quarter=new V(521.0f,176.458f);
            var far=new V(534.9f,175.837f);
            var shot=stage==0?("01-kmen-shade",eye,118f,false):
                stage==1?("02-trictvrtecni",quarter,107f,true):("03-mlada-koruna",far,30f,true);
            if(ParkArtFlag("-sadCatalogProof"))
                shot=stage==0?("01-sad-lipa-zblizka",eye,127f,false):
                    stage==1?("02-sad-okraj-louky",new V(505.8f,179.55f),48f,true):
                    ("03-sad-krizeni",new V(515.16f,176.72f),344f,true);
            CastleCanopyCamera(shot.Item2,shot.Item3,shot.Item4);Checkpoint(shot.Item1);return;
        }
        if(stage==3){
            foreach(var group in castleCanopyViews)group.ForceLOD(-1);
            foreach(var group in sadCatalogViews)group.ForceLOD(-1);
            foot=focus=castleCanopyWalk[0];velocity=V.zero;castleWalkIndex=1;stage++;return;
        }
        int dir=stage==4?1:-1;
        for(int tick=0;tick<256;tick++){
            V aim=castleCanopyWalk[castleWalkIndex];
            if(D(foot,aim)<.15f){
                castleWalkIndex+=dir;
                if(castleWalkIndex>=castleCanopyWalk.Length||castleWalkIndex<0){
                    Debug.Log($"CASTLE CANOPY {(dir>0?"outward":"return")} walked {castleTravel:F2} m on the old paths.");
                    if(dir<0){
                        Debug.Log("ROUTE PASS – Sad Svobody crowns, fixed trunk collisions, old footway both ways.");
                        Application.Quit();return;
                    }
                    castleWalkIndex=castleCanopyWalk.Length-2;castleWalkTicks=0;castleStall=castleTravel=0;
                    velocity=V.zero;stage++;return;
                }
                continue;
            }
            V was=foot;
            MoveOnFoot(new Controls{axes=aim-foot},3.38f);
            float dd=D(was,foot);castleTravel+=dd;castleWalkTicks++;
            castleStall=dd<.001f?castleStall+Step:0;
            if(castleStall>2.65f||castleWalkTicks>12000){
                CastleCanopyFailure($"castle footway stalled at {foot}, target={aim}");return;
            }
        }
    }
}
