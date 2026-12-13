using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;

public partial class District {
    static int Wax(float x,float y,float light=0){
        float m=Sin(x*174.38f+32*Sin(y*94.27f))*.11f+Sin(x*.13f+y*.19f)*.037f;
        return CastMix(0x643a20,0xd19345,.54f+m+light);
    }

    // Washed mustard canvas. The sleeves are separate shells in elbow/shoulder
    // space so the animator carries cloth folds and side seams with the limb.
    static void Raglan(Forms b,int s,bool elbow){
        if(VojtaFit.Active){VojtaFit.Sleeve(b,s,elbow);return;}
        float[] r=elbow?new float[]{45,55,61,65,58,66,72,76,71,68}
            :new float[]{54,64,69,75,71,78,79,79,77,64,48,19,3};
        float lo=elbow?-257:-336,hi=elbow?28:80;
        const int steps=48,rows=33;
        Vector3 Sleeve(float a,float t,float lift){
            float j=(r.Length-1)*t;
            int k=Min(r.Length-2,FloorToInt(j));
            float rad=Lerp(r[k],r[k+1],j-k);
            float x=Sin(a),z=Cos(a),v=Sin(t*PI);
            float bunch=elbow?1:.5f+.57f*InverseLerp(.7f,.06f,t);
            float warp=Sin(7*PI*t+2.6f*x+1.6f*z)+1.2f*Sin(t*12*PI+z*2);
            rad+=lift+v*(warp*3.1f*bunch+3.1f*Sin(6*a+4*t));
            float y=Lerp(lo,hi,t)+warp*3*v;
            return new(x*rad-(elbow?0:14*s*t*t),y,z*rad*1.1f-5*v);
        }
        b.CastGrid(Cloth,steps,rows,(i,j)=>Sleeve(i*2*PI/steps,j/(float)rows,0),(i,j)=>{
            float t=j/(float)rows,a=i*2*PI/steps;
            float creases=Sin(7*PI*t+2.6f*Sin(a)+1.6f*Cos(a));
            return Wax(i,j,.074f*creases+.063f*Sin(6*a+4*t)-.06f+Sin(a)*s*.055f);
        },true);
        b.CastGrid(Cloth,3,26,(i,j)=>Sleeve(s*1.78f+i*.042f,j/26f*.93f,1.3f),
            (i,j)=>i==0||i==3?0x79441f:0xbd782e);
        if(elbow){
            // The split is intentionally overlapped at the bend. A tucked fold
            // closes the outside of the joint even at maximum sprint flexion.
            Detail(b,0x905927,new(0,-4,0),68,75,74,Cloth);
            b.CastGrid(Cloth,steps,4,(i,j)=>Sleeve(i*2*PI/steps,j*.026f,2+2*Sin(j*PI/4)),
                (i,j)=>j==0||j==4?0x60381f:Wax(i,j,-.11f),true);
        }
    }

    static void CourierShell(Forms b){
        if(VojtaFit.Active){VojtaFit.Jacket(b);return;}
        // Upper jacket under the zipped front. The collar is carried by the chest;
        // it must sit clear of the ear when the head turns.
        float[] width={184,195,191,180,171,168,173,187,198,204,217,180,85};
        float[] depth={126,135,138,129,124,122,131,138,143,145,131,99,70};
        Vector3 Body(float a,float t,float lift=0){
            int k=Min(11,FloorToInt(t*12));
            float u=t*12-k,r=Lerp(width[k],width[k+1],u),d=Lerp(depth[k],depth[k+1],u);
            float x=Sin(a),z=Cos(a);
            float f=Sin(a*8-t*5)+.61f*Sin(a*14+18*t);
            float g=Sin(t*13*PI+2.6f*Sin(3*a)+x*3)*InverseLerp(.65f,.14f,t);
            float dr=lift+Sin(t*PI)*(f*3.1f+g*6);
            return new(x*(r+dr)*(1+.23f*z*z),Lerp(-84,568,t)+Sin(t*PI)*(9*f+5*g),
                z*(d+dr)*(1+.24f*x*x)-7+9*t);
        }
        b.CastGrid(Cloth,60,56,(i,j)=>Body(i*PI/30,j/56f),(i,j)=>{
            float a=i*PI/30,t=j/56f;
            return Wax(i,j,.051f*Sin(8*a-5*t)+.06f*Sin(t*13*PI+2.6f*Sin(3*a)+3*Sin(a))-.06f);
        },true);
        b.CastGrid(Cloth,60,4,(i,j)=>Body(i*PI/30,j*.014f,2+2*Sin(j*PI/4)),
            (_,j)=>j==0||j==4?0x6b391c:0x9f5d25,true);
        b.Loft(0x302a26,Cloth,(.433f,.035f,-.061f,.145f,.032f),(.465f,.072f,-.078f,.143f,.068f),(.538f,.108f,-.081f,.127f,.086f),
            (.558f,.082f,-.075f,.113f,.078f),(.579f,.075f,-.066f,.09f,.074f));
        // Ribbed undershirt around the cutaway neckline. No bright neck cylinder.
        b.Loft(0x242529,Cloth,(.531f,.103f,-.068f,.128f,.089f),(.563f,.087f,-.059f,.111f,.08f),
            (.573f,.076f,-.068f,.098f,.074f));
        // Soft neck planes carrying the jaw shadow into the collar. The two
        // oblique ridges converge at the sternum, behind the ribbed undershirt.
        float Tendon(float x,float z,float t)=>
            Pow(Clamp01(1-Abs(Abs(x)-(.28f+.58f*t))*4.3f),2)*Max(0,z);
        b.CastGrid(Skin,48,20,(i,j)=>{
            float a=i*PI/24,t=j*.05f,x=Sin(a),z=Cos(a);
            float slope=1-Pow(1-t,3);
            float relief=Tendon(x,z,t)*5+3*Max(0,z)*Cos(5*a)*Sin(PI*t);
            return new(x*(73-16*slope+relief),537+147*t,19+7*t+z*(74-11*slope+relief));
        },(i,j)=>{
            float a=i*PI/24,t=j*.05f,x=Sin(a),z=Cos(a);
            float shade=InverseLerp(.25f,.73f,t+.093f*z);
            float grain=Sin(73*i+27*j+5*Sin(4*i+j))*.044f;
            float tone=.55f+.18f*z+.12f*Tendon(x,z,t)+.065f*Sin(6*a+t*3)+grain;
            return CastMix(0x56372d,0xc88963,tone-.47f*shade);
        },true);
        // Hood hangs in a deep fold across the shoulder blades.
        Vector3 Hood(float a,float t,float lift){
            float x=Sin(a),z=Cos(a),u=Sin(PI*t);
            float wrinkle=4*Sin(6*a+3*t)+6*Sin(4*PI*t+x*2);
            float r=Lerp(68,131,t)+u*61+wrinkle;
            float dz=Lerp(25,92,t)+u*23;
            float y=Lerp(331,625,t)+x*17*u-37*x*t+18*z*t+8*Sin(6*a)*t;
            float pressure=SmoothStep(0,1,InverseLerp(-.18f,.42f,x))*SmoothStep(0,1,InverseLerp(.36f,.91f,t));
            return new(x*(r+lift),y-wrinkle*u-pressure*33,-135+26*t+z*(dz+lift+wrinkle*.6f)+pressure*53);
        }
        b.CastGrid(Cloth,64,26,(i,j)=>Hood(i*PI/32,j/26f,0),
            (i,j)=>Wax(i,j,.09f*Sin(i*PI/5+j*.65f)-.15f),true);
        b.CastGrid(Cloth,64,5,(i,j)=>Hood(i*PI/32,.925f+j*.015f,1.5f+Sin(j*.628f)*4.7f),
            (i,j)=>j==0?0x6f3a1c:Wax(i,j,.05f),true);
        b.CastGrid(Cloth,64,6,(i,j)=>Hood(i*PI/32,.59f+j*.068f,-2),
            (i,j)=>j==6?0x583421:0x382820,true,true);
        Vector3 Collar(float a,float t,float lift){
            float x=Sin(a),z=Cos(a);
            float crest=654-8*Sin(3*a)-11*x-49*Max(0,z);
            float shrink=Sin(PI*t);
            float r=Lerp(131,105,t)-18*shrink+4*Sin(a*8+5*t);
            float d=Lerp(117,121,t)-10*shrink+4*Sin(a*5-3*t);
            return new(x*(r+lift),Lerp(513,crest,t)+3*Sin(11*a),14+z*(d+lift));
        }
        float Arc(float u)=>Lerp(.39f,2*PI-.55f,u);
        b.CastGrid(Cloth,68,17,(i,j)=>Collar(Arc(i/68f),j/17f,0),
            (i,j)=>Wax(i,j,.066f*Sin(i*.48f+j*.25f)-.025f));
        b.CastGrid(Cloth,68,7,(i,j)=>Collar(Arc(i/68f),j/7f,-3),
            (i,j)=>CastMix(0x2a2221,0x714832,.34f+.12f*Sin(i*.7f)),false,true);
        b.CastGrid(Cloth,68,4,(i,j)=>Collar(Arc(i/68f),1-Abs(j-2)*.026f,3.8f-j*2.7f),
            (i,j)=>j<2?Wax(i,j,.07f):0x493024);
        b.CastGrid(Cloth,68,3,(i,j)=>Collar(Arc(i/68f),.86f+.013f*j,1.35f),
            (i,j)=>j==1&&i%3!=0?0xd39b59:0x62371b);
        for(int s=-1;s<2;s+=2){
            bool right=s>0;
            // zip tape, storm flap and outer fold are different layers. Near side
            // packed under the strap, left flap blown open just below the jaw.
            Vector3 Lapel(float u,float t,float lift){
                float k=t*t;
                float inner=(right?34:49)*Pow(t,1.32f)+8;
                float w=Lerp(20,right?54:92,t);
                float y=Lerp(436,right?609:619,t)+u*(right?16:-49)*k-6*Sin(u*PI)*k;
                float z=160-25*k+Sin(PI*t)*4+Sin(u*PI)*11+lift-18*u*t;
                return new(s*(inner+u*w),y,z);
            }
            // Turn the collar out, connecting the neckline to the cut edge.
            Vector3 Fold(int i,int j){
                float u=i/12f,t=j/7f;
                var c=Collar(right?.39f+.93f*u:2*PI-.55f-1.1f*u,1-.42f*u,0);
                return Vector3.Lerp(Lapel(u,1,0),c,t)+new Vector3(3*s,4,-3)*Sin(t*PI);
            }
            b.CastGrid(Cloth,12,7,Fold,(i,j)=>j<2?Wax(i,j,.01f):0x714223,false,!right);
            b.CastGrid(Cloth,12,7,Fold,(i,j)=>j<2?Wax(i,j,-.06f):0x4a2c20,false,right);
            b.CastGrid(Cloth,12,17,(i,j)=>Lapel(i/12f,j/17f,0),
                (i,j)=>i<3?0x33231a:i==4?0x583119:Wax(i,j,i>8?.04f:-.15f),false,!right);
            b.CastGrid(Cloth,12,17,(i,j)=>Lapel(i/12f,j/17f,-3),
                (_,_)=>0x53341f,false,right);
            b.CastGrid(Cloth,3,35,(i,j)=>Lapel(i*.026f,j/35f,2.4f),
                (i,j)=>i==1&&j%2==1?0x967f57:0x241e1b,false,!right);
            b.CastGrid(Cloth,10,2,(i,j)=>Lapel(i/10f,.962f+j*.018f,1.75f),
                (i,j)=>j==1&&i%3==2?0xe0b476:0x72471e,false,!right);
            var snap=Lapel(.65f,.85f,3.8f);
            Detail(b,0x6e4827,snap,5.1f,5.1f,2.8f,Metal);
            Detail(b,0xcb9652,snap+Vector3.forward*2,3.8f,3.8f,1.5f,Metal);
            b.Stroke(0x80502a,Cloth,5.4f,3,new(s*114,524,84),new(s*151,465,146),new(s*185,329,72),.9f,.8f);
        }
        b.CastGrid(Cloth,6,56,(i,j)=>{
            float t=j/56f;
            var p=Body((i-3)*.016f,t*.802f,3.1f);
            p.x=(i-3)*3.3f+1.6f*Sin(t*5);
            if(t>.75f)p.z=Max(p.z,157);
            return p;
        },(i,j)=>i==3&&j%2==0?0x977448:i==0||i==6?0x794622:0x382921);
        b.Box(0,.444f,.164f,.018f,.018f,.009f,0x9f7640,Metal);
        b.Stroke(0x4c3b2d,Leather,4,3,new(0,444,166),new(-2,414,174),new(-12,400,166),1,1);
        b.Piece(0x935421,Cloth,new(-167,342,112),new(-67,371,152),new(-162,317,117),new(-61,347,158));
        b.Stroke(0x63331b,Cloth,4,3,new(-168,320,118),new(-107,333,146),new(-63,345,157),.8f,.8f);
    }
}
