using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;

public partial class District {
    // Ambient rigs keep their original roots, dimensions and pose pivots. This
    // flag is only a counterfactual for matched images and performance checks.
    static readonly bool classicStreetPeople=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-civilianClassic")>=0;
    static bool NewStreetFigure(Figure f)=>f.outfit.Active&&!classicStreetPeople;

    readonly struct StreetFaceCut {
        public readonly float jaw,cheek,temple,chin,nose,bridge,eye,brow,mouth,smile,age,jowl;
        public StreetFaceCut(float jaw,float cheek,float temple,float chin,float nose,float bridge,
                float eye,float brow,float mouth,float smile,float age,float jowl){
            this.jaw=jaw;this.cheek=cheek;this.temple=temple;this.chin=chin;this.nose=nose;this.bridge=bridge;
            this.eye=eye;this.brow=brow;this.mouth=mouth;this.smile=smile;this.age=age;this.jowl=jowl;
        }
    }
    // Dimensions in mm; independent jaw, cheek, temples, eye shape and nose.
    static StreetFaceCut StreetFaceProfile(StreetCut cut)=>cut switch {
        StreetCut.Wrap       =>new(56,76,79, 10,15,20,  7.7f, 4,25, 4,.24f,1),
        StreetCut.Shopper    =>new(67,82,75,  1,18,22,  5.2f, 2,29, 1,.86f,6),
        StreetCut.Daypack    =>new(70,80,82,  7,20,18,  6.7f,-3,31,-1,.19f,3),
        StreetCut.Windbreaker=>new(53,78,76,  8,14,30,  5.9f,-1,26,-2,.34f,1),
        StreetCut.Peacoat    =>new(76,88,84,  9,23,27,  4.7f,-3,34,-1,.92f,8),
        StreetCut.Gilet      =>new(76,89,87,  2,23,16,  5.4f, 1,33, 5,.61f,9),
        StreetCut.Mac        =>new(54,81,80,  3,16,24,  7.6f, 3,27, 2,.37f,1),
        StreetCut.Headset    =>new(61,74,78,  8,17,17,  7.1f, 2,27, 1,.12f,2),
        _                    =>new(61,77,83, 13,16,29,  4.9f,-2,27,-4,.71f,3)
    };
    static Transform TailoredStreetFace(Figure f,int skin,int hair){
        var b=new Forms(true);var kit=f.outfit;var fit=StreetFaceProfile(kit.cut);
        bool beard=kit.cut==StreetCut.Gilet||kit.cut==StreetCut.Daypack&&kit.alternate;
        bool moustache=kit.cut==StreetCut.Peacoat;
        int umber=CastMix(skin,0x552f29,.61f),brow=CastMix(hair,0x352625,.66f);
        int lip=CastMix(skin,0x863d34,.51f),shade=CastMix(skin,0x673c32,.31f);
        (float y,float radius,float rear,float front)[] rings={
            (0,10,40,74),(7,fit.jaw*.59f,6,92+fit.chin),(19,fit.jaw*.83f,-21,94+fit.chin),
            (30,fit.jaw,-41,98+fit.chin*.54f),(44,fit.jaw+fit.jowl*.4f,-59,100),
            (59,Lerp(fit.jaw,fit.cheek,.64f),-78,99),(72,fit.cheek-1,-91,100),
            (81,fit.cheek,-99,99),(93,fit.cheek,-103,99),(104,fit.cheek-2,-105,98),
            (113,fit.temple-3,-106,99),(122,fit.temple-1,-107,102),
            (133,fit.temple,-105,104),(150,fit.temple,-103,101),
            (169,fit.temple-3,-96,94),(187,fit.temple-9,-88,82),
            (204,fit.temple-22,-72,67),(215,41,-56,50),(225,24,-33,31),(230,3,-4,7)
        };
        (float r,float tail,float face) Shape(float y){
            int k=0;while(k<rings.Length-2&&rings[k+1].y<y)k++;
            var a=rings[k];var z=rings[k+1];float t=InverseLerp(a.y,z.y,y);
            return (Lerp(a.radius,z.radius,t),Lerp(a.rear,z.rear,t),Lerp(a.front,z.front,t));
        }
        float Spot(float x,float y,float a,float c,float w,float h){
            float u=(x-a)/w,v=(y-c)/h,g=Max(0,1-u*u-v*v);return g*g;
        }
        float Eye(float x)=>108.5f+.09f*fit.brow*(Abs(x)-33)+(x<0?.35f:-.5f);
        float Mouth(float x)=>43+fit.smile*Pow(Abs(x)/fit.mouth,1.8f)+x*.018f;
        float Z(float x,float y){
            var (r,tail,face)=Shape(y);float u=Abs(x),t=Clamp01(1-x*x/(r*r));
            float centre=(tail+face)*.5f;
            float depth=centre+(face-centre)*Pow(t,.40f);
            float bulge=fit.bridge*Spot(u,y,0,81,fit.nose*.83f,24)
                +fit.bridge*.68f*Spot(u,y,0,99,fit.nose*.59f,36)
                +fit.bridge*.34f*Spot(u,y,fit.nose*.63f,74,fit.nose*.51f,10);
            return depth+bulge+(4+fit.jowl*.39f)*Spot(u,y,47,83,30,25)
                -(4+fit.age*2)*Spot(u,y-Eye(x),32,0,21,15)
                +(3+fit.age*3)*Spot(u,y,27,126+fit.brow*.5f,30,13)
                +(1+fit.jowl*.39f)*Spot(u,y,51,43,23,27)
                +3*Spot(u,y-Mouth(x),12,-2,24,9)
                -3*Spot(u,y-Mouth(x),fit.mouth,0,6,7)
                -fit.age*2.7f*Spot(u,y,fit.nose+8,58,8,18);
        }
        int Pigment(float x,float y){
            float u=Abs(x),eye=y-Eye(x),mouth=y-Mouth(x);
            int c=CastMix(skin,umber,.23f+fit.age*.21f*Spot(u,y,45,57,38,33)+.45f*Spot(u,eye,33,-7,26,10));
            c=CastMix(c,0xdf926f,.28f*Spot(u,y,49,85,34,25)+.21f*Spot(u,y,3,80,14,10));
            c=CastMix(c,shade,.24f*Spot(u,eye,35,3,27,17)+.51f*Spot(u,y,fit.nose*.66f,71,7,5));
            c=CastMix(c,lip,.72f*Spot(u,mouth,0,-1,fit.mouth+1,6));
            c=CastMix(c,0x583a26,.45f*Spot(u,y,8,31,24,4));
            if(beard)c=CastMix(c,hair,.76f*InverseLerp(45+u*.44f,14+u*.35f,y)*(1-.81f*Spot(u,y,1,42,fit.mouth+2,9)));
            if(y<16)c=CastMix(c,umber,.64f*InverseLerp(16,0,y));
            return c;
        }
        // Sample the profile, not a helmet primitive. Separate front spacing
        // from the back to put vertices over eyelids and nose without cast-tier cost.
        const int frontCols=16,rearCols=7;
        int Ring(int row)=>row<15?row:row==15?16:row==16?18:19;
        b.CastGrid(Skin,frontCols+rearCols,17,(i,j)=>{
            var r=rings[Ring(j)];float a=PI*(i-frontCols)/rearCols;
            float x=i<=frontCols?r.radius*(2*i/(float)frontCols-1):r.radius*Cos(a);
            return new(x,r.y,i<=frontCols?Z(x,r.y):Lerp((r.front+r.rear)*.5f,r.rear,Sin(a)));
        },(i,j)=>i>frontCols?shade:Pigment(rings[Ring(j)].radius*(2*i/(float)frontCols-1),rings[Ring(j)].y),true,resample:false);
        Vector3 On(float x,float y,float lift)=>new(x,y,Z(x,y)+lift);
        for(int s=-1;s<=1;s+=2){
            float side=s;
            // Low, tucked ear, not the large spheres used on early extras.
            b.Orb(side*(fit.cheek+1)*.001f,.099f,.009f,.0098f,.0235f,.014f,shade,Skin,0,7,4);
            b.Stroke(CastMix(skin,umber,.4f),Skin,1.6f,1.4f,
                new(side*(fit.cheek+7),115,17),new(side*(fit.cheek+10),102,20),new(side*(fit.cheek+5),91,17),.28f,.47f,new(side,0,.4f),3);
            if(kit.cut is StreetCut.Shopper or StreetCut.Mac)
                b.Orb(side*(fit.cheek+7)*.001f,.080f,.016f,.0045f,.0048f,.004f,0xcdab69,Metal,0,6,3);
            const int eyeSteps=8;
            b.CastGrid(Skin,eyeSteps,3,(i,j)=>{
                float t=i/(float)eyeSteps,x=side*(17+30*t);
                float lid=Pow(Max(0,Sin(PI*t)),.77f);
                return On(x,Eye(x)+(j/3f-.50f)*fit.eye*lid+Sin(PI*t*2)*.66f,1.7f+1.9f*lid);
            },(i,j)=>{
                float dist=Abs(i-4+(kit.alternate?.46f:-.46f));
                return j==3||i==0||i==eyeSteps?CastMix(umber,0x2a211d,.44f):
                    j==0?CastMix(umber,skin,.29f):dist<1.6f?0x2c302a:CastMix(skin,0xd3c6a9,.76f);
            },false,s<0,resample:false);
            b.Stroke(brow,Skin,2.4f+fit.age*.8f,1.6f,
                On(side*15,122+fit.brow,1.25f),On(side*35,130+fit.brow,1.85f),On(side*53,122+fit.brow*.71f,1.9f),.18f,.67f,segments:4);
            b.Stroke(umber,Skin,1.10f,1.28f,
                On(side*fit.nose*.39f,71,1.2f),On(side*fit.nose*.63f,75,1.6f),On(side*fit.nose*.91f,71,.9f),.41f,.35f,segments:4);
            if(fit.age>.65f)b.Stroke(CastMix(skin,umber,.57f),Skin,1.02f,.74f,
                On(side*21,100,.9f),On(side*36,94,1.8f),On(side*51,101,1.8f),.27f,.32f,segments:4);
            if(moustache)b.Stroke(CastMix(hair,0x8e8476,.26f),Cloth,5.8f,3.8f,
                On(side*2,55,2.6f),On(side*15,56,4.2f),On(side*29,50,2.7f),.24f,.72f,segments:5);
        }
        b.CastGrid(Skin,12,1,(i,j)=>{
            float v=2*i/12f-1,x=v*fit.mouth;
            return On(x,Mouth(x)+(j-.54f)*2.1f*Max(.14f,1-v*v),1.7f+Abs(v)*1.58f);
        },(_,j)=>j==1?CastMix(lip,0x432820,.68f):lip,resample:false);
        StreetGroom(b,kit,hair,Shape,Z);
        var head=b.Finish("Head",f.chest);head.localPosition=new(0,.625f,.029f);return head;
    }

    static void StreetGroom(Forms b,Walkwear kit,int hair,
            System.Func<float,(float r,float tail,float face)> shape,System.Func<float,float,float> depth){
        var cut=kit.cut;
        int litHair=CastMix(hair,0xbb946e,.23f),dark=CastMix(hair,0x211c20,.31f);
        bool caps=cut is StreetCut.Wrap or StreetCut.Daypack or StreetCut.Windbreaker or StreetCut.Peacoat;
        bool knot=cut==StreetCut.Mac, curls=cut==StreetCut.Headset, bob=cut==StreetCut.Shopper;
        float mass=caps?3.7f:curls?12:bob?8:knot?4.7f:cut==StreetCut.Gilet?4.1f:5.7f;
        int columns=caps?12:18,rows=caps?4:6;
        b.CastGrid(Cloth,columns,rows,(i,j)=>{
            float angle=i*2*PI/columns,u=Sin(angle),v=Cos(angle),t=j/(float)rows;
            float front=caps?150:cut==StreetCut.Blazer?171:cut==StreetCut.Gilet?166:bob?168:162;
            float back=bob?45:knot?69:curls?77:cut==StreetCut.Gilet?110:88;
            float fringe=Lerp(back,front,SmoothStep(0,1,InverseLerp(-.28f,.72f,v)));
            if(!caps)fringe+=(bob?9:cut==StreetCut.Gilet?2:5)*Sin(angle*2.35f)+3*Sin(angle*5);
            float y=Lerp(fringe,230,t);
            var (radius,rear,tip)=shape(y);float x=radius*u;
            float z=v>=0?depth(x,y):Lerp((tip+rear)*.5f,rear,-v);
            float volume=mass+Sin(t*PI)*Sin(angle*(curls?7:4)+t*7)*mass*.19f;
            // Follow the same scalp sections as the head. This avoids skin
            // breaking through a close-cropped crown or receding hairline.
            return new(x+u*volume*(1-t*.84f),y+mass*(.22f+.78f*t),z+v*volume*(1-t*.84f));
        },(i,j)=>CastMix(j==0?dark:hair,litHair,.12f+.33f*Pow(.5f+.5f*Cos(i*2.91f+j*.52f),3)),true,resample:false);
        void Lock(int colour,float width,Vector3 start,Vector3 mid,Vector3 end,Vector3 normal=default)=>
            b.Stroke(colour,Cloth,width,width*.74f,start,mid,end,.14f,.46f,normal,4);
        if(bob){
            // Silver bob tucks behind one cheek, with a higher left part.
            for(int s=-1;s<=1;s+=2)for(int i=0;i<3;i++)
                Lock(CastMix(hair,litHair,.3f+.08f*i),9.2f,new(s*(24+8*i),223-i*4,79-i*13),
                    new(s*(95+i),161,92-i*10),new(s*(85-i*4),50+i*9,19-i*19),new(s,.2f,.6f));
        }else if(knot){
            int ribbon=kit.alternate?0xa35f46:0x9b7856;
            b.Orb(0,.208f,-.120f,.046f,.047f,.048f,dark,Cloth,0,9,6);
            for(int i=0;i<4;i++){
                float r=i*2.39996f;
                Lock(CastMix(hair,litHair,.21f+i*.096f),6.4f,new(Sin(r)*19,197,-112),
                    new(Sin(r)*42,225+Cos(r)*21,-154),new(Cos(r)*18,185,-150),new(0,.3f,-1));
            }
            b.Loft(ribbon,Cloth,(.199f,.032f,-.150f,-.089f,.028f),(.211f,.037f,-.158f,-.082f,.032f));
            Lock(litHair,5.5f,new(38,217,58),new(94,159,79),new(79,96,39));
        }else if(curls){
            for(int i=0;i<7;i++){
                float a=i*2.399963f,r=35+13*Sin(i*1.76f);
                Lock(CastMix(hair,litHair,.15f+.31f*Pow(Sin(a),2)),8.7f,
                    new(Sin(a)*r,211,Cos(a)*r+67),new(Sin(a+.38f)*(r+23),251+5*Sin(a),Cos(a+.59f)*(r+13)+72),
                    new(Sin(a+.7f)*(r+18),222+9*Cos(a),Cos(a+.56f)*r+53));
            }
        }else if(!caps&&cut!=StreetCut.Gilet){
            for(int i=0;i<4;i++)
                Lock(CastMix(hair,litHair,.28f+.087f*i),7.2f,new(-55+i*6,181+i*6,94-i*7),
                    new(-37+i*15,231+i*.8f,109-i*14),new(69-i*7,202+i*3,40-i*19));
        }
        if(cut is StreetCut.Wrap or StreetCut.Daypack){
            int knit=cut==StreetCut.Wrap?(kit.alternate?0x573a3d:0x415159):kit.trim;
            int brim=CastMix(knit,0xd4c0a3,.17f);
            float r=(shape(150).r+21)*.001f;
            b.Loft(knit,Cloth,(.145f,r,-.119f,.123f,.097f),(.183f,r+.004f,-.128f,.131f,.101f),
                (.227f,r-.012f,-.116f,.119f,.087f),(.265f,r-.04f,-.081f,.077f,.058f),(.281f,.027f,-.045f,.017f,.027f));
            b.Loft(brim,Cloth,(.127f,r+.004f,-.126f,.130f,.11f),(.146f,r+.008f,-.134f,.136f,.111f),(.167f,r+.002f,-.128f,.131f,.108f));
            if(cut==StreetCut.Wrap)Lock(hair,16,new(54,120,-78),new(78,42,-126),new(39,-44,-156),new(.38f,0,-1));
            else b.Piece(CastMix(knit,0xb99770,.60f),Cloth,new(-24,139,140),new(10,140,141),new(-24,155,140),new(10,155,141));
        }else if(cut is StreetCut.Peacoat or StreetCut.Windbreaker){
            bool flat=cut==StreetCut.Peacoat;
            int cap=flat?0x665342:kit.alternate?0x3c545d:0x3a384b;
            b.Loft(cap,Cloth,(.143f,.111f,-.122f,.125f,.099f),(.184f,flat?.128f:.116f,-.132f,flat?.152f:.138f,.105f),
                (.219f,flat?.111f:.104f,-.119f,.135f,.098f),(.247f,.067f,-.097f,.089f,.066f),(.258f,.033f,-.043f,.054f,.034f));
            b.Loft(CastMix(cap,0x181b24,.23f),Cloth,(.142f,.092f,.066f,flat?.19f:.231f,.050f),
                (.153f,.098f,.061f,flat?.188f:.228f,.057f),(.165f,.095f,.06f,flat?.174f:.211f,.056f));
        }
        if(cut==StreetCut.Headset){
            int crown=kit.alternate?0x9d6949:0x5b7a7a;
            for(int s=-1;s<=1;s+=2){
                Lock(crown,8.5f,new(0,272,5),new(115*s,257,4),new(100*s,115,8),Vector3.forward);
                b.Orb(s*.092f,.102f,.011f,.027f,.049f,.043f,ink,Cloth,0,8,5);
                b.Orb(s*.112f,.102f,.009f,.017f,.045f,.038f,crown,Cloth,0,8,4);
            }
        }
        if(cut==StreetCut.Blazer){
            // Two rounded acetate frames and one bridge; no opaque lenses.
            int rim=kit.alternate?0x44422e:0x342c28;
            for(int s=-1;s<=1;s+=2){
                b.CastGrid(Cloth,12,4,(i,j)=>{
                    float a=i*PI/6,t=j*PI*.5f,u=Cos(a),v=Sin(a),thick=Cos(t)*2;
                    return new(s*(34+25*u+thick*u),109+14*v+thick*v,121-6*u+2*Sin(t));
                },(_,_)=>rim,true,s<0,resample:false);
                Lock(rim,2.3f,new(58*s,111,113),new(88*s,111,65),new(83*s,102,7));
            }
            Lock(rim,2.1f,new(-11,110,123),new(0,117,127),new(11,110,123));
        }
    }
}
