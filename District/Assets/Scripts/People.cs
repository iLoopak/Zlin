using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    const int Cloth=15,Leather=16,Skin=17;
    const int ink=0x202935,ochre=0xd69932;
    enum Look { Courier, Trench, Hiker, Cap, Rain, Server, Guest, Jersey }
    sealed class Figure {
        public Look style;
        public CastRole role;
        public Transform root,chest,head,umbrella,contactShade;
        public readonly Transform[] thigh=new Transform[2],shin=new Transform[2],boot=new Transform[2],
            sleeve=new Transform[2],arm=new Transform[2],shade=new Transform[2];
        public V previous;
        public bool ready;
        public bool streetCast;
        public Walkwear outfit;
        public Forms.ZankaPortrait zankaPortrait;
        public float canopy;
        public bool sheltering;
        public float scale,build,seed,phase,pace,weight,heading,turn;
        public Sole left,right;
        public float lean;
    }
    Figure hero;

    // Root sits under the feet. Body parts use metres relative to their anatomical pivots.
    Figure Dress(Look style,int fabric,int id,float height=1.81f,float build=1,CastRole role=CastRole.Extra,Walkwear outfit=default){
        bool player=style==Look.Courier;
        if(player)role=CastRole.Vojta;
        if(style==Look.Server){role=CastRole.Zanka;fabric=0x353439;}
        var f=new Figure{style=style,role=role,scale=height/1.81f,build=build,seed=id*2.39996f,phase=Repeat(.245f+id*.38197f,1)};
        f.outfit=outfit;
        f.streetCast=outfit.Active||role!=CastRole.Extra&&UseStreetCast();
        if(role==CastRole.Zanka&&ZankaPortraitEnabled)f.zankaPortrait=Forms.LoadZankaPortrait(f.streetCast);
        var dagmar=role==CastRole.Dagmar?DagmarHead(f.streetCast):null;
        f.root=new GameObject(style.ToString()).transform;
        f.root.localScale=Vector3.one*f.scale;
        int skin=id%5==2?0xa56845:id%3==1?0xd3966f:0xe1aa82;
        int hair=id%3==1?0x753d26:id%3==2?0x231e21:0x372623;
        if(style==Look.Cap)hair=0x938776;
        if(role!=CastRole.Extra)skin=PortraitCut(role).skin;
        int pants=player?0x273440:style==Look.Hiker?0x435367:style==Look.Cap?0x4c4239:0x30313e;
        int shoes=style switch {Look.Courier=>0x623620,Look.Trench=>0x4c2624,Look.Hiker=>0x343a35,
            Look.Rain=>0x79503b,Look.Jersey=>0x462f2b,_=>0x272326};
        if(outfit.Active){fabric=outfit.shell;hair=outfit.hair;pants=outfit.denim;}
        var b=new Forms(f.streetCast);
        float w=build;
        if(dagmar!=null){
            fabric=0xab754c;
            DagmarCoat(b,fabric);
        }
        else if(player)CourierShell(b);
        else if(f.zankaPortrait!=null)ZankaShirt(b,fabric,skin,style!=Look.Server);
        else if(NewStreetFigure(f))TailoredStreetTorso(b,f,fabric,skin);
        else{
            b.Loft(fabric,Cloth,(-.083f,.184f*w,-.134f,.119f,.094f),(-.048f,.195f*w,-.143f,.125f,.108f),
                (.036f,.19f*w,-.139f,.129f,.115f),(.138f,.168f*w,-.121f,.125f,.094f),
                (.22f,.17f*w,-.117f,.129f,.103f),(.342f,.191f*w,-.14f,.15f,.127f),
                (.435f,.203f*w,-.139f,.149f,.132f),(.493f,.209f*w,-.111f,.118f,.093f),
                (.537f,.157f*w,-.096f,.104f,.084f),(.574f,.084f,-.062f,.077f,.052f));
            b.Loft(ink,Cloth,(-.097f,.185f*w,-.139f,.121f,.089f),(-.065f,.192f*w,-.143f,.125f,.098f));
            if(role==CastRole.Extra)b.Rod(new(0,.499f,.014f),new(0,.669f,.016f),.071f,skin,0,12,.87f);
            else{
                float neck=role==CastRole.Zanka||role==CastRole.Patrik?.048f:.059f;
                b.Loft(CastMix(skin,0x684338,.26f),Skin,(.496f,.089f,-.06f,.091f,.074f),
                    (.58f,neck+.003f,-.056f,.069f,neck),(.63f,neck,-.046f,.075f,neck),
                    (.684f,neck+.006f,-.046f,.083f,neck),(.712f,neck+.011f,-.043f,.07f,neck));
            }
            if(role==CastRole.Extra){
                b.Loft(fabric,Cloth,(.5f,.132f,-.119f,.135f,.105f),(.56f,.128f,-.112f,.146f,.11f),(.61f,.108f,-.091f,.123f,.103f));
                b.Loft(ink,Cloth,(.597f,.112f,-.1f,.133f,.099f),(.619f,.105f,-.094f,.119f,.098f));
            }
            if(style==Look.Hiker||style==Look.Rain){
                b.Rod(new(0,-.071f,.126f),new(0,.217f,.133f),.008f,ink);
                b.Rod(new(0,.217f,.133f),new(0,.392f,.154f),.008f,ink);
                b.Rod(new(0,.392f,.154f),new(0,.577f,.145f),.008f,ink);
                for(int s=-1;s<=1;s+=2){
                    b.Rod(new(s*.085f,.017f,.129f),new(s*.148f*w,.114f,.101f),.01f,ink);
                }
            }
        }
        if(outfit.Active)StreetLayers(b,f);
        else if(role==CastRole.Extra)Layers(b,f,fabric);
        else if(f.zankaPortrait==null&&dagmar==null)Wardrobe(b,f,fabric);
        else if(style==Look.Server)ZankaApron(b);
        var (headScale,jacket,shoulder,sleeve)=CastFit(role);
        if(jacket!=1)b.StretchCast(new(jacket,1,1));
        f.chest=b.Finish("Jacket",f.root);
        f.head=role switch {
            CastRole.Extra=>NewStreetFigure(f)?TailoredStreetFace(f,skin,hair):Head(f,skin,hair),
            CastRole.Vojta=>Vojta.Sculpt(f),
            CastRole.Zanka when f.zankaPortrait!=null=>f.zankaPortrait.Attach(f.chest),
            CastRole.Dagmar when dagmar!=null=>dagmar.Attach(f.chest),
            _=>PortraitHead(f)
        };
        // Scale around the base of the chin; do not move the neck pivot.
        f.head.localScale=outfit.Active?new Vector3(1.06f,1.05f,1.05f):headScale;
        if(outfit.Active)fabric=outfit.sleeve;
        for(int i=0;i<2;i++)Limbs(f,i,fabric,pants,shoes,skin,shoulder,sleeve,dagmar!=null);
        var shadow=new Forms();
        shadow.Spot(0,.013f,0,1.47f,1.26f,0x110e1c,.56f);
        shadow.Spot(.031f,.014f,-.067f,.89f,.863f,0x14111b,.47f);
        f.contactShade=shadow.Finish("Contact",f.root,true);
        if(style==Look.Rain)f.umbrella=Umbrella(f);
        return f;
    }
    Transform Head(Figure f,int skin,int hair){
        var b=new Forms(f.streetCast);
        // Chin, cheekbone, temple and crown. The head is about 1/7.4 of stature.
        b.Loft(skin,Skin,(0,.037f,.021f,.086f,.029f),(.027f,.059f,-.036f,.098f,.05f),
            (.071f,.075f,-.075f,.103f,.071f),(.122f,.085f,-.092f,.102f,.081f),
            (.176f,.084f,-.088f,.094f,.079f),(.213f,.063f,-.06f,.067f,.061f));
        for(int s=-1;s<=1;s+=2){
            b.Orb(s*.082f,.094f,.002f,.015f,.029f,.019f,skin,Skin);
            b.Rod(new(s*.019f,.123f,.103f),new(s*.051f,.126f,.098f),.0039f,hair);
            b.Rod(new(0,.046f,.102f),new(s*.023f,.048f,.1f),.0028f,0x894637);
            b.Rod(new(s*.077f,.161f,.063f),new(s*.078f,.108f,.037f),.009f,hair);
            b.Box(s*.035f,.108f,.102f,.017f,.008f,.006f,0x4c3027);
        }
        b.Box(0,.087f,.109f,.031f,.053f,.031f,skin,Skin,0,0,.49f,-.014f);
        b.Loft(hair,Cloth,(.05f,.066f,-.092f,-.026f,.035f),(.114f,.091f,-.109f,.031f,.069f),
            (.169f,.094f,-.105f,.098f,.088f),(.202f,.088f,-.096f,.114f,.08f),
            (.232f,.057f,-.059f,.089f,.055f),(.241f,.026f,-.012f,.056f,.024f));
        if(!f.outfit.Hat){
            b.Orb(-.032f,.196f,.077f,.067f,.039f,.047f,hair,Cloth);
            b.Orb(.035f,.211f,.047f,.052f,.036f,.066f,hair,Cloth);
        }
        if(f.outfit.Active)StreetHair(b,f.outfit);
        else Hair(b,f,hair);
        var head=b.Finish("Head",f.chest);head.localPosition=new(0,.625f,.029f);return head;
    }
    void Limbs(Figure f,int i,int fabric,int pants,int shoes,int skin,float shoulder,float sleeve,bool tailoredCoat){
        int side=i==0?-1:1;
        var b=new Forms(f.streetCast);
        bool fitted=f.role==CastRole.Vojta&&VojtaFit.Active;
        if(fitted)VojtaFit.Denim(b,side,false);
        else if(NewStreetFigure(f))TailoredStreetLeg(b,f,pants,false,side);
        else b.Loft(pants,Cloth,(-.494f,.052f,-.042f,.047f,.038f),(-.452f,.072f,-.068f,.083f,.061f),
            (-.377f,.071f,-.061f,.081f,.059f),(-.233f,.081f,-.082f,.089f,.08f),
            (-.111f,.093f,-.115f,.098f,.091f),(.017f,.091f,-.103f,.092f,.083f),(.067f,.064f,-.056f,.067f,.052f));
        f.thigh[i]=b.Finish("Hip",f.root);
        b=new Forms(f.streetCast);
        if(fitted)VojtaFit.Denim(b,side,true);
        else if(NewStreetFigure(f))TailoredStreetLeg(b,f,pants,true,side);
        else b.Loft(pants,Cloth,(-.427f,.056f,-.066f,.055f,.051f),(-.401f,.064f,-.069f,.057f,.055f),
            (-.365f,.055f,-.066f,.047f,.05f),(-.184f,.067f,-.093f,.055f,.063f),
            (-.119f,.072f,-.094f,.064f,.066f),(-.043f,.068f,-.073f,.071f,.064f),(.027f,.058f,-.06f,.061f,.057f));
        f.shin[i]=b.Finish("Knee",f.thigh[i]);f.shin[i].localPosition=Vector3.down*Upper;
        b=new Forms(f.streetCast);
        if(fitted)VojtaFit.Boot(b);
        else if(NewStreetFigure(f))TailoredStreetShoe(b,f,shoes);
        else{
            bool laced=f.style==Look.Hiker||f.style==Look.Courier||f.style==Look.Jersey||f.role==CastRole.Patrik;
            int sole=f.style==Look.Hiker||f.style==Look.Jersey||f.role==CastRole.Patrik?0xad9d80:0x242123;
            b.Loft(sole,0,(-.085f,.054f,-.079f,.18f,.048f),(-.07f,.061f,-.084f,.196f,.052f),(-.054f,.061f,-.085f,.194f,.055f));
            b.Loft(shoes,Leather,(-.061f,.061f,-.083f,.191f,.058f),(-.027f,.06f,-.08f,.184f,.056f),
                (-.006f,.057f,-.078f,.149f,.054f),(.033f,.056f,-.073f,.067f,.052f),(.081f,.058f,-.07f,.054f,.051f));
            if(laced)for(int j=0;j<3;j++)
                b.Box(0,.038f-j*.009f,.069f+.018f*j,.063f,.009f,.011f,0x9f8465);
            if(f.style==Look.Trench||f.style==Look.Rain){
                b.Loft(shoes,Leather,(.02f,.058f,-.079f,.066f,.055f),(.174f,.069f,-.09f,.061f,.063f),
                    (.191f,.071f,-.093f,.065f,.067f));
            }
        }
        f.boot[i]=b.Finish("Ankle",f.shin[i]);f.boot[i].localPosition=Vector3.down*Lower;
        b=new Forms(f.streetCast);
        b.Spot(0,0,.044f,.462f,.725f,0x100b11,.83f);
        f.shade[i]=b.Finish("Sole shadow",f.root,true);
        b=new Forms(f.streetCast);
        if(f.style==Look.Courier)Raglan(b,side,false);
        else if(tailoredCoat)DagmarSleeve(b,fabric,side,false);
        else if(f.zankaPortrait!=null)ZankaSleeve(b,f.style==Look.Server?fabric:ZankaPetrol,f.style==Look.Server,side);
        else b.Loft(fabric,Cloth,(-.343f,.046f,-.046f,.043f,.042f),(-.306f,.069f,-.078f,.062f,.058f),
            (-.263f,.061f,-.073f,.057f,.056f),(-.237f,.071f,-.085f,.065f,.064f),
            (-.107f,.076f,-.092f,.077f,.069f),(-.015f,.077f,-.09f,.082f,.076f),
            (.032f,.062f,-.068f,.065f,.058f),(.06f,.032f,-.039f,.043f,.031f));
        if(NewStreetFigure(f)&&f.outfit.cut==StreetCut.Windbreaker)
            b.Stroke(f.outfit.trim,Cloth,7.2f,3.4f,new(side*58,-72,64),new(side*77,-114,39),new(side*74,-162,4),.81f,.81f,new(side,0,.45f),5);
        if(sleeve!=1)b.StretchCast(new(sleeve,1,sleeve));
        f.sleeve[i]=b.Finish("Shoulder",f.chest);
        f.sleeve[i].localPosition=new(side*.202f*f.build*shoulder,.462f,0);
        b=new Forms(f.streetCast);
        if(f.zankaPortrait!=null)f.zankaPortrait.Hand(b,side,f.style==Look.Server);
        if(f.style==Look.Server){
            if(f.zankaPortrait==null){
                b.Loft(skin,Skin,(-.297f,.03f,-.027f,.035f,.028f),(-.176f,.041f,-.045f,.048f,.039f),
                    (-.095f,.054f,-.054f,.065f,.052f),(.019f,.051f,-.05f,.057f,.049f));
                b.Loft(0x55514f,Cloth,(-.064f,.067f,-.069f,.069f,.062f),(-.012f,.069f,-.072f,.071f,.066f));
                // Žanka's cube house tattoo on the outside of her forearm.
                if(i==1){
                    b.Piece(0x514035,Skin,new(48,-165,-19),new(48,-165,20),new(51,-126,-19),new(51,-126,20));
                    b.Box(.052f,-.148f,0,.004f,.014f,.023f,skin,Skin);
                }
            }
        }else{
            if(f.style==Look.Courier)Raglan(b,side,true);
            else if(tailoredCoat)DagmarSleeve(b,fabric,side,true);
            else b.Loft(f.zankaPortrait!=null?ZankaPetrol:fabric,Cloth,(-.255f,.044f,-.046f,.047f,.041f),(-.224f,.061f,-.059f,.062f,.052f),
                (-.192f,.053f,-.057f,.055f,.051f),(-.127f,.061f,-.063f,.075f,.06f),
                (-.063f,.067f,-.064f,.078f,.063f),(.011f,.061f,-.062f,.062f,.055f));
            b.Loft(ink,Cloth,(-.274f,.043f,-.044f,.045f,.042f),(-.241f,.046f,-.047f,.046f,.044f));
        }
        if(f.role==CastRole.Dagmar){
            skin=0x513a2c;
            if(i==0){
                b.Loft(0x83827f,Metal,(-.278f,.046f,-.045f,.048f,.045f),(-.257f,.048f,-.047f,.05f,.046f));
                Detail(b,0xaaa79c,new(-44,-268,6),7,20,20,Metal);
                Detail(b,0x282e33,new(-50,-268,6),3,16,16,Metal);
            }
        }
        if(fitted)VojtaFit.Hand(b,side);
        else if(f.zankaPortrait==null){
            b.Loft(skin,Skin,(-.397f,.018f,.008f,.061f,.017f),(-.377f,.028f,-.012f,.066f,.024f),
                (-.329f,.032f,-.034f,.058f,.029f),(-.268f,.026f,-.029f,.036f,.025f));
            b.Orb(-side*.026f,-.328f,.051f,.017f,.033f,.018f,skin,Skin);
            for(int j=0;j<4;j++)b.Rod(new(-side*.006f,-.372f,-.004f+j*.018f),
                new(-side*.014f,-.396f-.009f*Sin(PI*j/3),.007f+j*.017f),.012f,skin,0,6,.83f);
        }
        f.arm[i]=b.Finish("Elbow",f.sleeve[i]);f.arm[i].localPosition=Vector3.down*.301f;
    }
}
