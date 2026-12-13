using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;

public partial class District {
    static partial class VojtaFit {
        static readonly float[] Thigh={30,69,75,78,79,85,90,94,93,82,55};
        static readonly float[] Shin={51,59,57,58,60,63,69,72,70,69,55};
        // Indigo twill with a little knee wear. Both pieces terminate inside
        // the bend; the IK anchors, ankle height and ground contacts stay put.
        public static void Denim(Forms b,int s,bool shin){
            float Fold(float a,float t){
                float x=Sin(a),z=Cos(a);
                return shin?4*Pinch(t-.12f+.042f*x,.062f)+4*Pinch(t-.21f-.067f*z,.052f)
                    +4*Pinch(t-.76f+.042f*x-.052f*z,.063f)-2.5f*Pinch(t-.64f+.069f*x,.068f)
                    :5*Pinch(t-.22f-.062f*x,.055f)+4*Pinch(t-.32f+.061f*x,.063f)
                    +4*Pinch(t-.63f+.08f*x*s,.065f)*Max(z,0);
            }
            Vector3 Leg(float a,float t,float lift){
                float x=Sin(a),z=Cos(a),r=Section(shin?Shin:Thigh,t)+lift+Fold(a,t);
                float y=shin?Lerp(-413,31,t):Lerp(-501,60,t);
                float calf=shin?-18*Press(t-.63f,.44f):8*Press(t-.18f,.31f)-6*Press(t-.80f,.32f);
                return new(x*r*(1+.058f*z*z),y,z*r*(1.058f+.047f*x*x)+calf);
            }
            b.CastGrid(Cloth,28,30,(i,j)=>Leg(i*PI/14,j/30f,0),(i,j)=>{
                float a=i*PI/14,t=j/30f,z=Cos(a),knee=shin?.92f:.12f;
                float light=.48f+.28f*Press(t-knee,.18f)*Max(0,z)+.027f*Fold(a,t)+.13f*z
                    -.21f*Pow(Abs(Sin(a)),4)+.04f*Sin(i*28+j*63)-.16f*Press(t-.99f,.34f);
                return CastMix(0x121e29,0x405669,light);
            },true);
            b.CastGrid(Cloth,4,26,(i,j)=>Leg(s*1.63f+(i-2)*.045f,.017f+j*.036f,1.8f),
                (i,j)=>i==2?0x5c6872:0x1c2a37);
            if(shin){
                b.CastGrid(Cloth,28,6,(i,j)=>Leg(i*PI/14,j*.012f,3.8f),
                    (i,j)=>j==0||j==6?0x1a232e:j==2?0x796447:0x354556,true);
            }else{
                // Short line of burnished copper rivets at the outer pocket.
                b.CastGrid(Cloth,14,3,(i,j)=>Leg(s*(.55f+i*.055f),.775f-i*.009f+j*.006f,2),
                    (i,j)=>j==1?0x947959:0x152330,false,s<0);
                Detail(b,0x996543,Leg(s*1.27f,.672f,4),3.7f,3.7f,3.7f,Metal);
            }
        }

        public static void Boot(Forms b){
            // Preserve the established contact footprint. A worn welt separates
            // the outsole from the upper; each lace actually crosses the instep.
            b.Loft(0x261d1b,0,(-.085f,.054f,-.079f,.18f,.048f),(-.071f,.061f,-.084f,.196f,.052f),
                (-.057f,.061f,-.085f,.194f,.055f));
            b.Loft(0x9f653a,Leather,(-.060f,.061f,-.085f,.194f,.055f),(-.054f,.062f,-.085f,.195f,.054f),
                (-.05f,.06f,-.084f,.191f,.053f));
            b.Loft(0x5f3221,Leather,(-.052f,.06f,-.083f,.191f,.058f),(-.033f,.06f,-.08f,.184f,.056f),
                (-.018f,.057f,-.078f,.159f,.054f),(.029f,.056f,-.073f,.067f,.052f),(.081f,.058f,-.07f,.054f,.051f));
            b.Loft(0x42241b,Leather,(.055f,.059f,-.071f,.056f,.050f),(.082f,.060f,-.074f,.057f,.050f));
            b.Stroke(0x9e6843,Leather,2.4f,1.4f,new(-57,-41,137),new(0,8,166),new(57,-41,137),.7f,.7f,Vector3.up);
            foreach(int s in new[]{-1,1}){
                b.Stroke(0x7f4729,Leather,8,4,new(47*s,46,34),new(49*s,10,89),
                    new(42*s,-24,133),.41f,1,Vector3.up);
                for(int j=0;j<4;j++){
                    var eye=new Vector3(30*s,33-11*j,65+20*j);
                    Detail(b,Tooth,eye,5,4,5,Metal);
                    b.Stroke(0xc3a173,Cloth,2.6f,2.6f,eye,new(0,45-11*j+s*2,76+20*j),
                        new(-30*s,22-11*j,85+20*j),.94f,.94f,Vector3.up,4);
                }
            }
        }

        // A relaxed hand, not four parallel pegs under a solid mitten.
        static readonly float[] FingerLength={59,69,74,68};
        public static void Hand(Forms b,int s){
            int skin=0xbc805d;
            b.Loft(skin,Skin,(-.36f,.023f,-.029f,.045f,.02f),(-.342f,.027f,-.032f,.048f,.025f),
                (-.316f,.026f,-.034f,.046f,.024f),(-.266f,.025f,-.028f,.033f,.024f));
            for(int j=0;j<4;j++){
                float len=FingerLength[j],z=-20+17*j;
                Vector3 p=new(3*s,-347,z),joint=new(-3*s,-347-len*.54f,z+3),tip=new(-22*s,-347-len*.92f,z+4);
                b.Stroke(skin,Skin,9,10,p,Vector3.Lerp(p,joint,.5f)+new Vector3(3*s,0,0),joint,.92f,1,Vector3.forward,4);
                b.Stroke(skin,Skin,8,9,joint,Vector3.Lerp(joint,tip,.6f)+new Vector3(2*s,-5,0),tip,.56f,1,Vector3.forward,4);
                Detail(b,0xb77956,joint,9,9,9);
            }
            b.Stroke(skin,Skin,14,11,new(-8*s,-303,19),new(-24*s,-318,60),new(-27*s,-358,49),.69f,.7f,Vector3.right);
            Detail(b,skin,new(-27*s,-356,49),7.8f,9,7.8f);
        }
    }
}
