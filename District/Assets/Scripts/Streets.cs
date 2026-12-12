using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;
public partial class District {
    const int iron=0x323441,lit=0xffce76,concrete=0xdfd5c5;
    float R(float lo,float hi)=>Random.Range(lo,hi);
    void Lamp(float x,float z){
        Block(x,z,.29f,.29f);
        town.Rod(new(x,.04f,z),new(x,4.48f,z),.087f,iron,0,8,.64f);
        town.Rod(new(x,.04f,z),new(x,.72f,z),.15f,iron);
        town.Rod(new(x,4.4f,z),new(x,4.86f,z),.143f,lit,4,8,1.38f);
        town.Rod(new(x,4.86f,z),new(x,5.03f,z),.279f,black,0,8,.24f);
        pools.Spot(x,4.66f,z-.12f,2.9f,2.9f,0xffac49,.31f,true);
        pools.Spot(x,.151f,z,8,7.3f,0xffad48,.135f);

    }
    void Stripe(V a,V b,float w,int color=0xdedbc9,float y=.128f,float h=.018f){
        V p=(a+b)*.5f;
        town.Box(p.x,y,p.y,w,h,D(a,b),color,Paint,0,Angle(b-a));
    }
    static float BusZ(float x)=>Street(x)+4.96f+Clamp(x-91,0,33)*.029f-2.95f*Ramp(180,219,x);
    static float EastZ(float x)=>x<128?Street(x)-4.5f:x<224?4.8f-.03f*(x-128):x<252?Lerp(1.92f,2.1f,(x-224)/28):x<282?Lerp(2.1f,-2.1f,(x-252)/30):x<303?Lerp(-2.1f,-6,(x-282)/21):x<324?Lerp(-6,-11.3f,(x-303)/21):-11.3f-.318f*(x-324);
    void Park(int style,float x,float z,bool flip=false){
        var m=Vehicle(style,flip?alternate[style]:colors[style]);
        PlaceCar(m,new(x,z),flip?V.down:V.up);
        Block(x,z,profiles[style].w*2+.08f,profiles[style].l*2+.12f);
    }
    void Streets(){
        for(int x=-142;x<221;x++){
            void Mark(float z,float next,float width=.12f)=>Stripe(new(x,z),new(x+1,next),width);
            if(x<112){
                if(x<14)Mark(Street(x),Street(x+1),.18f);
                else if(x<80){
                    float w=(x-14)*.023f;
                    Mark(Street(x)+w,Street(x+1)+w);
                    Mark(Street(x)-w,Street(x+1)-w);
                    if(x%2==0)Stripe(new(x-w,Street(x)-w),new(x+w,Street(x)+w),.46f);
                }
                if(x%6>=3||x%6< -2)continue;
                foreach(float d in new[]{3.45f,-3.45f,-6.8f,-10.1f}){
                    if(d< -5&&x< -6||d< -9&&x<48)continue;
                    float offset=d>0?Max(0,x-80)*.086f:Min(0,14-x)*.022f;
                    Mark(Street(x)+d+offset,Street(x+1)+d+offset);
                }
            }else if(x>=142&&x%6<3){
                Mark(9.3f+(x-128)*.158f,9.3f+(x-127)*.158f);
                Mark(EastZ(x)+3,EastZ(x+1)+3);
            }
        }
        foreach(var q in new V[]{new(-90.1f,16.7f),new(105.4f,95),new(103.2f,-13.7f),new(120,-12),new(137,-12)}){
            bool across=q.x>102&&q.y<0&&q.x<110;
            for(int j=-4;j<=4;j++){
                V a=across?V.up:V.right,b=across?V.right:V.up;
                Stripe(q+j*.76f*a-b*1.52f,q+j*.76f*a+b*1.52f,.39f);
            }
        }
        foreach(var p in new V[]{new(-104,16.7f),new(-57,10.5f),new(-14,10),new(34,12),new(69,14),new(109,19),new(151,24),new(193,31)}){
            float x=p.x;
            float south=x>105?x>180?-4.6f:-8.5f:Street(x)-(x<0?8:14.8f);
            foreach(float z in new[]{p.y,south}){
                town.Rod(new(x,.04f,z),new(x,7.8f,z),.12f,iron,0,10,.63f);Block(x,z,.24f,.24f);
                float dz=z>Street(x)?-2:2;
                town.Rod(new(x,7.1f,z),new(x,7.64f,z+dz),.065f,iron);
                town.Box(x,7.64f,z+dz,.36f,.15f,1.14f,lit,0,2);
            }
            town.Rod(new(x,5.25f,south),new(x,5.25f,p.y),.024f,iron);
        }
        for(int x=-144;x<368;x+=4)foreach(float d in new[]{-.39f,.39f})
        foreach(bool west in new[]{true,false}){
            Vector3 Wire(int u)=>new(u,5.1f,(west?BusZ(u):EastZ(u))+d);
            town.Rod(Wire(x),Wire(x+4),.031f,0x44332e,0,5);
        }
        // A few additional crowns visible in the orthophoto and local lighting.
        foreach(var q in new V[]{new(-22,33),new(31,18),new(99,46),new(97,54),new(-108,37),new(-111,24),new(-37,-16),new(-2,-15),new(29,-17),new(58,-16),new(77,-14),new(98,-11)})Tree(q.x,q.y,R(.78f,1.25f));
        foreach(var q in new V[]{new(-82,18),new(-27,31.7f),new(-3,34),new(29,25.9f),new(57,26.8f),new(89.9f,43),new(-94,94),new(-20,94),new(31,96),new(98,96),new(147,96.4f),new(187,79)})Lamp(q.x,q.y);
        Bench(-17,32);
        foreach(var q in new V[]{new(112,19.5f),new(109,-7),new(140,10.3f),new(118,-13.6f),new(139.9f,-12.1f)}){
            town.Rod(P(q),P(q,4.87f),.084f,iron);Block(q.x,q.y,.22f,.22f);
            town.Box(q.x,4.26f,q.y,.43f,1.27f,.32f,black);
            for(int j=0;j<3;j++){
                float h=4.66f-j*.4f;
                bool lit=q.y< -10?j==0:j==2;
                town.Rod(new(q.x-.2f,h,q.y),new(q.x-.265f,h,q.y),.145f,lit?(j==0?0xff4821:0x4bdd8a):0x333130,lit?2.45f:0,12);
            }
        }
        for(int i=0;i<5;i++)Stripe(new(149+i*.62f,-16.9f),new(150+i*.62f,-14.5f),.36f);
        Stripe(new(111,-4.9f),new(110.3f,7),.38f);
        Stripe(new(141,11.8f),new(140,18.3f),.38f);
        for(int j=0;j<9;j++)Stripe(new(142.7f,80.4f+.69f*j),new(142.7f,81.09f+.69f*j),.34f,j%2==0?0xe1bb58:iron,.139f,.074f);
        foreach(var row in new[]{(-47,27.9f,13),(-47,17.45f,14),(-86,27.9f,11),(-101,77.6f,12),(7,130.3f,26),(57,89.32f,10),(114,89.32f,10),(144,89.32f,15)}){
            for(int i=0;i<row.Item3;i++){
                float x=row.Item1+i*2.58f,z=row.Item2;
                Stripe(new(x,z-2.37f),new(x,z+2.37f),.078f,0xb9b4ac);
                if(i==row.Item3-1||x> -27&&x< -10&&z>25&&z<31||i%4==1||i%7==3)continue;
                Park((i*5+row.Item3)%6,x+1.29f,z,i%3!=0);
            }
        }
    }
}
