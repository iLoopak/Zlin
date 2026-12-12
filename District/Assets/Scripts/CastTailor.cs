using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;

public partial class District {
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

    static void CourierKit(Forms b){
        const int canvas=0x233640,webbing=0x192731,turn=0xf4dfb6;
        // A partially unzipped collar. Keep the folded hood narrow at the right
        // shoulder: on that side the courier strap actually presses it down.
        b.Loft(0x2a2a2b,Cloth,(.51f,.119f,-.103f,.125f,.096f),(.552f,.097f,-.076f,.121f,.091f),
            (.572f,.086f,-.071f,.109f,.086f));
        b.Loft(0xb87529,Cloth,(.295f,.068f,-.174f,-.117f,.024f),(.378f,.131f,-.192f,-.1f,.044f),
            (.481f,.164f,-.2f,-.067f,.065f),(.541f,.128f,-.172f,.008f,.075f));
        b.Loft(0x6e421e,Cloth,(.494f,.122f,-.164f,-.042f,.05f),(.55f,.121f,-.157f,-.041f,.058f));
        b.Stroke(0xd19332,Cloth,32,28,new(-89,555,69),new(-229,550,-143),new(-75,372,-172),.72f,.68f,Vector3.up);
        b.Stroke(0x9d6026,Cloth,10,9,new(-89,553,76),new(-196,557,-145),new(-56,393,-174),.85f,.83f,Vector3.up);
        b.Stroke(0xe4a13b,Cloth,22,21,new(-105,556,-138),new(-21,578,-197),new(94,535,-123),.72f,.72f,Vector3.up);
        Vector3 Collar(int i,int j){
            float angle=Lerp(.47f,2*PI-.47f,i/24f),t=j/4f;
            float x=Sin(angle),z=Cos(angle);
            float top=648-71*Max(0,x)-55*Pow(Max(0,z),3);
            return new(x*(108+20*t),Lerp(514,top,t),z*(120+24*t)+11);
        }
        b.CastGrid(Cloth,24,4,Collar,(i,j)=>j==4?0xeeb150:0xcd8626);
        b.CastGrid(Cloth,24,4,Collar,(i,j)=>j==4?0xa3692c:0x68401f,false,true);
        // A single load-bearing strap. Its front edge starts at the opposite hip;
        // the raised right shoulder rolls over the collapsed hood and into the bag.
        (Vector3 a,Vector3 b)[] pad={
            (new(-170,109,91),new(-135,83,115)),
            (new(-77,260,150),new(-37,235,156)),
            (new(7,364,168),new(73,316,164)),
            (new(34,430,168),new(148,369,151)),
            (new(67,508,167),new(202,457,116)),
            (new(84,591,147),new(227,536,87)),
            (new(98,619,35),new(235,563,6)),
            (new(85,615,-113),new(224,547,-112)),
            (new(67,569,-215),new(203,478,-180)),
            (new(35,470,-228),new(172,389,-198)),
            (new(12,382,-224),new(112,322,-192)),
            (new(-43,242,-219),new(11,222,-212))
        };
        Vector3 Pad(float u,float row,float lift){
            int i=Min(FloorToInt(row),pad.Length-2);
            var p=Vector3.Lerp(pad[i].a,pad[i].b,u);
            var next=Vector3.Lerp(pad[i+1].a,pad[i+1].b,u);
            var v=Vector3.Lerp(p,next,row-i);
            var outward=Vector3.Cross(pad[i].b-pad[i].a,next-p).normalized;
            return v+outward*(lift+Sin(PI*u)*7);
        }
        b.CastGrid(Cloth,10,pad.Length-1,(i,j)=>Pad(i*.1f,j,0),
            (i,j)=>i==0||i==10||j<3?webbing:canvas);
        foreach(float u in new[]{.02f,.98f})for(int j=0;j<pad.Length-1;j++){
            Vector3 a=Pad(u,j,-3),c=Pad(u,j+1,-3);
            b.Rod(a*.001f,c*.001f,.008f,webbing,0,6);
        }
        // "Vracák": one rally hairpin in unbleached cloth, legible from either side.
        foreach(int sign in new[]{-1,1}){
            b.CastGrid(Cloth,12,4,(i,j)=>{
                float u=i/12f;
                float row=6+sign*(1.09f+.58f*(1-Abs(u*2-1))+j*.118f);
                return Pad(.055f+.89f*u,row,6);
            },(_,_)=>turn,false,sign<0);
        }
        // Folded storm flaps and a solid brass pull, not a second cross-body belt.
        b.Piece(0x353330,Cloth,new(-95,542,115),new(94,539,126),new(-64,506,139),new(68,506,141),new(-3,383,161),new(4,383,161));
        b.Piece(0x714420,Cloth,new(-119,591,101),new(-57,605,148),new(-94,494,159),new(-40,509,156),new(-12,396,158),new(-4,396,162));
        b.Piece(0xe29830,Cloth,new(-128,592,92),new(-83,608,122),new(-114,509,144),new(-83,540,166),new(-31,419,158),new(-28,430,163));
        b.Stroke(0xf0ae42,Cloth,5,4,new(-83,608,122),new(-86,508,177),new(-6,392,162),.83f,.85f);
        b.Stroke(webbing,Cloth,6,5,new(-56,594,144),new(-46,484,160),new(-3,393,161),.96f,.75f);
        b.Stroke(webbing,Cloth,6,5,new(62,576,142),new(58,492,155),new(5,394,162),.91f,.8f);
        b.Box(.006f,.382f,.17f,.016f,.04f,.012f,0xb98b42,Metal);
        b.Piece(0x9c5e22,Cloth,new(-176,339,110),new(-67,362,157),new(-171,314,117),new(-65,339,160));
        b.Box(-.084f,.317f,.147f,.014f,.037f,.012f,0x80552d,Leather);
        b.Loft(canvas,Cloth,(-.049f,.151f,-.219f,-.113f,.045f),(-.012f,.181f,-.253f,-.105f,.056f),
            (.164f,.179f,-.255f,-.1f,.051f),(.223f,.157f,-.229f,-.114f,.049f));
        b.Box(0,.122f,-.254f,.273f,.119f,.023f,0x344c51,Cloth);
        b.Box(.034f,.096f,-.268f,.043f,.088f,.013f,0x8e532e,Leather);
        b.Box(.034f,.113f,-.277f,.049f,.03f,.008f,0xc39560,Metal);
    }

    static void Wardrobe(Forms b,Figure f,int colour){
        float w=f.build;
        void Collar(int c,float height,float outer,float top){
            b.Loft(c,Cloth,(.492f,outer,-.119f,.13f,.106f),
                (.557f,outer*.91f,-.118f,.129f,.102f),(height,top,-.105f,.126f,.098f));
        }
        void Coat(float end,int c,int lapel){
            b.Loft(c,Cloth,(end,.219f*w,-.19f,.195f,.105f),(end+.036f,.221f*w,-.182f,.194f,.112f),
                (.027f,.204f*w,-.15f,.152f,.095f),(.237f,.179f*w,-.128f,.138f,.105f),
                (.427f,.203f*w,-.144f,.15f,.112f));
            b.Rod(new(.018f,end,.197f),new(.018f,.277f,.148f),.004f,lapel);
            for(int s=-1;s<2;s+=2){
                b.Piece(lapel,Cloth,new(s*100,551,92),new(s*151,515,95),
                    new(s*65,481,146),new(s*139,447,141),new(s*7,284,159),new(s*38,306,163));
                b.Piece(CastMix(lapel,0xeccba3,.13f),Cloth,new(s*76,586,90),new(s*145,523,91),
                    new(s*57,510,163),new(s*137,454,149),new(s*53,481,163),new(s*109,490,154));
                b.Stroke(CastMix(c,0x342527,.38f),Cloth,7,5,new(s*112,91,157),new(s*143,51,146),new(s*184,11,115));
            }
            for(int j=0;j<3;j++)Detail(b,0x4c382d,new(30,197-105*j,148+6*j),10,10,5,Leather);
        }
        void Hoodie(int c){
            b.Loft(c,Cloth,(.281f,.062f,-.162f,-.09f,.016f),(.446f,.178f,-.208f,-.093f,.055f),
                (.534f,.158f,-.199f,-.03f,.079f),(.599f,.115f,-.182f,-.034f,.07f));
            for(int s=-1;s<2;s+=2)
                b.Stroke(c,Cloth,45,39,new(s*85,497,123),new(s*209,602,21),new(s*77,581,-143),.7f,.78f,Vector3.up);
        }
        switch(f.role){
            case CastRole.Vojta: CourierKit(b);break;
            case CastRole.Zanka:
                const int linen=0xc6a881;
                b.Loft(linen,Cloth,(-.274f,.206f,-.077f,.21f,.081f),(-.043f,.195f,-.06f,.164f,.078f),(.15f,.168f,-.067f,.144f,.09f));
                b.Piece(linen,Cloth,new(-150,81,161),new(150,81,161),new(-135,403,161),new(135,403,161));
                b.Box(0,.095f,.164f,.339f,.033f,.019f,0xaa895e,Cloth);
                b.Box(.054f,-.064f,.178f,.132f,.102f,.02f,0xb09371,Cloth);
                for(int s=-1;s<2;s+=2){
                    b.Piece(linen,Cloth,new(s*86,389,162),new(s*121,389,163),new(s*104,549,98),new(s*133,537,83),
                        new(s*93,563,-12),new(s*124,558,-31),new(s*88,491,-123),new(s*119,483,-127),
                        new(-s*145,116,-112),new(-s*118,116,-121));
                    b.Box(s*.103f,.42f,.159f,.042f,.017f,.008f,0x95724f,Metal);
                    b.Stroke(0x4d4647,Cloth,13,9,new(s*78,551,43),new(s*107,524,124),new(0,481,143));
                }
                break;
            case CastRole.Jindra:
                b.Loft(colour,Cloth,(-.083f,.213f,-.151f,.163f,.109f),(.133f,.229f,-.141f,.202f,.116f),
                    (.253f,.226f,-.144f,.184f,.115f),(.42f,.232f,-.143f,.152f,.117f));
                Collar(0x253346,.601f,.158f,.131f);
                for(int s=-1;s<2;s+=2){
                    b.Piece(0x40515f,Cloth,new(s*112,612,48),new(s*170,571,26),
                        new(s*66,566,147),new(s*126,523,139),new(s*6,389,165),new(s*20,396,165));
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
                Hoodie(0x914431);
                b.Loft(0x3c4838,Cloth,(-.111f,.186f,-.143f,.131f,.092f),(-.07f,.198f,-.152f,.143f,.103f),
                    (.195f,.178f,-.137f,.141f,.101f),(.426f,.211f,-.15f,.155f,.119f),(.512f,.183f,-.103f,.127f,.087f));
                for(int s=-1;s<2;s+=2){
                    b.Piece(0x53624d,Cloth,new(s*140,530,102),new(s*172,502,78),new(s*41,432,161),new(s*135,435,147),
                        new(s*7,325,163),new(s*54,347,158));
                    b.Rod(new(s*.064f,.501f,.14f),new(s*.074f,.312f,.167f),.006f,0x342623);
                }
                b.Piece(0x864432,Cloth,new(-98,535,127),new(98,535,127),new(-50,434,162),new(50,434,162),new(-1,323,159),new(1,323,159));
                b.Rod(new(0,-.091f,.14f),new(0,.348f,.16f),.005f,ink);
                break;
            case CastRole.Dagmar:
                Coat(-.338f,colour,0xc79968);Collar(0x756f69,.605f,.107f,.087f);
                b.Piece(0x756f69,Cloth,new(-87,552,126),new(87,552,126),new(-34,436,153),new(34,436,153),new(-5,311,157),new(5,311,157));
                break;
            case CastRole.Vlasta:
                Coat(-.24f,colour,0x873f40);Collar(0x856353,.565f,.11f,.093f);
                b.Piece(0x8e695b,Cloth,new(-83,539,126),new(83,539,126),new(-41,438,153),new(41,438,153),new(-5,311,157),new(5,311,157));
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
                b.Piece(0x9eb7c6,Cloth,new(-104,524,122),new(104,524,122),new(-51,445,156),new(51,445,156),new(-5,311,157),new(5,311,157));
                b.Piece(0x783139,Cloth,new(-28,542,143),new(28,542,143),new(-15,485,158),new(15,485,158),new(-27,351,164),new(27,351,164),new(-2,312,166),new(2,312,166));
                break;
            case CastRole.Hradil:
                Collar(0x272d34,.62f,.152f,.115f);
                b.Loft(0x171b21,Cloth,(.583f,.121f,-.118f,.135f,.098f),(.622f,.119f,-.11f,.133f,.099f));
                for(int s=-1;s<2;s+=2){
                    b.Piece(0x373f45,Cloth,new(s*116,622,45),new(s*147,594,66),new(s*20,569,145),new(s*90,549,133),
                        new(s*9,482,161),new(s*22,477,161));
                    b.Rod(new(s*.084f,.303f,.158f),new(s*.175f,.317f,.133f),.005f,0x555f60);
                }
                b.Stroke(0x606465,Metal,4,4,new(0,-68,134),new(0,312,184),new(0,518,140),1,1);
                b.Box(0,.504f,.145f,.016f,.038f,.012f,0x939694,Metal);
                break;
        }
    }
}
