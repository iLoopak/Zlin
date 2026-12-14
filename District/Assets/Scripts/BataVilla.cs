using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    // OSM 55971402. The unit vector and SW corner are also the modelling datum
    // in Data/BataVilla/bake.py; everything in this local frame is in metres.
    static readonly V villaU=new(Mathf.Cos(-.1725f),Mathf.Sin(-.1725f));
    static V VillaPoint(float u,float v)=>new V(252.133f,706.1407f)+villaU*u-Right(villaU)*v;
    static bool VillaGrounds(V point){
        V d=point-VillaPoint(14.5f,3.8f);
        return Mathf.Abs(V.Dot(d,villaU))<23&&Mathf.Abs(V.Dot(d,Right(villaU)))<16;
    }
    bool villaProof,villaBaseline;
    Renderer villaShade;

    bool InstallBataVilla(Rect lot){
        var args=System.Environment.GetCommandLineArgs();
        villaProof=System.Array.IndexOf(args,"-streetTest")>=0&&System.Array.IndexOf(args,"-bataVilla")>=0;
        villaBaseline=villaProof&&System.Array.IndexOf(args,"-bataBaseline")>=0;
        var body=new Forms();var shade=new Forms();
        // Atomic swap: an incomplete resource set must keep the original parcel.
        if(villaBaseline||!Forms.AppendKit("BataVilla",body)||!Forms.AppendKit("BataArbour",shade))return false;
        body.Finish("Vila Tomáše Bati • Gahurova 292");
        Obstacle(lot.center.x,lot.center.y,lot.width,lot.height,17.2f);
        villaShade=shade.Finish("Vila Tomáše Bati • pergola",null,false,false).GetComponent<Renderer>();
        // The default industrial cutaway has printed standing seams. Use
        // the weather-lit wood/metal finish already used at the market.
        var finish=Resources.Load<Shader>("MarketShelter");
        villaShade.sharedMaterial=finish&&finish.isSupported?new Material(finish):new Material(roof);
        canopyList.Add((VillaPoint(10.84f,-2.222f),villaU,new V(15.75f,2.26f),villaShade));

        // Keep the cadastral wall ring. Each brick pier is solid but the two
        // bays remain open, including the through lane under the pergola.
        void Post(float u,float v,float r){
            parcels.Add(new[]{VillaPoint(u-r,v-r),VillaPoint(u-r,v+r),VillaPoint(u+r,v+r),VillaPoint(u+r,v-r)});
        }
        foreach(float u in new[]{3.20f,8.29f,13.38f,18.47f})Post(u,-4.03f,.324f);
        foreach(float u in new[]{-4.051f,-.74f,22.422f,25.733f}){
            Post(u,-3.903f,.486f);Post(u,-.521f,.486f);
        }
        Post(31.87f,3.87f,.38f);
        V tree=VillaPoint(-5.34f,-10.07f);
        RoundBase(tree,.237f);trees.Add(new Vector3(tree.x,1.51f,tree.y));
        Dab(VillaPoint(6.14f,-.7f),2.6f,1,.54f);
        Dab(VillaPoint(22.91f,-1.2f),2.3f,1,.47f);
        return true;
    }

    // -streetTest <folder> -svahy -bataVilla [-bataBaseline]
    void VillaFrames(){
        if(delay-->0)return;
        void Fail(string reason){Debug.LogError("VILA "+reason);Application.Quit(2);}
        if(stage==0){
            if(!villaBaseline&&!villaShade){Fail("missing landmark");return;}
            if(!Solid(VillaPoint(10.7f,4f),.2f)||
               (!villaBaseline&&!Solid(VillaPoint(3.2f,-4.03f),.12f))){Fail("wall or pier");return;}
            if(!CheckLanding("Vila – podloubí",VillaPoint(-8,-2.36f),VillaPoint(31,-2.36f))||
               !CheckLanding("Vila – ke dveřím",VillaPoint(6.14f,-12),VillaPoint(6.14f,-.53f))){Application.Quit(2);return;}
            for(int i=0;i<=195;i++){
                V p=VillaPoint(-8+.2f*i,-2.36f);
                if(!CanDrive(p,Angle(villaU))||!CanDrive(p,Angle(-villaU))){Fail($"lane at {p}");return;}
            }
        }
        if(stage>=5){
            Debug.Log($"ROUTE PASS – VILA – {(villaBaseline?"reference":"Blender kits")}, walking, both driving directions and cutaway");
            Application.Quit();return;
        }
        Orbit(0,0,true);
        if(stage==0){
            foot=focus=VillaPoint(10.83f,-6.8f);Orbit(-3.12f,-400,false);
        }else if(stage==1){
            foot=focus=VillaPoint(29.4f,1.8f);Orbit(-81,-410,false);
        }else if(stage==2){
            foot=focus=VillaPoint(6.14f,-7.3f);Orbit(8,390,false);
        }else if(stage==3){
            foot=focus=VillaPoint(-2.39f,-2.36f);
        }else{
            // A fifth QA-only elevation at a fixed orbit; the first four
            // remain actual follow-camera views. No change to controls.
            foot=focus=VillaPoint(11.04f,-10.7f);
            Draw(2);
            if(!villaBaseline&&!villaShade.enabled){Fail("lost upper arbour");return;}
            cam.transform.rotation=Quaternion.Euler(33,-17,0);
            cam.transform.position=P(VillaPoint(12,5),-5.02f)-cam.transform.forward*49;
            cam.fieldOfView=38;
            Checkpoint("05-model-QA");return;
        }
        Draw(2);
        if(stage==3&&(Solid(foot,.38f)||(!villaBaseline&&villaShade.enabled))){Fail("cutaway");return;}
        Checkpoint(new[]{"01-dvur","02-vychod","03-vstup","04-podloubi"}[stage]);
    }
}
