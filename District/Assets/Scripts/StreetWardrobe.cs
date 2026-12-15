using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;

public partial class District {
    // Only the route walkers opt in. Keep their original height/build, phase, contact
    // envelope and random stream. The café, rally and other staged extras stay authored.
    enum StreetCut { None, Wrap, Shopper, Daypack, Windbreaker, Peacoat, Gilet, Mac, Headset, Blazer }
    readonly struct Walkwear {
        public readonly StreetCut cut;
        public readonly int shell,sleeve,trim,hair,denim;
        public readonly bool alternate;
        public bool Active=>cut!=StreetCut.None;
        public bool Hat=>cut is StreetCut.Wrap or StreetCut.Daypack or StreetCut.Peacoat or StreetCut.Windbreaker;

        public Walkwear(int id,Look style,int cloth){
            // Adjacent members of the same size class take different cuts. A second,
            // slower beat changes knits and hair without locking them to skin tone.
            bool second=(id/4)%2!=0;
            alternate=(id/8+id%3)%2==0;
            cut=style switch{
                Look.Trench=>second?StreetCut.Shopper:StreetCut.Wrap,
                Look.Hiker=>second?StreetCut.Windbreaker:StreetCut.Daypack,
                Look.Cap=>second?StreetCut.Peacoat:StreetCut.Gilet,
                Look.Rain=>StreetCut.Mac,
                Look.Jersey=>StreetCut.Headset,
                _=>StreetCut.Blazer
            };
            shell=cloth;sleeve=cloth;trim=alternate?0xe1b069:0xeadaad;
            hair=alternate?0x382723:0x865037;
            denim=alternate?0x364455:0x282e39;
            switch(cut){
                case StreetCut.Wrap:
                    trim=alternate?0xc15741:0xe1c894;
                    hair=alternate?0x2d2726:0xaa7b52;break;
                case StreetCut.Shopper:
                    hair=alternate?0xc4b49f:0x564239;trim=0xe6d6ae;break;
                case StreetCut.Daypack:
                    trim=alternate?0xcd572f:0xf0cd88;break;
                case StreetCut.Windbreaker:
                    sleeve=0x343e4a;trim=alternate?0xbcc9c1:0xddab5e;break;
                case StreetCut.Peacoat:
                    shell=sleeve=alternate?0x38435a:0x4c4946;
                    hair=alternate?0xaea693:0xd9cdb7;trim=alternate?0xb74e38:0x809c88;denim=0x524637;break;
                case StreetCut.Gilet:
                    hair=alternate?0x817569:0x4e3e32;
                    sleeve=alternate?0xafa690:0x526576;trim=0x283237;break;
                case StreetCut.Mac:
                    shell=sleeve=second?0xb05a47:0x52847a;
                    trim=alternate?0x7d3648:0x28586d;break;
                case StreetCut.Headset:
                    sleeve=alternate?0xcfbf9e:0xaaa590;trim=alternate?0xe67c45:0xd4aa58;
                    hair=alternate?0x28232b:0x603322;break;
                case StreetCut.Blazer:
                    hair=alternate?0x2c2526:0xa19788;trim=0xcfc6b9;break;
            }
            if(classicStreetPeople)return;
            // Accents identify a cut at playing scale. No logos or textures.
            switch(cut){
                case StreetCut.Wrap:
                    shell=sleeve=alternate?0x835046:0x4a6170;trim=alternate?0xccb27c:0xc88165;
                    hair=alternate?0x644338:0x342628;denim=0x343b43;break;
                case StreetCut.Shopper:
                    shell=sleeve=alternate?0x843d4b:0x506660;trim=0xc6ae8f;
                    hair=alternate?0xbcb4a8:0x8c8173;denim=alternate?0x776b55:0x675852;break;
                case StreetCut.Daypack:
                    shell=sleeve=alternate?0x344c56:0x864532;trim=alternate?0xd0a466:0xc76c41;
                    denim=alternate?0x414951:0x3d4c48;break;
                case StreetCut.Windbreaker:
                    shell=alternate?0x567c8c:0x676581;sleeve=alternate?0x304957:0x363c57;
                    trim=alternate?0xd2caaa:0xb7bd9c;denim=0x385265;break;
                case StreetCut.Peacoat:
                    shell=sleeve=alternate?0x323d51:0x57524d;trim=alternate?0x925746:0xa9a889;
                    hair=alternate?0xa2978b:0xb0a79d;denim=alternate?0x554838:0x464349;break;
                case StreetCut.Gilet:
                    shell=alternate?0x697052:0x946852;sleeve=alternate?0xb1a78e:0x627684;
                    hair=alternate?0x787167:0x4f4239;trim=0x42494b;denim=0x414851;break;
                case StreetCut.Mac:
                    shell=sleeve=alternate?0x8d5063:0x49837e;trim=alternate?0x71404f:0x315e70;
                    denim=alternate?0x4f4350:0x3b414a;break;
                case StreetCut.Headset:
                    shell=alternate?0x55787b:0x665169;sleeve=alternate?0xc8b59b:0xa7a0ad;
                    trim=alternate?0xbc8566:0xb39671;denim=alternate?0x624f49:0x5c514b;break;
                case StreetCut.Blazer:
                    shell=sleeve=alternate?0x6a6951:0x66767d;hair=alternate?0x76685f:0x4e4541;
                    trim=0xc8bc9e;denim=alternate?0x474952:0x5b5863;break;
            }
        }
    }

    // One torso mesh. Broad shapes are intentional: at street zoom a torso
    // spans only about twenty pixels. Lofts use metres, cloth panels use mm.
    static void StreetLayers(Forms b,Figure f){
        var kit=f.outfit;
        int shell=kit.shell,trim=kit.trim,dark=CastMix(shell,0x151d27,.42f);
        float w=f.build;
        void Collar(int c){
            b.Loft(c,Cloth,(.492f,.134f,-.134f,.146f,.107f),(.548f,.157f,-.153f,.16f,.144f),
                (.595f,.146f,-.144f,.165f,.124f),(.631f,.116f,-.101f,.116f,.1f));
        }
        void Hood(int lining){
            b.Loft(dark,Cloth,(.265f,.08f,-.174f,-.12f,.023f),(.425f,.164f,-.229f,-.083f,.071f),
                (.54f,.176f,-.205f,-.045f,.076f),(.585f,.137f,-.158f,.031f,.077f));
            if(NewStreetFigure(f)){
                int edge=CastMix(dark,lining,.36f);
                b.Stroke(edge,Cloth,9,7,new(-130,521,-172),new(0,462,-237),new(130,521,-172),.51f,.51f,new(0,0,-1),5);
            }else{
                b.Loft(lining,Cloth,(.517f,.176f,-.217f,-.114f,.048f),(.548f,.17f,-.21f,-.04f,.072f),
                    (.589f,.139f,-.153f,.025f,.075f));
                b.Loft(dark,Cloth,(.569f,.107f,-.131f,0,.052f),(.596f,.106f,-.117f,.01f,.061f));
            }
        }
        switch(kit.cut){
            case StreetCut.Wrap:
                b.Loft(shell,Cloth,(-.298f,.23f,-.194f,.21f,.136f),(-.224f,.213f,-.183f,.187f,.129f),
                    (-.05f,.19f,-.15f,.143f,.111f),(.14f,.157f,-.13f,.138f,.105f));
                b.Loft(dark,Cloth,(.071f,.178f,-.149f,.146f,.104f),(.122f,.168f,-.136f,.147f,.106f));
                Collar(trim);
                b.Piece(trim,Cloth,new(-114,511,119),new(-13,515,173),new(-60,352,155),new(24,375,162),
                    new(48,191,136),new(105,220,117),new(79,142,129),new(132,161,96));
                b.Piece(trim,Cloth,new(-44,508,-155),new(41,515,-152),new(-89,371,-146),new(-11,372,-151),
                    new(-125,267,-113),new(-52,248,-141));
                break;
            case StreetCut.Shopper:
                Collar(0xebe2cb);
                // Folded canvas tote hangs from both straps on the same shoulder.
                b.Loft(trim,Cloth,(-.108f,.143f,-.247f,-.116f,.037f),(.068f,.157f,-.241f,-.134f,.047f),
                    (.213f,.162f,-.232f,-.121f,.033f));
                b.Box(0,-.071f,-.246f,.266f,.066f,.013f,0x945036,Cloth);
                for(int s=-1;s<=1;s+=2)
                    b.Stroke(0xb59868,Cloth,14,9,new(105*s,172,-232),new(-178,468,-216),new(-141,523,-68),1,1);
                b.Rod(new(-.141f,.526f,-.072f),new(-.139f,.517f,.09f),.015f,0xb59868);
                break;
            case StreetCut.Daypack:
                b.Loft(0x293f47,Cloth,(.018f,.129f,-.241f,-.11f,.058f),(.059f,.169f,-.308f,-.1f,.09f),
                    (.373f,.157f,-.294f,-.11f,.083f),(.467f,.122f,-.247f,-.104f,.069f));
                b.Loft(trim,Cloth,(.073f,.124f,-.331f,-.251f,.039f),(.216f,.12f,-.33f,-.259f,.032f),
                    (.25f,.095f,-.312f,-.238f,.036f));
                b.Box(0,.204f,-.333f,.157f,.015f,.009f,0x333438);
                for(int s=-1;s<=1;s+=2){
                    b.Stroke(ink,Cloth,33,24,new(121*s,376,-226),new(165*s,682,-9),new(136*s,396,136),1,1);
                    b.Stroke(ink,Cloth,26,17,new(136*s,400,136),new(120*s,242,132),new(167*s,93,13),.71f,1);
                }
                break;
            case StreetCut.Windbreaker:
                if(NewStreetFigure(f)){
                    // Straight front zip, short reflective panels on both sleeves.
                    // The contrast lives on the garment, not a second torso shell.
                    for(int s=-1;s<=1;s+=2)
                        b.Stroke(dark,Cloth,6.6f,3.8f,new(75*s,117,129),new(109*s,143,126),new(132*s,178,112),.64f,.54f,segments:4);
                }else{
                    b.Loft(0x343e4a,Cloth,(.335f,.2f*w,-.151f,.161f,.123f),(.454f,.212f*w,-.133f,.15f,.119f),
                        (.52f,.181f*w,-.121f,.122f,.105f),(.559f,.119f,-.091f,.091f,.081f));
                    b.Loft(trim,Cloth,(.308f,.196f*w,-.149f,.158f,.12f),(.352f,.202f*w,-.153f,.165f,.12f));
                }
                Hood(trim);
                break;
            case StreetCut.Peacoat:
            case StreetCut.Blazer:
                bool full=kit.cut==StreetCut.Peacoat;
                if(full)b.Loft(shell,Cloth,(-.164f,.227f,-.199f,.196f,.113f),(.066f,.237f,-.161f,.166f,.139f),
                    (.357f,.24f,-.17f,.17f,.13f),(.459f,.212f,-.152f,.149f,.118f));
                else b.Piece(trim,Cloth,new(-109,535,114),new(109,535,114),
                    new(-58,457,155),new(58,457,155),new(-6,321,149),new(6,321,149));
                for(int s=-1;s<=1;s+=2){
                    b.Piece(dark,Cloth,new(92*s,564,96),new(158*s,498,116),new(85*s,454,156),
                        new(166*s,432,138),new(9*s,247,177),new(19*s,251,173));
                    if(full)for(int j=0;j<3;j++)
                        b.Orb(s*.055f,.013f+.093f*j,.171f,.013f,.013f,.007f,0xc0ad8e,Metal,0,6,3);
                }
                if(full)Collar(trim);
                break;
            case StreetCut.Gilet:
                if(NewStreetFigure(f)){
                    // One continuous down-filled shell, no overlapping caps.
                    float x=.19f*w;
                    b.Loft(shell,Cloth,(-.088f,x,-.158f,.141f,.119f),(-.052f,x+.015f,-.185f,.165f,.131f),
                        (.02f,x-.007f,-.157f,.144f,.112f),(.061f,x+.016f,-.186f,.17f,.133f),
                        (.134f,x-.012f,-.152f,.149f,.112f),(.175f,x+.003f,-.182f,.181f,.129f),
                        (.249f,x-.009f,-.159f,.159f,.116f),(.286f,x+.009f,-.186f,.178f,.132f),
                        (.36f,x,-.165f,.156f,.118f),(.407f,x+.012f,-.167f,.159f,.128f),(.466f,x-.009f,-.138f,.141f,.118f));
                }else for(int i=0;i<5;i++){
                    float y=-.086f+.111f*i,x=.19f*w-(i==2?.019f:0);
                    b.Loft(shell,Cloth,(y,x,-.16f,.145f,.12f),(y+.05f,x+.013f,-.191f,.17f,.138f),
                        (y+.106f,x+.002f,-.163f,.149f,.117f));
                }
                Collar(trim);b.Box(0,.192f,.17f,.022f,.558f,.019f,trim,Cloth);
                break;
            case StreetCut.Mac:
                b.Loft(shell,Cloth,(-.202f,.206f,-.171f,.176f,.104f),(-.096f,.202f,-.155f,.148f,.108f),
                    (.033f,.195f,-.142f,.139f,.106f));
                Hood(0xe5c987);
                break;
            case StreetCut.Headset:
                b.Loft(trim,Cloth,(-.079f,.19f,-.148f,.129f,.115f),(-.049f,.192f,-.151f,.131f,.118f));
                if(!NewStreetFigure(f))b.Loft(kit.sleeve,Cloth,(.492f,.219f*w,-.12f,.131f,.102f),(.538f,.166f*w,-.102f,.114f,.085f),
                    (.572f,.09f,-.083f,.085f,.079f));
                // A compact sling across the upper back, not the hero's waist bag.
                b.Stroke(ink,Cloth,24,17,new(-146,526,87),new(-162,607,-41),new(-110,441,-156),1,1);
                b.Piece(ink,Cloth,new(-167,525,89),new(-126,549,91),new(-126,427,149),new(-73,457,160),
                    new(-55,359,165),new(0,389,165),new(24,286,148),new(81,318,153),
                    new(109,196,118),new(145,247,101),new(148,146,69),new(169,203,19));
                b.Stroke(0x332832,Cloth,86,59,new(-123,446,-123),new(36,326,-237),new(164,189,-47),.55f,.5f);
                b.Stroke(trim,Cloth,10,6,new(-89,423,-206),new(0,366,-259),new(103,291,-192),.73f,.78f);
                break;
        }
    }

    static void StreetHair(Forms b,Walkwear kit){
        int hair=kit.hair,shine=CastMix(hair,0xe6bf8c,.21f);
        switch(kit.cut){
            case StreetCut.Daypack:
            case StreetCut.Wrap:
                int knit=kit.cut==StreetCut.Wrap?0x363741:kit.trim;
                b.Loft(knit,Cloth,(.128f,.105f,-.119f,.126f,.098f),(.223f,.105f,-.124f,.13f,.096f),
                    (.274f,.077f,-.112f,.082f,.074f),(.293f,.033f,-.074f,.017f,.029f));
                b.Loft(CastMix(knit,0xffefd7,.17f),Cloth,(.116f,.111f,-.124f,.133f,.104f),
                    (.139f,.114f,-.129f,.136f,.11f),(.17f,.111f,-.128f,.132f,.109f));
                if(kit.cut==StreetCut.Wrap)
                    b.Stroke(hair,Cloth,54,51,new(0,125,-85),new(60,12,-139),new(28,-49,-184),.3f,.83f);
                break;
            case StreetCut.Shopper:
            case StreetCut.Mac:
                if(kit.cut==StreetCut.Mac&&kit.alternate){
                    b.Orb(0,.176f,-.099f,.064f,.056f,.062f,hair,Cloth);
                    b.Stroke(hair,Cloth,48,42,new(0,183,-134),new(-46,104,-196),new(-31,-41,-123),.2f,.81f);
                    b.Orb(0,.164f,-.143f,.036f,.027f,.034f,kit.trim,Cloth);
                    break;
                }
                b.Loft(hair,Cloth,(.018f,.108f,-.126f,-.009f,.056f),(.074f,.117f,-.131f,.027f,.078f),
                    (.164f,.105f,-.114f,.041f,.076f),(.219f,.077f,-.087f,.068f,.072f));
                for(int s=-1;s<=1;s+=2){
                    b.Stroke(hair,Cloth,35,48,new(55*s,192,60),new(117*s,157,24),new(85*s,15,37),.42f,.93f);
                    b.Stroke(shine,Cloth,9,7,new(16*s,229,68),new(119*s,197,75),new(98*s,65,56),.1f,.1f);
                }
                break;
            case StreetCut.Peacoat:
            case StreetCut.Windbreaker:
                bool flat=kit.cut==StreetCut.Peacoat;
                int cap=flat?0x634733:0x313947;
                b.Loft(cap,Cloth,(.134f,.112f,-.122f,.127f,.104f),(.192f,.116f,-.13f,.139f,.108f),
                    (.238f,.094f,-.117f,.114f,.092f),(.265f,.055f,-.081f,.056f,.053f));
                b.Orb(0,.147f,.128f,.101f,.017f,flat?.067f:.102f,flat?0x3c3028:kit.trim,Cloth);
                if(flat){
                    b.Orb(0,.186f,.043f,.124f,.06f,.133f,cap,Cloth);
                    for(int s=-1;s<=1;s+=2)
                        b.Stroke(hair,Cloth,13,9,new(0,61,109),new(19*s,69,117),new(44*s,47,94),.25f,1);
                }
                break;
            case StreetCut.Headset:
                // The band must read across the crown, not just as two tinted ears.
                for(int s=-1;s<=1;s+=2){
                    b.Stroke(kit.trim,Cloth,17,14,new(0,263,3),new(124*s,265,8),new(107*s,105,6),.82f,1);
                    b.Orb(s*.103f,.11f,.01f,.034f,.062f,.052f,ink,Cloth);
                    b.Orb(s*.128f,.11f,.01f,.018f,.052f,.043f,kit.trim,Cloth);
                }
                break;
            default:
                // Greying temples, offset part, eye line under acetate frames.
                for(int s=-1;s<=1;s+=2){
                    b.Stroke(shine,Cloth,18,11,new(62*s,183,71),new(99*s,147,50),new(88*s,98,19),.4f,1);
                    b.Box(s*.039f,.117f,.107f,.075f,.008f,.009f,ink);
                    b.Rod(new(s*.076f,.116f,.107f),new(s*.087f,.107f,.015f),.005f,ink);
                }
                b.Stroke(shine,Cloth,13,11,new(-62,190,84),new(5,270,105),new(75,195,43),.2f,.37f);
                break;
        }
    }

    // Only animate local joints after the leg solver. Walking, yielding and
    // impact/rejoin all keep their simulation positions and exact stride.
    void PasserbyPose(Figure f,float dt,bool first){
        float u=Repeat(.47f*f.seed+clock/(6.7f+.83f*Cos(f.seed)),2);
        float glance=Ramp(.06f,.13f,u)*(1-Ramp(.214f,.308f,u));
        if(glance>0){
            float side=f.outfit.alternate?-1:1;
            f.head.localRotation*=Quaternion.Euler(-3*glance,26*glance*side,2*glance*side);
            f.chest.localRotation*=Quaternion.Euler(0,6*glance*side,0);
        }
        if(f.outfit.cut==StreetCut.Headset){
            float touch=Ramp(.455f,.546f,u)*(1-Ramp(.61f,.723f,u));
            if(touch>0){
                f.sleeve[1].localRotation=Quaternion.Slerp(f.sleeve[1].localRotation,Quaternion.Euler(1,-51,113),touch);
                f.arm[1].localRotation=Quaternion.Slerp(f.arm[1].localRotation,Quaternion.Euler(-169,-10,52),touch);
            }
        }
        if(f.outfit.cut!=StreetCut.Mac)return;

        // Start on falling rain, not puddles or the forecast. Slightly stagger
        // thresholds and keep hysteresis to avoid a whole row popping together.
        float rain=Zlin.Atmosphere.Atmosphere.State.RainIntensity;
        float threshold=.105f+.06f*Sin(f.seed);
        f.sheltering=rain>threshold*(f.sheltering?.4f:1);
        float prev=f.canopy;
        f.canopy=first?(f.sheltering?1:0):MoveTowards(prev,f.sheltering?1:0,dt*1.14f);
        // Impact takes the whole object out of play. Weather only owns its
        // renderer, so recovering on a dry street cannot bring back a canopy.
        if(first||(prev>0)!=(f.canopy>0))f.umbrella.GetComponent<MeshRenderer>().enabled=f.canopy>0;
        if(f.canopy<=0)return;
        float lift=Ramp(0,.62f,f.canopy),spread=Ramp(.5f,1,f.canopy);
        f.sleeve[1].localRotation=Quaternion.Slerp(f.sleeve[1].localRotation,Quaternion.Euler(-2,0,9),lift);
        f.arm[1].localRotation=Quaternion.Slerp(f.arm[1].localRotation,Quaternion.Euler(-98,0,0),lift);
        f.umbrella.position=f.arm[1].TransformPoint(-.011f,-.327f,.045f);
        float radius=Ramp(0,.27f,f.canopy)*.17f+.83f*spread;
        f.umbrella.localScale=new(Max(.01f,radius),Max(.01f,lift),Max(.01f,radius));
    }
}
