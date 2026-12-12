using UnityEngine;
using static UnityEngine.Mathf;

public partial class District {
    // All face features are constructed on the same jaw, malar and brow surface.
    // Widths are half-extents in mm. +X is the wearer's right, +Z faces the viewer.
    readonly struct FaceCut {
        public readonly int skin,hair;
        public readonly float jaw,temple,cheek,nose,bridge,smile,age,brow;
        public FaceCut(int skin,int hair,float jaw,float temple,float cheek,float nose,float bridge,float smile,float age,float brow){
            this.skin=skin;this.hair=hair;this.jaw=jaw;this.temple=temple;this.cheek=cheek;
            this.nose=nose;this.bridge=bridge;this.smile=smile;this.age=age;this.brow=brow;
        }
    }
    static FaceCut PortraitCut(CastRole role)=>role switch {
        CastRole.Vojta =>new(0xc89068,0x593a29, 66,81,80,18,27, 4,.44f,-1),
        CastRole.Zanka =>new(0xdfa482,0x76361f, 54,80,81,15,20, 5,.14f, 4),
        CastRole.Jindra=>new(0xcf9471,0x968777, 77,88,91,21,26,-2,.80f,-2),
        CastRole.Patrik=>new(0xd8a17b,0x342622, 59,82,76,16,27,-4,.23f, 6),
        CastRole.Dagmar=>new(0xd5a181,0xbfb8ab, 54,79,76,15,25,-2,.82f, 3),
        CastRole.Vlasta=>new(0xd9a88a,0xb3a99a, 66,81,88,18,21, 5,1.0f, 4),
        CastRole.Barina=>new(0xd39978,0x513b33, 75,85,91,21,23, 8,.62f, 0),
        CastRole.Hradil=>new(0xc89372,0x9a8b7b, 75,85,83,18,26,-3,.64f,-3),
        _=>default
    };
    static int CastMix(int a,int b,float f){
        int Channel(int shift)=>RoundToInt(Lerp((a>>shift)&255,(b>>shift)&255,f));
        return Channel(16)<<16|Channel(8)<<8|Channel(0);
    }
    static void Detail(Forms b,int colour,Vector3 c,float x,float y,float z,int material=Skin){
        int sides=x>10?14:9,rows=x>10?8:5;
        b.CastGrid(material,sides,rows,(i,j)=>{
            float angle=i*(2*PI/sides),lat=PI*.997f*(j/(float)rows-.5f);
            return c+new Vector3(x*Sin(angle)*Cos(lat),y*Sin(lat),z*Cos(angle)*Cos(lat));
        },(_,_)=>colour,true);
    }
    static Transform PortraitHead(Figure f){
        var b=new Forms();
        var role=f.role;
        var cut=PortraitCut(role);
        int skin=cut.skin,hair=cut.hair;
        bool driver=role==CastRole.Vojta;
        bool stubble=driver||role==CastRole.Patrik;
        bool woman=role==CastRole.Zanka||role==CastRole.Dagmar||role==CastRole.Vlasta;
        int shadow=CastMix(skin,0x502827,.29f),lip=CastMix(skin,0x7d302c,woman?.55f:.4f);
        int brow=CastMix(hair,0x3c2722,woman?.38f:.61f);
        // Anatomical sections, chin to skull. Cheek and jaw radii vary separately.
        (float y,float r,float back,float front)[] rings={
            (-2,9,47,79),(2,26,17,95),(9,37,-4,102),(19,cut.jaw*.82f,-18,103),
            (28,cut.jaw,-35,99),(36,cut.jaw+2,-49,100),(46,cut.jaw+5,-66,104),
            (60,cut.jaw*.5f+cut.cheek*.5f,-82,103),(74,cut.cheek-4,-92,101),
            (87,cut.cheek,-98,102),(96,cut.cheek,-103,102),(106,cut.cheek-2,-105,100),
            (114,cut.temple-4,-107,100),(123,cut.temple-2,-106,104),(133,cut.temple,-103,105),
            (151,cut.temple,-99,101),(169,cut.temple-3,-94,94),(183,cut.temple-9,-87,85),
            (199,cut.temple-20,-74,72),(211,cut.temple-34,-60,56),(220,36,-44,37),(225,10,-16,11)
        };
        float Spot(float x,float y,float cx,float cy,float rx,float ry){
            float u=(x-cx)/rx,v=(y-cy)/ry,m=Clamp01(1-u*u-v*v);
            return m*m;
        }
        float Depth(float x,float y){
            float dx=Abs(x);
            int i=0;
            while(i<rings.Length-2&&rings[i+1].y<y)i++;
            var a=rings[i];var r=rings[i+1];
            float t=InverseLerp(a.y,r.y,y),u=x/Lerp(a.r,r.r,t);
            float front=Lerp(a.front,r.front,t),back=Lerp(a.back,r.back,t);
            float socket=Spot(dx,y,33,111,30,18);
            return (front+back)*.5f+(front-back)*.5f*Pow(Clamp01(1-u*u),.37f)
                +5*Spot(dx,y,46,87,28,21)-4.5f*socket+3*Spot(dx,y,32,125,34,14)
                +2*Spot(dx,y,15,51,30,22)-cut.age*3*Spot(dx,y,34,67,13,28);
        }
        const int sections=64;
        Vector3 Skull(int i,int j){
            float theta=i*(2*PI/sections),v=Cos(theta);
            var row=rings[j];
            float x=row.r*Sin(theta);
            float z=v>=0?Depth(x,row.y):.5f*(row.front+row.back+v*(row.front-row.back));
            return new(x,row.y,z);
        }
        int Tone(int i,int j){
            var p=Skull(i,j);
            float x=Abs(p.x),y=p.y;
            float dark=.07f+Spot(x,y,34,110,30,20)*.69f+cut.age*Spot(x,y,39,99,29,14)*.41f;
            int c=CastMix(skin,shadow,dark);
            c=CastMix(c,0xb95d44,Spot(x,y,45,79,38,25)*(role==CastRole.Barina?.34f:.12f));
            if(stubble){
                float beard=SmoothStep(0,1,InverseLerp(51+x*.54f,29+x*.5f,y));
                beard*=1-Spot(x,y,0,45,34,13);
                c=CastMix(c,0x544238,.78f*beard);
                c=CastMix(c,0x664a36,.52f*Spot(x,y,10,57,20,11));
            }
            return CastMix(c,shadow,InverseLerp(20,-3,y));
        }
        b.CastGrid(Skin,sections,rings.Length-1,Skull,Tone,true);
        Vector3 On(float x,float y,float dz=0)=>new(x,y,Depth(x,y)+dz);
        void Stroke(int c,float w,Vector3 a,Vector3 bend,Vector3 end,float r=.3f)=>
            b.Stroke(c,Skin,w,w*.69f,a,bend,end,r,r);
        for(int s=-1;s<=1;s+=2){
            float ear=s*(cut.temple+1);
            Detail(b,skin,new(ear,88,1),15,31,17);
            Detail(b,shadow,new(ear+9*s,90,8),7,18,9);
            Stroke(skin,4,new(ear,102,19),new(ear+s*10,112,20),new(ear+s*10,80,17));
            // Almond whites, recessed irises, upper lid, lower lid and socket crease.
            float Eye(float t)=>110+2*t+1.2f*Sin(t*PI)+cut.smile*.21f*t;
            Vector3 Lid(float t,float v){
                float x=(17+t*31)*s,y=Eye(t)+(v-.5f)*9*Sin(t*PI);
                return On(x,y,1.4f+Sin(t*PI));
            }
            b.CastGrid(Skin,10,2,(i,j)=>Lid(i*.1f,j*.5f),(_,_)=>0xdbc0a0,false,s<0);
            float gaze=s*32+(driver?2.1f:0);
            Detail(b,0x432d24,On(gaze,112,2.4f),4.8f,4.6f,1.55f);
            Detail(b,0x221f1c,On(gaze,112,3.8f),2.6f,2.9f,.85f);
            Detail(b,0xf5dfb8,On(gaze+1.55f,113.1f,4.37f),.95f,.95f,.5f);
            Stroke(0x482d25,1.8f,Lid(0,0),On(s*32,123,3.3f),Lid(1,1));
            Stroke(shadow,1.4f,Lid(.03f,0),On(s*30,104,4),Lid(1,.1f));
            Stroke(shadow,1.1f,On(s*19,118,2),On(s*34,127,3),On(s*52,115));
            float y=124+cut.brow+(s<0?2:0);
            if(driver&&s<0){
                Stroke(brow,4.2f,On(s*12,y,2),On(s*23,y+4,3),On(s*34,y+4,3),.75f);
                Stroke(brow,3.3f,On(s*38,y+3,3),On(s*50,y+5,2),On(s*60,y-3));
                Stroke(0xe4b68f,1.2f,On(s*33,y-3,2),On(s*36,y+2,3),On(s*39,y+11,1));
            }else Stroke(brow,woman?3.5f:5.2f,On(s*12,y,2),On(s*32,y+10,5),On(s*58,y-2,1));
            if(cut.age>.3f){
                Stroke(shadow,1,On(s*18,100),On(s*39,92,3),On(s*54,106,1));
                Stroke(shadow,1.2f,On(s*22,71,1),On(s*31,60,2),On(s*35,38,1));
                Stroke(shadow,.9f,On(s*48,106,1),On(s*54,103,2),On(s*60,100));
            }
        }
        // Continuous bridge and soft alae rather than a detached block.
        float[] noseY={66,70,75,80,88,103,117,129};
        float[] width={.38f,1,1,.85f,.73f,.67f,.8f,1};
        float[] projection={.08f,.52f,.94f,1,.85f,.57f,.34f,.01f};
        Vector3 Nose(int i,int j){
            float u=i/8f-1,x=u*width[j]*cut.nose;
            return On(x,noseY[j],projection[j]*cut.bridge*Pow(Clamp01(1-u*u),1.25f)-.15f);
        }
        b.CastGrid(Skin,16,7,Nose,(i,j)=>j<2?shadow:skin);
        for(int s=-1;s<=1;s+=2){
            Detail(b,skin,On(s*cut.nose*.66f,74,5),7.3f,5.3f,7.2f);
            Detail(b,0x774632,On(s*cut.nose*.55f,70.5f,10),4.1f,1.7f,1.8f);
        }
        float Mouth(float u)=>45+cut.smile*u*u+(driver?2.1f*u:0)+1.2f*Sin(Abs(u)*PI*2);
        b.CastGrid(Skin,20,4,(i,j)=>{
            float u=i/10f-1,t=j/4f;
            float y=Mouth(u)+(t-.56f)*(woman?14:11)*(1-u*u);
            return On(u*26,y,1+4*Sin(t*PI)*(1-u*u));
        },(i,j)=>j==2?0x652f23:j==1?CastMix(lip,skin,.3f):lip);
        if(driver){
            // Short directional bristles break up the lower jaw without a beard shell.
            for(int j=0;j<7;j++)for(int i=-12;i<=12;i++){
                float x=(i+.28f*Sin(j*9+i))*4.3f;
                float y=11+j*5.2f+Abs(x)*.6f+1.3f*Sin(i*13+j);
                if(Abs(x)>56||Spot(x,y,0,45,33,13)>.04f||y>38+.57f*Abs(x))continue;
                int c=CastMix(0x513627,skin,.27f+.14f*Sin(i+j*3));
                b.Stroke(c,Skin,.49f,.33f,On(x,y,.27f),On(x*.98f,y-1.6f,.55f),On(x*.97f,y-3.1f,.1f),.1f,.37f,default,2);
            }
            for(int i=-8;i<=8;i++){
                float x=i*2.7f,y=61-Abs(x)*.32f;
                Stroke(0x784c35,.57f,On(x,y,.47f),On(x*1.04f,y-2,.66f),On(x*1.08f,y-4,.44f));
            }
        }
        if(cut.age>.4f)for(int j=0;j<2;j++)
            Stroke(CastMix(skin,shadow,.65f),.93f,On(-29,142+j*7),On(0,145+j*7,4),On(30,143+j*7));
        PortraitHair(b,role,cut);
        var head=b.Finish("Head",f.chest);
        head.localPosition=new(0,.625f,driver?.046f:.029f);
        return head;
    }

    static void PortraitHair(Forms b,CastRole role,FaceCut cut){
        int hair=cut.hair;
        bool hero=role==CastRole.Vojta;
        float shortness=role==CastRole.Hradil?.26f:1;
        float recession=role==CastRole.Barina?20:0;
        // Hairline follows the temple, then rounds the crown toward an offset part.
        Vector3 Cap(int i,int j){
            float angle=i*(2*PI/88),u=Sin(angle),v=Cos(angle),t=j/12f;
            float start=Lerp(55,168+recession,SmoothStep(0,1,InverseLerp(-.06f,.81f,v)));
            start+=10*u*u+3*Sin(angle*5);
            float lat=Lerp((start-124)*.0098f,PI*.50f,t);
            float gain=3+shortness*(6+(2*Sin(7*angle+t*3)+1.2f*Sin(25*angle+5*t))*Sin(t*PI));
            if(role==CastRole.Hradil)gain+=1.2f*Sin(i*3.1f+j*4.6f);
            float rx=(cut.temple+6+gain)*Cos(lat);
            return new(u*rx+3*t,124+(106+gain)*Sin(lat),v*(115+gain)*Cos(lat)-2);
        }
        b.CastGrid(Cloth,88,12,Cap,(i,j)=>CastMix(hair,0x15141a,.28f*(1-j/12f)+.065f*Sin(i*1.8f+j*.83f)),true);
        if(hero){
            // Short split quiff, combed away from the little break in the left brow.
            for(int i=0;i<9;i++){
                float k=i/8f;
                int c=CastMix(hair,0xcca66e,i%3==0?.21f:.06f);
                Vector3 a=new(-48+k*16,171+k*45,74-84*k);
                Vector3 m=new(3,219+45*k,134-80*k);
                Vector3 end=new(71-k*23,154+37*k,44-86*k);
                b.Stroke(c,Cloth,15,12,a,m,end,.09f,.48f,Vector3.up,10);
                b.Stroke(CastMix(c,0xd7b878,.32f),Cloth,2.2f,2.4f,a+Vector3.up*6,m+Vector3.up*16,end,.1f,.13f,Vector3.up);
            }
            for(int s=-1;s<2;s+=2){
                b.Stroke(hair,Cloth,15,9,new(68*s,191,33),new(93*s,159,44),new(78*s,100,29),.25f,.54f,new(s,0,0));
                b.Stroke(0x74503a,Cloth,12,7,new(51*s,197,72),new(90*s,169,58),new(87*s,150,-23),.1f,.5f,new(s,0,0));
            }
            for(int j=0;j<4;j++){
                float x=26+j*11;
                b.Stroke(CastMix(hair,0xbf9661,j*.09f),Cloth,9,7,new(-54+j*2,171+j*9,75),new(2,217+9*j,132-6*j),new(x,159+j*8,85-j*8),.07f,.47f);
            }
            b.Stroke(0x8e5a36,Cloth,5,4,new(-42,188,82),new(-2,228,131),new(55,159,81),.05f,.4f);
        }
        if(role==CastRole.Jindra){
            // A soft ribbed cap pulled over his ears. Grey walrus moustache, no beard.
            b.CastGrid(Cloth,96,10,(i,j)=>{
                float angle=i*2*PI/96;
                float r=j<1?1:j<4?1.048f:j==4?1.02f:Cos((j-4)*PI/12);
                r+=j>0&&j<9?.011f*Cos(i*PI):0;
                float y=j<=4?j*13:52+96*Sin((j-4)*PI/12);
                return new Vector3(103*r*Sin(angle),128+y+8*Cos(angle),127*r*Cos(angle)-4);
            },(i,j)=>CastMix(j>4?0x344351:0x45535b,0x172b37,.16f*((i+1)%2)),true);
            for(int s=-1;s<=1;s+=2){
                b.Stroke(hair,Cloth,13,9,new(0,59,113),new(33*s,60,117),new(40*s,33,89),.37f,.55f);
                for(int i=0;i<10;i++){
                    int c=CastMix(0x6e5c4d,0xe2d6c3,(i*7%11)/10f);
                    b.Stroke(c,Cloth,3,2,new(i*2*s,65,112),new((i*3+9)*s,59,132-i),new((i*3+12)*s,43-i,119-i*2),.08f,.36f);
                }
            }
        }
        if(role==CastRole.Dagmar){
            // Smooth, flared bob. Front edges fall beside the jaw, clear of the lips.
            Vector3 Bob(int i,int j){
                float u=i/44f,t=j/11f;
                float angle=Lerp(.81f,2*PI-.81f,u),x=Sin(angle),z=Cos(angle);
                float r=99+17*Sin(t*PI)+4*Sin(angle*14+4*t)-37*t*t*t;
                return new(x*r+7*Sin(t*PI),18+195*t+9*Sin(3*angle+1),z*1.12f*r-7+16*(1-t));
            }
            b.CastGrid(Cloth,44,11,Bob,(i,j)=>CastMix(0x70635b,0xe4ddca,.39f+.32f*j/11+.14f*Sin(i*2.35f)),false);
            b.CastGrid(Cloth,44,11,Bob,(_,_)=>0x7d746a,false,true);
            for(int i=0;i<9;i++){
                float k=i/8f;
                int c=CastMix(0xa19586,0xe9e5d8,k);
                b.Stroke(c,Cloth,14,13,new(-37,214,56-70*k),new(87,235+23*k,146-96*k),
                    new(84+8*k,88+52*k,59-68*k),.1f,.59f,Vector3.forward,9);
                b.Stroke(c,Cloth,12,10,new(-28,215,56-61*k),new(-102,210,139-88*k),
                    new(-97,61+44*k,58-76*k),.11f,.4f,Vector3.forward,9);
            }
            for(int s=-1;s<=1;s+=2)Detail(b,0xe1c48b,new(83*s,63,23),6,9,6,Forms.Metal);
        }
        if(role==CastRole.Zanka||role==CastRole.Vlasta){
            bool up=role==CastRole.Zanka;
            if(up){
                Detail(b,hair,new(-8,238,-70),83,79,80,Cloth);
                // Sharp end tucked in, ochre pencil exposed above the right temple.
                b.Rod(new(.153f,.284f,.018f),new(-.078f,.215f,-.108f),.007f,0xe9a947,0,6);
                b.Rod(new(.153f,.284f,.018f),new(.172f,.29f,.028f),.007f,0xf2cc93,0,6,.16f);
            }
            // Short curls around the older face; swept up and loose around Žanka's temples.
            for(int k=0;k<3;k++)for(int i=0;i<13;i++){
                float angle=2*PI*(i+k*.41f)/13;
                float z=Cos(angle),x=Sin(angle),q=Sin(i*51+k*9);
                float r=79-k*12+q*10;
                float y=(up?128:91)+Max(0,z)*(up?50:71)+k*(up?37:30)+12*q;
                if(up&&k==2)y+=17;
                Vector3 p=new(x*r,y,z*(r+19)-(up?21*k:9));
                Vector3 n=new(x,0,z),side=new(z,0,-x);
                int c=CastMix(hair,up?0xc97139:0xe9dac6,.19f+.18f*q);
                b.Stroke(c,Cloth,17,17,p-side*26-Vector3.up*15,p+n*(18+9*q)+Vector3.up*(33+14*q),
                    p+side*22+Vector3.up*q*19,.35f,.48f,n);
                b.Stroke(CastMix(c,0x3c2a23,.25f),Cloth,9,9,p+side*19,p+n*18-Vector3.up*(18+13*q),
                    p-side*17+Vector3.up*12,.25f,.76f,n);
            }
            if(up)for(int s=-1;s<=1;s+=2){
                b.Stroke(hair,Cloth,6,5,new(s*57,182,86),new(102*s,154,84),new(74*s,118,66),.51f,.72f);
                b.Stroke(hair,Cloth,4,3,new(74*s,118,66),new(52*s,93,76),new(83*s,67,48));
            }
        }
        if(role==CastRole.Patrik||role==CastRole.Barina){
            bool young=role==CastRole.Patrik;
            for(int i=0;i<11;i++){
                float k=i/10f,q=Sin(32*i);
                int c=CastMix(hair,young?0x957151:0xa4927d,.12f+.12f*q);
                Vector3 a=new(70-k*12,163+k*26,53-k*94);
                Vector3 m=new(0,young?282+31*q:244+16*k,140-123*k);
                Vector3 e=new(-80+7*k,young?125+33*k+q*27:167+25*k,55-82*k);
                b.Stroke(c,Cloth,13,young?17:10,a,m,e,.08f,.62f,Vector3.up,10);
            }
            if(young){
                b.Stroke(hair,Cloth,9,8,new(44,190,69),new(12,200,140),new(-31,131,109));
                b.Stroke(hair,Cloth,7,5,new(38,185,69),new(38,190,121),new(16,144,99));
                b.Rod(new(.083f,.112f,-.061f),new(.098f,.195f,.009f),.005f,0xc88937,0,6);
                b.Rod(new(.098f,.195f,.009f),new(.101f,.21f,.02f),.005f,0xecdcb9,0,6,.12f);
            }
        }
        if(role==CastRole.Vlasta||role==CastRole.Patrik){
            bool round=role==CastRole.Vlasta;
            int rim=round?0x785333:0x1d1b1b;
            float radius=round?1.9f:3.6f;
            for(int s=-1;s<2;s+=2){
                Vector3 Point(float phase){
                    float Curve(float t)=>round?t:t*(1.46f-.46f*t*t);
                    float dx=Curve(Cos(2*PI*phase)),dy=Curve(Sin(2*PI*phase));
                    return new((36+27*dx)*s,(round?104:110)+dy*(round?22:19),115-dx*7);
                }
                for(int i=0;i<20;i++)b.Rod(Point(i/20f)*.001f,Point((i+1)/20f)*.001f,radius*.001f,rim,0,5);
                b.Stroke(rim,Cloth,radius,radius,Point(.04f),new(89*s,119,107),new(88*s,112,1),.7f,1,Vector3.up);
            }
            b.Stroke(rim,Cloth,radius,radius,new(-10,113,121),new(0,120,128),new(10,113,121),1,1);
        }
    }
}
