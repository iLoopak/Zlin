using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    const int yellow=0xffc510,blue=0x1153ba,rubber=0x141820,pane=0x35485c;
    const float BusHinge=1.12f,BusFrontBack=-.81f,BusFrontZ=9,BusRearA=-7.88f,BusRearZ=-.31f;
    // One frame feeds the visual rig and the collision modules, even when the
    // bus and its rear article use different tangents on a bend.
    static void BusAxes(V p,Agent a,bool hasRear,out Vector3 forward,out Vector3 hinge,out Vector3 rear){
        var line=a?.hill;
        float s=line==null?0:Repeat(a.travel,line.Length);
        forward=(line!=null?Ground(line.At(s+3.4f))-Ground(line.At(s-3.4f)):
            Ground(new(p.x-4,BusZ(p.x-4)))-Ground(new(p.x+4,BusZ(p.x+4)))).normalized;
        hinge=Ground(p)-BusHinge*forward;
        rear=!hasRear?forward:line!=null?(hinge-Ground(line.At(s-9))).normalized:
            (hinge-Ground(new(p.x+9,BusZ(p.x+9)),hinge.y-Grade(hinge.x,hinge.z))).normalized;
    }
    sealed class BusRig {
        public Transform body,joint,doorA,doorB;
        // The chime starts at 1.9 s remaining; the motor follows 0.8 s later.
        // This is a follower, never a second timetable or a passenger hold.
        public static float Opening(Agent vehicle)=>vehicle==null||vehicle.doors==0?0:
            vehicle.doors==1?Ramp(6.2f,5.76f,vehicle.dwell):Ramp(.59f,1.10f,vehicle.dwell);
        public Transform[] poles=new Transform[2];
        public void Place(V p,bool street=true,Agent vehicle=null){
            var line=vehicle?.hill;
            float s=line==null?0:Repeat(vehicle.travel,line.Length);
            if(street){
                BusAxes(p,vehicle,joint,out var forward,out _,out var rear);
                body.SetPositionAndRotation(Ground(p),Quaternion.LookRotation(forward));
                if(joint)joint.rotation=Quaternion.LookRotation(rear);
            }else body.SetPositionAndRotation(P(p,.078f),Quaternion.identity);
            if(doorA){
                float open=Opening(vehicle);
                float slide=.605f*open,release=.054f*Ramp(0,.27f,open);
                doorA.localPosition=new(release,0,-slide);
                doorB.localPosition=new(release,0,slide);
            }
            for(int j=0;j<2;j++){
                Transform arm=poles[j];Vector3 v=arm.position;
                float x=v.x+5.73f;
                // The stop pull-in is vehicle-only. The pole still reaches
                // the surveyed wire, not a second invisible wire above the bay.
                float side=line?.DockShift(s)??0;
                float contact=side>0?s-2.407f-Sqrt(5.733f*5.733f-side*side):s-8.14f;
                Vector3 shoe=line!=null?Ground(line.WireAt(contact)+Right(line.WireDirection(contact))*(j==0?-.39f:.39f),5.1f):
                    street?Ground(new(x,BusZ(x)+(j==0?-.39f:.39f)),5.1f):new(v.x,5.1f,v.z-5.73f);
                arm.rotation=Quaternion.LookRotation(shoe-v);
                arm.localScale=new(1,1,(shoe-v).magnitude);
            }
        }
    }
    Material cabGlass;
    BusRig Solaris(bool articulated,bool hill=false,string serviceLabel=null){
        var rig=new BusRig();
        int number=articulated?451:hill?273:272;
        // Two independent frames share the kingpin. Body centre is the route sample.
        Transform Module(bool rear,float a,float z){
            var b=new Forms();var shadow=new Forms();
            float span=z-a,mid=(z+a)*.5f;
            bool tail=rear||!articulated;
            shadow.Spot(0,.044f,mid,5.28f,span*1.48f,0x0e0b15,.97f);
            const int enamel=20,behindGlass=19; // Dusk: satin livery, shared side-window reflection
            b.Loft(blue,enamel,(.193f,1.202f,a+.071f,z-.055f,.29f),(.293f,1.273f,a,z,.237f),(.766f,1.274f,a,z,.238f));
            b.Loft(yellow,enamel,(.765f,1.274f,a,z,.238f),(1.262f,1.274f,a,z,.238f));
            // +Z is forward, -X is the driver's side (opposite the doors).
            // Leave a real cab volume at the nose of the leading module.
            float sideSpan=span-.253f-.248f;
            float cabStart=rear?z:z-.248f-sideSpan/Max(1,RoundToInt(sideSpan/1.69f));
            b.Loft(rubber,0,(1.245f,1.276f,a,cabStart,.242f),(2.641f,1.276f,a,cabStart,.242f));
            b.Loft(yellow,enamel,(2.628f,1.273f,a,z,.24f),(2.933f,1.266f,a+.014f,z-.024f,.267f),
                (3.026f,1.215f,a+.058f,z-.09f,.318f),(3.072f,1.118f,a+.14f,z-.18f,.31f));
            b.Box(0,3.073f,mid,2.139f,.024f,span-.59f,0xc0b9a2,0);
            var glazing=rear?null:new Forms();
            void Cab(){
                // Open both sight lines onto *one* driver and wheel, so the
                // driver remains in the same seat through a camera orbit.
                float bay=z-.248f-cabStart;
                float midZ=cabStart+.5f*bay;
                b.Box(0,1.297f,midZ,2.502f,.087f,bay,rubber);
                b.Box(0,1.293f,z-.187f,2.336f,.087f,.398f,rubber);
                b.Box(0,1.951f,cabStart,2.548f,1.397f,.129f,0x1e2833);
                b.Box(1.232f,1.951f,midZ,.089f,1.397f,bay,rubber);
                b.Box(-1.257f,1.287f,midZ,.051f,.096f,bay,rubber);
                b.Box(-1.257f,2.532f,midZ,.051f,.217f,bay,rubber);
                for(int sign=-1;sign<=1;sign+=2){
                    b.Box(1.142f*sign,1.792f,z-.071f,.137f,1.308f,.322f,rubber);
                    b.Box(1.222f*sign,1.942f,z-.182f,.118f,1.41f,.254f,rubber);
                }
                b.Loft(rubber,0,(1.107f,1.185f,z-.46f,z+.081f,.201f),(1.159f,1.19f,z-.46f,z+.081f,.196f));
                b.Loft(rubber,0,(2.409f,1.201f,z-.44f,z+.062f,.195f),(2.837f,1.206f,z-.42f,z+.057f,.195f),
                    (3.012f,1.129f,z-.39f,z+.009f,.18f));
                float front=z+.064f;
                glazing.Facet(new(-1.097f,1.14f,front),new(1.097f,1.14f,front),
                    new(1.097f,2.43f,front),new(-1.097f,2.43f,front),0xffffff);
                glazing.Facet(new(-1.27f,1.32f,cabStart),new(-1.27f,1.32f,z-.248f),
                    new(-1.27f,2.444f,z-.248f),new(-1.27f,2.444f,cabStart),0xffffff);

                const int shirt=0x75a4c5,vest=0x233d58,face=0xc38b61,hair=0x352832;
                const float driver=-.734f;
                float seat=z-1.204f;
                b.Box(driver,1.65f,seat-.19f,.473f,.839f,.116f,0x18202d,Cloth,0,0,.81f,-.062f);
                b.Box(driver,1.354f,seat+.047f,.494f,.061f,.498f,0x1d2b37,Cloth);
                b.Box(driver,1.582f,seat,.458f,.495f,.332f,vest,Cloth,0,0,.91f,.037f);
                b.Box(driver,1.859f,seat+.044f,.433f,.127f,.247f,shirt,Cloth,0,0,.71f);
                b.Box(driver,1.863f,seat+.166f,.079f,.111f,.013f,vest,Cloth,0,0,.72f,-.032f);
                b.Box(driver,1.936f,seat+.069f,.116f,.147f,.105f,face,Skin);
                b.Orb(driver,2.041f,seat+.112f,.102f,.136f,.115f,face,Skin);
                b.Orb(driver,2.126f,seat+.087f,.114f,.074f,.121f,hair,Cloth);
                b.Box(driver,2.039f,seat+.022f,.177f,.138f,.074f,hair,Cloth);
                b.Box(driver,2.033f,seat+.222f,.036f,.048f,.041f,face,Skin,0,0,.69f,-.018f);

                b.Box(-.13f,1.292f,z-.086f,1.961f,.322f,.265f,0x1a2431);
                b.Box(driver,1.462f,z-.19f,.524f,.113f,.233f,rubber,0,0,0,.89f);
                b.Box(driver,1.476f,z-.31f,.269f,.041f,.012f,0x77bbc1,0,.27f);
                Vector3 hub=new(driver,1.637f,seat+.622f);
                b.Rod(new(driver,1.378f,z-.235f),hub,.04f,rubber);
                Vector3 Rim(float t)=>hub+new Vector3(.211f*Cos(t),.1f*Sin(t),.175f*Sin(t));
                for(int j=0;j<14;j++)b.Rod(Rim(j*PI/7),Rim((j+1)*PI/7),.018f,rubber,0,5);
                b.Rod(Rim(0),Rim(PI),.021f,rubber);
                for(int side=-1;side<=1;side+=2){
                    float x=driver+side*.211f;
                    b.Box(driver+side*.106f,1.389f,seat+.248f,.197f,.138f,.438f,0x354151,Cloth);
                    Vector3 elbow=new(x,1.536f,seat+.209f);
                    b.Rod(new(driver+side*.188f,1.842f,seat+.047f),elbow,.072f,shirt,0,8,.82f);
                    b.Rod(elbow,new(x,1.607f,hub.z-.083f),.059f,shirt,0,8,.77f);
                    b.Rod(new(x,1.607f,hub.z-.089f),new(x,1.641f,hub.z+.026f),.045f,face);
                    b.Box(driver+side*.042f,2.057f,seat+.216f,.027f,.009f,.012f,hair);
                    b.Box(driver+side*.19f,1.85f,seat+.047f,.093f,.021f,.139f,vest,Cloth);
                }
            }
            // Only the rigid 9 has a surveyed passenger service. Batch all
            // split leaves by direction; retain the dark reveal behind them.
            Forms[] sliders=hill&&!articulated?new Forms[]{new(),new()}:null;
            float[] doors=rear?new[]{a+1.086f,z-1.11f}:articulated?new[]{a+3.09f,z-1.279f}:
                sliders==null?new[]{a+1.11f,z-6.02f,z-1.279f}:new[]{RearDoor,MiddleDoor,FrontDoor};
            foreach(int side in new[]{-1,1}){
                float x=1.285f*side;
                void Windows(float start,float end){
                    int count=Max(1,RoundToInt((end-start)/1.69f));
                    float size=(end-start)/count;
                    if(size<.14f)return;
                    for(int i=0;i<count;i++){
                        float center=start+(i+.5f)*size;
                        bool cab=!rear&&side<0&&i==count-1;
                        if(!cab)b.Box(x,1.946f,center,.022f,1.235f,size-.072f,pane,13);
                        // The narrow end lites beside the doors have no seat.
                        if(!cab&&size>=1.06f&&(i+number)%3!=0){
                            float u=x*1.01f;
                            float passenger=center+Sin(center*4)*size*.117f-.047f;
                            // Shallow profiles behind the glass. Anchor the coat at the
                            // sill, then vary eye height, lean and hair without RNG calls.
                            float eye=1.91f+.067f*Sin(center*13);
                            float lean=.058f+.045f*Sin(center*5);
                            float face=passenger+lean;
                            int style=(i+number+(side>0?1:0))%4;
                            int coat=style switch {0=>0x694030,1=>0x2d4346,2=>0x60373b,_=>0x2f3542};
                            int hair=style==1?0x766050:style==3?0x393033:0x2a2022;
                            int skin=style==2?0x855640:0xb58260;
                            b.Box(u,1.523f,passenger-.145f,.018f,.395f,.112f,0x262b30,behindGlass);
                            float shoulder=eye-.252f;
                            b.Box(u,(1.327f+shoulder)*.5f,passenger,.042f,shoulder-1.327f,.312f,coat,behindGlass,0,0,.91f,lean*.48f);
                            b.Box(u,shoulder+.056f,passenger+lean*.48f,.039f,.114f,.284f,coat,behindGlass,0,0,.65f,.016f);
                            b.Box(u,1.391f,passenger+.186f,.034f,.092f,.176f,coat,behindGlass,0,0,.88f,.022f);
                            b.Box(u,1.416f,passenger+.292f,.024f,.057f,.079f,skin,behindGlass);
                            b.Orb(u,eye,face,.021f,.118f,.096f,skin,behindGlass);
                            b.Box(u,eye-.015f,face+.097f,.025f,.032f,.037f,skin,behindGlass,0,0,.68f,-.016f);
                            b.Orb(u,eye+.068f,face-.016f,.027f,.085f,.109f,hair,behindGlass);
                            b.Box(u,eye-.021f,face-.073f,.041f,style==1?.248f:.103f,.085f,hair,behindGlass);
                            b.Box(u,eye-.12f,face-.025f,.026f,.089f,.095f,skin,behindGlass);
                            b.Box(u,eye-.17f,face-.04f,.056f,.063f,.203f,coat,behindGlass,0,0,.76f);
                            b.Box(u,2.46f,center,.021f,.043f,size*.82f,lit,0,.81f);
                            b.Box(u,1.971f,center+size*.33f,.019f,1.02f,.041f,0xc0a067,behindGlass);
                        }
                        if(!cab)b.Box(x*1.011f,2.252f,center,.019f,.044f,size-.056f,rubber);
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
                        var panel=sliders==null?b:sliders[leaf<0?0:1];
                        panel.Box(1.317f,1.488f,d+leaf*.325f,.014f,2.078f,.541f,pane,13);
                        panel.Box(1.328f,1.322f,d+leaf*.328f,.012f,.056f,.562f,black);
                        panel.Box(1.329f,1.167f,d+leaf*.112f,.013f,.41f,.029f,0xb7af89);
                        if(sliders!=null){
                            panel.Box(1.333f,1.483f,d+leaf*.032f,.024f,2.1f,.048f,black);
                            panel.Box(1.324f,.414f,d+leaf*.323f,.028f,.078f,.605f,yellow);
                        }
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
                Cab();
                b.Box(.571f,1.126f,z+.089f,1.048f,.238f,.035f,rubber);
                b.Box(0,2.694f,z+.075f,2.189f,.387f,.035f,0x090d11);
                b.Box(0,.902f,z+.012f,2.297f,.446f,.034f,yellow,enamel);
                b.Box(0,.625f,z+.022f,2.337f,.193f,.078f,0xccc6af,8);
                b.Box(0,.574f,z+.066f,1.418f,.025f,.023f,black);
                b.Box(0,.415f,z+.017f,2.167f,.211f,.067f,blue,enamel);
                foreach(int side in new[]{1,-1}){
                    float blade=side<0?-1.018f:.18f;
                    b.Rod(new(side*.547f,1.171f,z+.128f),new(blade,1.939f,z+.128f),.021f,black);
                    b.Rod(new(blade,1.554f,z+.138f),new(blade,2.233f,z+.138f),.018f,black);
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
            var part=b.Finish(rear?"Zadní článek":articulated?"27Tr • 451":"26Tr • "+number);
            if(sliders!=null){
                rig.doorA=sliders[0].Finish("Dveře 9 • A",part);
                rig.doorB=sliders[1].Finish("Dveře 9 • B",part);
            }
            if(!rear){
                if(!cabGlass)cabGlass=new Material(Resources.Load<Shader>("Glazing"));
                glazing.Finish("Skla kabiny",part,false,false).GetComponent<Renderer>().sharedMaterial=cabGlass;
            }
            if(rear)Rolling(part,1.276f,a+3.26f,.492f,black,10);
            else {Rolling(part,1.276f,z-2.79f,.488f,black,10);Rolling(part,1.276f,z-8.68f,.493f,black,10);}
            shadow.Finish("Contact",part,true);
            if(!rear){
                void Display(string text,float y,float size,float offset,Color32 col){
                    Transform sign=Letter(text,0,y,z+offset,size);
                    sign.SetParent(part,false);sign.localRotation=Quaternion.Euler(0,180,0);
                    sign.GetComponent<TextMesh>().color=col;
                }
                Display(serviceLabel??(hill?"9   STŘEDOVÁ":articulated?"6   KOCANDA":"55  OTROKOVICE"),2.69f,.159f,.12f,Ink(0xffdb65));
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
        rig.body=Module(false,articulated?BusFrontBack:-6,articulated?BusFrontZ:6);
        if(articulated){
            rig.joint=new GameObject("Kloub").transform;rig.joint.SetParent(rig.body,false);
            rig.joint.localPosition=new(0,0,-BusHinge);
            Module(true,BusRearA,BusRearZ).SetParent(rig.joint,false);
            var bellows=new Forms();
            bellows.Box(0,1.552f,0,2.297f,2.627f,.844f,black);
            for(int j=-4;j<=4;j++)bellows.Loft(j==0?0xc0bdb4:0x74757b,0,
                (.227f,1.211f,j*.078f-.024f,j*.078f+.024f,.021f),(2.946f,1.209f,j*.078f-.024f,j*.078f+.024f,.022f),(3.064f,1.094f,j*.078f-.024f,j*.078f+.024f,.021f));
            bellows.Finish("Měch",rig.joint);
        }
        return rig;
    }
}
