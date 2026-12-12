using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;

// A short insert the overhead view cannot show. Actors, scenery and props are
// in the current room. Follow computes the live return shot underneath it.
public partial class District {
    const float InsertAt=2.2f, ReactionAt=4.8f, ReturnAt=6.9f, IntroEnds=7.5f;
    float dawnTime=IntroEnds;
    bool InOpening=>dawnTime<IntroEnds;
    Transform receipt,phone;

    void StartOpening(){
        dawnTime=0;
        interact=false;
        if(!receipt)BuildReceipt();
        receipt.gameObject.SetActive(true);
    }

    void EndOpening(bool cancel){
        dawnTime=IntroEnds;
        interact=false;
        if(receipt)receipt.gameObject.SetActive(false);
        if(!cancel)return; // The first voice message is still waiting for its own E.
        ReleaseSix();ranni.Cancel();Warn("Ranní · volná jízda");
    }

    void OpeningStep(){
        if(!InOpening||paused)return;
        float old=dawnTime;
        dawnTime+=Step;
        // Test a crossing rather than equality: the same cues for test and live framerates.
        if(old<.67f&&dawnTime>=.67f)Play2D("cafe.clink.0",.64f);
        if(old<2.66f&&dawnTime>=2.66f)Play2D("ui.confirm",.65f);
        if(old<5.32f&&dawnTime>=5.32f)Play2D("parcel.pickup",.54f);
        if(old<ReturnAt&&dawnTime>=ReturnAt)receipt.gameObject.SetActive(false);
        if(!InOpening)EndOpening(false);
    }

    // Countertop in Café's local space. The slip sits in the clear strip between
    // the row of mugs and the counter edge; no new collider, scene or prefab.
    void BuildReceipt(){
        var b=new Forms();
        b.Box(0,0,0,.159f,.002f,.212f,0xeee3cc);
        b.Box(0,.0013f,.074f,.158f,.0005f,.037f,0x17493f);
        for(int i=0;i<16;i++)b.Box(-.072f+i*.0096f,.0014f,.02f,.004f,.0005f,.0018f,0x564f42);
        for(int i=0;i<24;i++)b.Box(-.05f+i*.0043f,.0014f,-.078f,i%3==0?.0032f:.0017f,.0005f,.016f,0x423e37);
        b.Box(0,.0014f,-.036f,.142f,.0006f,.032f,0x963c30);
        receipt=b.Finish("03:12 • noční účet",cafeGroup);
        receipt.localPosition=new(16.386f,1.357f,-12.166f);
        receipt.localRotation=Quaternion.Euler(0,7,0);
        void Row(string s,float z,float size,int ink){
            var t=Letter(s,0,.0026f,z,size);
            t.SetParent(receipt,false);t.localRotation=Quaternion.Euler(90,0,0);
            t.GetComponent<TextMesh>().color=Ink(ink);
        }
        Row("ZAPLETAL VEZE",.074f,.013f,0xffefd6);
        Row("03:12    P. PŘIKRYL",.039f,.010f,0x2a2923);
        Row("600 Kč",.0005f,.018f,0x25231c);
        Row("NEZAPLACENO",-.036f,.013f,0xfff9ee);

        b=new Forms();
        b.Box(0,0,0,.079f,.0095f,.156f,0x182628,Metal);
        b.Box(0,.005f,0,.07f,.001f,.139f,0x205651,0,.3f);
        b.Box(0,.006f,.049f,.052f,.001f,.007f,0xf2e5ce,0,.27f);
        for(int i=0;i<13;i++)b.Box(-.027f+i*.0045f,.006f,0,.002f,.001f,.017f+.012f*Sin(i*3.4f),0xebe8cd,0,.51f);
        phone=b.Finish("Hlasovka",receipt);
        phone.localRotation=Quaternion.Euler(0,-17,0);
    }

    // Called after the normal Follow rig and normal café poses every frame.
    // Follow resets its lens before the next draw. Orbit, zoom, player and clock are untouched.
    void OpeningCamera(){
        if(!InOpening||dawnTime>=ReturnAt)return;
        float t=dawnTime;
        float buzz=t-2.66f;
        float vibration=buzz<0?0:Sin(buzz*103)*.0042f*(1-Ramp(.29f,.58f,buzz));
        phone.localPosition=new(-.171f+vibration,.0036f,0);

        Vector3 eye,aim;
        if(t<InsertAt){
            float u=Ramp(0,2.7f,t);
            eye=new(Lerp(15.7f,16.3f,u),Lerp(6.6f,5.1f,u),-15.56f);
            aim=new(16.3f,1.27f,-12.14f);
            cam.fieldOfView=39;
        }else if(t<ReactionAt){
            float u=Ramp(1.95f,5.1f,t);
            eye=new(Lerp(16.14f,16.37f,u),Lerp(2.21f,2.03f,u),-12.49f);
            aim=new(16.31f,1.36f,-12.16f);
            cam.fieldOfView=32;
        }else{
            float u=Ramp(ReactionAt,ReturnAt,t);
            eye=new(Lerp(16.51f,16.37f,u),1.81f,-12.57f);
            aim=new(16.02f,1.56f,-10.65f);
            cam.fieldOfView=30;
        }
        // Žanka looks up from the counter at Vojta instead of the phone.
        // AtCafe restores the full pose on the very next draw, even on a skip.
        foreach(var f in indoors)if(f.style==Look.Server){
            float up=Ramp(4.99f,5.72f,t);
            f.head.localRotation=Quaternion.Euler(22-21*up+2*Sin(t*2),-10-12*up,-2*up);
            f.chest.localRotation=Quaternion.Euler(8-5*up,3*Sin(t*1.72f),0);
            f.sleeve[0].localRotation=Quaternion.Euler(-14-23*Sin(PI*Ramp(4.93f,6.32f,t)),0,-6);
            break;
        }
        Vector3 world=cafeGroup.TransformPoint(eye);
        cam.transform.SetPositionAndRotation(world,Quaternion.LookRotation(cafeGroup.TransformPoint(aim)-world,Vector3.up));
        Shader.SetGlobalFloat("_Lift",0);
    }

    void OpeningHud(float w,float h){
        float band=Min(56,h*.072f);
        Fill(new(0,0,w,band),Ink(0x081012));
        Fill(new(0,h-band,w,band),Ink(0x081012));
        if(dawnTime<InsertAt){
            Caption(new(30,h-band,w-410,band),"BÍLÝ KŮŇ     /     DOMA     •     ZLÍN, SVIT     /     05:46",16,amber,true,TextAnchor.MiddleLeft);
        }else if(dawnTime<ReactionAt){
            Caption(new(30,h-band,w-410,band),"03:12     P. PŘIKRYL     /     600 Kč     •     NEZAPLACENO",16,paper,true,TextAnchor.MiddleLeft);
        }
        Caption(new(w-391,h-band,360,band),"Mezerník   Přeskočit úvod      Backspace   Konec",13,paper,false,TextAnchor.MiddleRight);
        float fade=1-Ramp(.05f,.43f,dawnTime)+Ramp(6.45f,6.85f,dawnTime)-Ramp(6.95f,IntroEnds,dawnTime);
        if(fade>0)Fill(new(0,0,w,h),Ink(0x080d0f,(byte)(Clamp01(fade)*255)));
    }
}
