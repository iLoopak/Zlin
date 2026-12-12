using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    const int yellow=0xffc510,blue=0x1153ba,rubber=0x141820,pane=0x35485c;
    sealed class BusRig {
        public Transform body,joint;
        public Transform[] poles=new Transform[2];
        public void Place(V p,bool street=true){
            if(street){
                var forward=Ground(new(p.x-4,BusZ(p.x-4)))-Ground(new(p.x+4,BusZ(p.x+4)));
                body.SetPositionAndRotation(Ground(p),Quaternion.LookRotation(forward));
            }else body.SetPositionAndRotation(P(p,.078f),Quaternion.identity);
            if(joint && street){
                Vector3 v=joint.position;
                joint.rotation=Quaternion.LookRotation(v-Ground(new(p.x+9,BusZ(p.x+9)),v.y-Grade(v.x,v.z)));
            }
            for(int j=0;j<2;j++){
                Transform arm=poles[j];Vector3 v=arm.position;
                float x=v.x+5.73f;
                Vector3 shoe=street?Ground(new(x,BusZ(x)+(j==0?-.39f:.39f)),5.1f):new(v.x,5.1f,v.z-5.73f);
                arm.rotation=Quaternion.LookRotation(shoe-v);
                arm.localScale=new(1,1,(shoe-v).magnitude);
            }
        }
    }
    BusRig Solaris(bool articulated){
        var rig=new BusRig();
        int number=articulated?451:272;
        // Two independent frames share the kingpin. Body centre is the route sample.
        Transform Module(bool rear,float a,float z){
            var b=new Forms();var shadow=new Forms();
            float span=z-a,mid=(z+a)*.5f;
            bool tail=rear||!articulated;
            shadow.Spot(0,.044f,mid,5.28f,span*1.48f,0x0e0b15,.97f);
            b.Loft(blue,0,(.193f,1.202f,a+.071f,z-.055f,.29f),(.293f,1.273f,a,z,.237f),(.766f,1.274f,a,z,.238f));
            b.Loft(yellow,0,(.765f,1.274f,a,z,.238f),(1.262f,1.274f,a,z,.238f));
            b.Loft(rubber,0,(1.245f,1.276f,a,z,.242f),(2.641f,1.276f,a,z,.242f));
            b.Loft(yellow,0,(2.628f,1.273f,a,z,.24f),(2.933f,1.266f,a+.014f,z-.024f,.267f),
                (3.026f,1.215f,a+.058f,z-.09f,.318f),(3.072f,1.118f,a+.14f,z-.18f,.31f));
            b.Box(0,3.073f,mid,2.139f,.024f,span-.59f,0xc0b9a2,0);
            float[] doors=rear?new[]{a+1.086f,z-1.11f}:articulated?new[]{a+3.09f,z-1.279f}:new[]{a+1.11f,z-6.02f,z-1.279f};
            foreach(int side in new[]{-1,1}){
                float x=1.285f*side;
                void Windows(float start,float end){
                    int count=Max(1,RoundToInt((end-start)/1.69f));
                    float size=(end-start)/count;
                    if(size<.14f)return;
                    for(int i=0;i<count;i++){
                        float center=start+(i+.5f)*size;
                        b.Box(x,1.946f,center,.022f,1.235f,size-.072f,pane,13);
                        if((i+number)%3!=0){
                            float u=x*1.01f;
                            float passenger=center+Sin(center*4)*size*.187f;
                            float eye=1.89f+.11f*Sin(center*13);
                            b.Box(u,1.54f,passenger-.117f,.018f,.48f,.147f,0x262b30);
                            b.Orb(u,eye-.338f,passenger,.023f,.231f,.184f,i%2==0?0x453531:0x303743);
                            b.Orb(u,eye,passenger+.024f,.021f,.118f,.098f,0x94684b);
                            b.Orb(u,eye+.064f,passenger,.027f,.088f,.106f,0x302521);
                            b.Box(u,eye-.163f,passenger,.018f,.089f,.108f,0x553f35);
                            b.Box(u,2.46f,center,.021f,.043f,size*.82f,lit,0,.81f);
                            b.Box(u,1.971f,center+.294f,.019f,1.02f,.041f,0xc0a067);
                        }
                        b.Box(x*1.011f,2.252f,center,.019f,.044f,size-.056f,rubber);
                        b.Box(x,1.014f,center-size*.5f,.014f,.467f,.016f,0xa06c29);
                        b.Box(x,.431f,center,.023f,.067f,.144f,0xff9835,0,.68f);
                    }
                }
                float start=a+.253f;
                if(side>0)foreach(float d in doors){
                    Windows(start,d-.68f);start=d+.68f;
                    b.Box(x,.242f,d,.06f,.103f,1.411f,yellow);
                    b.Box(x,1.451f,d,.056f,2.336f,1.366f,rubber);
                    foreach(int leaf in new[]{-1,1}){
                        b.Box(1.317f,1.488f,d+leaf*.325f,.014f,2.078f,.541f,pane,13);
                        b.Box(1.328f,1.322f,d+leaf*.328f,.012f,.056f,.562f,black);
                        b.Box(1.329f,1.167f,d+leaf*.112f,.013f,.41f,.029f,0xb7af89);
                    }
                }
                Windows(start,z-.248f);
                for(int i=0;i<5;i++){
                    b.Box(1.282f*side,2.91f,a+.55f+i*(span-1.1f)*.25f,.024f,.052f,.157f,0xffac37,0,.62f);
                }
                b.Box(side*1.21f,3.025f,mid,.044f,.058f,span-.66f,0xc5931c);
                b.Box(side*1.278f,.751f,mid,.011f,.023f,span-.49f,0x3c4651);
            }
            if(!rear){
                Axle(b,1.276f,z-2.79f,.488f,black,10,true,true);
                Axle(b,1.276f,z-8.68f,.493f,black,10,true,true);
                // Solaris windshield and asymmetric low edge below the driver's sightline.
                b.Loft(rubber,0,(1.107f,1.185f,z-.46f,z+.081f,.201f),(2.837f,1.206f,z-.42f,z+.057f,.195f),(3.012f,1.129f,z-.39f,z+.009f,.18f));
                b.Box(0,1.785f,z+.091f,2.195f,1.293f,.028f,pane,13);
                b.Box(.571f,1.126f,z+.089f,1.048f,.238f,.035f,rubber);
                b.Box(0,2.694f,z+.075f,2.189f,.387f,.035f,0x090d11);
                b.Box(0,.902f,z+.012f,2.297f,.446f,.034f,yellow);
                b.Box(0,.625f,z+.022f,2.337f,.193f,.078f,0xccc6af,8);
                b.Box(0,.574f,z+.066f,1.418f,.025f,.023f,black);
                b.Box(0,.415f,z+.017f,2.167f,.211f,.067f,blue);
                foreach(int side in new[]{1,-1}){
                    b.Rod(new(side*.547f,1.171f,z+.128f),new(side*.53f-.356f,1.939f,z+.128f),.021f,black);
                    b.Rod(new(side*.54f-.36f,1.554f,z+.138f),new(side*.54f-.36f,2.233f,z+.138f),.018f,black);
                    b.Rod(new(side*1.104f,2.677f,z-.125f),new(side*1.514f,2.716f,z+.322f),.041f,black);
                    b.Rod(new(side*1.514f,2.716f,z+.322f),new(side*1.514f,2.368f,z+.322f),.033f,black);
                    b.Orb(side*1.512f,2.212f,z+.311f,.128f,.252f,.081f,rubber);
                    for(int k=0;k<3;k++){
                        float x=side*(.791f+k*.14f);
                        b.Rod(new(x,.639f,z+.055f),new(x,.639f,z+.081f),.084f,black,0,20);
                        b.Rod(new(x,.639f,z+.058f),new(x,.639f,z+.098f),.066f,k==2?0xff993a:0xfff3cf,2.54f,14);
                    }
                    shadow.Spot(side*.883f,.033f,z+.84f,2.04f,3.82f,0xffd686,.21f);
                }
                // Front electrical cabinet with yellow fascia and an inset air intake.
                b.Loft(yellow,0,(3.034f,1.141f,z-6.81f,z-.91f,.154f),(3.373f,1.14f,z-6.72f,z-1.004f,.18f),
                    (3.434f,1.053f,z-6.612f,z-1.08f,.209f));
                for(int j=0;j<4;j++){
                    float y=3.12f+.054f*j;
                    b.Box(0,y,z-.958f,1.906f,.026f,.061f,black);
                }
                b.Box(0,3.438f,z-3.79f,1.832f,.041f,5.126f,0xb4ac92,8);
                for(int j=0;j<2;j++){
                    float f=z-2.2f-j*1.41f;
                    b.Rod(new(0,3.45f,f),new(0,3.49f,f),.575f,iron,0,36);
                    for(int i=-5;i<=5;i++)b.Box(i*.095f,3.501f,f,.028f,.023f,2*Sqrt(.311f-i*i*.009025f),0x8e8d86);
                    b.Rod(new(0,3.49f,f),new(0,3.52f,f),.108f,silver,0,16);
                }
                b.Box(0,3.493f,z-5.323f,1.58f,.093f,1.506f,0xd7d1bb);

            }
            if(rear)Axle(b,1.276f,a+3.26f,.492f,black,10,true,true);
            if(tail){
                b.Box(0,1.957f,a-.012f,2.172f,1.178f,.035f,pane,13);
                for(int i=0;i<6;i++)b.Box(0,.831f+i*.054f,a-.014f,1.503f,.024f,.031f,0x634726);
                b.Loft(yellow,0,(3.041f,1.096f,a+.37f,a+2.332f,.166f),(3.328f,1.067f,a+.486f,a+2.183f,.159f),(3.384f,.957f,a+.55f,a+2.123f,.181f));
                for(int i=-5;i<=5;i++)b.Box(i*.142f,3.389f,a+1.34f,.074f,.014f,1.162f,iron);
                foreach(int side in new[]{1,-1}){
                    for(int k=0;k<3;k++)b.Orb(1.074f*side,.61f+.159f*k,a-.021f,.076f,.068f,.052f,k==2?0xff880a:0xfe1909,0,1.84f);
                    if(side<0)for(int i=0;i<9;i++)b.Box(1.28f*side,.834f+i*.042f,a+.688f,.018f,.018f,.77f,iron);
                    b.Rod(new(.487f*side,1.323f,a),new(.487f*side,1.323f,a-.137f),.193f,black,0,18);
                    b.Rod(new(.487f*side,1.323f,a-.119f),new(.473f*side,3.31f,a-.109f),.017f,black);
                    b.Box(side*.39f,3.181f,a+3.62f,.386f,.213f,1.802f,iron,8);
                    b.Rod(new(side*.39f,3.24f,a+3.593f),new(side*.39f,3.416f,a+3.593f),.157f,black,0,16);
                }
            }
            var part=b.Finish(rear?"Zadní článek":articulated?"27Tr • 451":"26Tr • 272");
            if(rear)Rolling(part,1.276f,a+3.26f,.492f,black,10);
            else {Rolling(part,1.276f,z-2.79f,.488f,black,10);Rolling(part,1.276f,z-8.68f,.493f,black,10);}
            shadow.Finish("Contact",part,true);
            if(!rear){
                void Display(string text,float y,float size,float offset,Color32 col){
                    Transform sign=Letter(text,0,y,z+offset,size);
                    sign.SetParent(part,false);sign.localRotation=Quaternion.Euler(0,180,0);
                    sign.GetComponent<TextMesh>().color=col;
                }
                Display(articulated?"6   KOCANDA":"55  OTROKOVICE",2.69f,.159f,.12f,Ink(0xffdb65));
                Display(number.ToString(),.873f,.159f,.057f,Ink(0x282731));
            }
            if(tail)for(int j=0;j<2;j++){
                var arm=new Forms();
                arm.Rod(Vector3.zero,new(0,0,.361f),.06f,iron,0,10,.72f);
                arm.Rod(new(0,0,.36f),new(0,0,.96f),.042f,yellow,0,10,.73f);
                arm.Rod(new(0,0,.936f),new(0,0,1),.038f,black);
                arm.Box(0,0,1,.082f,.081f,.049f,black);
                rig.poles[j]=arm.Finish("Sběrač",part);
                rig.poles[j].localPosition=new(j==0?-.39f:.39f,3.407f,a+3.593f);
            }
            return part;
        }
        rig.body=Module(false,articulated?-.81f:-6,articulated?9:6);
        if(articulated){
            rig.joint=new GameObject("Kloub").transform;rig.joint.SetParent(rig.body,false);
            rig.joint.localPosition=new(0,0,-1.12f);
            Module(true,-7.88f,-.31f).SetParent(rig.joint,false);
            var bellows=new Forms();
            bellows.Box(0,1.552f,0,2.297f,2.627f,.844f,black);
            for(int j=-4;j<=4;j++)bellows.Loft(j==0?0xc0bdb4:0x74757b,0,
                (.227f,1.211f,j*.078f-.024f,j*.078f+.024f,.021f),(2.946f,1.209f,j*.078f-.024f,j*.078f+.024f,.022f),(3.064f,1.094f,j*.078f-.024f,j*.078f+.024f,.021f));
            bellows.Finish("Měch",rig.joint);
        }
        return rig;
    }
}
