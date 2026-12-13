using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
public partial class District {
    void Chair(Forms b,float xx,float z,int s){
        b.Box(xx,.6f,z,.54f,.123f,.56f,0xa85a2a,Wood);
        for(int k=-1;k<=1;k+=2)for(int m=-1;m<=1;m+=2)b.Box(xx+.196f*k,.35f,z+.22f*m,.067f,.46f,.064f,0x5e3421);
        b.Orb(xx,.659f,z,.254f,.06f,.262f,0x713625);
        for(int v=-2;v<=2;v++)b.Rod(new(xx+s*.228f,.57f,z+v*.112f),new(xx+s*.293f,1.194f,z+v*.121f),.03f,0x5e3421);
        b.Box(xx+s*.291f,1.18f,z,.094f,.114f,.587f,0xa85a2a,Wood);
    }
    bool placing;
    Transform cafeGroup;
    void CafeShell(){
        void Wing(float x,float z,float w,float l){
            Block(x,z,w,l);Obstacle(x,z,w,l,7.7f);
            var b=new Forms();
            b.Box(x,2.34f,z,w,10.36f,l,0xac573b,Brick);
            b.Box(x,7.61f,z,w+.14f,.22f,l+.16f,0x60616e,Roof);
            for(int side=-1;side<=1;side+=2){
                float edge=x+side*w*.5f;
                b.Box(edge,7.84f,z,.18f,.31f,l,concrete,Stone);
                b.Box(x,7.83f,z+side*l*.5f,w,.235f,.16f,iron);
                if(w>3){
                    for(int j=-2;j<=2;j++){
                        float u=z+j*3.1f;
                        b.Box(edge,5.19f,u,.13f,2.73f,2.69f,j==1?0xf9bd79:0x507384,Window,j==1?.68f:0);
                        b.Box(edge,3.8f,u,.36f,.15f,2.88f,concrete);
                        b.Box(edge,5.33f,u,.24f,.13f,2.75f,silver);
                        b.Box(edge,5.04f,u+1.56f,.31f,5.65f,.29f,concrete);
                        b.Box(x+j*3.47f,5.11f,z+side*l*.5f,3.06f,2.69f,.139f,0x628591,Window,.094f);
                    }
                }
            }
            if(w>3){
                for(int j=0;j<3;j++){
                    float u=x-6+j*2.7f;
                    b.Box(u,8.17f,z+2,2.22f,.79f,3.96f,0x98958e);
                    foreach(float v in new[]{z+1,z+3}){
                        b.Rod(new(u,8.56f,v),new(u,8.71f,v),.841f,iron,0,16);
                        for(int k=-3;k<=3;k++)b.Box(u+k*.188f,8.72f,v,.063f,.027f,1.34f,silver);
                    }
                }
                b.Box(x-3.27f,8.02f,z-1.42f,9,.47f,.64f,0x747676);
                for(int j=0;j<4;j++)b.Box(x+4,7.946f,z-5+j*3,3.4f,.42f,2.66f,0x748f97,Metal,0,0,.81f);
            }
            b.Finish("227337152 • closed");
        }
        Wing(-11.82f,56.99f,18.64f,16.22f);
        Wing(-20.45f,44.34f,1.49f,9.05f);
        Wing(-3.57f,44.34f,2.26f,9.05f);
    }
    static void LegacyCrown(Forms top){
        top.Box(15.5f,4.28f,-13.5f,15.07f,1.84f,9.04f,0xad4f34,Brick);
        top.Box(15.5f,5.23f,-13.5f,15.17f,.19f,9.23f,0x656571,Roof);
        for(int i=0;i<6;i++)top.Box(9.27f+i*2.49f,4.28f,-8.93f,2.03f,1.17f,.14f,0x63849b);
        // The entire lantern, flashing and masonry fade as one assembly.
        top.Box(15.5f,5.4f,-8.984f,15.23f,.242f,.28f,0xb6aba3);
        for(int i=0;i<6;i++){
            float x=9.27f+i*2.49f;
            top.Box(x,3.678f,-8.804f,2.16f,.127f,.27f,concrete);
            top.Box(x,4.52f,-8.837f,2.09f,.055f,.127f,0x86867a);
            for(int j=-1;j<=1;j++)top.Box(x+j*.59f,4.28f,-8.838f,.062f,1.16f,.12f,0xa7a39a);
        }
        for(int j=-3;j<=3;j++)top.Box(15.5f+j*2.49f,4.27f,-8.864f,.21f,1.915f,.21f,concrete);
        for(int j=0;j<3;j++){
            float x=10.4f+j*4.97f;
            top.Box(x,5.46f,-14.53f,3.76f,.26f,3.24f,iron);
            top.Box(x,5.67f,-14.53f,3.56f,.33f,3.01f,0x678090,0,0,0,.94f);
            for(int k=-2;k<=2;k++)top.Box(x+k*.828f,5.854f,-14.53f,.084f,.11f,3.07f,silver);
            top.Box(x,5.862f,-14.53f,3.57f,.102f,.083f,silver);
        }
    }
    // Both halves must load as one: the fixed front stays with the interior,
    // the complete upper volume follows the existing door/camera roof fade.
    bool RanniArt(out Forms front,out Forms crown){
        front=new Forms();crown=new Forms();
        var args=System.Environment.GetCommandLineArgs();
        bool check=System.Array.IndexOf(args,"-streetTest")>=0;
        bool baseline=check&&System.Array.IndexOf(args,"-ranniArtBase")>=0;
        var shelter=baseline?null:Resources.Load<Shader>("MarketShelter");
        bool installed=shelter&&shelter.isSupported&&AppendKit("RanniStreet",front)&&AppendKit("RanniCrown",crown);
        if(installed)roof.shader=shelter;
        else if(!baseline){
            front=new Forms();crown=new Forms();
            Debug.LogWarning("Ranní: incomplete shopfront or unsupported shelter shader; using original storefront.");
        }
        if(check)Debug.Log($"RANNI ART installed={installed} streetVerts={front.VertexCount} crownVerts={crown.VertexCount}");
        return installed;
    }
    void Cafe(){
        placing=true;cafeGroup=new GameObject("Ranní • fictional tenancy").transform;
        bool ranniArt=RanniArt(out var b,out var top);
        const int oak=0xa85a2a,walnut=0x5e3421,cream=0xffdb9f;
        void Wall(float x,float z,float w,float l){
            Block(x,z,w,l);
            b.Box(x,1.66f,z,w,3.2f,l,0xac4931,Brick);
            b.Box(x,3.26f,z,w+.095f,.163f,l+.095f,0x563732);
            b.Box(x,.28f,z,w+.05f,.4f,l+.05f,concrete,Stone);
        }
        Wall(8,-13.5f,.28f,9);Wall(23,-13.5f,.28f,9);
        Wall(9,-9,2,.28f);Block(17.5f,-9,11,.28f);
        b.Box(17.5f,.355f,-9,11,.54f,.28f,0x964027,Brick);
        b.Box(17.5f,2.978f,-9,11,.673f,.28f,0x964027,Brick);
        b.Box(17.5f,3.26f,-9,11,.18f,.39f,walnut);
        Wall(15.5f,-18,15,.28f);
        b.Box(15.5f,.091f,-13.5f,15,.1f,9,0xf6c48e,Tile);
        b.Box(8.15f,1.76f,-13.5f,.045f,2.95f,8.74f,cream);
        b.Box(22.84f,1.76f,-13.5f,.045f,2.95f,8.74f,cream);

        foreach(float x in new[]{8,10,12,15.67f,19.33f,23}){
            b.Box(x,1.73f,-9,.26f,3.26f,.39f,concrete);
            b.Box(x,1.73f,-18,.26f,3.26f,.39f,concrete);
        }
        foreach(int s in new[]{-1,1}){
            Block(11+s*.98f,-9,.14f,.34f); // jamb, two centimetres proud of the façade
            Block(11+s*.98f,-9.54f,.113f,1.06f); // the visible leaf is folded against the side
            b.Box(11+s*.98f,1.55f,-9,.14f,3.05f,.34f,walnut);
            b.Box(11+s*.98f,1.51f,-9.54f,.089f,2.82f,1.06f,oak,Wood);
            b.Box(11+s*.98f,1.77f,-9.54f,.113f,1.85f,.81f,0xc58b49,Window,.5f);
        }
        b.Box(11,3.07f,-9,2.15f,.34f,.33f,walnut);
        b.Box(11,.16f,-8.97f,1.91f,.054f,1.26f,0x8e4724,Wood);
        b.Box(11,3.29f,-9.17f,3.94f,.61f,.22f,0x452a24);
        Letter("K A V Á R N A",11,3.29f,-9.3f,.412f);
        pools.Spot(11,.181f,-8.45f,5,5,0xffac48,.51f);
        b.Box(17.2f,.537f,-9.54f,7.88f,.78f,.65f,walnut,Wood);
        for(int j=0;j<=4;j++)b.Box(13.31f+j*1.94f,1.74f,-9.9f,.081f,1.78f,.31f,walnut,Wood);
        b.Box(17.2f,2.66f,-9.71f,7.86f,.084f,.16f,0xffcb76,0,2.18f);
        for(int i=0;i<4;i++){
            b.Box(17.2f,.96f+i*.53f,-9.93f,7.88f,.1f,.36f,oak,Wood);
            for(int j=0;j<20;j++){
                float x=13.7f+j*.36f;float y=1+i*.53f;
                int bottle=j%3==0?0x285844:j%3==1?0x9b622c:0x641f11;
                float h=y+R(.186f,.285f);
                b.Rod(new(x,y,-9.95f),new(x,h,-9.95f),.077f,bottle);
                b.Rod(new(x,h,-9.95f),new(x,h+.056f,-9.95f),.077f,bottle,0,10,.5f);
                b.Rod(new(x,h+.056f,-9.95f),new(x,h+.147f,-9.95f),.038f,bottle);
                b.Rod(new(x,y+.051f,-9.95f),new(x,y+.156f,-9.95f),.08f,j%4==0?0xc68a31:0xd9c298);
                b.Rod(new(x,h+.14f,-9.95f),new(x,h+.162f,-9.95f),.043f,0xcca875);
            }
        }
        Block(17.2f,-9.55f,7.89f,.89f);
        Block(17,-11.86f,6.83f,1.07f);
        b.Box(17,.68f,-11.86f,6.76f,1.13f,1.04f,oak,Wood);
        for(int i=0;i<38;i++)b.Box(13.71f+i*.177f,.677f,-12.401f,.038f,1.09f,.047f,walnut,Wood);
        b.Box(17,.234f,-12.436f,6.8f,.14f,.061f,walnut);
        pools.Spot(17,.17f,-12.18f,11.4f,3.8f,0x170b0d,.88f);
        pools.Spot(17,.169f,-9.6f,13,4,0x281412,.68f);
        b.Box(17,1.28f,-11.86f,6.95f,.149f,1.17f,walnut,Wood);
        // Brass-framed, open display case. Two offset rows of buns and berry cakes.
        b.Box(18.5f,1.389f,-11.86f,2.67f,.086f,.96f,0xf2d198,0,.53f);
        b.Box(18.5f,1.654f,-11.42f,2.67f,.52f,.06f,0xffcb71,0,.38f);
        b.Box(18.5f,1.558f,-11.658f,2.66f,.052f,.373f,cream);
        foreach(float z in new[]{-11.426f,-12.308f}){
            b.Box(18.5f,1.966f,z,2.69f,.056f,.062f,0xd19340,Metal);
            foreach(float x in new[]{17.18f,18.5f,19.82f})b.Rod(new(x,1.38f,z),new(x,1.98f,z),.024f,0xca8b44);
        }
        b.Box(18.5f,1.906f,-11.5f,2.6f,.027f,.061f,0xffd792,0,3);
        for(int i=0;i<6;i++){
            float x=17.429f+i*.427f;
            b.Rod(new(x,1.59f,-11.65f),new(x,1.75f,-11.65f),.148f,i%2==0?0x773923:0xc98638,0,16);
            b.Orb(x,1.765f,-11.65f,.153f,.038f,.151f,cream);
            b.Orb(x,1.826f,-11.65f,.062f,.066f,.064f,0xb92215);
            for(int j=-2;j<=2;j++)b.Orb(x+j*.052f,1.497f,-12.067f+.027f*j*j,.069f,.082f-.016f*Abs(j),.13f-.014f*Abs(j),j%2==0?0xd07921:0xf7a43f);
        }
        for(int j=0;j<4;j++)b.Rod(new(15.7f+j*.3f,1.34f,-11.85f),new(15.7f+j*.3f,1.53f,-11.85f),.084f,cream);
        // Espresso machine with group heads, warming rack, dials and a small grinder.
        b.Box(14.55f,1.414f,-11.87f,1.24f,.105f,.76f,iron,Metal);
        b.Box(14.55f,1.649f,-11.669f,1.21f,.54f,.386f,0x651e15,Metal);
        b.Box(14.55f,1.89f,-11.872f,1.23f,.186f,.765f,0xab9e8e,Metal);
        b.Box(14.55f,1.99f,-11.872f,1.124f,.03f,.64f,iron);
        for(int i=-1;i<=1;i++){
            float x=14.55f+i*.38f;
            b.Rod(new(x,1.75f,-12.074f),new(x,1.81f,-12.074f),.112f,black);
            b.Rod(new(x,1.901f,-12.256f),new(x,1.901f,-12.304f),.059f,cream);
            b.Rod(new(x,2,-11.87f),new(x,2.14f,-11.87f),.096f,0xfff0d7,0,12,.73f);
            b.Rod(new(x,1.749f,-12.074f),new(x+.057f,1.749f,-12.376f),.029f,black);
        }
        b.Rod(new(15.31f,1.35f,-11.76f),new(15.31f,1.8f,-11.76f),.111f,iron);
        b.Rod(new(15.31f,1.79f,-11.76f),new(15.31f,2.08f,-11.76f),.091f,0x4c2418,0,14,1.54f);
        b.Rod(new(15.31f,2.08f,-11.76f),new(15.31f,2.12f,-11.76f),.151f,black);
        CafeFigure(Look.Server,0xf5dfbe,16,-10.65f,180,1.731f);Block(16,-10.65f,.58f,.61f);
        foreach(float x in new[]{10,14,18,22})foreach(float z in new[]{-11,-15}){
            b.Rod(new(x,2.59f,z),new(x,3.25f,z),.023f,iron);
            b.Rod(new(x,2.694f,z),new(x,2.855f,z),.114f,0xb77a34,0,15,.47f);
            b.Orb(x,2.54f,z,.18f,.21f,.18f,0xffdf8b,0,4);
            pools.Spot(x,2.63f,z-.17f,2.03f,2,0xffb54a,.35f,true);
        }
        foreach(float x in new[]{10,14,18,21.5f}){
            float z=x==14?-15.68f:x==18?-14.97f:-15.27f;
            b.Box(x,.92f,z,1.54f,.133f,1.06f,oak,Wood);
            b.Rod(new(x,.16f,z),new(x,.91f,z),.134f,iron);
            Block(x,z,1.6f,1.1f);
            pools.Spot(x,.159f,z,3.3f,3,0x28182a,.65f);
            foreach(int s in new[]{-1,1}){
                float xx=x+s*1.04f;
                Block(xx,z,.56f,.6f);
                Chair(b,xx,z,s);
                pools.Spot(xx,.163f,z,1.55f,1.72f,0x211218,.72f);
                if((x==14&&s==1)||(x==18&&s==-1)||(x>20&&s==1)){
                    CafeFigure(x==14?Look.Guest:x==18?Look.Jersey:Look.Cap,
                        x==14?0x446281:x==18?0x963c30:0x715946,xx,z,s*-90,x==14?1.69f:x==18?1.827f:1.75f);
                }
                b.Rod(new(x+s*.43f,.991f,z),new(x+s*.43f,1.018f,z),.161f,cream,0,18);
                b.Orb(x+s*.536f,1.073f,z,.055f,.034f,.028f,cream);
                b.Box(x+s*.44f,1.006f,z-.299f,.192f,.018f,.243f,0xeed6aa,0,0,s*13);
                b.Box(x+s*.44f,1.022f,z-.299f,.024f,.02f,.228f,silver,Metal,0,s*13);
                b.Rod(new(x+s*.43f,.99f,z),new(x+s*.43f,1.15f,z),.101f,0xffecd0);
                b.Rod(new(x+s*.43f,1.15f,z),new(x+s*.43f,1.16f,z),.082f,walnut);
            }
            b.Rod(new(x,1,z),new(x,1.22f,z),.064f,lit,3);
            // Visitor book, ink pad and wooden stamp on the table nearest the door.
            if(x==10){
                b.Box(x,1.005f,z+.31f,.42f,.025f,.27f,0x184d45,Wood);
                for(int s=-1;s<=1;s+=2)b.Box(x+s*.1f,1.024f,z+.31f,.19f,.02f,.25f,0xffefd1);
                b.Rod(new(x+.08f,1.035f,z+.31f),new(x+.08f,1.039f,z+.31f),.055f,0x9a442c);
                b.Box(x+.36f,1.003f,z+.28f,.19f,.024f,.15f,0x213741);
                b.Rod(new(x+.36f,1.015f,z+.28f),new(x+.36f,1.06f,z+.28f),.064f,walnut);
                b.Orb(x+.36f,1.11f,z+.28f,.043f,.07f,.043f,oak,Wood);
            }
        }
        foreach(float x in new[]{8.69f,22.17f}){
            b.Rod(new(x,.15f,-10.34f),new(x,.72f,-10.34f),.24f,oak,0,10,1.38f);
            RoundBase(new UnityEngine.Vector2(x,-10.34f),.3312f);
            for(int j=0;j<18;j++)b.Orb(x+R(-.36f,.36f),R(.96f,1.6f),-10.34f+R(-.33f,.33f),.17f,.39f,.17f,0x447337,Leaf);
        }
        for(int i=0;i<4;i++){
            float x=12.52f+i*.194f;
            b.Rod(new(x,3.24f,-9.32f),new(x,2.69f,-9.32f),.014f,walnut);
            for(int j=0;j<10-i;j++){
                float h=2.7f-j*.119f;
                b.Rod(new(x,h,-9.32f),new(x,h-.16f,-9.32f),.023f,0x5c6421);
                b.LeafCluster(new(x,h,-9.37f),j%2==0?0x658231:0x364b18,.34f,.09f);
            }
        }
        for(int i=0;i<4;i++){
            float z=-11.54f-i*1.52f;
            b.Box(22.78f,1.96f,z,.13f,1.26f,1.1f,walnut);
            b.Box(22.69f,1.96f,z,.068f,1.08f,.94f,cream);
            b.Box(22.63f,1.97f,z,.064f,.72f,.68f,i%2==0?0x9a5a31:0x48716d);
        }
        b.Box(15.5f,.28f,-17.789f,14.74f,.21f,.188f,walnut,Wood);
        b.Box(15.5f,2.97f,-17.789f,14.74f,.118f,.163f,walnut,Wood);
        foreach(float x in new[]{8.69f,22.17f})pools.Spot(x,.156f,-10.34f,2.55f,2.68f,0x1d1011,.74f);
        if(!ranniArt)LegacyCrown(top);
        // Oak panelling, banquette lighting, mirrors and a striped border to the encaustic floor.
        for(int j=0;j<5;j++){
            float x=9.5f+j*3;
            b.Box(x,1.63f,-17.82f,2.79f,2.61f,.16f,walnut,Wood);
            b.Box(x,1.984f,-17.692f,2.53f,1.66f,.11f,0x29544b);
            b.Box(x,1.93f,-17.608f,1.21f,1.32f,.074f,0xc0894e);
            b.Box(x,1.93f,-17.56f,1.11f,1.24f,.05f,cream);
            if(!ranniArt)for(int k=-2;k<=2;k++)b.Box(x+k*.184f,1.89f,-17.52f,.136f,.43f+.125f*((j+k+3)%4),.044f,k%2==0?0xaa4221:0x244a41);
            b.Box(x,1.01f,-17.67f,2.86f,.102f,.34f,oak,Wood);
            b.Box(x,2.91f,-17.62f,2.4f,.061f,.09f,lit,0,2.3f);
        }
        foreach(float z in new[]{-17.35f,-9.54f})b.Box(15.5f,.145f,z,14,.01f,.145f,walnut);
        foreach(float x in new[]{8.57f,22.43f})b.Box(x,.145f,-13.45f,.13f,.012f,7.92f,walnut);
        b.Box(11,.152f,-9.82f,1.73f,.02f,1.39f,0x21413b,Cloth);
        for(int j=-3;j<=3;j++)b.Box(11,.166f,-9.82f+j*.166f,1.49f,.011f,.027f,0x956435);
        roofMesh=top.Finish("Removable roof",cafeGroup,false,false).GetComponent<Renderer>();
        roofMesh.sharedMaterial=roof;
        Frontage(b,ranniArt);
        b.Finish("Kavárna • interior",cafeGroup);
        pools.Finish("Coffee lights",cafeGroup,true);
        cafeGroup.SetPositionAndRotation(new(3.3f,2.4f,30.85f),Quaternion.Euler(0,180,0));
        placing=false;
    }
}
