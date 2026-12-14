using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    sealed class WheelPair {
        public Transform spin;
        public float radius,phase;
        public Vector3 last;
        public bool ready;
        public void Roll(){
            if(!spin||!spin.gameObject.activeInHierarchy){ready=false;return;}
            Vector3 p=spin.position;
            if(ready){
                float arc=Vector3.Dot(p-last,spin.parent.forward);
                if(Abs(arc)<3)phase=Repeat(phase+Rad2Deg*arc/radius,360);
                spin.localRotation=Quaternion.Euler(phase,0,0);
            }
            last=p;ready=true;
        }
    }
    readonly List<WheelPair> axles=new();
    void Rolling(Transform t,float w,float z,float r,int trim,int spokes,int coachStyle=-1){
        var b=new Forms();
        if(coachStyle>=0)Coachwork.Wheels(b,coachStyle,w,0,r);
        else Axle(b,w,0,r,trim,spokes,false);
        var pivot=new GameObject("Náprava").transform;pivot.SetParent(t,false);
        pivot.localPosition=new(0,r,z);b.Finish("Kola",pivot).localPosition=Vector3.down*r;
        axles.Add(new WheelPair{spin=pivot,radius=r});
    }
    readonly Dictionary<(int,int),Transform> parkedModels=new();
    readonly Vector4[] beams=new Vector4[5];
    void Headlamps(){
        int n=0;
        void Beam(V p,V d,float length){
            V q=p+d*length;
            beams[n++]=new(q.x,q.y,d.x,d.y);
        }
        Beam(car,F(yaw),2.13f);
        foreach(var a in crowd){
            if(a.person||D(a.p,Target)>46)continue;
            Beam(a.p,a.d,a.half);
            if(n>=beams.Length)break;
        }
        while(n<beams.Length)beams[n++]=new(999,999,1,0);
        Shader.SetGlobalVectorArray("_Beams",beams);
        Shader.SetGlobalVector("_PlayerLampsOut",PlayerLamps());
    }
    Transform carDoor;
    float doorStart=-10,doorSide;
    V depart;
    bool scriptedDoor;
    void BeginDoor(V source){
        bool quick=clock-doorStart<.14f;
        depart=source;doorStart=clock;
        doorSide=Sign(V.Dot(source-car,Right(F(yaw))));
        if(carDoor)carDoor.gameObject.SetActive(false);
        scriptedDoor=(odvoz.Active||ServiceActive||rideTransferBase)&&!reduceShake;
        BeginRideTransfer(source,scriptedDoor||quick);
        if(!scriptedDoor&&handoff.door<=0){carDoor=null;return;}
        carDoor=ride.door;
        if(!carDoor){
            var b=new Forms();
            b.Box(0,-.213f,-.572f,.09f,.64f,1.145f,ride.paint,12);
            b.Box(0,.334f,-.571f,.046f,.472f,1.073f,glass,13);
            b.Box(0,.579f,-.571f,.062f,.061f,1.142f,ride.paint,12);
            b.Box(0,.323f,-1.114f,.085f,.56f,.071f,black);
            b.Box(0,.321f,-.025f,.055f,.57f,.063f,ride.paint);
            b.Box(0,.028f,-.57f,.107f,.065f,1.153f,silver);
            carDoor=ride.door=b.Finish("Dveře",ride.model);
        }
        var body=profiles[ride.style];
        carDoor.localPosition=new((body.w-.011f)*doorSide,body.belt-.05f,body.cowl-.23f);
        carDoor.localScale=new(1,body.height/profiles[3].height,1);
        carDoor.localRotation=Quaternion.identity;
        carDoor.gameObject.SetActive(scriptedDoor);
    }
    void Board(float dt){
        float u=scriptedDoor&&!ServiceActive&&!reduceShake?Clamp01((clock-doorStart)/.48f):1;
        var frame=ReadRideTransfer();
        if(carDoor){
            float swing=scriptedDoor?49*Sin(PI*u):frame.door;
            bool showing=scriptedDoor?u<1:swing>.25f;
            if(showing)carDoor.localRotation=Quaternion.Euler(0,-doorSide*swing,0);
            if(carDoor.gameObject.activeSelf!=showing)carDoor.gameObject.SetActive(showing);
        }
        human.gameObject.SetActive(!driving||u<.66f||frame.show);
        if(ServiceAboard){
            StepPose(hero,foot,facing,dt,serviceWalk,serviceDeck);
            if(dt>0)serviceWalk=0;
            ResetHeroGait();
        }else if(!driving)DrawHeroGait(dt);
        if(u<1){
            float sit=driving?Ramp(.02f,.72f,u):1-Ramp(0,.65f,u);
            V seat=car+Right(F(yaw))*doorSide*.43f+F(yaw)*.16f;
            V spot=V.Lerp(driving?depart:foot,seat,sit);
            human.position=P(spot,FloorAt(spot,ride.inPracePassage)+.104f-.41f*sit);
            if(driving)human.rotation=Quaternion.Euler(0,Angle(seat-depart),0);
            hero.chest.localRotation=(driving?Quaternion.identity:hero.chest.localRotation)*Quaternion.Euler(28*Sin(u*PI),0,0);
        }
        if(driving){hero.ready=false;ResetHeroGait();}

        DrawTransferPose(frame);
    }
}
