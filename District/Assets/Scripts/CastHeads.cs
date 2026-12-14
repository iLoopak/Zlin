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
        CastRole.Zanka =>new(0xcf926d,0x5e2d20, 54,80,81,15,20, 5,.14f, 4),
        CastRole.Jindra=>new(0xcf9471,0x968777, 77,88,91,21,26,-2,.80f,-2),
        CastRole.Patrik=>new(0xd8a17b,0x342622, 59,82,76,16,27,-4,.23f, 6),
        CastRole.Dagmar=>new(0xc18a6b,0xb8ac9b, 54,79,76,15,25,-2,.82f, 3),
        CastRole.Vlasta=>new(0xcc9975,0xa09283, 66,81,88,18,21, 5,1.0f, 4),
        CastRole.Barina=>new(0xc28564,0x48352e, 75,85,91,21,23, 8,.62f, 0),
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
    static readonly bool dagmarOriginal=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-dagmar-original")>=0;
    static readonly Forms.ZankaPortrait[] dagmarHeads=new Forms.ZankaPortrait[2];
    static readonly bool[] lookedForDagmar=new bool[2];
    static Forms.ZankaPortrait DagmarHead(bool street){
        if(dagmarOriginal)return null;
        int tier=street?0:1;
        if(!lookedForDagmar[tier]){
            lookedForDagmar[tier]=true;
            dagmarHeads[tier]=Forms.ZankaPortrait.Read(street?"DagmarPortraitStreet":"DagmarPortrait",headOnly:true);
        }
        return dagmarHeads[tier];
    }

    static Transform PortraitHead(Figure f){
        var b=new Forms(f.streetCast);
        var role=f.role;
        var cut=PortraitCut(role);
        int skin=cut.skin,hair=cut.hair;
        bool stubble=role==CastRole.Patrik;
        bool woman=role==CastRole.Zanka||role==CastRole.Dagmar||role==CastRole.Vlasta;
        int shadow=CastMix(skin,0x502827,.29f),lip=CastMix(skin,0x7d302c,woman?.55f:.4f);
        int brow=CastMix(hair,0x3c2722,woman?.38f:.61f);
        // Anatomical sections, chin to skull. Cheek and jaw radii vary separately.
        (float y,float r,float back,float front)[] rings={
            (-2,9,47,79),(2,cut.jaw*.43f,17,95),(9,cut.jaw*.65f,-4,102),
            (19,cut.jaw*.84f,-18,103),
            (28,cut.jaw*.95f,-35,99),(36,cut.jaw,-49,100),(46,cut.jaw+2,-66,104),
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
        bool broad=role==CastRole.Barina||role==CastRole.Jindra;
        bool narrowed=role==CastRole.Hradil||role==CastRole.Jindra;
        // Width of the mouth, horizontal gaze in mm, vertical cant of the eyes.
        // Patrik watches the exit, Vlasta looks up, Bařina squints when he grins.
        (float span,float glance,float up,float arch)=role switch {
            CastRole.Zanka=>(28,-4,1, 4.1f), CastRole.Dagmar=>(26,1,-1, 3f),
            CastRole.Vlasta=>(29,-3,1, 2f), CastRole.Patrik=>(24,3,0,-1f),
            CastRole.Barina=>(35,-1,0,1.3f), CastRole.Jindra=>(32,4,-1,0),
            _=>(29,0,0,-2.5f)
        };
        float Noise(float x,float y)=>Sin(47.06f*x+27.1f*y+19*Sin(x*y+12.47f));
        float Eye(float x)=>110+arch*(Abs(x)-32)/31f+(x<0?-.75f:.55f);
        float Mouth(float x){
            float u=x/span;
            return 44+cut.smile*u*u*.9f+.89f*Sin(Abs(u)*PI*2)+(role==CastRole.Zanka?3f:1)*u;
        }
        float Fold(float dx,float y)=>dx-cut.nose-1-(72-y)*.57f+.008f*(56-y)*(56-y);
        float Wing(float x,float y)=>Spot(x,y,cut.nose*.66f,74,cut.nose*.52f,8.5f);
        float Bridge(float x,float y){
            float h=InverseLerp(65,79,y);
            float fall=InverseLerp(132,78,y);
            float radius=cut.nose*(.88f+.05f*Sin(y*.25f));
            float shape=Clamp01(1-x*x/(radius*radius));
            return cut.bridge*(h*h*(3-2*h))*fall*shape*shape+11*Wing(x,y);
        }
        float Depth(float x,float y){
            float dx=Abs(x),dy=y-Eye(x),dm=y-Mouth(x);
            int i=0;
            while(i<rings.Length-2&&rings[i+1].y<y)i++;
            var a=rings[i];var r=rings[i+1];
            float t=InverseLerp(a.y,r.y,y),u=x/Lerp(a.r,r.r,t);
            float front=Lerp(a.front,r.front,t),back=Lerp(a.back,r.back,t);
            float z=(front+back)*.5f+(front-back)*.5f*Pow(Clamp01(1-u*u),.39f);
            // Radix, malar shelf, orbital cavity, lips, mouth corners, chin and jowl
            // are displaced from one continuous surface, not overlapping masks.
            z+=Bridge(dx,y)+3.6f*Spot(dx,y,5,85,12,22)
                -1.7f*Spot(dx,y,cut.nose*.59f,70.5f,6,3)
                +4*Spot(dx,y,7,118,10,19)
                +(narrowed?6:3)*Spot(dx,y,27,125+cut.brow,35,13)
                -(woman?5:7)*Spot(dx,dy,32,1,25,15)
                +(broad?8:4)*Spot(dx,y,46,87,29,22)
                -(broad?-9:role==CastRole.Patrik?7:3)*Spot(dx,y,50,59,19,32)
                +3*Spot(dx,y,13,51,31,23)
                +2.7f*Spot(dx,dm,7,3,27,6)+4.4f*Spot(dx,dm,5,-3.3f,27,6)
                -1.1f*Spot(dx,dm,17,0,26,2)-2.5f*Spot(dx,dm,span,0,6,7)
                -1.4f*Spot(dx,y,5,30,22,6)
                +2*Spot(dx,y,8,17,30,7)
                -(cut.age*2.7f+.27f)*Spot(Fold(dx,y),y,0,55,4,22)
                +(cut.age*2.8f+.67f)*Spot(Fold(dx,y),y,5,61,7,21)
                +cut.age*2.75f*Spot(dx,dy,35,-8,24,7);
            if(role==CastRole.Barina)z+=6*Spot(dx,y,37,43,32,29)+3*Spot(dx,y,8,63,38,47);
            if(role==CastRole.Jindra)z+=4*Spot(dx,y,40,33,26,21);
            return z;
        }
        int Tone(float x,float y){
            float dx=Abs(x),dy=y-Eye(x),dm=y-Mouth(x),noise=Noise(x,y);
            float lid=Sin((dx-17)*.098f);
            float dark=.1f+Spot(dx,dy,32,3,32,20)*.4f+cut.age*Spot(dx,dy,39,-10,29,15)*.36f;
            int c=CastMix(skin,0x56352e,dark+noise*.071f+.048f*Sin(x*.51f+y*.78f));
            c=CastMix(c,0xbf604b,Spot(dx,y,45,79,38,25)*(broad?.49f:.3f)+.38f*Spot(dx,y,4,77,18,8));
            c=CastMix(c,0xf1ba86,.17f*Spot(dx,y,51,91,23,9)+.23f*Spot(dx,y,3,95,5,22));
            c=CastMix(c,0x50291d,.76f*Spot(dx,dy,32,6,26,13)+.36f*Spot(dx,dy,32,-4,26,7)
                +.26f*Spot(dx,y,14,92,7,28)+(.13f+cut.age*.29f)*Spot(Fold(dx,y),y,0,55,4,21)
                +.75f*Spot(dx,y,cut.nose*.59f,70.5f,6,3.8f));
            c=CastMix(c,0x613021,.43f*Spot(dx,dy-lid*5,31,5,23,2.4f)
                +cut.age*.48f*Spot(dx,dy+lid*7,33,-5,24,2.5f)
                +cut.age*.66f*Spot(dx,y,5+.26f*(y-129),131,2,11));
            if(stubble||role==CastRole.Hradil){
                float beard=SmoothStep(0,1,InverseLerp(39+dx*.53f,19+dx*.52f,y));
                beard*=1-Spot(dx,y,0,45,34,13);
                c=CastMix(c,0x3e3029,(stubble?.49f:.25f)*beard*(1+.33f*noise));
                c=CastMix(c,0x664a36,(stubble?.42f:.15f)*Spot(dx,y,11,57,20,11));
            }
            float width=Max(0,1-(dx*dx)/(span*span));
            float height=(woman?9:7)*width+.001f;
            c=CastMix(c,dm<0?lip:CastMix(lip,0x742f2a,.59f),Clamp01(1-Abs(dm+.9f)/height));
            c=CastMix(c,0x37211d,Spot(dx,dm,span-.5f,0,6,4)*.69f+.73f*Spot(dx,y,8,30,19,5));
            return CastMix(c,0x442d28,.7f*InverseLerp(19,-3,y));
        }
        // Keep the density where the expression is, not under hat and hair.
        int face=b.StreetCast?48:96,rear=b.StreetCast?12:18,rows=b.StreetCast?43:83;
        var p=new Vector3[face+rear,rows+1];
        for(int j=0;j<=rows;j++){
            float row=j*83f/rows;
            float y=row<=70?-2+row*2.2f:152+(row-70)*73f/13;
            int k=0;
            while(k<rings.Length-2&&rings[k+1].y<y)k++;
            var a=rings[k];var r=rings[k+1];float t=InverseLerp(a.y,r.y,y);
            float radius=Lerp(a.r,r.r,t);
            float front=Lerp(a.front,r.front,t),back=Lerp(a.back,r.back,t);
            for(int i=0;i<face+rear;i++){
                float angle=(i-face)*PI/rear;
                float x=i<=face?radius*(2*i/(float)face-1):radius*Cos(angle);
                float z=i<=face?Depth(x,y):.5f*(front+back-Sin(angle)*(front-back));
                p[i,j]=new(x,y,z);
            }
        }
        b.CastGrid(Skin,face+rear,rows,(i,j)=>p[i,j],
            (i,j)=>i>face?shadow:Tone(p[i,j].x,p[i,j].y),true,resample:false);
        Vector3 On(float x,float y,float dz=0)=>new(x,y,Depth(x,y)+dz);
        void Stroke(int c,float w,Vector3 a,Vector3 bend,Vector3 end,float r=.3f)=>
            b.Stroke(c,Skin,w,w*.69f,a,bend,end,r,r);
        for(int s=-1;s<=1;s+=2){
            Vojta.Ear(b,s,cut.cheek-77,skin);
            float opening=narrowed?6.6f:role==CastRole.Barina?6.8f:role==CastRole.Patrik?10:8.7f;
            Vector3 Lid(int i,int j){
                float t=i/28f,v=j/10f,x=s*(16+32*t);
                float f=Pow(Max(0,Sin(PI*t)),.77f);
                return On(x,Eye(x)+(v-.48f)*opening*f+.63f*Sin(PI*t*2),
                    1.53f+1.12f*Sin(PI*v)*f);
            }
            int Iris(int i,int j){
                var pt=Lid(i,j);
                float x=pt.x-s*32-glance,y=pt.y-Eye(pt.x)-up;
                float d=x*x+y*y;
                int iris=role==CastRole.Zanka?0x67673e:role==CastRole.Hradil?0x485864:0x604535;
                int c=d>38?0xb89c7f:d>27?0x272326:d>8?iris:0x161415;
                if(j>=9||i==0||i==28)c=0x291913;
                if(j==0)c=0x733a30;
                if(Abs(x-1.6f)<.91f&&Abs(y-1.66f)<.97f)c=0xffecc9;
                return CastMix(c,0x36211c,.5f*InverseLerp(6,10,j));
            }
            b.CastGrid(Skin,28,10,Lid,Iris,false,s<0);
            for(int edge=0;edge<2;edge++){
                bool upper=edge==1;
                b.CastGrid(Skin,28,4,(i,j)=>{
                    var a=Lid(i,edge*10);float f=Sin(PI*i/28);
                    return On(a.x,a.y+(upper?1:-1)*1.25f*j*f,1.43f-.35f*j+1.68f*Sin(PI*j/4)*f);
                },(i,j)=>CastMix(upper?0x2a1812:0x62372c,shadow,j*.24f),false,upper?s<0:s>0);
            }
            b.CastGrid(Skin,29,4,(i,j)=>{
                float u=i/29f,v=j*.25f;
                float inner=role==CastRole.Patrik?7:narrowed?-4:0;
                float y=121+cut.brow+inner*(1-u)+6*Sin(PI*u)+(s<0?1:0)+.76f*Noise(i,j);
                return On(s*(10+49*u),y+(v-.47f)*(woman?6:10)*(1-.59f*u),.73f+1.4f*Sin(v*PI));
            },(i,j)=>CastMix(brow,shadow,.18f+.15f*Noise(i,j)+(j==4||j==0?.21f:0)),false,s<0);
            int hollow=CastMix(shadow,0x44251b,.54f);
            if(!b.StreetCast&&cut.age>.3f){
                Stroke(shadow,.86f,On(s*17,101,.62f),On(s*40,90,3),On(s*53,105,.27f));
                for(int k=0;k<3;k++)Stroke(hollow,.45f,On(s*46,109+k*2,.36f),
                    On(s*52,108+k*2,1.6f),On(s*59,103+k*4,.5f));
            }
            Stroke(0x48251e,1.35f,On(s*cut.nose*.3f,70.3f,1),
                On(s*cut.nose*.61f,74,1.8f),On(s*cut.nose*.87f,70.4f,.42f));
        }
        if(!b.StreetCast&&role==CastRole.Zanka)for(int j=0;j<90;j++){
            float x=Noise(j,5)*58,y=85+Noise(j,13)*10;
            if(Abs(x)<14||Abs(x)>53)continue;
            float radius=.51f+.49f*Noise(j,19);
            Detail(b,0x925434,On(x,y,.27f),radius,radius,.52f);
        }
        b.CastGrid(Skin,40,3,(i,j)=>{
            float u=i/20f-1,x=u*span;
            return On(x,Mouth(x)+(j-1)*.86f,.34f);
        },(i,j)=>j==0?lip:j==3?0x703931:0x39211b);
        if(!b.StreetCast&&cut.age>.4f)for(int j=0;j<3;j++)
            b.CastGrid(Skin,32,1,(i,k)=>{
                float x=(i-16)*2.1f;
                return On(x,137+6*j+Sin(.24f*x+j)*.62f+k*.64f+x*x*.002f,.22f);
            },(i,k)=>CastMix(skin,0x733d2f,.42f*Sin(PI*i/32)));
        PortraitHair(b,role,cut);
        (float pitch,float tilt)=role switch {
            CastRole.Zanka=>(-2,-5), CastRole.Jindra=>(-4,4),
            CastRole.Patrik=>(2,-4),CastRole.Dagmar=>(-9,-3),
            CastRole.Vlasta=>(-5,5),CastRole.Barina=>(1,2),_=>(-3,0)
        };
        b.Gaze(pitch,tilt);
        var head=b.Finish("Head",f.chest);
        head.localPosition=new(0,broad?.604f:.616f,broad?.052f:.041f);
        return head;
    }

    static void PortraitHair(Forms b,CastRole role,FaceCut cut){
        int hair=cut.hair;
        // Tangential wisps break up the hairline. Keep room for the curl halo
        // and for the front panels of Dagmar's bob; no stock helmet beneath.
        bool curls=role==CastRole.Zanka||role==CastRole.Vlasta;
        bool close=role==CastRole.Hradil;
        bool bob=role==CastRole.Dagmar;
        bool young=role==CastRole.Patrik;
        bool part=role==CastRole.Barina;
        float Noise(float x)=>Sin(31.834f*x+Sin(x*231.714f)*8.6789f);
        Vector3 Hair(float angle,float t,float raise=0){
            float u=Sin(angle),v=Cos(angle);
            float fringe=close?167:part?184:bob?184:161;
            float start=Lerp(62,fringe,SmoothStep(0,1,InverseLerp(-.18f,.76f,v)));
            start+=11*u*u+3*Sin(angle*5);
            if(part)start+=12*Sin(2*angle)+6*Cos(6*angle);
            if(close)start+=9*Sin(7*angle)*u;
            float lat=Lerp((start-124)*.0098f,PI*.50f,t);
            float wave=(2*Sin(7*angle+t*3)+1.2f*Sin(25*angle+5*t))*Sin(t*PI);
            float gain=(close?2:part?4:8)+wave+raise;
            float rx=(cut.temple+5+gain)*Cos(lat);
            return new(u*rx+3*t,124+(106+gain)*Sin(lat),v*(114+gain)*Cos(lat)-2);
        }
        b.CastGrid(Cloth,96,12,(i,j)=>Hair(i*PI/48,j/12f,close?1.3f*Noise(i*13+j):0),
            (i,j)=>CastMix(hair,0x211d21,.35f*(1-j/12f)+.127f*Noise(i*16+j)),true);
        // A stroke carries its own highlight; width is reduced before the tip.
        void Tuft(int c,float w,Vector3 start,Vector3 bend,Vector3 end,Vector3 n,int highlight){
            b.Stroke(c,Cloth,w,.71f*w,start,bend,end,.08f,.51f,n,8);
            if(b.StreetCast)return;
            float d=Max(.5f,w*.7f);
            b.Stroke(CastMix(c,highlight,.32f),Cloth,.22f*w,.1f*w,start,bend+n*d,end+n*.39f,.04f,.4f,n,7);
        }
        // Buzz-cut grain can be represented by the skull pigment in the
        // street tier. Keep rolls, heavy curls and the silhouette of the part.
        if((close&&!b.StreetCast)||part||young){
            int count=close?98:67;
            for(int i=0;i<count;i+=b.StreetCast?2:1){
                float a=i*2*PI/count,q=Noise(i),v=Noise(i+12),k=.53f+.19f*q;
                Vector3 n=new(Sin(a),.3f,Cos(a));
                var end=Hair(a,0,1.3f)-Vector3.up*(3.4f+4.4f*q);
                if(close){
                    // Hradil: a rough steel-grey crop, temples shaved closer.
                    for(int h=0;h<3;h++){
                        float f=(h+.21f*v)*.23f;
                        b.Stroke(CastMix(0x6a594b,0xbba888,.46f+.42f*Noise(h*19+i)),Cloth,2.3f,1.21f,
                            Hair(a,f,-2),Hair(a+.016f,f+.08f,5+2*q),Hair(a+.03f,f+.16f,1+3*v),
                            .05f,.61f,n,4);
                    }
                    if(Cos(a)>.28f)
                        b.Stroke(0x887662,Cloth,2.3f,1.22f,Hair(a,.1f,-1),Hair(a+.013f,.04f,4),end,.05f,.5f,n,4);
                    continue;
                }
                int tint=CastMix(hair,young?0x8e694e:0xc0ad9c,.16f+.15f*v);
                if(part&&Cos(a)<.33f)tint=CastMix(tint,0xc0ad9c,.22f*InverseLerp(.2f,.96f,Abs(Sin(a))));
                if(!part||Cos(a)<.67f)
                    Tuft(tint,4.6f+q*2,Hair(a-.22f,k,-2),Hair(a-.16f,k*.5f,14+q*5),end,n,0xc18a58);
            }
            if(young){
                // Patrik: tousled quiff, one tired cowlick across the spectacles.
                for(int i=0;i<38;i+=b.StreetCast?2:1){
                    float q=Noise(i+3),v=Noise(i+17),u=i/37f;
                    Vector3 a=new(48+24*q,181+19*v,55-u*104);
                    Vector3 c=new(13+57*v,241+41*q,144-109*u);
                    Vector3 tip=new(-46+21*q,144+54*u+12*v,83-96*u);
                    Tuft(CastMix(hair,0x8f6954,.22f+.19f*q),7+3*v,a,c,tip,new(0,1,.8f),0xba8454);
                }
                if(!b.StreetCast)for(int i=0;i<15;i++){
                    float u=i/14f,q=Noise(i*3),v=Noise(i+5);
                    Tuft(hair,2.76f+1.25f*v,new(49+19*q,194,61),new(30-58*u,191+38*q,145),
                        new(31-72*u+17*v,138+9*q+5*u,100),new(0,.1f,1),0x926b4a);
                }
                b.Rod(new(.083f,.102f,-.042f),new(.098f,.178f,.058f),.005f,0xc88937,0,6);
                b.Rod(new(.098f,.178f,.058f),new(.101f,.192f,.075f),.005f,0xecdcb9,0,6,.12f);
            }
            if(part){
                // Bařina: swept back from a receding temple, silver sideburns.
                for(int i=0;i<24;i+=b.StreetCast?2:1){
                    float u=i/23f,q=Noise(i+23);
                    Tuft(CastMix(hair,0xbb865b,.16f+.14f*q),6.1f+q*2.7f,new(-53,176+19*u,61-81*u),
                        new(12,265+25*u+8*q,136-121*u),new(88,113+52*u,39-86*u),new(0,.85f,.55f),0xc78865);
                }
            }
        }
        if(role==CastRole.Jindra){
            // A rolled ribbed band and an offset, slightly collapsed crown.
            b.CastGrid(Cloth,128,20,(i,j)=>{
                float angle=i*2*PI/128;
                float r=j<1?1:j<7?1.047f:j==7?1.02f:Cos((j-7)*PI/26);
                r+=j>0&&j<19&&!b.StreetCast?.015f*Cos(i*PI):0;
                float y=j<=7?j*7:49+81*Sin((j-7)*PI/26);
                return new Vector3(102*r*Sin(angle)-18*Pow(j*.05f,4),131+y+6*Cos(angle),123*r*Cos(angle)-4-15*Pow(j*.05f,3));
            },(i,j)=>CastMix(j>7?0x30414d:0x45535b,0x12212c,j==7?.77f:b.StreetCast?.21f:.44f*((i+1)%2)),true);
            for(int s=-1;s<=1;s+=2){
                b.Stroke(0x6a5646,Cloth,14,9,new(0,58,112),new(31*s,58,119),new(39*s,32,89),.37f,.55f);
                for(int i=0;i<20;i+=b.StreetCast?4:1){
                    int c=CastMix(0x6e5c4d,0xe2d6c3,(i*7%11)/10f);
                    float u=i/19f;
                    b.Stroke(c,Cloth,2.5f,2,new((u*21+1)*s,65,112),new((u*31+9)*s,59,132-10*u),new((u*29+12)*s,43-u*11+Noise(i*7)*4,119-u*21),.08f,.36f);
                }
            }
        }
        if(bob){
            // Flared silver bob, layered from a deep side part; one ear visible.
            Vector3 Bob(float a,float t,float depth){
                float x=Sin(a),z=Cos(a);
                float r=95+20*Sin(t*PI)+4*Sin(a*14+4*t)-35*t*t*t+depth;
                return new(x*r+8*Sin(t*PI),21+192*t+8*Sin(3*a+1)+7*Sin(13*a)*(1-t),
                    z*1.12f*r-7+16*(1-t));
            }
            float Angle(float t)=>Lerp(.77f,2*PI-1.11f,t);
            b.CastGrid(Cloth,64,16,(i,j)=>Bob(Angle(i/64f),j/16f,0),
                (i,j)=>CastMix(0x4c403b,0xd2c7af,.42f+.32f*j/16+.14f*Sin(i*2.35f)));
            b.CastGrid(Cloth,64,16,(i,j)=>Bob(Angle(i/64f),j/16f,-2),(_,_)=>0x62564f,false,true);
            for(int i=0;i<50;i+=b.StreetCast?2:1){
                float a=Angle(i/49f),q=Noise(i+12);
                int c=CastMix(0x74665b,0xcec1aa,.51f+.45f*q);
                var n=new Vector3(Sin(a),.3f,Cos(a));
                Tuft(c,5.8f+q*3,Bob(a,.94f,-9),Bob(a+.06f,.49f,23+5*q),Bob(a+.1f,0,2)-Vector3.up*(7+11*q),n,0xf5eddc);
            }
            for(int i=0;i<21;i+=b.StreetCast?2:1){
                float k=i/20f,q=Noise(i*8);
                int c=CastMix(0x88766a,0xe6ddca,.52f+.43f*q);
                Tuft(c,10+q*4,new(-37,210,56-92*k),new(79,254+25*k+8*q,145-120*k),
                    new(90+10*k,75+65*k+q*17,59-80*k),new(.3f,1,.62f),0xf4eadb);
                Tuft(c,8+q*3,new(-32,216,54-86*k),new(-102,224+11*q,129-91*k),
                    new(-95,79+59*k+17*q,43-74*k),new(-.36f,.51f,1),0xf4eadb);
            }
            for(int s=-1;s<=1;s+=2){
                b.Stroke(0xbb9862,Forms.Metal,1,1,new(s*82,76,30),new(s*84,60,37),new(s*83,49,38),1,1);
                Detail(b,0xe1c48b,new(83*s,47,38),5,7,5,Forms.Metal);
            }
        }
        if(curls){
            bool up=role==CastRole.Zanka;
            if(up){
                Detail(b,hair,new(-8,228,-63),77,65,75,Cloth);
                // Sharp end tucked away, the shaft remains visible over the temple.
                b.Rod(new(.132f,.251f,.024f),new(-.078f,.215f,-.108f),.006f,0xe9a947,0,6);
                b.Rod(new(.132f,.251f,.024f),new(.15f,.257f,.034f),.006f,0xf2cc93,0,6,.16f);
            }
            // Draw the wave along the scalp, turn over and taper at each loose end.
            // Front coils meet the crown instead of sticking vertically out of it.
            int tone=up?0xb36136:0xe9dac6;
            for(int h=0;h<4;h++)for(int i=0;i<17;i+=b.StreetCast?2:1){
                float a=2*PI*(i+h*.41f)/17;
                float z=Cos(a),x=Sin(a),q=Noise(i*3+h*9),k=Noise(i+h*14);
                float r=up?83-h*13+7*k:92+7*q-12*h;
                float y=(up?117:91)+Max(0,z)*(up?49:77)+h*(up?28:20)+15*q;
                if(up&&h>1)y+=8;
                if(!up&&h==3)y-=8;
                if(!up&&z>.52f&&h<2)y-=4;
                Vector3 p=new(x*r,y,z*(r+16)-(up?23*h:9));
                Vector3 n=new(x,.12f*h,z),side=new(z,0,-x);
                int c=CastMix(hair,tone,.25f+.21f*q);
                float radius=7.21f+3.46f*k;
                var start=p-side*(31+8*k)-Vector3.up*(17+22*q)-n*12;
                var end=p+side*(24+13*q)+Vector3.up*k*26-n*6;
                Tuft(c,radius,start,p+n*(22+9*q)+Vector3.up*(34+21*k),end,n,tone);
                Tuft(CastMix(c,0x3c2a23,.23f),radius*.82f,end,p+n*(25+15*k)-Vector3.up*(18+22*q),
                    p-side*17+Vector3.up*10,n,tone);
                if(!b.StreetCast)b.Stroke(c,Cloth,1.25f,.83f,start,p+n*(37+16*k)+Vector3.up*(33+28*k),end+side*12,.1f,.45f,n);
            }
            for(int s=-1;s<=1;s+=2)for(int i=0;i<4;i++){
                float q=Noise(i+s*12);
                Vector3 end=new(s*(77+7*q),129+15*q,64+8*q);
                Tuft(hair,3.8f+1.9f*q,new(s*54,179,73),new(s*(115+12*q),149+25*q,91),end,new(s,.1f,.5f),tone);
                Tuft(hair,2.1f+q,end,new((up?55:128)*s,94+15*q,73),new((91+17*q)*s,up?60+25*q:101+10*q,48),new(s,.1f,.5f),tone);
            }
        }
        if(role==CastRole.Vlasta||role==CastRole.Patrik){
            bool round=role==CastRole.Vlasta;
            int rim=round?0x715235:0x221f1c;
            float radius=round?1.65f:2.86f;
            for(int s=-1;s<2;s+=2){
                Vector3 Point(float phase){
                    float Curve(float t)=>round?t:t*(1.46f-.46f*t*t);
                    float dx=Curve(Cos(2*PI*phase)),dy=Curve(Sin(2*PI*phase));
                    return new((36+27*dx)*s,(round?104:110)+dy*(round?22:19),117-dx*8);
                }
                for(int i=0;i<20;i++)b.Rod(Point(i/20f)*.001f,Point((i+1)/20f)*.001f,radius*.001f,rim,0,5);
                b.Stroke(rim,Cloth,radius,radius,Point(.04f),new(89*s,119,107),new(83*s,112,7),.7f,1,Vector3.up);
            }
            b.Stroke(rim,Cloth,radius,radius,new(-10,113,121),new(0,120,128),new(10,113,121),1,1);
        }
    }
}
