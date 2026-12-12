using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static float Axis(float z)=>207.36f-.055f*z;
    static bool Slot(V p,float r=0)=>p.y>=-31-r&&p.y<=41+r&&Abs(p.x-Axis(p.y))<3+r;
    static bool Mouth(V p)=>p.y< -11||p.y>32;
    static float LowLevel(float x,float z){
        float floor=Lerp(-2.95f,-2.36f,InverseLerp(32,-11,z));
        return Lerp(floor,Grade(x,z),Max(InverseLerp(-11,-31,z),InverseLerp(32,41,z)));
    }
    bool below;
    bool PassageClear(V p,float r){
        // The ramp's inner handrail is visibly further in than the wall of
        // the passage. Use the same opening on the first step and underground.
        bool ramp=Mouth(p);
        float half=ramp?2.656f:2.78f;
        if(below){
            if(p.y<=-31||p.y>=41)return true;
            return Abs(p.x-Axis(p.y))<half-r;
        }
        if(!ramp||!Slot(p,r))return true;
        return (foot.y<=-31||foot.y>=41)&&Abs(p.x-Axis(p.y))<half-r;
    }
    void Underpass(){
        var b=new Forms();
        for(int i=-31;i<41;i++){
            float z=i+.5f;
            b.Box(Axis(z),.026f,z,6.12f,.15f,1.005f,0xb7ad9e,Stone,.14f,-3.15f);
            foreach(int s in new[]{-1,1}){
                float x=Axis(z)+s*2.96f;
                float high=Max(1,Grade(x,z)-LowLevel(x,z)+.6f);
                b.Box(x,high*.5f,z,.18f,high,1.016f,0x948276,Stone,.08f,-3.15f);
                b.Box(x-.12f*s,.48f,z,.15f,.31f,1.025f,0x478886,0,.22f,-3.15f);
                if(i%4==0){
                    b.Box(x-.125f*s,.83f,z,.16f,.12f,.89f,0xffcb85,0,2.1f);
                    pools.Spot(x,1.15f,z,2,1.3f,0xffca71,.12f);
                }
                if(Mouth(new(x,z))){
                    b.Box(x-.26f*s,1.13f,z,.087f,.075f,1.06f,silver,Metal,0,-3.15f);
                    if(i%2==0)b.Box(x-.26f*s,.58f,z,.055f,1.16f,.054f,iron);
                }
            }
        }
        b.Drape(LowLevel);b.Finish("Podchod • náměstí Práce",null,false,false);
        // Bridge over the open walkway through the factory frontage.
        var span=new Forms();
        span.Box(204.5f,2.85f,68.1f,4.92f,3.04f,12.7f,0xac573b,Brick);
        span.Box(204.5f,4.42f,68.1f,5.08f,.23f,12.87f,concrete,Stone);
        foreach(float z in new[]{61.68f,74.5f}){
            span.Box(204.5f,2.99f,z,4.5f,1.84f,.19f,glass,Window,.19f);
            for(int i=-2;i<=2;i++)span.Box(204.5f+i*.88f,3,z,.097f,1.94f,.25f,silver);
        }
        span.Finish("Průchod 1",null,false,false);
        Block(201.97f,68, .2f,13);Block(207,68,.2f,13);
    }
    void Prace(){
        Underpass();
        // Concrete and glass transit canopies. Posts have independent collision.
        void Shelter(float x,float z,float w,float depth,float angle){
            V along=Right(F(angle));
            var b=new Forms();
            var canopy=new Forms();
            canopy.Box(x,4.02f,z,w,.21f,depth,0xaab3be,Metal,0,angle);
            int bays=RoundToInt(w/5);
            for(int i=0;i<bays;i++){
                V p=new V(x,z)+along*(w*((i+.5f)/bays-.5f));
                Dab(p,6.8f,1,.72f);
                b.Box(p.x,2,p.y,.2f,4,.21f,iron);Block(p.x,p.y,.24f,.24f);
                canopy.Box(p.x,3.83f,p.y,.19f,.44f,depth,concrete,Stone,0,angle);
                canopy.Box(p.x,4.158f,p.y,w/bays-.24f,.092f,depth*.7f,0x668495,Metal,0,angle);
                if(i==0||i==bays-1){
                    b.Box(p.x,1.63f,p.y,.95f,1.77f,.227f,0x144592,0,0,angle);
                    b.Box(p.x,2.37f,p.y,.96f,.32f,.236f,yellow,0,.14f,angle);
                    b.Box(p.x,1.51f,p.y,.79f,1.22f,.254f,concrete,0,.13f,angle);
                    for(int j=0;j<7;j++)b.Box(p.x,1.13f+j*.14f,p.y,.64f,.035f,.267f,iron,0,0,angle);
                }
                if(i==bays/2){
                    V q=p-F(angle)*(depth*.5f);
                    b.Box(q.x,3.67f,q.y,5.29f,.59f,.14f,0x162e5a,0,0,angle);
                    b.Box(q.x,3.98f,q.y,5.31f,.087f,.158f,yellow,0,.33f,angle);
                    q-=F(angle)*.094f;
                    Letter("NÁMĚSTÍ PRÁCE",q.x,Grade(q.x,q.y)+3.67f,q.y,.36f).rotation=Quaternion.Euler(0,angle,0);
                }
                canopy.Box(p.x,3.75f,p.y,2.7f,.13f,.26f,lit,0,1.84f,angle);
            }
            b.Drape(Grade);b.Finish("Zastávka • náměstí Práce");
            canopy.Drape(Grade);
            var sheet=canopy.Finish("Střecha MHD "+x,null,false,false).GetComponent<Renderer>();
            sheet.sharedMaterial=new Material(roof);
            canopyList.Add((new V(x,z),along,new V(w/2,depth/2),sheet));
        }
        Shelter(242.46f,-8.12f,43,8.57f,1);
        Shelter(298.2f,52.8f,15.2f,4.26f,-15);
        foreach(var p in new V[]{new(150, -19),new(194,-26),new(218,-37),new(218,-63),new(236,-71),new(258,-88),new(302,-53),new(314,-21),new(222,56),new(284,55),new(302,96),new(268,97),new(214,98),new(173,-89)})Lamp(p.x,p.y);
        foreach(var p in new V[]{new(251,16),new(266,25),new(284,18),new(294,26),new(301,24),new(311,31),new(319,22),new(307,15),new(322,9),new(328,17),new(329,27),new(333,32),new(275,28)})Tree(p.x,p.y,R(1,1.49f));
        for(int x=221;x<364;x++){
            if(x%6>=3)continue;
            foreach(float d in new[]{-1.71f,1.71f})Stripe(new(x,Street(x)+d),new(x+1,Street(x+1)+d),.117f);
            foreach(float d in new[]{1.5f,4.7f})Stripe(new(x,EastZ(x)+d),new(x+1,EastZ(x+1)+d),.12f);
        }
        foreach(float x in new[]{225,257,292,328}){
            float a=EastZ(x)-5.9f,c=Street(x)+6.8f;
            foreach(float z in new[]{a,c}){
                town.Rod(new(x,.02f,z),new(x,6.84f,z),.088f,iron);
                RoundBase(new(x,z),.088f);
                if(z==a||x==257||x==292)RoadLamp(new(x,z),z==a?V.up:V.down,3.33f,true);
            }
            for(int j=0;j<12;j++)town.Rod(new(x,5.23f,Lerp(a,c,j/12f)),new(x,5.23f,Lerp(a,c,(j+1)/12f)),.024f,iron);
        }
        for(int z=-90;z<0;z+=2){
            float X(float at)=>at< -59?107+(at+59)*.59f:at< -13?128.3f+(at+13)*.46f:129;
            for(int j=-1;j<=1;j+=2)foreach(float d in new[]{-.39f,.39f}){
                float dx=3.12f*j+d;
                town.Rod(new(X(z)+dx,5.1f,z),new(X(z+2)+dx,5.1f,z+2),.031f,iron,0,5);
            }
            if(z%6!=0)Stripe(new(X(z),z),new(X(z+2),z+2),.14f);
        }
        for(int j=-3;j<=3;j++)Stripe(new(117.6f+j*.18f,-72.4f+j*.68f),new(120.2f+j*.18f,-71.5f+j*.68f),.37f);
        for(int j=0;j<8;j++){
            float z=87.8f+.64f*j;
            Stripe(new(203.7f,z),new(211,z),.1f,0xc0ad99);
        }
        // Parking aligned with the two oblique edges of the square.
        void Row(V p,float heading,int count){
            V forward=F(heading),right=Right(forward);
            for(int i=0;i<count;i++){
                V t=p+right*(i*2.76f);
                Stripe(t-forward*2.36f,t+forward*2.36f,.076f,0xc1bcb1);
                if(i==count-1||i%4==0||i%6==1)continue;
                int style=(i+count)%6;if(p.y>85&&style==4)style=0;
                V q=t+right*1.38f;
                int paint=i%2==0?colors[style]:alternate[style];
                var model=Vehicle(style,paint);
                PlaceCar(model,q,forward*(i%3==0?-1:1));
                for(int k=-1;k<=1;k++){
                    V h=q+k*forward*(profiles[style].l-.91f);
                    Block(h.x,h.y,1.98f,1.98f);
                }
                RegisterStreetCar(model,style,paint,q,heading+(i%3==0?180:0),3);
            }
        }
        Row(new(214,90.23f),0,13);Row(new(273,90.84f),0,9);
        Row(new(251,-61),-12,24);Row(new(269,-74),-12,17);
        Row(new(122,-98),15,17);Row(new(123,-116),15,15);
        Row(new(281,-91),25,13);
    }
}
