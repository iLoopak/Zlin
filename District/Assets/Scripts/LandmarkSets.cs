using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;

public partial class District {
    // A small fictional exhibit about a documented technology, not a copy
    // of the real entrance hall or access to the operating lift.
    void LiftExhibit(LandmarkRoom s,Forms b,Forms shade,Forms glasswork){
        float y=s.deck;
        const int putty=0xc9beaa,sage=0x5d7464,oak=0x856548,brass=0xb99d69,blue=0x253745;
        // Dark rubber flooring set within aggregate terrazzo, with a quiet
        // battered brass inlay pointing from the threshold to the exhibit.
        b.Box(0,y+.004f,4.59f,3.54f,.012f,6.51f,sage,0,.29f);
        for(int i=-1;i<=1;i+=2){
            b.Box(i*1.72f,y+.014f,4.59f,.026f,.009f,6.49f,brass,0,.22f);
            for(int j=0;j<4;j++)b.Box(i*(1.9f+j*.97f),y+.014f,2.1f,.046f,.008f,2.12f,brass,0,.25f);
        }
        b.Box(0,y+.013f,3.33f,1.3f,.009f,.72f,0x35493f,0,.27f);
        for(int i=-2;i<=2;i++){
            float x=i*.215f;
            b.Box(x,y+.026f,3.31f,.096f,.009f,.16f,0xd4c59f,0,.28f);
        }
        foreach(float x in new[]{-5.62f,5.62f}){
            b.Rod(new(x,y+.024f,4.71f),new(x,y+3.26f,4.71f),.269f,putty,0,14,1.16f);
            b.Rod(new(x,y+.024f,4.71f),new(x,y+.208f,4.71f),.312f,0x6e7c77,.22f,12);
            RoomSolid(s,x,4.71f,.64f,.64f);
        }
        b.Box(0,y+1.53f,8.52f,12.25f,2.64f,.155f,oak,Wood,.25f);
        for(int i=0;i<14;i++){
            float x=(i-6.5f)*.866f;
            b.Box(x,y+1.64f,8.415f,.025f,2.25f,.071f,0x433e37,0,.18f);
        }
        b.Box(0,y+2.86f,8.478f,12.24f,.144f,.267f,brass,Metal,.21f);
        b.Box(.54f,y+2.13f,8.4f,3.93f,.87f,.11f,blue,0,.19f);
        RoomLetter(s,.54f,y+2.16f,8.324f,"21  /  MALÁ EXPOZICE",.364f);
        RoomLetter(s,.54f,y+1.83f,8.322f,"TECHNIKA V BUDOVĚ",.155f);
        // Pneumatic post: a bronze header and three bent delivery tubes.
        for(int i=0;i<3;i++){
            float x=3.1f+i*.54f;
            Vector3 a=new(x,y+2.529f,8.26f),c=new(x,y+2.529f,7.99f);
            b.Rod(a,c,.046f,brass,.28f,8);
            b.Rod(c,new(x,y+1.43f,7.99f),.047f,brass,.26f,8);
            b.Rod(new(x,y+.99f,8.03f),new(x,y+1.44f,8.03f),.088f,0x435655,.28f,9);
            b.Rod(new(x,y+.965f,8.03f),new(x,y+1.016f,8.03f),.111f,brass,.32f,10);
            b.Box(x,y+1.25f,7.92f,.075f,.105f,.057f,i==0?0xc2dac5:0x715048,0,.38f);
        }
        b.Box(3.64f,y+.56f,8.11f,2.14f,1.123f,.78f,0x304948,Wood,.18f);
        RoomSolid(s,3.64f,8.12f,2.17f,.83f);
        RoomLetter(s,3.64f,y+.67f,7.704f,"POTRUBNÍ POŠTA",.194f);

        // Main exhibit: an interpreted section of the moving office.
        // The clipped side frames the desk, the sink and the original idea.
        float cx=-3.9f,z=4.25f;
        b.Box(cx,y+.437f,z,3.33f,.889f,1.95f,blue,Wood,.22f);
        b.Box(cx,y+.895f,z,3.47f,.142f,2.09f,brass,Metal,.31f);
        b.Box(cx-.17f,y+1.066f,z+.14f,2.44f,.14f,1.46f,oak,Wood,.29f);
        b.Box(cx-.17f,y+1.548f,z+.86f,2.44f,1.06f,.078f,putty,0,.30f);
        b.Box(cx-1.355f,y+1.546f,z+.33f,.075f,1.02f,1.111f,putty,0,.26f);
        b.Box(cx-.48f,y+1.59f,z+.819f,.086f,1.065f,.12f,blue,Metal,.24f);
        b.Box(cx+.53f,y+1.59f,z+.819f,.086f,1.065f,.12f,blue,Metal,.24f);
        b.Box(cx+.925f,y+1.755f,z+.461f,.226f,1.299f,.102f,0x374b4c,Metal,.28f);
        for(int j=0;j<5;j++)b.Box(cx+.927f,y+1.51f+j*.098f,z+.40f,.146f,.017f,.012f,j==3?0xffbe64:0xc2b384,0,.21f);
        b.Box(cx-.49f,y+1.397f,z+.26f,.935f,.099f,.584f,0xad8554,Wood,.28f);
        b.Box(cx-.63f,y+1.294f,z+.267f,.442f,.199f,.503f,0x534137,Wood,.18f);
        b.Box(cx-.55f,y+1.458f,z+.17f,.336f,.023f,.248f,0xf2dda3,0,.41f,9);
        b.Box(cx-.17f,y+1.48f,z+.43f,.167f,.064f,.137f,blue,0,.18f);
        b.Rod(new(cx-.262f,y+1.518f,z+.426f),new(cx-.086f,y+1.518f,z+.426f),.037f,0x343233,0,7);
        b.Box(cx-.49f,y+1.256f,z-.256f,.35f,.078f,.284f,0x556b56,0,.23f);
        b.Box(cx-.49f,y+1.38f,z-.373f,.348f,.265f,.055f,0x556b56,0,.19f);
        b.Box(cx+.58f,y+1.414f,z+.52f,.382f,.077f,.269f,0xdcd6bd,0,.35f);
        b.Orb(cx+.58f,y+1.462f,z+.531f,.151f,.023f,.088f,0x657879,Metal,.25f,9,4);
        b.Rod(new(cx+.614f,y+1.456f,z+.647f),new(cx+.614f,y+1.563f,z+.591f),.023f,brass,.32f);
        glasswork.Facet(new(cx-1.611f,y+.912f,z-.976f),new(cx-1.611f,y+2.27f,z-.976f),
            new(cx+1.611f,y+2.27f,z-.976f),new(cx+1.611f,y+.912f,z-.976f),0xffffff);
        b.Box(cx,y+2.286f,z-.971f,3.28f,.083f,.128f,blue,Metal,.26f);
        foreach(float side in new[]{-1f,1f})
            b.Box(cx+side*1.602f,y+2.286f,z+.027f,.071f,.081f,2.062f,blue,Metal,.26f);
        foreach(int sign in new[]{-1,1})b.Box(cx+sign*1.612f,y+1.59f,z-.977f,.067f,1.362f,.063f,brass,Metal,.22f);
        b.Box(cx,y+.55f,z-1.004f,2.69f,.31f,.091f,0x443f39,0,.24f);
        RoomLetter(s,cx,y+.558f,z-1.054f,"POJÍZDNÁ KANCELÁŘ  /  MODEL",.234f);
        RoomSolid(s,cx,z,3.54f,2.16f);
        shade.Spot(cx,y+.025f,z,4.52f,2.89f,0x283130,.65f);

        // An open bench and a small set of schematic drawers opposite
        // the big exhibit keep the room's layout intentionally asymmetric.
        b.Box(4.05f,y+.36f,3.56f,2.68f,.132f,.62f,oak,Wood,.27f);
        foreach(float x in new[]{3.02f,5.08f})b.Box(x,y+.2f,3.56f,.103f,.40f,.448f,blue,Metal,.28f);
        RoomSolid(s,4.05f,3.56f,2.72f,.68f);
        b.Box(4.6f,y+.595f,5.82f,1.67f,1.08f,1.56f,0x4d6357,Metal,.27f);
        for(int i=0;i<5;i++){
            b.Box(4.6f,y+.20f+i*.19f,5.011f,1.531f,.157f,.075f,oak,Wood,.28f);
            b.Box(4.6f,y+.20f+i*.19f,4.966f,.154f,.052f,.036f,brass,Metal,.28f);
        }
        RoomSolid(s,4.6f,5.82f,1.75f,1.65f);
        // Diffuse strips remain readable at night and at the normal zoom.
        foreach(float x in new[]{-3.8f,3.4f}){
            b.Box(x,y+2.888f,8.08f,2.61f,.135f,.108f,blue,0,.31f);
            b.Box(x,y+2.805f,8.064f,2.53f,.065f,.121f,0xffd5a5,0,2.13f);
            shade.Spot(x,y+.025f,6.72f,4.96f,4.49f,0xffc789,.27f);
        }
    }

    void ProduceHall(LandmarkRoom s,Forms b,Forms shade){
        float y=s.deck;
        const int cream=0xcabc9e,red=0xa44939,teal=0x385c55,wood=0x84613f,steel=0x5b6d6a;
        // Durable pale linings, a covered central aisle and two independent
        // stalls. No receipt system, stock simulation or service gate.
        for(int i=0;i<7;i++){
            float z=4.82f+i*.644f;
            b.Box(0,y+.013f,z,3.92f,.009f,.019f,0x8c8672,0,.24f);
        }
        foreach(float x in new[]{-1.981f,1.981f})b.Box(x,y+.015f,6.83f,.093f,.014f,4.47f,teal,0,.23f);
        foreach(float x in new[]{-5.83f,5.83f}){
            b.Rod(new(x,y-.05f,6.36f),new(x,y+3.12f,6.36f),.303f,cream,0,12,1.04f);
            b.Rod(new(x,y-.05f,6.36f),new(x,y+.238f,6.36f),.331f,teal,0,12);
            RoomSolid(s,x,6.36f,.662f,.662f);
        }
        b.Box(0,y+1.716f,9.169f,12.95f,3.36f,.16f,cream,0,.255f);
        b.Box(0,y+2.82f,9.066f,5.97f,.4f,.162f,teal,0,.26f);
        RoomLetter(s,0,y+2.83f,8.968f,"TRŽNICE / ZELENINA A OVOCE",.322f);
        for(int i=-5;i<=5;i++)
            b.Box(i*1.12f,y+2.01f,9.071f,.043f,1.065f,.16f,0xa89e88,0,.24f);

        void Stall(float x,float z,int stripe,bool apples){
            float floor=s.Surface(s.At(x,z)), h=Max(floor,y-.032f);
            b.Box(x,h+.468f,z,2.72f,.91f,1.43f,teal,Wood,.18f);
            b.Box(x,h+.955f,z,2.89f,.112f,1.57f,wood,Wood,.28f);
            foreach(float side in new[]{-1f,1f}){
                b.Box(x+side*1.25f,h+1.17f,z+.62f,.095f,2.35f,.11f,steel,Metal,.20f);
                b.Box(x+side*1.26f,h+.46f,z-.732f,.108f,.79f,.108f,steel,Metal,.16f);
            }
            for(int i=0;i<10;i++){
                float xx=x+(i-4.5f)*.291f;
                b.Box(xx,h+2.272f,z+.472f,.292f,.067f,1.391f,i%2==0?stripe:cream,Cloth,.24f,0,1,.22f);
                b.Box(xx,h+2.196f,z-.179f,.296f,.196f,.077f,i%2==0?stripe:cream,Cloth,.29f);
            }
            int[] colours=apples?new[]{0xb8402a,0xd68b2a,0x8f9e3f}:new[]{0x78495d,0xc96a32,0xc4a36a};
            for(int i=0;i<3;i++){
                float xx=x+(i-1)*.86f;
                b.Box(xx,h+1.061f,z-.19f,.763f,.148f,.609f,0x705632,Wood,.22f);
                foreach(float side in new[]{-1f,1f}){
                    b.Box(xx+side*.36f,h+1.139f,z-.19f,.04f,.18f,.61f,0xab8453,Wood,.25f);
                    b.Box(xx,h+1.139f,z-.19f+side*.288f,.73f,.17f,.046f,0xb38b52,Wood,.28f);
                }
                for(int j=0;j<11;j++){
                    float u=xx+((j%4)-1.5f)*.154f+.017f*Sin(j*4);
                    float v=z-.187f+((j/4)-1)*.163f;
                    float r=.071f+.016f*Sin(i+7*j);
                    Fruit(b,new(u,h+1.185f+.012f*Cos(j*8),v),r,r*(apples?1.165f:.94f),colours[i],j*.381f);
                }
                b.Box(xx-.17f,h+1.149f,z-.521f,.215f,.139f,.037f,0xeed4a2,0,.42f,0,1,.056f);
            }
            RoomSolid(s,x,z,2.96f,1.64f);
            shade.Spot(x,h+.025f,z,3.81f,2.55f,0x322923,.54f);
        }
        Stall(-3.64f,5.62f,red,true);
        Stall(3.91f,4.78f,0xc38a39,false);

        // The counter scale is visible from game height, with a circular
        // enamel dial, wire guard, dented pan and counterweight.
        float sx=-1.24f,sz=8.08f;
        b.Box(sx,y+.53f,sz,2.17f,1.079f,1.037f,wood,Wood,.23f);
        b.Box(sx,y+1.092f,sz,2.29f,.117f,1.157f,cream,0,.28f);
        b.Box(sx+.44f,y+1.28f,sz,.59f,.319f,.423f,teal,Metal,.32f);
        b.Rod(new(sx+.44f,y+1.607f,sz-.253f),new(sx+.44f,y+1.607f,sz-.176f),.234f,steel,.24f,16,.91f);
        b.Rod(new(sx+.44f,y+1.607f,sz-.263f),new(sx+.44f,y+1.607f,sz-.25f),.2f,0xf1dfbc,0,16);
        b.Rod(new(sx+.44f,y+1.607f,sz-.273f),new(sx+.548f,y+1.707f,sz-.273f),.011f,red,0,6);
        b.Rod(new(sx+.44f,y+1.766f,sz),new(sx+.44f,y+1.85f,sz),.265f,steel,.17f,14,1.16f);
        b.Box(sx-.34f,y+1.23f,sz-.064f,.53f,.158f,.63f,0x413b33,Wood,.28f);
        b.Box(sx-.37f,y+1.318f,sz-.041f,.389f,.022f,.428f,0xf2ddb0,0,.37f,-11);
        RoomSolid(s,sx,sz,2.34f,1.22f);
        foreach(float x in new[]{-3.65f,3.71f}){
            b.Box(x,y+2.627f,8.69f,2.46f,.11f,.144f,teal,0,.23f);
            b.Box(x,y+2.554f,8.659f,2.39f,.058f,.152f,0xffddb1,0,2.29f);
            shade.Spot(x,y+.022f,7.69f,5.12f,3.43f,0xffca79,.27f);
        }
    }

    // At game distance each fruit is a few pixels. Six sides and three
    // bevelled bands instead of the full character sphere, no random state.
    static void Fruit(Forms mesh,Vector3 c,float radius,float height,int hue,float turn){
        const int facets=6;
        Vector3 Edge(int i,float r,float y){
            float a=turn+i*2*PI/facets;
            return c+new Vector3(r*radius*Sin(a),y*height,r*radius*Cos(a));
        }
        for(int i=0;i<facets;i++){
            Vector3 a=Edge(i,.63f,-.64f),b=Edge(i+1,.63f,-.64f);
            Vector3 m=Edge(i,1,.07f),n=Edge(i+1,1,.07f);
            Vector3 p=Edge(i,.65f,.73f),q=Edge(i+1,.65f,.73f);
            mesh.Facet(a,b,n,m,hue);
            mesh.Facet(m,n,q,p,hue);
            mesh.Triangle(p,q,c+Vector3.up*(.84f*height),hue,0);
        }
    }
}
