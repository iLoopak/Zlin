using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;

public partial class District {
    // Cuts use waist, shoulder, and front volume independently instead of
    // widening the same jacket. Keep the rig bones and the in-game capsule.
    static void TailoredStreetTorso(Forms b,Figure f,int fabric,int skin){
        var cut=f.outfit.cut;float frame=f.build;
        (float hip,float waist,float shoulder,float depth,float slope) shape=cut switch {
            StreetCut.Wrap       =>(1.03f,.91f,.974f,1.01f,.009f),
            StreetCut.Shopper    =>(1.01f,1.025f,.966f,1.06f,.012f),
            StreetCut.Daypack    =>(.951f,.937f,1.028f,1.01f,-.006f),
            StreetCut.Windbreaker=>(.94f,.91f,1.02f,.937f,-.006f),
            StreetCut.Peacoat    =>(1.018f,1.055f,1.011f,.988f,.009f),
            StreetCut.Gilet      =>(.964f,.984f,.971f,.944f,.019f),
            StreetCut.Mac        =>(.981f,.945f,.984f,1.03f,.012f),
            StreetCut.Headset    =>(1.036f,.962f,1.018f,.97f,-.005f),
            _                    =>(.977f,.913f,1.012f,.949f,.002f)
        };
        float hips=frame*shape.hip,waist=frame*shape.waist,shoulder=frame*shape.shoulder,d=shape.depth,r=shape.slope;
        b.Loft(fabric,Cloth,(-.087f,.184f*hips,-.134f,.119f*d,.094f),(-.048f,.195f*hips,-.143f,.125f*d,.108f),
            (.036f,.19f*hips,-.139f,.129f*d,.115f),(.138f,.168f*waist,-.121f,.127f*d,.094f),
            (.22f,.17f*waist,-.117f,.13f*d,.103f),(.342f,.191f*waist,-.14f,.151f*d,.124f),
            (.435f,.203f*shoulder,-.139f,.149f*d,.132f),(.493f-r,.207f*shoulder,-.111f,.118f,.093f),
            (.537f-r*.33f,.157f*shoulder,-.096f,.104f,.084f),(.574f,.084f,-.063f,.077f,.052f));
        int hem=CastMix(fabric,ink,.38f);
        b.Loft(hem,Cloth,(-.098f,.184f*hips,-.139f,.12f*d,.089f),(-.064f,.194f*hips,-.143f,.127f*d,.105f));
        int under=CastMix(skin,0x684338,.24f);
        float neck=cut is StreetCut.Peacoat or StreetCut.Gilet?.062f:.051f;
        b.Loft(under,Skin,(.51f,.075f,-.054f,.088f,.061f),(.58f,neck+.005f,-.051f,.071f,neck),
            (.63f,neck,-.042f,.078f,neck),(.654f,neck+.004f,-.038f,.092f,neck));
        if(cut is StreetCut.Shopper or StreetCut.Headset or StreetCut.Blazer){
            int collar=cut==StreetCut.Shopper?0xd4c0a3:cut==StreetCut.Blazer?0x30494e:hem;
            b.Loft(collar,Cloth,(.54f,.118f,-.096f,.104f,.095f),(.575f,.102f,-.079f,.111f,.087f),(.598f,.091f,-.072f,.101f,.081f));
        }else if(cut is StreetCut.Windbreaker or StreetCut.Daypack or StreetCut.Mac){
            b.Loft(hem,Cloth,(.524f,.120f,-.105f,.122f,.102f),(.56f,.117f,-.106f,.135f,.108f),(.593f,.102f,-.092f,.121f,.096f));
            // The zip tracks the actual loft sections rather than a straight
            // box cutting through the collar and showing as scattered dots.
            b.Piece(hem,Cloth,new(-5,-63,129*d),new(5,-63,129*d),new(-5,135,130*d),new(5,135,130*d),
                new(-5,220,133*d),new(5,220,133*d),new(-5,343,155*d),new(5,343,155*d),
                new(-5,435,153*d),new(5,435,153*d),new(-5,493-r*1000,123),new(5,493-r*1000,123),
                new(-5,535,125),new(5,535,125));
            b.Box(.007f,.492f-r,.126f,.011f,.027f,.009f,CastMix(hem,0xb2aba2,.37f),Metal,0,0,.78f);
        }
        if(cut==StreetCut.Wrap){
            // Low contrast woven placket and two offset pockets on the long side.
            b.Stroke(hem,Cloth,7.3f,4.2f,new(-17,390,154),new(14,150,149),new(12,-202,193),.9f,.61f,segments:5);
            for(int s=-1;s<=1;s+=2)b.Stroke(hem,Cloth,6.1f,3.8f,new(s*87,4,142),new(s*133,39,127),new(s*148,83,100),.66f,.50f,segments:4);
        }
        if(cut==StreetCut.Shopper){
            int seam=CastMix(fabric,0xe2be90,.22f);
            for(int i=0;i<5;i++)b.Orb(0,.079f+.079f*i,.138f*d,.009f,.009f,.004f,seam,Cloth,0,6,3);
            b.Stroke(seam,Cloth,17f,9f,new(-167,321,103),new(-131,205,127),new(-137,21,99),.65f,.57f,segments:5);
        }
    }

    static void TailoredStreetLeg(Forms b,Figure f,int pants,bool calf,int side){
        var cut=f.outfit.cut;
        (float top,float knee,float cuff,float depth) size=cut switch {
            StreetCut.Wrap       =>(.93f,.88f,.91f,.94f), // narrow straight leg below wool
            StreetCut.Shopper    =>(1.12f,1.10f,1.06f,1.04f),
            StreetCut.Daypack    =>(.98f,.95f,.89f,1f),
            StreetCut.Windbreaker=>(.96f,.87f,.82f,.92f), // running trousers with tight ankle
            StreetCut.Peacoat    =>(1.11f,1.055f,1.07f,1.06f),
            StreetCut.Gilet      => (1.13f,1.03f,1.13f,1.065f),
            StreetCut.Mac        =>(.951f,.92f,.91f,.94f),
            StreetCut.Headset    =>(1.12f,1.11f,1.06f,1f),
            _                    =>(.965f,.952f,.923f,.97f)
        };
        float w=size.top,k=size.knee,a=size.cuff,d=size.depth;
        if(!calf){
            b.Loft(pants,Cloth,(-.494f,.052f*k,-.045f,.048f,.038f),(-.451f,.067f*k,-.067f,.082f*d,.060f),
                (-.370f,.071f*k,-.067f,.077f*d,.059f),(-.234f,.082f*w,-.083f,.102f*d,.073f),
                (-.112f,.092f*w,-.101f,.104f*d,.086f),(.022f,.091f*w,-.099f,.097f*d,.081f),
                (.064f,.063f,-.055f,.066f,.052f));
            if(cut is StreetCut.Gilet or StreetCut.Headset){
                // Patch hangs on the outside of each actual thigh, not a floating block.
                int patch=CastMix(pants,0x111c25,cut==StreetCut.Gilet?.28f:.19f);
                float edge=side*.071f*w;
                b.Box(edge,-.225f,-.001f,.014f,.139f,.094f,patch,Cloth,0,0,.89f);
                b.Box(edge+side*.006f,-.165f,.001f,.014f,.031f,.100f,CastMix(patch,0x877862,.24f),Cloth);
            }
        }else{
            b.Loft(pants,Cloth,(-.426f,.054f*a,-.063f,.053f,.049f),(-.402f,.061f*a,-.069f,.057f,.055f),
                (-.365f,.058f*a,-.069f,.051f,.054f),(-.188f,.065f*k,-.089f,.060f*d,.060f),
                (-.111f,.07f*k,-.091f,.064f*d,.064f),(-.045f,.068f*k,-.072f,.070f*d,.062f),
                (.025f,.057f*k,-.059f,.061f*d,.052f));
            if(cut is StreetCut.Windbreaker or StreetCut.Headset){
                int band=CastMix(pants,f.outfit.trim,cut==StreetCut.Windbreaker?.66f:.23f);
                b.Stroke(band,Cloth,4.3f,2.1f,new(side*64*k,-56,23),new(side*69*k,-205,24),
                    new(side*55*a,-367,21),.55f,.71f,new(side,.05f,0),5);
            }
        }
    }

    static void TailoredStreetShoe(Forms b,Figure f,int leather){
        var cut=f.outfit.cut;
        bool trainer=cut is StreetCut.Daypack or StreetCut.Windbreaker or StreetCut.Headset;
        bool boot=cut is StreetCut.Wrap or StreetCut.Gilet or StreetCut.Mac;
        float h=trainer?.048f:boot?.184f:.078f;
        float toe=cut==StreetCut.Headset?.191f:cut==StreetCut.Windbreaker?.183f:.181f;
        float w=trainer?.065f:cut==StreetCut.Blazer?.052f:.061f;
        int baseShade=trainer?(cut==StreetCut.Windbreaker?0x92908a:0xb8ae96):0x2a2723;
        int sole=trainer?CastMix(baseShade,0x2c3638,.3f):0x241e1b;
        leather=trainer?cut==StreetCut.Headset?0x3e4544:0x36434c:cut==StreetCut.Peacoat?0x4b362b:leather;
        // Maintain -85 mm contact and the same heel/ankle pivot used by Plant.
        b.Loft(sole,0,(-.085f,w*.86f,-.077f,toe-.009f,.048f),(-.069f,w,-.084f,toe+.009f,.05f),
            (-.055f,w,-.083f,toe+.006f,.054f));
        b.Loft(leather,Leather,(-.061f,w,-.082f,toe+.002f,.053f),(-.026f,w*.98f,-.081f,toe-.004f,.055f),
            (-.006f,w*.95f,-.078f,toe-.033f,.054f),(.024f,w*.96f,-.074f,.075f,.055f),
            (.061f,w*.97f,-.069f,.052f,.05f),(Max(.067f,h),w,-.069f,.047f,.05f));
        if(trainer){
            b.Box(0,-.061f,toe-.009f,w*1.52f,.009f,.013f,baseShade,Cloth,0,0,.88f);
            b.Stroke(f.outfit.trim,Cloth,5f,3.9f,new(0,42,-64),new(4,-3,-76),new(0,-35,-82),.9f,.84f,segments:4);
        }
        if(trainer||cut==StreetCut.Gilet||cut==StreetCut.Peacoat){
            int thread=trainer?0xc1b39b:0x806143;
            for(int j=0;j<3;j++)b.Box(0,.032f-j*.009f,.069f+.018f*j,w*.95f,.0057f,.007f,thread,Cloth,0,(j%2==0?1:-1)*10);
        }
    }
}
