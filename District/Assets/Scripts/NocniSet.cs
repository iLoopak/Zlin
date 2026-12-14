using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;
using NightRun=Zlin.Story.Nocni.Beat;

public partial class District {
    BusRig serviceBus;
    Transform serviceSet,serviceCut,servicePaper,serviceLights,serviceStreet;
    readonly Transform[] serviceStatusLights=new Transform[2];
    Voice serviceMotor;
    Figure serviceDriver;
    bool serviceCutaway,serviceReveal;
    partial void NightServiceMixState(bool active,bool aboard,bool blackout,bool reveal,float speed,V centre,V player,ref bool handled);

    void ShowService(bool show){
        if(!show){
            bool handled=false;
            NightServiceMixState(false,false,false,false,0,V.zero,V.zero,ref handled);
            if(serviceSet)serviceSet.gameObject.SetActive(false);
            if(serviceMotor!=null){serviceMotor.gain=0;serviceMotor.s.Stop();}
            return;
        }
        if(!serviceSet)BuildServiceSet();
        serviceSet.gameObject.SetActive(true);
        serviceBus.body.gameObject.SetActive(true);
        serviceCut.gameObject.SetActive(false);
        serviceCutaway=serviceReveal=false;
        if(soundOn&&serviceMotor==null){
            var go=new GameObject("Noční služební · trakce");go.transform.SetParent(serviceSet,false);
            serviceMotor=Source(go,2,true,.15f,3.8f,58,true);
        }
    }

    void BuildServiceSet(){
        var state=Random.state;
        try{
            Random.InitState(241126);
            serviceSet=new GameObject("Noční služební • izolovaná vzpomínka").transform;
            serviceBus=Solaris(true,false,"SLUŽEBNÍ");
            serviceBus.body.SetParent(serviceSet,true);
            var b=new Forms();
            const int honey=0xc9a45b, steel=0x5d6866, felt=0x455b61, rubber=0x30363c, rib=0x829087;

            // In the cutaway the player sees the real wheelbase on the real road,
            // but no roof obscures the narrow traversable space.
            for(int i=0;i<2;i++){
                float mid=i==0?-4.87f:4.03f,length=i==0?7.83f:9.78f;
                b.Box(0,.35f,mid,2.50f,.73f,length,0x195091,Paint);
                b.Box(0,.68f,mid,2.36f,.18f,length-.046f,rubber,Metal);
                b.Box(0,.749f,mid,.94f,.035f,length-.086f,0x596568,Metal);
                for(int s=-1;s<2;s+=2){
                    b.Box(s*1.225f,.846f,mid,.11f,.88f,length-.09f,honey,Paint);
                    b.Box(s*1.22f,1.3f,mid,.13f,.051f,length-.12f,steel,Metal);
                    for(int j=0;j<(i==0?4:5);j++){
                        float z=mid+(j-1.6f)*1.44f;
                        if(i==1&&s==1&&j==4)continue; // front step is clear
                        b.Box(s*.868f,.995f,z,.615f,.207f,1.06f,felt,Cloth);
                        b.Box(s*.929f,1.312f,z-.4f,.603f,.672f,.16f,steel,Cloth);
                        b.Rod(new(s*1.111f,.79f,z-.317f),new(s*1.111f,2.93f,z-.317f),.024f,honey,0,9);
                    }
                }
            }
            b.Box(0,.685f,-.89f,2.25f,.19f,.81f,0x47535b,Metal);
            for(int i=-5;i<=5;i++)
                b.Box(0,.778f,-.89f+i*.064f,2.18f,.035f,.023f,rib,Metal);
            b.Box(0,.766f,-8.66f,1.11f,.043f,.58f,0xaf9e72,Metal);
            b.Box(0,.766f,7.56f,1.08f,.042f,.63f,honey,Metal);
            b.Box(0,1.2f,7.69f,2.42f,.90f,.15f,honey,Metal);
            b.Box(-.73f,1.39f,7.99f,.49f,.12f,.47f,0x20363d,Cloth);
            b.Box(-.73f,1.65f,7.73f,.47f,.63f,.12f,0x28424a,Cloth);
            b.Rod(new(-.73f,1.51f,8.37f),new(-.73f,1.78f,8.50f),.03f,0x1d2b30,0,9);
            b.Box(-.71f,1.67f,8.63f,.86f,.14f,.44f,0x1d3c42,Metal);
            b.Box(-.71f,1.752f,8.49f,.31f,.042f,.163f,0x519b87,Paint,.67f);
            b.Box(.676f,1.34f,5.83f,.32f,.11f,.52f,0x5d6b69,Metal);
            b.Box(.674f,1.41f,5.86f,.22f,.054f,.32f,0x7ea18a,Paint,.54f);
            b.Box(-.812f,1.068f,-6.36f,.61f,.06f,1.10f,0x1d343b,Cloth);

            // Actual wheel positions align with the external body when the camera fades.
            foreach(float z in new[]{6.21f,.31f,-5.75f})Axle(b,1.276f,z,.486f,0x242b2c,10,false);
            serviceCut=b.Finish("27Tr • řez vozu pro cestujícího",serviceSet);
            serviceDriver=CastFigure(CastRole.Jindra);
            serviceDriver.root.SetParent(serviceCut,false);
            serviceDriver.root.localPosition=new(-.725f,.777f,7.94f);
            serviceDriver.root.localRotation=Quaternion.identity;
            for(int i=0;i<serviceStatusLights.Length;i++){
                var bulb=new Forms();
                bulb.Orb(.639f+i*.052f,1.447f,5.842f,.019f,.012f,.02f,0x68dccc,Paint,2.1f,9,6);
                serviceStatusLights[i]=bulb.Finish("Potvrzovací kontrolka "+(i+1),serviceCut);
            }
            b=new Forms();
            for(int i=0;i<4;i++){
                float z=-7.55f+4.42f*i;
                foreach(float x in new[]{-.98f,.98f})
                    b.Box(x,2.94f,z,.095f,.075f,1.43f,0xffd798,0,1.68f);
                b.Spot(0,.78f,z,2.10f,2.81f,0xe8a95b,.28f);
            }
            serviceLights=b.Finish("Plné osvětlení vozu",serviceCut,true,false);
            b=new Forms();
            b.Box(-.78f,1.13f,-6.27f,.274f,.032f,.372f,0xe2c996,Wood);
            b.Box(-.78f,1.151f,-6.24f,.226f,.006f,.295f,0xe9e1c4);
            for(int j=0;j<12;j++)b.Box(-.78f,1.156f,-6.322f+.015f*j,.138f,.001f,.004f,0x56573d);
            servicePaper=b.Finish("Kopie strany DÁRKY",serviceCut);

            b=new Forms();
            var desk=ServiceDesk+new V(-.44f,.98f);
            b.Box(desk.x,.82f,desk.y,1.44f,1.64f,.58f,0x3c4b50,Metal);
            b.Box(desk.x,1.31f,desk.y-.311f,1.28f,.42f,.042f,honey,Paint);
            for(int i=0;i<5;i++){
                V p=ServiceLine(serviceFault+i*.89f)+V.up*1.76f;
                b.Box(p.x,.08f,p.y,.43f,.16f,.31f,0x3c4544,Metal);
                b.Box(p.x,.38f,p.y,.14f,.61f,.17f,0xaa713e,Paint);
                b.Box(p.x,.719f,p.y,.18f,.12f,.15f,0xff8e43,Paint,1.28f);
            }
            b.Drape(Grade);serviceStreet=b.Finish("Služební výluka a předávací místo",serviceSet);
            var sign=Letter("PŘEVZETÍ",desk.x,Grade(desk.x,desk.y)+1.31f,desk.y-.346f,.34f);
            sign.GetComponent<TextMesh>().color=Ink(0x1b2a30);
            sign.SetParent(serviceStreet,true);
        }finally{Random.state=state;}
    }

    void ServiceDraw(float dt){
        if(!ServiceActive||!serviceSet)return;
        serviceBus.Place(ServiceLine(serviceX));
        // Halfway through the same-camera cut, not a loaded alternate scene.
        bool cut=serviceCutaway;
        if(serviceFade<=.42f)cut=ServiceAboard;
        if(serviceCutaway!=cut){
            serviceCutaway=cut;
            serviceCut.gameObject.SetActive(cut);
            serviceBus.body.gameObject.SetActive(!cut);
        }
        serviceCut.SetPositionAndRotation(serviceBus.body.position,serviceBus.body.rotation);
        servicePaper.gameObject.SetActive(!nocni.HasCopy);
        bool glow=nocni.Stage!=NightRun.Test;
        serviceLights.gameObject.SetActive(glow);
        for(int i=0;i<serviceStatusLights.Length;i++)
            serviceStatusLights[i].gameObject.SetActive(!glow&&
                (i<nocni.Pulses||i==nocni.Pulses&&!nocni.Speaking&&nocni.Needle>=nocni.Left&&nocni.Needle<=nocni.Right));
        AtCafe(serviceDriver);
        if(nocni.Stage==NightRun.Ask||nocni.Stage==NightRun.Coast&&nocni.Speaking)
            serviceDriver.head.localRotation=Quaternion.Euler(1,-51,0);
        if(nocni.Stage==NightRun.Coast&&nocni.Speaking&&nocni.Current.text.StartsWith("Dáša zaplatila",System.StringComparison.Ordinal))
            serviceReveal=true;
        bool handled=false;
        NightServiceMixState(true,ServiceAboard,!glow,nocni.Stage==NightRun.Coast&&serviceReveal,
            serviceSpeed,ServiceLine(serviceX),foot,ref handled);
        if(handled&&serviceMotor!=null){
            serviceMotor.gain=0;if(serviceMotor.s.isPlaying)serviceMotor.s.Stop();
        }else if(serviceMotor!=null){
            if(!serviceMotor.s.clip)serviceMotor.s.clip=Clip("trolley.whine");
            if(serviceMotor.s.clip&&!serviceMotor.s.isPlaying&&!paused)serviceMotor.s.Play();
            float rate=Clamp01(serviceSpeed/5.2f);
            float gain=glow&&nocni.Aboard?.21f*(.31f+.69f*rate):0;
            serviceMotor.s.transform.position=Ground(ServiceLine(serviceX),1.1f);
            serviceMotor.s.pitch=.54f+rate*.39f;
            serviceMotor.gain=MoveTowards(serviceMotor.gain,gain,dt*1.65f);
        }
    }

    bool ServicePropBlocks(V p,float r){
        if(nocni.Stage!=NightRun.Handoff)return false;
        V a=ServiceDesk+new V(-.44f,.98f);
        return Hits(p,r,new Rect(a.x-.72f,a.y-.29f,1.44f,.58f));
    }
}
