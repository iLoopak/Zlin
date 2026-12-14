using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;

public partial class District {
    bool? streetCast;
    bool UseStreetCast(){
        if(streetCast is bool cached)return cached;
        var args=System.Environment.GetCommandLineArgs();
        bool close=castStudio||System.Array.IndexOf(args,"-close-cast")>=0;
        bool street=!close||System.Array.IndexOf(args,"-street-cast")>=0;
        streetCast=street;return street;
    }

    Figure OdvozFigure(int index)=>CastFigure(index switch {
        0=>CastRole.Vlasta,1=>CastRole.Barina,2=>CastRole.Patrik,3=>CastRole.Hradil,
        _=>throw new System.ArgumentOutOfRangeException(nameof(index))
    });

    // Named figures share the existing walking and seated rig, not a second animator.
    Figure CastFigure(CastRole role)=>role switch {
        CastRole.Vojta=>Dress(Look.Courier,ochre,0),
        CastRole.Zanka=>Dress(Look.Server,0x353439,1,1.731f,.91f),
        CastRole.Jindra=>Dress(Look.Guest,0x253343,34,1.74f,1.19f,role),
        CastRole.Patrik=>Dress(Look.Guest,0x934734,18,1.88f,.955f,role),
        CastRole.Dagmar=>Dress(Look.Trench,0xb58a5d,39,1.6f,.96f,role),
        CastRole.Vlasta=>Dress(Look.Trench,0x76343a,28,1.62f,1.09f,role),
        CastRole.Barina=>Dress(Look.Guest,0x3c4047,31,1.77f,1.15f,role),
        CastRole.Hradil=>Dress(Look.Guest,0x232830,36,1.85f,1.18f,role),
        _=>throw new System.ArgumentOutOfRangeException(nameof(role))
    };

    // The effect is mainly clothed shoulder breadth, not the height of the
    // skull. Only touch the outliers in the measured eight-person lineup.
    static (Vector3 head,float chest,float shoulder,float sleeve) CastFit(CastRole role)=>role switch {
        CastRole.Vojta=>(new(1.076f,1.045f,1.032f),.972f,.963f,.969f),
        CastRole.Jindra=>(new(1.048f,1.022f,1.025f),.982f,.968f,.956f),
        CastRole.Hradil=>(new(1.076f,1.045f,1.032f),.972f,.963f,.969f),
        _=>(Vector3.one,1,1,1)
    };

    // Dagmar: a single unbroken coat body, from the hem to the shoulder.
    // The revers and cashmere share this curved cutting surface, so neither
    // needs to float in front of a second, generic jacket or meet a boxy neck.
    static void DagmarCoat(Forms b,int wool){
        const int knit=0x5c5754,edge=0x70442f,button=0x47312a;
        (float y,float w,float d)[] cut={
            (-338,213,181),(-326,216,184),(-165,208,169),(0,195,148),
            (152,163,129),(268,178,142),(361,196,151),(435,207,148),
            (482,210,125),(506,189,111),(537,143,93),(570,78,66)
        };
        (float w,float d) Size(float y){
            int k=0;
            while(k<cut.Length-2&&cut[k+1].y<y)k++;
            float t=InverseLerp(cut[k].y,cut[k+1].y,y);
            return (Lerp(cut[k].w,cut[k+1].w,t),Lerp(cut[k].d,cut[k+1].d,t));
        }
        Vector3 Shell(float angle,float y){
            var (width,depth)=Size(y);
            float pleat=InverseLerp(402,-330,y)*(3*Sin(7*angle+.006f*y)+4*Sin(12*angle-.002f*y));
            return new(Sin(angle)*width,y,6+Cos(angle)*(depth+pleat));
        }
        Vector3 Face(float x,float y,float lift){
            var (width,_)=Size(y);
            var p=Shell((float)System.Math.Asin(Clamp(x/width,-1,1)),y);
            return p+Vector3.forward*lift;
        }
        float Y(int j){
            int k=Min(cut.Length-2,j/4);
            return Lerp(cut[k].y,cut[k+1].y,(j-k*4)*.25f);
        }
        b.CastGrid(Cloth,80,44,(i,j)=>Shell(i*PI/40,Y(j)),(i,j)=>{
            float t=.085f+.046f*Sin(.91f*i+.13f*j)+.029f*Sin(3*i-.31f*j);
            return CastMix(wool,0x523522,j==0?.58f:i==40?.28f:t);
        },true);
        b.CastGrid(Cloth,80,2,(i,j)=>Shell(i*PI/40,-338)*(1-.475f*j)+Vector3.down*(338*.475f*j),
            (i,j)=>edge,true,true);
        // Soft V and vertical rib. Each piece ends beneath the adjacent one.
        float Opening(float y)=>Lerp(3,78,InverseLerp(235,511,y));
        b.CastGrid(Cloth,44,24,(i,j)=>{
            float y=231+13*j;
            return Face((Opening(y)+7)*(i/22f-1),y,3.8f+.83f*Cos(PI*i*.5f));
        },(i,j)=>CastMix(knit,0x28272a,.12f+.07f*Cos(PI*i*.5f)+.04f*Sin(1.7f*j)));
        // Dark base, folded cashmere lip and a return inside the neck mesh.
        float[] h={465,493,514,518,532,567,594,601,604,598,572,558};
        float[] radius={100,91,84,86,91,89,80,74,63,52,43,33};
        float[] depth={130,111,101,108,111,101,86,81,73,65,56,41};
        b.CastGrid(Cloth,112,11,(i,j)=>{
            float a=2*PI*i/112,c=Cos(a),r=.95f*Cos(i*PI*.5f)+1.4f*Sin(4*a+j*.66f);
            float drape=InverseLerp(3,8,j)*(-13*c+5*Sin(3*a+.37f)-5*Sin(a));
            return new(Sin(a)*(radius[j]+r),h[j]+drape,19+c*(depth[j]+r));
        },(i,j)=>CastMix(knit,0x181519,.10f+.085f*Cos(i*PI*.5f)+.04f*Sin(i*.39f)
                        +(j==2?.39f:j>7?.12f*(j-7):0)),true,false,false);
        // The narrow notch is a real turn along the outer silhouette,
        // not an intersection of two triangular lapel cards.
        (float y,float x)[] corners={(228,9),(273,32),(377,98),(444,150),
            (457,157),(464,113),(477,158),(510,144),(538,121),(561,98),(568,79)};
        for(int s=-1;s<=1;s+=2){
            Vector3 Revers(int i,int j,float back=0){
                int k=Min(corners.Length-2,j/2);
                float t=.5f*(j-2*k),u=i/12f;
                float y=Lerp(corners[k].y,corners[k+1].y,t);
                float x=Lerp(Opening(y)-1,Lerp(corners[k].x,corners[k+1].x,t),u);
                float fold=9+9*Sin(u*PI)+8*InverseLerp(450,530,y);
                return Face(s*x,y,fold+back);
            }
            b.CastGrid(Cloth,12,20,(i,j)=>Revers(i,j),(i,j)=>
                CastMix(0xba8050,edge,.15f+.13f*Sin(i*.57f)+.10f*Sin(2.4f*j+.22f*i)+(i==12?.32f:0)),
                false,s<0,false);
            b.CastGrid(Cloth,12,20,(i,j)=>Revers(i,j,-3),(i,j)=>edge,false,s>0,false);
            foreach(int i in new[]{0,12})
                b.CastGrid(Cloth,1,20,(u,j)=>Revers(i,j,-3*u),(u,j)=>edge,false,(i==0)==(s>0),false);
            b.Stroke(edge,Cloth,4,3,Face(91*s,76,2),Face(128*s,39,2),Face(152*s,-9,2),.6f,.68f);
        }
        b.CastGrid(Cloth,2,20,(i,j)=>Face(10+i*2,-337+j*28,2.4f),(i,j)=>i==0?edge:wool);
        for(int j=0;j<3;j++){
            float y=189-112*j;
            Detail(b,button,Face(-9,y,5),10,10,5,Leather);
            Detail(b,0x836149,Face(-9,y,9),6,6,2,Leather);
        }
    }

    // Round cap comes inward to meet the shoulder seam. Overlap the two
    // elbow pieces around the existing joint instead of adding a new bone.
    static void DagmarSleeve(Forms b,int wool,int side,bool forearm){
        (float y,float x,float r,float d)[] cut=forearm?
            new (float,float,float,float)[]{
                (-251,0,43,44),(-249,0,49,50),(-244,0,50,51),(-236,0,50,51),
                (-164,0,52,55),(-96,-2,56,59),(-57,-2,56,60),(-32,-2,55,59),
                (-19,-2,57,60),(0,-2,55,55),(17,-2,50,51),(33,-3,39,42),(43,-3,9,10)
            }:
            new (float,float,float,float)[]{
                (-349,-1,9,10),(-341,-1,39,40),(-326,-1,51,53),(-308,-1,55,57),
                (-291,-1,56,59),(-277,-1,55,58),(-262,-2,58,61),(-238,-1,57,60),
                (-154,-2,58,68),(-83,-4,63,76),(-22,-7,68,82),(0,-11,68,83),
                (15,-16,67,81),(31,-24,61,73),(43,-33,54,62),(54,-42,40,44),(58,-51,23,29)
            };
        b.CastGrid(Cloth,28,cut.Length-1,(i,j)=>{
            var (y,x,r,d)=cut[j];
            float a=PI*i/14;
            float pleat=1.3f*Sin(4*a+.24f*j)+.8f*Sin(7*a+j*.19f);
            return new(side*x+Sin(a)*(r+pleat),y,Cos(a)*(d+pleat));
        },(i,j)=>CastMix(wool,0x523522,.07f+.045f*Sin(i*.91f+.19f*j)+
                        (forearm&&j<2?.37f:i==14?.14f:0)),true,false,false);
    }

    static void CourierKit(Forms b){
        if(VojtaFit.Active){VojtaFit.Kit(b);return;}
        const int canvas=0x24333a,webbing=0x181f23,turn=0xedddbc;
        // A single load-bearing strap. Its front edge starts at the opposite hip;
        // the raised right shoulder rolls over the collapsed hood and into the bag.
        (Vector3 a,Vector3 b)[] pad={
            (new(-163,118,92),new(-139,86,118)),
            (new(-77,260,150),new(-37,235,156)),
            (new(7,364,168),new(73,316,164)),
            (new(34,430,168),new(148,369,151)),
            (new(67,508,167),new(202,457,116)),
            (new(84,591,147),new(227,536,87)),
            (new(98,619,35),new(235,563,6)),
            (new(85,615,-113),new(224,547,-112)),
            (new(67,569,-215),new(203,478,-180)),
            (new(35,470,-228),new(172,389,-198)),
            (new(12,382,-206),new(112,322,-182)),
            (new(-43,224,-196),new(11,205,-189))
        };
        Vector3 Pad(float u,float row,float lift){
            int i=Min(FloorToInt(row),pad.Length-2);
            // Keep the hip anchor fixed; only narrow the padded section.
            u=Lerp(u,.5f,.22f*InverseLerp(1,3,row));
            var p=Vector3.Lerp(pad[i].a,pad[i].b,u);
            var next=Vector3.Lerp(pad[i+1].a,pad[i+1].b,u);
            var v=Vector3.Lerp(p,next,row-i);
            var outward=Vector3.Cross(pad[i].b-pad[i].a,next-p).normalized;
            return v+outward*(lift+Sin(PI*u)*5);
        }
        b.CastGrid(Cloth,20,88,(i,j)=>Pad(i*.05f,j/8f,j%5==0?-1.1f:1.55f),
            (i,j)=>i<2||i>18||j<24?webbing:j%5==0?0x132229:CastMix(canvas,0x3e4c4a,.19f*Sin(i*15+j)));
        if(!b.StreetCast)foreach(float u in new[]{.085f,.912f})
            b.CastGrid(Cloth,1,112,(i,j)=>Pad(u+i*.012f,3+j/14f,3.4f),
                (i,j)=>j%3==0?0x192327:0x726655);
        foreach(float u in new[]{.02f,.98f})for(int j=0;j<pad.Length-1;j++){
            Vector3 a=Pad(u,j,-3),c=Pad(u,j+1,-3);
            b.Rod(a*.001f,c*.001f,.006f,webbing,0,6);
        }
        // "Vracák": one rally hairpin in unbleached cloth, legible from either side.
        foreach(int sign in new[]{-1,1}){
            b.CastGrid(Cloth,12,4,(i,j)=>{
                float u=i/12f;
                float row=6+sign*(1.09f+.58f*(1-Abs(u*2-1))+j*.118f);
                return Pad(.087f+.826f*u,row,6);
            },(_,_)=>turn,false,sign<0);
        }
        // Continue round the left flank into the front of the bag.
        b.Piece(webbing,Cloth,new(-163,118,92),new(-139,86,118),new(-194,112,55),new(-179,79,71),
            new(-198,121,-37),new(-189,79,-31),new(-145,152,-105),new(-140,110,-123),
            new(-127,156,-161),new(-131,115,-157));
        // A compact document pouch, tucked against the small of his back.
        b.Loft(canvas,Cloth,(.006f,.117f,-.2f,-.118f,.035f),(.035f,.142f,-.226f,-.116f,.044f),
            (.172f,.14f,-.227f,-.111f,.04f),(.219f,.123f,-.206f,-.118f,.038f));
        b.Box(0,.141f,-.226f,.214f,.093f,.018f,0x344c51,Cloth);
        b.Box(.027f,.12f,-.238f,.034f,.069f,.011f,0x8e532e,Leather);
        b.Box(.027f,.134f,-.245f,.039f,.024f,.006f,0xc39560,Metal);
    }

    static void Wardrobe(Forms b,Figure f,int colour){
        float w=f.build;
        // Edges run across the fabric; the folds follow the rise toward the neck.
        // Cut the dark underside separately, so a turned lapel still has thickness.
        void Panel(int dye,float relief,params (Vector3 a,Vector3 b)[] edges){
            const int columns=10;
            int rows=5*(edges.Length-1);
            Vector3 Front(int i,int j){
                float u=i/(float)columns,k=j*.2f;
                int n=Min(edges.Length-2,FloorToInt(k));
                var a=Vector3.Lerp(edges[n].a,edges[n].b,u);
                var b=Vector3.Lerp(edges[n+1].a,edges[n+1].b,u);
                float y=Sin(u*PI)*(relief+Sin(u*11+j*.32f)*relief*.4f);
                return Vector3.Lerp(a,b,k-n)+Vector3.forward*y;
            }
            int Tint(int i,int j){
                float v=.08f+.042f*Sin(7*i+11.3f*j)+.045f*Sin(i*1.1f+j*.14f);
                if(i==0||i==columns||j==rows)v+=.17f;
                return CastMix(dye,0x211c1c,v);
            }
            bool flip=Vector3.Cross(Front(columns,0)-Front(0,0),Front(0,rows)-Front(0,0)).z<0;
            b.CastGrid(Cloth,columns,rows,Front,Tint,false,flip);
            b.CastGrid(Cloth,columns,rows,(i,j)=>Front(i,j)-Vector3.forward*2,
                (i,j)=>CastMix(Tint(i,j),0x241d1c,.29f),false,!flip);
        }
        void Collar(int c,float height,float outer,float top){
            float fold=f.role==CastRole.Dagmar?15:8;
            float depth=f.role==CastRole.Dagmar?99:129;
            Vector3 Neck(int i,int j){
                float a=i*PI/36,t=j/16f,u=Sin(a),v=Cos(a);
                float warp=Sin(2.5f*a+.31f*j)*Sin(PI*t);
                float r=Lerp(1000*outer,1000*top,t)+fold*Sin(PI*t)+warp*3;
                float z=Lerp(133,depth,t)+fold*Sin(PI*t)+4*Sin(j*.87f+a*3);
                float y=Lerp(485,1000*height,t)+Sin(3*a)*t*5+4*warp;
                return new(u*r,y,v*z);
            }
            b.CastGrid(Cloth,72,16,Neck,(i,j)=>{
                float stripe=f.role==CastRole.Dagmar&&!b.StreetCast?(i%2)*.16f:.028f*Sin(i*3);
                return CastMix(c,0x191b1d,.12f+stripe+.07f*Sin(j*.87f+i*PI/12)+(j==15?.25f:0));
            },true);
            b.CastGrid(Cloth,72,5,(i,j)=>{
                var p=Neck(i,16);
                return new(p.x*(1-j*.1f),p.y-j*j*1.97f,p.z*(1-j*.09f));
            },(i,j)=>CastMix(c,0x171719,.2f+.13f*j),true);
        }
        void Coat(float end,int c,int lapel){
            b.Loft(c,Cloth,(end,.219f*w,-.19f,.195f,.105f),(end+.036f,.221f*w,-.182f,.194f,.112f),
                (.027f,.204f*w,-.15f,.152f,.095f),(.237f,.179f*w,-.128f,.138f,.105f),
                (.427f,.203f*w,-.144f,.15f,.112f));
            b.Rod(new(.018f,end,.197f),new(.018f,.277f,.148f),.004f,lapel);
            for(int s=-1;s<2;s+=2){
                Panel(lapel,9,(new(s*7,284,159),new(s*38,306,163)),
                    (new(s*47,426,162),new(s*143,443,151)),(new(s*73,479,145),new(s*162,468,133)),
                    (new(s*103,553,85),new(s*134,534,103)));
                Panel(CastMix(lapel,0xeccba3,.13f),7,(new(s*56,470,166),new(s*133,463,163)),
                    (new(s*66,518,150),new(s*149,507,119)),(new(s*85,589,71),new(s*144,537,67)),
                    (new(s*89,593,1),new(s*111,555,-9)));
                b.Stroke(CastMix(c,0x342527,.38f),Cloth,7,5,new(s*112,91,157),new(s*143,51,146),new(s*184,11,115));
            }
            for(int j=0;j<3;j++)Detail(b,0x4c382d,new(30,197-105*j,148+6*j),10,10,5,Leather);
        }
        void Hoodie(int c){
            b.Loft(c,Cloth,(.281f,.062f,-.162f,-.09f,.016f),(.446f,.178f,-.208f,-.093f,.055f),
                (.534f,.158f,-.199f,-.03f,.079f),(.599f,.115f,-.182f,-.034f,.07f));
            for(int s=-1;s<2;s+=2)
                b.Stroke(c,Cloth,38,33,new(s*104,529,135),new(s*181,630,56),new(s*77,581,-143),.7f,.78f,Vector3.up);
        }
        switch(f.role){
            case CastRole.Vojta: CourierKit(b);break;
            case CastRole.Zanka:
                const int linen=0xc6a881;
                b.Loft(linen,Cloth,(-.274f,.206f,-.077f,.21f,.081f),(-.043f,.195f,-.06f,.164f,.078f),(.15f,.168f,-.067f,.144f,.09f));
                Panel(linen,6,(new(-150,81,161),new(150,81,161)),(new(-135,403,161),new(135,403,161)));
                Panel(0x302b2d,8,(new(-51,392,153),new(51,392,153)),
                    (new(-78,493,136),new(78,493,136)),(new(-51,534,102),new(51,534,102)));
                for(int j=0;j<3;j++)Detail(b,0x1d1b1b,new(0,416+38*j,160-j*8),6,6,3,Leather);
                b.Box(0,.095f,.164f,.339f,.033f,.019f,0xaa895e,Cloth);
                b.Box(.054f,-.064f,.178f,.132f,.102f,.02f,0xb09371,Cloth);
                for(int s=-1;s<2;s+=2){
                    Panel(linen,3,(new(s*86,389,162),new(s*121,389,163)),
                        (new(s*92,461,154),new(s*126,455,151)),(new(s*100,525,118),new(s*133,514,113)),
                        (new(s*104,549,98),new(s*133,537,83)));
                    b.Piece(linen,Cloth,new(s*104,549,98),new(s*133,537,83),
                        new(s*93,563,-12),new(s*124,558,-31),new(s*88,491,-123),new(s*119,483,-127),
                        new(-s*145,116,-112),new(-s*118,116,-121));
                    b.Box(s*.103f,.42f,.159f,.042f,.017f,.008f,0x95724f,Metal);
                    Panel(0x464042,8,(new(s*26,512,142),new(s*88,466,152)),
                        (new(s*38,549,101),new(s*97,529,108)),(new(s*48,588,52),new(s*91,567,74)),
                        (new(s*44,589,2),new(s*87,562,0)));
                }
                break;
            case CastRole.Jindra:
                b.Loft(colour,Cloth,(-.083f,.213f,-.151f,.163f,.109f),(.133f,.229f,-.141f,.202f,.116f),
                    (.253f,.226f,-.144f,.184f,.115f),(.42f,.232f,-.143f,.152f,.117f));
                Collar(0x253346,.601f,.158f,.131f);
                for(int s=-1;s<2;s+=2){
                    Panel(0x40515f,9,(new(s*6,389,165),new(s*20,396,165)),
                        (new(s*66,548,151),new(s*126,523,139)),(new(s*112,612,48),new(s*170,571,26)));
                    b.Stroke(0x171b21,Cloth,4,4,new(s*91,567,97),new(s*134,487,174),new(s*75,351,185),1,1);
                    // Reading glasses hang by their temples, not over his eyes.
                    for(int i=0;i<16;i++){
                        Vector3 Rim(int j)=>new((42+33*Cos(j*PI/8))*s,342+21*Sin(j*PI/8),185);
                        b.Rod(Rim(i)*.001f,Rim(i+1)*.001f,.0028f,0xb39873,0,5);
                    }
                }
                b.Box(0,.345f,.185f,.022f,.005f,.005f,0xb39873,Metal);
                b.Stroke(0x131b22,Cloth,6,6,new(0,-82,172),new(0,139,239),new(0,410,158),1,1);
                break;
            case CastRole.Patrik:
                Hoodie(0x864432);
                Collar(0x824332,.57f,.113f,.084f);
                b.Loft(0x3c4838,Cloth,(-.111f,.186f,-.143f,.131f,.092f),(-.07f,.198f,-.152f,.143f,.103f),
                    (.195f,.178f,-.137f,.141f,.101f),(.426f,.211f,-.15f,.155f,.119f),(.512f,.183f,-.103f,.127f,.087f));
                for(int s=-1;s<2;s+=2){
                    Panel(0x455042,8,(new(s*7,325,163),new(s*54,347,158)),
                        (new(s*41,432,161),new(s*135,435,147)),(new(s*126,517,103),new(s*189,502,67)),
                        (new(s*137,539,3),new(s*192,513,13)));
                    b.Stroke(0x302520,Cloth,4,4,new(s*88,514,157),new(s*60,406,179),new(s*49,342,174),.85f,.95f);
                    Detail(b,0x886141,new(s*88,516,157),8,8,4,Metal);
                    b.Stroke(0x723a2a,Cloth,9,7,new(s*84,512,148),new(s*106,586,117),new(s*132,585,49));
                }
                Panel(0x864432,7,(new(-1,323,159),new(1,323,159)),(new(-50,434,162),new(50,434,162)),
                    (new(-98,535,136),new(98,535,136)));
                b.Rod(new(0,-.091f,.14f),new(0,.348f,.16f),.005f,ink);
                break;
            case CastRole.Dagmar:
                Coat(-.338f,colour,0xc79968);Collar(0x756f69,.605f,.107f,.087f);
                Panel(0x756f69,7,(new(-5,311,157),new(5,311,157)),(new(-34,436,153),new(34,436,153)),
                    (new(-87,551,121),new(87,551,121)));
                break;
            case CastRole.Vlasta:
                Coat(-.24f,colour,0x873f40);Collar(0x856353,.565f,.11f,.093f);
                Panel(0x8e695b,9,(new(-5,311,157),new(5,311,157)),(new(-41,438,153),new(41,438,153)),
                    (new(-83,539,126),new(83,539,126)));
                for(int i=-2;i<=2;i++)for(int j=0;j<3;j++){
                    var p=new Vector3(i*19-j*3,472+j*19,152-j*3);
                    Detail(b,0x51382b,p,6,7,3,Cloth);Detail(b,0xc69e70,p+Vector3.forward*2,3,4,2,Cloth);
                }
                const int ribbon=0xf2e5bc;
                for(int s=-1;s<2;s+=2){
                    b.Stroke(ribbon,Cloth,9,5,new(-99,424,163),new(-99+57*s,444,175),new(-99+28*s,460,169),.85f,.97f);
                    b.Stroke(ribbon,Cloth,8,4,new(-99+28*s,460,169),new(-99+13*s,472,167),new(-99,424,163),.81f,.82f);
                    b.Piece(ribbon,Cloth,new(-113,427,172),new(-95,427,172),new(-108+s*27,358,171),new(-91+s*27,349,171));
                }
                Detail(b,0xbe976c,new(-99,424,174),9,9,6,Metal);
                break;
            case CastRole.Barina:
                Coat(-.125f,colour,0x454954);
                Collar(0xa6c0cd,.565f,.112f,.084f);
                Panel(0x9eb7c6,6,(new(-5,311,157),new(5,311,157)),(new(-51,445,156),new(51,445,156)),
                    (new(-104,524,122),new(104,524,122)));
                for(int s=-1;s<2;s+=2)
                    Panel(0xb7c9d1,5,(new(s*21,528,150),new(s*47,481,171)),(new(s*65,569,118),new(s*99,520,132)),
                        (new(s*86,588,58),new(s*88,555,39)));
                Panel(0x783139,6,(new(-2,312,166),new(2,312,166)),(new(-27,351,164),new(27,351,164)),
                    (new(-15,485,165),new(15,485,165)),(new(-28,542,149),new(28,542,149)));
                Panel(0x622932,8,(new(-16,492,174),new(16,492,174)),(new(-28,533,162),new(28,533,162)));
                break;
            case CastRole.Hradil:
                Collar(0x272d34,.62f,.152f,.115f);
                b.Loft(0x171b21,Cloth,(.583f,.121f,-.118f,.135f,.098f),(.622f,.119f,-.11f,.133f,.099f));
                for(int s=-1;s<2;s+=2){
                    Panel(0x303940,8,(new(s*9,482,161),new(s*22,477,161)),
                        (new(s*20,584,144),new(s*122,548,132)),(new(s*112,631,68),new(s*151,604,71)));
                    b.Rod(new(s*.084f,.303f,.158f),new(s*.175f,.317f,.133f),.005f,0x555f60);
                }
                b.Stroke(0x606465,Metal,4,4,new(0,-68,134),new(0,312,184),new(0,518,140),1,1);
                b.Box(0,.54f,.156f,.016f,.033f,.012f,0x939694,Metal);
                b.Box(0,.534f,.162f,.009f,.018f,.006f,0x34383b,Metal);
                break;
        }
    }
}
