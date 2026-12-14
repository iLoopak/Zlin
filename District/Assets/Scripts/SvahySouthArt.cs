using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // Measured envelopes. Fenestration, stepped plinths, drains and colour
    // are a local interpretation, not survey attributes or public entrances.
    void SouthHouse(int index,float roof,V[] ring,V[] triangles){
        var b=new Forms();
        float bottom=999,high=-999;
        V centre=V.zero;
        foreach(V point in ring){
            float ground=Grade(point.x,point.y);
            bottom=Min(bottom,ground);high=Max(high,ground);centre+=point;
        }
        centre/=ring.Length;
        roof=Max(roof,high+2.55f);
        const int pearl=0xe7e0d1,metal=0x465658,soffit=0xc9c7b9,slate=0x607172;
        int accent=index switch{1=>0x547b77,2=>0xb58448,3=>0xa66754,4=>0x758559,_=>slate};
        bool lower=index==0;
        // The two west houses face one another on way 58902861. Match its
        // surveyed landings, not the longest side of the footprint. This is
        // façade detail only: no interaction, portal or extra collider.
        bool paired=index is 1 or 2;
        V landing=index==1?new V(679.1691f,871.5096f):new V(699.7132f,863.9267f);
        for(int i=0;i<triangles.Length;i+=3)
            b.Triangle(P(triangles[i],roof),P(triangles[i+1],roof),P(triangles[i+2],roof),slate,Roof);
        for(int i=0;i<ring.Length;i++){
            V a=ring[i],end=ring[(i+1)%ring.Length];
            float len=D(a,end);
            if(len<.01f)continue;
            V t=(end-a)/len,n=-Right(t);
            float angle=-Atan2(t.y,t.x)*Rad2Deg;
            void Panel(float x,float w,float y,float h,float depth,int paint,int mat=Stone,float glow=0){
                V p=a+x*t+n*depth;
                b.Elevation(P(p,y),P(p+t*w,y),h,paint,mat,glow);
            }
            void Bar(float x,float w,float y,float h,float d,float depth,int paint,int mat=Metal){
                V p=a+x*t+n*d;
                b.Box(p.x,y,p.y,w,h,depth,paint,mat,0,angle);
            }

            // Continuous envelope across X=668; sloping footings are below
            // grade on both sides, rather than floating at the street end.
            Panel(0,len,bottom-1.6f,roof-bottom+1.79f,0,lower?0xa9aea8:pearl);
            Bar(len*.5f,len,roof+.19f,.095f,.028f,.16f,metal);
            if(len<2.8f)continue;
            bool frontage=n.y>.68f&&len>13;
            int bays=Max(1,RoundToInt(len/(lower?3.11f:3.58f)));
            float bay=len/bays;
            if(len>5){
                Bar(.19f,.09f,(bottom+roof)*.5f,roof-bottom,.145f,.12f,slate);
                Panel(0,len,roof-.25f,.31f,.021f,soffit);
            }
            for(int j=0;j<bays;j++){
                float mid=bay*(j+.5f);
                V at=a+mid*t;
                float baseY=Grade(at.x,at.y);
                if(lower){
                    // Rear wall looks into the falling terrain, not another
                    // row of doors hanging in mid-air above the slope.
                    if(frontage){
                        float h=Min(2.35f,roof-baseY-.3f);
                        Bar(mid,bay-.22f,baseY+h*.5f,h,.04f,.16f,metal);
                        Panel(mid-bay*.5f+.21f,bay-.42f,baseY+.13f,h-.19f,.133f,
                              j%3==0?0x617976:0x788783,Metal);
                        for(int k=1;k<7;k++)
                            Panel(mid-bay*.5f+.22f,bay-.44f,baseY+h*k/7,.028f,.148f,metal,Metal);
                        Bar(mid,.25f,baseY+.89f,.06f,.173f,.065f,soffit);
                    }else{
                        Panel(mid-bay*.34f,bay*.68f,roof-1.41f,.57f,.039f,slate,Metal);
                        for(int l=1;l<4;l++)
                            Panel(mid-bay*.34f,bay*.68f,roof-1.41f+l*.13f,.043f,.068f,soffit);
                        Bar(mid-bay*.45f,.13f,(bottom+roof)*.5f,roof-bottom,.06f,.16f,soffit,Stone);
                    }
                    continue;
                }

                float pitch=(roof-high-.20f)/5;
                float plinth=Max(roof-.31f-5*pitch,baseY+.23f);
                Panel(bay*j,bay,bottom-.8f,plinth-bottom+.8f,.031f,0x848682);
                bool stairs=paired?D(at,landing)<1.85f:frontage&&j==bays/2;
                if(stairs)Panel(bay*j+.13f,bay-.26f,plinth,roof-plinth-.25f,.05f,accent);
                if(plinth-baseY>1.46f)Panel(mid-.62f,1.24f,plinth-.97f,.46f,.051f,metal,Window);
                for(int k=0;k<5;k++){
                    float y=roof-.28f-(5-k)*pitch;
                    if(stairs&&k==0){
                        if(paired)Bar(mid,1.92f,baseY+.151f,.15f,.29f,.58f,soffit,Stone);
                        Bar(mid,1.82f,baseY+1.16f,2.32f,.11f,.19f,metal);
                        Panel(mid-.77f,1.54f,baseY+.24f,1.86f,.218f,0x476879,Window,.28f);
                        Bar(mid+.19f,.067f,baseY+1.17f,2.18f,.24f,.08f,pearl);
                        Bar(mid,2.43f,baseY+2.44f,.14f,.46f,1.03f,metal);
                        Panel(mid-.87f,1.74f,baseY+2.27f,.08f,.23f,0xffdbac,0,1.05f);
                        continue;
                    }
                    float w=stairs?1.12f:bay*.64f;
                    float h=stairs?pitch*.72f:pitch*.55f;
                    float sill=Max(baseY+.43f,y+(stairs?.14f:.25f)*pitch);
                    bool warm=(i*17+j*7+index+k*3)%13==2;
                    Panel(mid-w*.5f-.085f,w+.17f,sill-.08f,h+.16f,.075f,metal,Metal);
                    Panel(mid-w*.5f,w,sill,h,.097f,warm?0xeabe88:0x466678,Window,warm?.64f:.026f);
                    Panel(mid-.036f,.072f,sill,h,.119f,pearl,Metal);
                    Bar(mid,w+.23f,sill-.071f,.10f,.12f,.22f,soffit);
                    if(!stairs&&(k+j+i*2+index)%7==0)
                        Panel(mid-w*.5f,w,sill+h*.68f,h*.32f,.125f,soffit);
                    // Repeated shallow balconies read at street distance.
                    if(!frontage||k==0||j%3!=1||stairs)continue;
                    Bar(mid,w+.25f,y+.08f,.16f,.48f,.94f,soffit,Stone);
                    Bar(mid,w+.23f,y+1.09f,.07f,.93f,.07f,metal);
                    Bar(mid,w+.13f,y+.59f,.61f,.93f,.071f,accent);
                    foreach(float sign in new[]{-1f,1f}){
                        float side=mid+sign*(w*.5f+.08f);
                        Bar(side,.05f,y+.61f,.94f,.93f,.05f,metal);
                        Bar(side,.05f,y+1.09f,.07f,.53f,.78f,metal);
                    }
                }
            }
        }
        if(!lower){
            b.Box(centre.x,roof+.57f,centre.y,3.8f,1.14f,2.51f,soffit,Stone);
            b.Box(centre.x,roof+1.17f,centre.y,4,.12f,2.73f,slate,Roof);
            for(int j=0;j<3;j++)
                b.Rod(P(centre+V.right*(j-1),roof+1.21f),P(centre+V.right*(j-1),roof+1.74f),.142f,metal);
        }
        b.Finish("Slunečná • jižní hrana "+southHouseIds[index]);
    }
}
