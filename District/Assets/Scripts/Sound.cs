using UnityEngine;
using static UnityEngine.Mathf;

// Locally synthesised loops and one-shots. No external samples or streaming.
public partial class District {
    AudioSource motor,air,events,transit;
    AudioClip footfall,door,bell;
    float lastStep;
    bool lastCar,lastRoom;
    AudioClip Wave(string label,float seconds,System.Func<float,float,float> sample){
        const int sr=24000;
        float[] data=new float[(int)(seconds*sr)];
        float noise=0;
        for(int i=0;i<data.Length;i++){
            float t=i/(float)sr;
            noise=Lerp(noise,R(-1,1),.23f);
            data[i]=Clamp(sample(t,noise)*Clamp01(Min(t,seconds-t)*180),-1,1);
        }
        var c=AudioClip.Create(label,data.Length,1,sr,false);c.SetData(data,0);return c;
    }
    void InitSound(){
        AudioSource Loop(AudioClip c){
            var src=gameObject.AddComponent<AudioSource>();src.clip=c;src.loop=true;src.volume=0;src.Play();return src;
        }
        events=gameObject.AddComponent<AudioSource>();
        air=Loop(Wave("Wind",5,(t,n)=>n*(.62f+.12f*Sin(t*2*PI/5))));
        motor=Loop(Wave("Engine",2,(t,n)=>.38f*Sin(t*2*PI*46)+.21f*Sin(t*2*PI*92)+.14f*Sin(t*2*PI*138)+n*.26f));
        transit=Loop(Wave("Traction",2,(t,n)=>.17f*Sin(t*2*PI*184)+.11f*Sin(t*2*PI*368)+n*.78f));
        footfall=Wave("Step",.14f,(t,n)=>(n+.35f*Sin(2*PI*t*(125-375*t)))*Exp(-t*38));
        door=Wave("Latch",.31f,(t,n)=>(n+.79f*Sin(2*PI*t*83))*(Exp(-t*37)+Exp(-Abs(t-.085f)*48)));
        bell=Wave("Welcome",1.3f,(t,n)=>(.47f*Sin(2*PI*t*880)+.28f*Sin(2*PI*t*1319)+.14f*Sin(2*PI*t*1771))*Exp(-t*4));
    }
    void Mix(float dt){
        if(testing)return;
        air.volume=Inside?.021f:.072f;
        motor.volume=MoveTowards(motor.volume,driving?.12f:0,dt);
        motor.pitch=.84f+Abs(speed)*.107f;
        var delta=crowd[^1].p-Target;
        transit.volume=.135f*Clamp01(1-delta.magnitude/27)*(Inside?.25f:1);
        transit.panStereo=Clamp(delta.x/15,-1,1);
        if(!driving&&Abs(lastStep-stride)>PI){events.PlayOneShot(footfall,.24f);lastStep=stride;}
        if(lastCar!=driving){events.PlayOneShot(door,.39f);lastCar=driving;lastStep=0;}
        if(lastRoom!=Inside){events.PlayOneShot(bell,.16f);lastRoom=Inside;}
    }
}
