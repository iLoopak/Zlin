using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    const int black=0x20202a, silver=0xadb3ba,glass=0x253047;
    static readonly int[] wool={0x8c4333,0x354858,0x42716d,0x633f57,0xbe956d,0x52654d,0x763344,0x576a7a};
    Figure Pedestrian(int id){
        Look cut=(Look)(1+(id-1)%4);
        if(id%7==0)cut=Look.Jersey;
        else if(id%11==0)cut=Look.Guest;
        float variation=Sin(id*1.713f);
        float height=cut switch {Look.Trench=>1.73f,Look.Hiker=>1.861f,Look.Cap=>1.76f,_=>1.654f};
        float width=cut switch {Look.Trench=>.91f,Look.Hiker=>1.03f,Look.Cap=>1.178f,_=>.974f};
        return Dress(cut,wool[(id*3+id/4)%wool.Length],id,height+variation*.047f,width-.034f*variation);
    }

    // Outerwear is built into the torso mesh. Independent accessories only where a joint needs them.
    void Layers(Forms b,Figure f,int color){
        int scarf=f.seed>30?0xe9a672:0xd9bf90;
        if(f.style==Look.Courier||f.style==Look.Jersey){
            int hide=f.style==Look.Courier?0x483a29:0x5c3122;
            b.Rod(new(-.154f,.527f,-.117f),new(.176f,.063f,-.163f),.024f,hide);
            b.Rod(new(-.154f,.542f,-.093f),new(-.154f,.54f,.112f),.032f,hide);
            b.Rod(new(-.15f,.526f,.105f),new(.169f,.087f,.137f),.021f,hide);
            b.Loft(hide,Leather,(.021f,.152f,-.232f,-.119f,.043f),(.071f,.18f,-.256f,-.104f,.048f),(.256f,.171f,-.245f,-.11f,.066f));
            b.Box(0,.211f,-.248f,.32f,.106f,.023f,0x906444,Leather);
            b.Box(0,.174f,-.268f,.048f,.041f,.016f,0xe6b057,Metal);
        }
        if(f.style==Look.Trench){
            b.Loft(color,Cloth,(-.302f,.229f,-.205f,.236f,.118f),(-.272f,.226f,-.199f,.217f,.111f),
                (-.046f,.187f,-.146f,.136f,.095f),(.139f,.158f,-.126f,.13f,.106f));
            b.Loft(0x54382a,Leather,(.084f,.166f,-.132f,.137f,.094f),(.124f,.162f,-.126f,.135f,.098f));
            b.Box(.022f,.102f,.141f,.061f,.037f,.012f,0xb69961,Leather);
            b.Loft(scarf,Cloth,(.497f,.108f,-.126f,.141f,.109f),(.557f,.149f,-.148f,.151f,.134f),(.62f,.134f,-.12f,.134f,.119f));
            b.Box(-.055f,.382f,.15f,.093f,.367f,.048f,scarf,Cloth,0,9,.88f,.022f);
            b.Rod(new(.153f,.537f,-.093f),new(-.168f,.132f,-.128f),.018f,0x4c312a);
            b.Orb(-.168f,.036f,-.108f,.088f,.131f,.123f,0x663629,Leather);
        }
        if(f.style==Look.Hiker){
            b.Loft(0x213337,Cloth,(.003f,.139f,-.266f,-.107f,.065f),(.067f,.18f,-.308f,-.085f,.097f),
                (.368f,.172f,-.294f,-.082f,.094f),(.477f,.144f,-.253f,-.093f,.078f),(.501f,.095f,-.222f,-.096f,.054f));
            b.Loft(0x9d542c,Cloth,(.051f,.143f,-.337f,-.216f,.044f),(.214f,.132f,-.337f,-.233f,.043f),(.241f,.121f,-.319f,-.218f,.041f));
            b.Box(0,.177f,-.339f,.194f,.021f,.017f,0xd3be95);
            for(int s=-1;s<=1;s+=2){
                b.Rod(new(s*.147f,.422f,-.193f),new(s*.149f,.543f,-.056f),.033f,ink);
                b.Rod(new(s*.149f,.543f,-.056f),new(s*.142f,.521f,.091f),.033f,ink);
                b.Rod(new(s*.142f,.521f,.091f),new(s*.132f,.414f,.148f),.027f,ink);
                b.Rod(new(s*.132f,.414f,.148f),new(s*.134f,.154f,.107f),.026f,ink);
            }
        }
        if(f.style==Look.Jersey||f.style==Look.Guest){
            b.Loft(color,Cloth,(.54f,.124f,-.113f,.112f,.088f),(.584f,.121f,-.118f,.154f,.108f),
                (.644f,.093f,-.079f,.113f,.09f));
        }
        if(f.style==Look.Cap){
            b.Loft(color,Cloth,(-.132f,.22f,-.154f,.142f,.116f),(.081f,.228f,-.156f,.164f,.126f),
                (.337f,.241f,-.166f,.187f,.157f),(.47f,.218f,-.134f,.143f,.111f));
            for(int s=-1;s<=1;s+=2){
                b.Rod(new(s*.143f,.526f,.097f),new(s*.015f,.29f,.184f),.033f,0x383845);
                for(int j=0;j<3;j++)b.Orb(s*.066f,.024f+.102f*j,.171f+j*.009f,.013f,.013f,.012f,0x9e845c,Leather);
            }
            b.Loft(0x772e26,Cloth,(.522f,.142f,-.109f,.157f,.122f),(.596f,.149f,-.124f,.163f,.13f),(.64f,.102f,-.103f,.137f,.102f));
        }
        if(f.style==Look.Rain){
            b.Loft(color,Cloth,(-.18f,.216f,-.184f,.182f,.09f),(-.042f,.206f,-.146f,.13f,.094f),
                (.185f,.168f,-.12f,.118f,.098f));
            b.Loft(0x344653,Cloth,(.238f,.094f,-.162f,-.125f,.018f),(.46f,.181f,-.223f,-.065f,.074f),(.579f,.156f,-.154f,.082f,.105f));
        }
        if(f.style==Look.Server){
            const int apron=0x204749;
            b.Loft(apron,Cloth,(-.263f,.21f,-.052f,.212f,.084f),(-.053f,.199f,-.053f,.165f,.079f),(.157f,.167f,-.069f,.142f,.092f));
            b.Box(0,.302f,.141f,.287f,.334f,.039f,apron,Cloth,0,0,.808f,.016f);
            b.Box(0,.056f,.153f,.337f,.043f,.022f,0x855133,Leather);
            b.Box(.058f,-.055f,.158f,.141f,.112f,.021f,0x34615d,Cloth);
            for(int s=-1;s<=1;s+=2){
                b.Rod(new(s*.085f,.448f,.157f),new(s*.124f,.557f,.074f),.018f,0x824826);
                b.Rod(new(s*.124f,.557f,.074f),new(s*.107f,.544f,-.092f),.017f,0x824826);
            }
        }
    }

    void Hair(Forms b,Figure f,int hair){
        if(f.style==Look.Trench||f.style==Look.Server){
            b.Orb(0,.154f,-.066f,.104f,.105f,.084f,hair,Cloth);
            b.Orb(0,.226f,-.126f,.062f,.069f,.067f,hair,Cloth);
            if(f.style==Look.Trench)b.Orb(0,.049f,-.125f,.061f,.142f,.06f,hair,Cloth);
            else b.Rod(new(0,.158f,0),new(0,.179f,0),.108f,0x46756c,0,22);
        }
        if(f.style==Look.Hiker){
            b.Loft(0xa24326,Cloth,(.137f,.109f,-.122f,.134f,.109f),(.22f,.106f,-.126f,.127f,.098f),
                (.266f,.073f,-.113f,.078f,.072f),(.296f,.035f,-.087f,.007f,.031f));
            b.Loft(0xcc6337,Cloth,(.113f,.106f,-.125f,.129f,.095f),(.125f,.116f,-.13f,.137f,.111f),(.163f,.115f,-.13f,.136f,.108f));
        }
        if(f.style==Look.Cap){
            b.Orb(0,.192f,.011f,.127f,.081f,.162f,0x53463a,Cloth);
            b.Orb(0,.148f,.105f,.111f,.016f,.093f,0x47382d,Cloth);
            b.Orb(0,.048f,.051f,.071f,.058f,.061f,0xaaa090,Cloth);
        }
        if(f.style==Look.Guest||f.style==Look.Rain){
            b.Loft(hair,Cloth,(-.024f,.103f,-.13f,-.018f,.051f),(.056f,.111f,-.126f,.009f,.063f),
                (.154f,.103f,-.114f,.049f,.073f),(.213f,.082f,-.093f,.075f,.074f));
            for(int s=-1;s<=1;s+=2)b.Orb(.084f*s,.1f,.008f,.026f,.111f,.065f,hair,Cloth);
        }
    }

    // Handle follows the hand while the canopy stays upright, even when turning.
    Transform Umbrella(Figure f){
        var b=new Forms();
        b.Rod(new(0,-.116f,0),new(0,.966f,0),.011f,iron);
        b.Rod(new(0,-.084f,0),new(0,.066f,0),.022f,0x674228);
        Vector3 Edge(int j,float r,float y)=>P(F(j*30)*r,y);
        for(int j=0;j<12;j++){
            int material=j%2==0?0x29616d:0x317787;
            var hub=new Vector3(0,.932f,0);
            var a=Edge(j,.608f,.699f);var c=Edge(j+1,.608f,.699f);
            var m=Edge(j,.359f,.883f);var n=Edge(j+1,.359f,.883f);
            b.Facet(hub,m,n,hub,material);b.Facet(m,a,c,n,material);
            b.Rod(hub,m,.006f,0x244750);b.Rod(m,a,.006f,0x244750);
            b.Rod(a,c,.009f,0x92b2ad);
        }
        return b.Finish("Deštník",f.root);
    }
}
