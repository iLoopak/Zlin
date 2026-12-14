using UnityEngine;
using static UnityEngine.Mathf;

// Cosmetic only. Each resolved event bends one local panel in the existing mesh;
// none of these values can feed back into handling, health, or the swept hull.
namespace Zlin.Vehicles {
    internal sealed class BodyWear {
        public const float ScuffAt=2.4f, DentAt=5.1f, LampAt=8.0f, MaxDent=.235f;
        public const int Nose=0, FrontLeft=1, FrontRight=2, Tail=3, RearLeft=4, RearRight=5, LeftFore=6, RightFore=7, LeftAft=8, RightAft=9;
        public const int LeftHead=0, RightHead=1, LeftTail=2, RightTail=3;
        struct Panel { public float scuff,bend; }
        readonly Panel[] panels=new Panel[10];
        int lamps;
        public bool Out(int lamp)=>(lamps&(1<<lamp))!=0;

        public static bool Qualifies(float speed,int kind)=>kind>0&&kind!=4&&speed>=ScuffAt&&!float.IsInfinity(speed);
        public static int Zone(float x,float z,float w,float l){
            float along=Abs(z)/l, side=Abs(x)/w;
            bool left=x<0;
            if(along>=.58f&&along>side*.81f){
                bool corner=side>=.34f;
                return z>=0 ? (corner?(left?FrontLeft:FrontRight):Nose) : (corner?(left?RearLeft:RearRight):Tail);
            }
            return z>=0?(left?LeftFore:RightFore):(left?LeftAft:RightAft);
        }
        // NaN/centre-point failures are rejected rather than denting an arbitrary
        // side. Contacts are expressed in local model metres, +Z is the bonnet.
        public bool Apply(float speed,int kind,float x,float z,float w,float l){
            if(!Qualifies(speed,kind)||float.IsNaN(x)||float.IsNaN(z)||float.IsInfinity(x)||float.IsInfinity(z)||Max(Abs(x)/w,Abs(z)/l)<.35f)return false;
            int zone=Zone(x,z,w,l);
            Panel p=panels[zone],old=p;
            p.scuff=Clamp01(p.scuff+Lerp(.25f,.76f,InverseLerp(ScuffAt,9f,speed)));
            if(speed>=DentAt)p.bend=Clamp01(p.bend+Lerp(.16f,1,InverseLerp(DentAt,12.5f,speed)));
            int before=lamps;
            if(speed>=LampAt){
                switch(zone){
                    case FrontLeft: lamps|=1<<LeftHead;break;
                    case FrontRight:lamps|=1<<RightHead;break;
                    case RearLeft: lamps|=1<<LeftTail;break;
                    case RearRight:lamps|=1<<RightTail;break;
                    case Nose when speed>=11.4f:lamps|=3;break;
                    case Tail when speed>=11.4f:lamps|=12;break;
                }
            }
            panels[zone]=p;
            return p.scuff!=old.scuff||p.bend!=old.bend||lamps!=before;
        }
        static float Ease(float a,float b,float v){
            float t=InverseLerp(a,b,v);
            return t*t*(3-2*t);
        }
        public Vector3 Bend(Vector3 v,float w,float l,float belt,out float scuff,out Vector3 crease){
            scuff=0;crease=Vector3.zero;
            if(v.y>.16f+belt||v.y<.28f)return v; // Greenhouse, tyres and attachments stay put.
            float high=Ease(.25f,.46f,v.y)*Ease(belt+.16f,belt-.015f,v.y);
            Vector3 offset=Vector3.zero;
            for(int i=0;i<panels.Length;i++){
                var hit=panels[i];
                if(hit.scuff<=0)continue;
                bool end=i<LeftFore, front=i<=FrontRight;
                float sign=i==FrontLeft||i==RearLeft||i==LeftFore||i==LeftAft?-1:1;
                bool centre=i==Nose||i==Tail;
                float x=end?(centre?0:.72f*sign*w):sign*w;
                float z=end?(front?1:-1)*(l-.22f):(i<=RightFore?.34f:-.39f)*l;
                float rx=end?(centre?.89f:.81f)*w:.58f*w, rz=end?.88f:Max(.82f,.57f*l);
                float dx=(v.x-x)/rx,dz=(v.z-z)/rz,shape=Clamp01(1-dx*dx-dz*dz);
                if(shape<=0)continue;
                float mask=shape*shape*(3-2*shape)*high;
                if(hit.bend>0){
                    var pull=end?new Vector3(centre?0:-.29f*sign,-.31f,front?-1:1):new Vector3(-sign,-.16f,0);
                    offset+=pull*(MaxDent*hit.bend*mask);
                    // The newly creased panel should catch oblique light.
                    // Keep the clean normals outside the impact, and all windows intact.
                    crease+=new Vector3(-dx,-.23f,-dz)*(.37f*hit.bend*mask);
                }
                // Concentrate the paint transfer around the trim/shoulder,
                // rather than applying a uniform tint to the car.
                float strip=.46f+.54f*Ease(.31f,.68f,v.y);
                scuff=Max(scuff,hit.scuff*mask*strip);
            }
            return v+Vector3.ClampMagnitude(offset,MaxDent);
        }
    }
}
