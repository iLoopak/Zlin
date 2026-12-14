using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly string[] edgeArgs=Environment.GetCommandLineArgs();
    static readonly bool edgeReview=Array.IndexOf(edgeArgs,"-streetTest")>=0&&Array.IndexOf(edgeArgs,"-centreEdgesCheck")>=0;
    static readonly bool edgeBaseline=Array.IndexOf(edgeArgs,"-streetTest")>=0&&Array.IndexOf(edgeArgs,"-centreEdgesBaseline")>=0;

    static readonly LooseProfile slateEdgeBin=new(){
        kind=LooseKind.EdgeBin,label="Plechový koš",halfWidth=.215f,standingHalf=.177f,front=-.177f,back=.177f,sill=.071f,top=.779f,bevel=.012f,
        tip=83,turn=90,minHit=3.95f,slide=.57f,slideMax=.79f,settle=.45f,
        hitWeight=.30f,hitCap=3.8f,downWeight=.18f,downCap=2.3f,bounce=.09f,downBounce=.06f,
        shadeWidth=.90f,shadeDepth=.75f,shadeOpacity=.44f
    };
    static readonly LooseProfile parkEdgeBin=new(){
        kind=LooseKind.EdgeBin,label="Olivový koš",halfWidth=.214f,standingHalf=.214f,front=-.214f,back=.214f,sill=.064f,top=.794f,bevel=.107f,
        tip=82,turn=90,minHit=4.05f,slide=.55f,slideMax=.79f,settle=.46f,
        hitWeight=.30f,hitCap=3.85f,downWeight=.17f,downCap=2.3f,bounce=.08f,downBounce=.05f,
        shadeWidth=.88f,shadeDepth=.88f,shadeOpacity=.45f
    };
    static readonly LooseProfile breadCrate=new(){
        kind=LooseKind.EdgeCrate,label="Prázdná přepravka",halfWidth=.175f,standingHalf=.287f,front=-.287f,back=.287f,sill=.074f,top=.306f,
        tip=74,turn=90,minHit=3.3f,slide=.43f,slideMax=.66f,settle=.38f,
        hitWeight=.19f,hitCap=2.6f,downWeight=.12f,downCap=1.7f,bounce=.065f,downBounce=.045f,
        shadeWidth=.65f,shadeDepth=.91f,shadeOpacity=.42f
    };
    static readonly LooseProfile tapedCarton=new(){
        kind=LooseKind.EdgeCarton,label="Kartonový balík",halfWidth=.212f,standingHalf=.148f,front=-.148f,back=.148f,sill=.079f,top=.339f,bevel=.009f,
        tip=75,turn=90,minHit=2.75f,slide=.44f,slideMax=.62f,settle=.34f,
        hitWeight=.11f,hitCap=1.35f,downWeight=.055f,downCap=.75f,bounce=.035f,downBounce=.024f,
        shadeWidth=.71f,shadeDepth=.53f,shadeOpacity=.43f
    };

    sealed class EdgeDressing {
        public readonly int key,ground;
        public readonly string slug;
        public readonly float low,high,near,far,door,walk,pivot;
        public readonly (string kit,LooseProfile profile,float u,float v,float turn)[] props;
        public EdgeDressing(int key,string slug,int ground,float low,float high,float near,float far,
            float door,float walk,float pivot,params (string,LooseProfile,float,float,float)[] props){
            this.key=key;this.slug=slug;this.ground=ground;this.low=low;this.high=high;this.near=near;this.far=far;
            this.door=door;this.walk=walk;this.pivot=pivot;this.props=props;
        }
    }

    // Hand-tuned pockets on the already surveyed wall axes, not a feature
    // scatter or the locations of real bins or real deliveries.
    static readonly EdgeDressing[] edgePlans={
        new(33903899,"pecivo",54,.58f,3.38f,.26f,.89f,5.56f,1.46f,1.78f,
            ("EdgeCrate",breadCrate,1.46f,.58f,90f),("EdgeCarton",tapedCarton,2.17f,.52f,10f)),
        new(33903920,"banka",27,.63f,3.73f,.48f,1.106f,7.46f,2.29f,1.65f,
            ("EdgeBinSlate",slateEdgeBin,1.65f,.818f,90f)),
        new(55781162,"lekarna",27,6.86f,10.43f,2.24f,2.98f,5.38f,4.36f,8.35f,
            ("EdgeBinPark",parkEdgeBin,8.35f,2.62f,90f))
    };

    readonly struct EdgePocket {
        public readonly EdgeDressing plan;
        public readonly V a,t,n;
        public EdgePocket(EdgeDressing p,Tenant tenant){plan=p;a=tenant.a;t=(tenant.b-tenant.a).normalized;n=-Right(t);}
        public V At(float u,float v)=>a+t*u+n*v;
        public Footprint Bounds()=>new(At((plan.low+plan.high)*.5f,(plan.near+plan.far)*.5f),n,
            (plan.far-plan.near)*.5f,(plan.high-plan.low)*.5f);
        public bool Contains(Footprint f){
            float u=V.Dot(f.p-a,t),v=V.Dot(f.p-a,n);
            return u-f.Radius(-t)>=plan.low&&u+f.Radius(t)<=plan.high&&
                v-f.Radius(-n)>=plan.near&&v+f.Radius(n)<=plan.far;
        }
    }

    // Record only art that actually installed, so a failed shop kit cannot
    // leave a fake delivery by a mismatched or unverified doorway.
    readonly Dictionary<int,Tenant> edgeTenants=new(3);
    readonly Dictionary<LooseProp,EdgePocket> edgeProps=new();
    void RememberCentreEdge(Tenant t){
        foreach(var plan in edgePlans)if(plan.key==t.parcel){edgeTenants[t.parcel]=t;return;}
    }
    bool CentreEdgePoseAllowed(LooseProp p,Footprint f)=>!edgeProps.TryGetValue(p,out var pocket)||pocket.Contains(f);

    bool EdgeClearOfRoutes(Footprint area){
        if(!LooseKeepsWalkway(area))return false;
        foreach(var actor in crowd){
            if(actor.person)continue; // existing precise pedestrian lane strips above
            float span=actor.bus||actor.boulevard?actor.Span:actor.length;
            float half=actor.bus?(actor.articulated?9.32f:6.30f):Max(actor.half+.30f,2.61f);
            float width=actor.bus?1.54f:Max(actor.width+.15f,1.16f);
            for(float q=0;q<span;q+=.4f){
                V p=actor.At(q);
                if(!area.Near(p,half+width+.26f))continue;
                V direction=(actor.At(q+.20f)-actor.At(q-.20f)).normalized;
                if(area.Meets(new Footprint(p,direction,half,width),out _))return false;
            }
        }
        return true;
    }

    // Prove the whole motion pocket is away from routes. Then audit all
    // actual upright anchors before committing any member of the group.
    void BuildCentreEdges(){
        if(edgeBaseline||chartBytes==null)return;
        foreach(var plan in edgePlans){
            if(!edgeTenants.TryGetValue(plan.key,out var tenant))continue;
            var pocket=new EdgePocket(plan,tenant);
            bool ok=EdgeClearOfRoutes(pocket.Bounds());
            var slate=new List<(Forms body,LooseProfile profile,V p,float heading,Footprint face)>(plan.props.Length);
            foreach(var (kit,model,u,v,turn) in plan.props){
                if(!ok)break;
                V p=pocket.At(u,v);
                float heading=Angle(pocket.n)+turn;
                var face=new Footprint(p,F(heading),model.standingHalf,model.halfWidth,model.bevel,model.bevel);
                if(!pocket.Contains(face)||looseAnchors.Contains(p)||ContactFor(null,face).kind!=0||
                    Surface(p)!=plan.ground){ok=false;break;}
                float lo=Grade(p.x,p.y),hi=lo;
                for(int j=0;j<8;j++){
                    V corner=face.Corner(j);
                    float g=Grade(corner.x,corner.y);
                    lo=Min(lo,g);hi=Max(hi,g);
                    if(DriveLimit(corner)||Surface(corner)!=plan.ground){ok=false;break;}
                }
                if(!ok||hi-lo>.085f){ok=false;break;}
                foreach(var pending in slate)if(face.Meets(pending.face,out _)){ok=false;break;}
                if(!ok)break;
                var body=new Forms();
                if(!Forms.AppendKit(kit,body)){ok=false;break;}
                slate.Add((body,model,p,heading,face));
            }
            if(!ok){
                if(edgeReview)Debug.LogWarning($"CENTRE EDGE {plan.slug}: art, site or clearance changed; skipping group.");
                continue;
            }
            foreach(var (body,model,p,heading,_) in slate){
                var shade=new Forms();
                shade.Spot(0,.166f,0,model.shadeWidth,model.shadeDepth,0x110e15,model.shadeOpacity);
                looseTemplates[(model,model.halfWidth)]=(body,shade);
                var prop=RegisterLoose(model,p,LooseSite.CentreEdge,heading);
                if(prop!=null)edgeProps.Add(prop,pocket);
                if(edgeReview)Debug.Log(FormattableString.Invariant($"EDGE placed {plan.slug} {model.kind} {p.x:R} {Grade(p.x,p.y):R} {p.y:R} {heading:R}"));
            }
        }
    }

    // Exercise the same contact/pose path used in the ordinary world, after
    // the matched captures. No special forces, renderer or gameplay toggles.
    bool CheckCentreEdgeMotion(){
        foreach(var (p,space) in edgeProps){
            bool gentle=!TipLooseProp(p,space.t,p.profile.minHit-.3f);
            bool tipped=TipLooseProp(p,space.t,10)||TipLooseProp(p,-space.t,10);
            bool clear=true;
            for(int i=0;i<120&&p.moving;i++){
                StepLooseProps();
                clear&=CentreEdgePoseAllowed(p,p.pose.hull)&&LooseKeepsWalkway(p.pose.hull);
            }
            bool rests=tipped&&!p.moving&&Solid(p.pose.hull.p,.047f)&&!walls.Contains(p.upright);
            bool modest=LooseDamage(p,12)<4&&LooseBounce(p)<.12f;
            ResetLooseProps();ResetLooseProps();
            bool restored=!p.detached&&!p.moving&&walls.FindAll(w=>w==p.upright).Count==1&&Solid(p.p,.048f);
            if(!gentle||!clear||!rests||!modest||!restored){
                Debug.LogError($"EDGE {space.plan.slug}/{p.profile.kind}: motion, rest or retry.");
                return false;
            }
        }
        Debug.Log($"EDGE physics: {edgeProps.Count} fixtures tipped safely, with exactly one restored hull each.");
        return true;
    }

    void CentreEdgeFrames(){
        if(stage==0){
            int expected=edgeBaseline?0:4;
            if(edgeProps.Count!=expected){
                Debug.LogError($"EDGE expected {expected} fixtures, got {edgeProps.Count}.");Application.Quit(2);return;
            }
            foreach(var plan in edgePlans){
                if(!edgeTenants.TryGetValue(plan.key,out var tenant)){Application.Quit(2);return;}
                var pocket=new EdgePocket(plan,tenant);
                if(!CheckLanding(plan.slug+" podél výlohy",pocket.At(.70f,plan.walk),
                   pocket.At(D(tenant.a,tenant.b)-.64f,plan.walk))||
                   !CheckLanding(plan.slug+" přístup",pocket.At(plan.door,plan.walk),pocket.At(plan.door,.69f))||
                   !HitsParcels(pocket.At(plan.door,-.28f),.24f)){
                    Debug.LogError($"EDGE public walk or original wall {plan.slug}");
                    Application.Quit(2);return;
                }
            }
            foreach(var p in edgeProps.Keys){
                if(!p.reachable||!looseByWall.TryGetValue(p.upright,out var q)||q!=p||
                   !Solid(p.p,.05f)||!CentreEdgePoseAllowed(p,p.standing)||
                   CentreEdgePoseAllowed(p,new Footprint(p.p+p.standing.d*2.7f,p.standing.d,p.standing.half,p.standing.width))){
                    Debug.LogError("EDGE registry or pocket mismatch.");Application.Quit(2);return;
                }
            }
        }
        if(stage>=6){
            if(!edgeBaseline&&!CheckCentreEdgeMotion()){Application.Quit(2);return;}
            Debug.Log("ROUTE PASS – Centre edges, three doors and unchanged paths.");Application.Quit();return;
        }
        var planAt=edgePlans[stage/2];
        var view=new EdgePocket(planAt,edgeTenants[planAt.key]);
        bool close=stage%2==0;
        V eye=view.At(planAt.pivot+(close?2.45f:6.15f),planAt.walk+(close?2.25f:7.25f));
        V centre=view.At(planAt.pivot+.48f,(planAt.near+planAt.far)*.5f);
        string id=planAt.slug+(close?"-chodec":"-ctvrt");
        V look=(centre-eye).normalized;
        foot=focus=view.At(planAt.pivot+.8f,planAt.walk);
        facing=Angle(look);hideHud=true;velocity=V.zero;Draw(2);
        Shader.SetGlobalFloat("_Lift",0);
        Vector3 position=Ground(eye,close?1.90f:9.85f),aim=Ground(centre,close?1.24f:.89f);
        cam.orthographic=false;cam.nearClipPlane=.075f;cam.fieldOfView=close?49:45;
        cam.transform.SetPositionAndRotation(position,Quaternion.LookRotation(aim-position));
        Debug.Log(FormattableString.Invariant($"EDGE frame {id} {position.x:R} {position.y:R} {position.z:R} {aim.x:R} {aim.y:R} {aim.z:R} {cam.fieldOfView:R}"));
        Checkpoint(id);
    }
}
