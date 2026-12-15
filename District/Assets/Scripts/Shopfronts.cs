using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    // Match a measured wall, not the closest shop to a point. Only explicitly
    // surveyed business addresses receive geometry. The original parcel, height
    // bound, minimap and collision stay authoritative; doors are closed.
    sealed class Tenant {
        public readonly int parcel,edge;
        public readonly V a,b;
        public readonly string kit;
        public readonly float cut,roof;
        public Tenant(int id,string kit,int edge,V a,V b,float roof,float cut){
            parcel=id;this.kit=kit;this.edge=edge;this.a=a;this.b=b;
            this.roof=roof;this.cut=cut;
        }
    }

    const int Orchard=55729286;
    static readonly Tenant drogerie=new(55819950,"ShopDrogerie",0,
        new(876.776f,62.876f),new(883.841f,75.991f),4.5f,2.93f);
    // Retain a baseline for paired QA captures, never a gameplay toggle.
    static readonly bool drogerieBaseline=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-streetTest")>=0
        &&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-dlouha507Baseline")>=0;
    static readonly Tenant[] tenants={
        new(Orchard,"ShopOrchard",6,new(-52.247f,651.058f),new(-45.069f,683.195f),-6.40f,0),
        new(33903920,"ShopBank",0,new(850.30f,77.75f),new(846.07f,70.31f),14.7f,3.54f),
        new(33903899,"ShopOven",13,new(604.04f,182.86f),new(606.01f,193.83f),8.7f,-2.55f),
        new(55781162,"ShopRemedy",4,new(714.59f,79.46f),new(724.50f,75.26f),13.7f,2.04f),
        new(55972887,"ShopLaundry",4,new(-20.13f,830.75f),new(-23.71f,822.56f),-6.5f,-6.76f),
        new(36987659,"ShopGallery",7,new(490.46f,503.20f),new(516.91f,652.82f),-5.6f,-5.86f),
        drogerie
    };
    int tenantCount;
    bool shopProof,shopBase;

    Tenant DressTenant(int id,float roof,V[] ring,Forms dst){
        foreach(var t in tenants){
            if(t.parcel!=id||(t==drogerie&&drogerieBaseline))continue;
            var args=System.Environment.GetCommandLineArgs();
            bool test=System.Array.IndexOf(args,"-streetTest")>=0;
            if(test&&System.Array.IndexOf(args,"-shopBase")>=0)return null;
            if(t.edge>=ring.Length||D(t.a,ring[t.edge])>.025f||D(t.b,ring[(t.edge+1)%ring.Length])>.025f
                ||Mathf.Abs(roof-t.roof)>.025f||!Forms.AppendKit(t.kit,dst)){
                Debug.LogWarning("Using original Zlín parcel instead of "+t.kit);
                return null;
            }
            tenantCount++;
            RememberCentreEdge(t);
            if(test)Debug.Log($"SHOP {t.kit}: {dst.VertexCount} vertices, parcel {id}");
            if(id==Orchard){
                // Local lights baked into the existing weather-aware street field.
                V along=(t.b-t.a).normalized;
                foreach(float d in new[]{4.8f,10.3f,15.7f,21.2f,27.8f})
                    Dab(t.a+along*d-Right(along)*.56f,4.25f,1,.49f);
            }
            return t;
        }
        return null;
    }

    // -shopCheck -dlouha507Frames: fixed eye-level views on the existing footway.
    void DrogerieFrames(){
        V axis=(drogerie.b-drogerie.a).normalized;
        V At(float u,float v)=>drogerie.a+axis*u-Right(axis)*v;
        if(stage==0){
            for(float u=.5f;u<14.5f;u+=.125f){
                if(Solid(At(u,.69f),.35f)||!HitsParcels(At(u,-.28f),.24f)){
                    Debug.LogError($"SHOP Dlouhá 507 clearance / backing at {u:F2}");
                    Application.Quit(2);return;
                }
            }
        }
        if(stage>=2){
            Debug.Log($"ROUTE PASS – Dlouhá 507, closed frontage, {tenantCount} façades");
            Application.Quit();return;
        }
        bool front=stage==0;
        foot=focus=At(7.45f,8.5f);velocity=V.zero;hideHud=true;
        Draw(2);
        cam.fieldOfView=front?58:43;
        cam.transform.position=Ground(front?At(7.45f,6.72f):At(.45f,5.95f),1.75f);
        cam.transform.LookAt(P(At(front?7.45f:4.03f,0),1.64f));
        Shader.SetGlobalFloat("_Lift",0);
        Checkpoint(front?"01-dlouha":"02-dlouha-detail");
    }

    // -streetTest <folder> -shopCheck [-shopBase]. Use the ordinary follow
    // camera and test contacts in both variants; no clickable fake doors.
    void ShopFrames(){
        if(delay-->0)return;
        void Fail(string message){Debug.LogError($"SHOP {message}");Application.Quit(2);}
        V At(int i,float u,float v){
            var t=tenants[i];V axis=(t.b-t.a).normalized;
            return t.a+axis*u-Right(axis)*v;
        }
        int expected=shopBase?0:tenants.Length-(drogerieBaseline?1:0);
        if(tenantCount!=expected){
            Fail($"expected {expected} façades, got {tenantCount}");return;
        }
        if(edgeReview){CentreEdgeFrames();return;}
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-dlouha507Frames")>=0){
            DrogerieFrames();return;
        }
        if(stage==0){
            // Cross from the far bays to the marked closed entrance. Also
            // allow the player to walk along the full shop without snagging.
            for(float q=.62f;q<=15;q+=.13f){
                if(Solid(At(0,27.8f,q),.39f)){Fail($"approach obstruction at {q:F2}");return;}
            }
            for(float q=.66f;q<32.3f;q+=.14f){
                if(Solid(At(0,q,1.08f),.39f)){Fail($"frontage blocked at {q:F2}");return;}
            }
            foreach(var (i,u) in new[]{(0,27.80f),(1,7.46f),(2,5.56f),(3,5.38f),
                                           (4,1.05f),(5,68.74f),(5,92.475f)}){
                if(Solid(At(i,u,.69f),.35f)||!HitsParcels(At(i,u,-.28f),.24f)){
                    Fail($"entrance clearance / backing {tenants[i].kit}");return;
                }
            }
            ride.p=focus=At(0,16.6f,14.4f);
            yaw=177;foot=car+Right(F(yaw))*1.56f;
            Sim(new Controls{use=true});
            if(!driving){Fail("parking approach");return;}
            orbit=desiredOrbit=0;magnification=1;hideHud=true;
            Draw(2);Checkpoint("01-parkoviste");return;
        }
        if(stage==1){
            Sim(new Controls{use=true});
            if(driving){Fail("car exit");return;}
        }
        if(stage<=8){
            var (name,i,u,v,yawDeg,mag)=stage switch{
                1=>("02-potraviny",0,16.1f,9.3f,80f,1f),
                2=>("03-predprostor",0,23.4f,4.24f,94f,.715f),
                3=>("04-banka",1,3.8f,5.25f,-56f,.71f),
                4=>("05-pecivo",2,4.58f,5.21f,94f,.71f),
                5=>("06-lekarna",3,4.7f,5.33f,-158f,.71f),
                6=>("07-pradelna",4,3.5f,5.61f,-54f,.73f),
                7=>("08-obchody",5,78f,7.3f,73f,.84f),
                _=>("09-pasaz",5,121f,7.38f,72f,.89f)};
            foot=focus=At(i,u,v);velocity=V.zero;orbit=desiredOrbit=yawDeg-13;
            magnification=mag;
            Draw(2);Checkpoint(name);return;
        }
        foot=focus=At(0,27.8f,12.09f);velocity=V.zero;
        orbit=desiredOrbit=81;magnification=.775f;
        V aim=At(0,27.8f,-.21f);
        float walk=D(foot,aim);
        for(int i=0;i<360;i++)Sim(new Controls{axes=aim-foot});
        if(D(foot,aim)>1.1f||D(foot,aim)<.3f||HitsParcels(foot,.18f)){
            Fail($"failed to stop at closed door: {foot}, target {aim}");return;
        }
        Draw(2);
        Debug.Log($"ROUTE PASS – shops {tenantCount} façades, 7 closed entries, parking, {walk-D(foot,aim):F2} m walk.");
        Application.Quit();
    }
}
