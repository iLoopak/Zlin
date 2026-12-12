using UnityEngine;
using Zlin.Story;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;
using Beat=Zlin.Story.Kotelna.Beat;
using Cargo=Zlin.Story.Kotelna.Cargo;

public partial class District {
    static readonly V kilnIvaBench=new(124.45f,256.76f),kilnIvaReceive=new(138.55f,256.02f);
    Transform kilnSet,kilnTray,kilnDeep,kilnShallow,kilnGate,kilnWater,kilnSignal;
    Figure kilnIva;

    void ShowKiln(bool value){
        if(value&&!kilnSet)BuildKiln();
        if(kilnSet)kilnSet.gameObject.SetActive(value);
    }

    void BuildKiln(){
        kilnSet=new GameObject("Kotelna · výdejní dvůr").transform;
        const int steel=0x485a60,dusk=0x20333a,pale=0xe7dcbf,red=0xb45440,green=0x618b79,gold=0xe3aa55;
        var b=new Forms();
        void Box(V p,float y,float width,float height,float length,int paint,int kind=0,float emit=0)
            =>b.Box(p.x,y,p.y,width,height,length,paint,kind,emit);
        void Plate(string s,V p,float h,float size,int ink){
            var t=Letter(s,p.x,Grade(p.x,p.y)+h,p.y,size);
            t.SetParent(kilnSet,true);
            t.localRotation=Quaternion.Euler(90,0,0);
            t.GetComponent<TextMesh>().color=Ink(ink);
        }
        // Open-sided set: reversible, above existing paving, with a different
        // silhouette from the wash box (gantry, divider and handover shelves).
        for(int i=0;i<17;i++)for(int j=0;j<15;j++){
            var p=new V(118.52f+i*1.275f,247.92f+j*1.274f);
            Box(p,.126f,1.256f,.026f,1.256f,(i+j)%3==0?0x687476:0x586569,Tile);
        }
        for(int i=0;i<9;i++){
            var w=kilnWalls[i];var r=w.center;
            Box(r,.61f,w.width,1.22f,w.height,i<6?steel:dusk,Metal);
            Box(r,.86f,w.width+.043f,.104f,w.height+.053f,i<6?0x688489:gold,Paint);
            Box(r,1.247f,w.width+.086f,.061f,w.height+.086f,i<6?0x889a99:0x738a8d,Metal);
        }
        foreach(float z in new[]{249.27f,252.53f}){
            Box(new V(117.82f,z),1.32f,.23f,2.64f,.21f,red,Metal);
            Box(new V(117.82f,z),.71f,.275f,.28f,.245f,gold,Paint);
        }
        Box(new V(117.82f,250.9f),2.73f,.25f,.31f,3.55f,dusk,Metal);
        Box(new V(117.82f,250.9f),2.92f,.26f,.057f,3.55f,pale,Paint,1.31f);
        Plate("VÝDEJ 04",new V(119.3f,250.77f),.153f,.61f,pale);
        Plate("NÍZKÝ PRŮCHOD",new V(126.31f,253.76f),.157f,.33f,pale);
        Plate("LÁVKA",new V(127.04f,257.54f),.158f,.38f,pale);
        Plate("ŠIROKÝ OCHOZ",new V(128.92f,264.95f),.156f,.44f,pale);
        Plate("PŘEDÁNÍ",new V(136.91f,256.46f),.156f,.46f,pale);

        // A conveyor with rolling geometry and a sharply legible pickup pad.
        Box(new V(122.49f,252.85f),.81f,5.86f,.24f,1.08f,steel,Metal);
        Box(new V(122.48f,252.85f),.966f,5.75f,.08f,.69f,0x243b41,Cloth);
        for(int j=0;j<25;j++)Box(new V(119.69f+j*.230f,252.85f),1.014f,.081f,.051f,.69f,0x718283,Metal);
        foreach(float x in new[]{119.67f,122.4f,125.30f}){
            Box(new V(x,253.30f),.47f,.17f,.94f,.13f,dusk,Metal);
            Box(new V(x,252.40f),.47f,.17f,.94f,.13f,dusk,Metal);
        }
        Box(new V(122.43f,252.38f),1.569f,.08f,1.57f,.073f,steel,Metal);
        Box(new V(122.43f,252.38f),2.36f,.81f,.15f,.12f,dusk,Metal);
        for(int i=0;i<6;i++)Box(new V(121.71f+i*.29f,251.62f),.152f,.149f,.022f,.067f,gold,Paint);
        Plate("BÍLÁ",new V(122.44f,250.48f),.154f,.37f,pale);

        // Raised grating distinguishes the narrow dry crossing from water.
        Box(new V(128.56f,257.54f),.153f,2.54f,.048f,1.04f,dusk,Metal);
        for(int i=0;i<19;i++)Box(new V(127.37f+i*.133f,257.54f),.19f,.054f,.027f,1f,0x7d8f8e,Metal);
        Box(new V(128.57f,265.05f),.152f,3.89f,.032f,2.18f,steel,Metal);
        for(int i=0;i<10;i++)Box(new V(126.82f+i*.39f,265.04f),.173f,.065f,.012f,2.11f,0x91aaa2,Metal);
        for(int i=10;i<kilnWalls.Length;i++){
            var r=kilnWalls[i];
            Box(r.center,.52f,r.width,1.04f,r.height,steel,Metal);
            Box(r.center,1.074f,r.width+.052f,.068f,r.height+.035f,i==11?green:i==12?gold:0x98a39a,Paint);
        }
        Plate("VÍCE ADRES",new V(123.58f,257.91f),.154f,.32f,0x9fe5cd);
        Plate("JEDEN DŮM",new V(123.6f,264.14f),.154f,.37f,0xffd385);
        b.Drape(Grade);b.Finish("Kotelna · kolejnice, přepravky a mostky",kilnSet);

        var pools=new Forms();
        foreach(var p in new[]{kilnBench,kilnIntake,kilnReceiver})
            pools.Spot(p.x,.162f,p.y,5.15f,3.7f,0xc0e2e0,.25f);
        pools.Spot(128.51f,.21f,257.54f,5.3f,2.3f,0x89d7dd,.27f);
        pools.Drape(Grade);pools.Finish("Kotelna · pracovní lampy",kilnSet,true,false);
        b=new Forms();
        b.Box(0,0,0,.68f,.075f,.13f,0xa9d9c4,Paint,1.72f);
        kilnSignal=b.Finish("Volná přepravka",kilnSet);
        b=new Forms();
        b.Box(0,0,0,.24f,.45f,2.31f,red,Metal);
        for(int j=0;j<8;j++)b.Box(-.13f,-.163f,-1.02f+.29f*j,.036f,.105f,.141f,gold,Paint,1.14f);
        kilnGate=b.Finish("Spuštěná zábrana",kilnSet);
        b=new Forms();
        b.Box(128.76f,.168f,253.76f,2.52f,.020f,2.18f,0x1d515e,Tile);
        for(int i=0;i<8;i++)b.Box(128.76f,.184f,252.85f+.264f*i,1.92f-.11f*(i%3),.007f,.035f,i%3==0?0x7ebcac:0x407883,Paint);
        b.Drape(Grade);kilnWater=b.Finish("Kotelna · voda mimo suché lávky",kilnSet);

        Transform LoadBox(float width,float height,float length,int tint,string mark){
            var mesh=new Forms();
            mesh.Box(0,height*.46f,0,width,height*.91f,length,tint,Cloth);
            mesh.Box(0,height,0,width+.035f,.055f,length+.035f,tint,Wood);
            foreach(float x in new[]{-width*.36f,width*.36f})
                mesh.Box(x,height+.032f,0,.087f,.024f,length+.041f,0x344d4a,Metal);
            mesh.Box(0,height+.036f,0,width*.58f,.012f,length*.48f,pale);
            var form=mesh.Finish(mark,kilnSet);
            // Print on the lid, not on the ground below the moving object.
            var label=Letter(mark,0,height+.045f,0,width*.135f);
            label.SetParent(form,false);label.localRotation=Quaternion.Euler(90,0,0);
            label.GetComponent<TextMesh>().color=Ink(dusk);
            return form;
        }
        kilnTray=LoadBox(.57f,.19f,.43f,0xc7d6ca,"VÝDEJ");
        kilnDeep=LoadBox(.95f,.44f,.67f,0xc9a163,"1 DŮM");
        kilnShallow=LoadBox(.47f,.17f,.37f,0x608e77,"ADRESY");
        kilnIva=Dress(Look.Trench,0xa64c45,97,1.69f,.89f);
        kilnIva.root.SetParent(kilnSet,true);
    }

    V KilnTrayPoint(float phase)=>new(119.79f+5.33f*phase/Kotelna.Lap,252.85f);
    void KilnDraw(float dt){
        if(!KilnActive||!kilnSet)return;
        float fall=kiln.Closed?1-Ramp(.58f,2.1f,kilnSpill):0;
        kilnSignal.gameObject.SetActive(kiln.Stage==Beat.Intake&&kiln.InReach);
        kilnSignal.position=Ground(new V(122.43f,252.34f),2.30f);
        kilnGate.position=Ground(new V(128.54f,253.75f),2.46f-1.59f*fall);
        kilnWater.gameObject.SetActive(fall>.04f);
        kilnWater.position=new Vector3(0,Lerp(-.08f,0,fall),0);
        V iva=kilnIvaBench;
        if(kiln.Closed){
            V n=new(125.87f,264.85f),e=new(135.38f,264.85f);
            iva=kilnTransfer<2.2f?V.Lerp(kilnIvaBench,n,kilnTransfer/2.2f):
                kilnTransfer<4.2f?V.Lerp(n,e,(kilnTransfer-2.2f)/2f):V.Lerp(e,kilnIvaReceive,(kilnTransfer-4.2f)/2.3f);
        }
        StepPose(kilnIva,iva,Angle((kilnTransfer<6.45f&&kiln.Closed?kilnIvaReceive:foot)-iva),dt>0?dt:Step);
        if(kiln.Stage==Beat.Bench)Hold(hero,kilnTray);
        else if(kiln.Closed&&kilnTransfer<6.45f)Hold(kilnIva,kilnTray);
        else if(kiln.Closed)kilnTray.SetPositionAndRotation(Ground(new V(137.99f,254.20f),1.109f),Quaternion.Euler(0,6,0));
        else kilnTray.SetPositionAndRotation(Ground(KilnTrayPoint(kiln.Intro?1.69f+.61f*kiln.InsertTime:kiln.Rail),1.043f),Quaternion.identity);

        void PlaceCargo(Transform model,Cargo cargo,V original){
            if(kiln.Stage==Beat.Carry&&kiln.Load==cargo)Hold(hero,model);
            else model.SetPositionAndRotation(Ground(kiln.Stage==Beat.Exit&&kiln.Load==cargo?new V(138.56f,254.20f):original,1.114f),Quaternion.Euler(0,3,0));
        }
        PlaceCargo(kilnDeep,Cargo.House,new V(121.99f,263.49f));
        PlaceCargo(kilnShallow,Cargo.Several,new V(121.97f,257.62f));
    }

    void KilnCamera(float dt,float lift){
        if(kiln.Intro){
            float t=Ramp(0,Kotelna.InsertLength,kiln.InsertTime);
            var tray=KilnTrayPoint(1.69f+.61f*kiln.InsertTime);
            var eye=Ground(new V(119.2f+2.35f*t,249.27f),2.14f+.61f*t);
            var aim=Ground(V.Lerp(tray,new V(122.45f,252.37f),.25f),1.14f+.27f*t);
            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye,Vector3.up));
            cam.fieldOfView=38;
            Shader.SetGlobalFloat("_Lift",0);
            return;
        }
        if(kilnEntryView<=0)return;
        // Nearby surveyed slabs can engulf the first frame of an immediate
        // skip or a return to the street. Preserve yaw and ease out locally.
        kilnEntryView=MoveTowards(kilnEntryView,0,dt*1.85f);
        if(kilnEntryView<=0)return;
        float w=SmoothStep(0,1,kilnEntryView);
        var r=Quaternion.Euler(71,bearing,0);
        var p=Ground(V.Lerp(foot,kilnIntake,.45f),.73f)-r*Vector3.forward*Clamp(26*magnification,22,31);
        cam.transform.SetPositionAndRotation(Vector3.Lerp(cam.transform.position,p,w),Quaternion.Slerp(cam.transform.rotation,r,w));
        cam.fieldOfView=Lerp(cam.fieldOfView,38,w);
        Shader.SetGlobalFloat("_Lift",Lerp(lift,0,w));
    }
}
