using UnityEngine;

// Sits on the listener, so it sees the final mix. A sample-accurate limiter holds the
// output under −1 dBFS and the meters feed the mission check (peaks before and after).
public sealed class MixGuard : MonoBehaviour {
    const float Ceiling=.891f;
    readonly object gate=new();
    float envelope=1,peakIn,peakOut,deepest=1;
    int overs;
    double energy;long frames;
    void OnAudioFilterRead(float[] data,int channels){
        float pin=0,pout=0,low=1;int over=0;double sum=0;
        for(int i=0;i<data.Length;i+=channels){
            float m=0;
            for(int c=0;c<channels;c++)m=Mathf.Max(m,Mathf.Abs(data[i+c]));
            pin=Mathf.Max(pin,m);if(m>1)over++;
            float want=m*envelope>Ceiling?Ceiling/m:1;
            envelope=want<envelope?want:envelope+(1-envelope)*.00035f;
            low=Mathf.Min(low,envelope);
            for(int c=0;c<channels;c++){
                float y=Mathf.Clamp(data[i+c]*envelope,-.98f,.98f);
                data[i+c]=y;pout=Mathf.Max(pout,Mathf.Abs(y));sum+=y*y;
            }
        }
        lock(gate){peakIn=Mathf.Max(peakIn,pin);peakOut=Mathf.Max(peakOut,pout);overs+=over;deepest=Mathf.Min(deepest,low);energy+=sum;frames+=data.Length;}
    }
    public string Report(bool reset=true){
        lock(gate){
            float rms=frames>0?Mathf.Sqrt((float)(energy/frames)):0;
            string s=$"peak in {Db(peakIn):F1} dBFS, out {Db(peakOut):F1} dBFS, rms {Db(rms):F1} dBFS, overs {overs}, limiter {Db(deepest):F1} dB";
            if(reset){peakIn=peakOut=0;overs=0;deepest=1;energy=0;frames=0;}
            return s;
        }
    }
    static float Db(float x)=>20*Mathf.Log10(Mathf.Max(x,1e-6f));
}
