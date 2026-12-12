using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // Optional free-roam hook. In a branch without discoveries the compiler
    // erases the call; this room never creates mission or save state.
    partial void RegisterDiscovery(string key,V position,string label);
    static readonly V printCentre=new(521.8f,131);
    static readonly V printAxis=new V(7.04f,2.29f).normalized;
    static float PrintDepth(V p){
        V d=p-printCentre;
        return Min(3.64f-Abs(V.Dot(d,printAxis)),2.42f-Abs(V.Dot(d,Right(printAxis))));
    }

    bool printBuilt;
    void PrintShop(){
        if(printBuilt)return;
        printBuilt=true;
        V dx=printAxis,dz=-Right(dx);
        float yaw=-Atan2(dx.y,dx.x)*Rad2Deg;
        V Local(float x,float z)=>printCentre+x*dx+z*dz;
        var wallsAndRoof=new Forms();
        var furniture=new Forms();
        void BoxAt(Forms b,float x,float y,float z,float w,float h,float l,int color,int kind=0,float glow=0){
            V p=Local(x,z);
            b.Box(p.x,y,p.y,w,h,l,color,kind,glow,yaw);
        }
        void Stop(float x,float z,float w,float l){
            V a=.5f*w*dx,b=.5f*l*dz,q=Local(x,z);
            parcels.Add(new V[]{q-a-b,q-a+b,q+a+b,q+a-b});
        }
        void Wall(float x,float z,float w,float d){
            Stop(x,z,w,d);
            BoxAt(furniture,x,.56f,z,w,1.04f,d,0x557268,Wood);
            BoxAt(wallsAndRoof,x,2.1f,z,w,2.06f,d,0xeddfc1,Stone);
        }
        Wall(-3.59f,0,.2f,4.97f);Wall(3.59f,0,.2f,4.97f);
        Wall(0,2.39f,7.26f,.2f);
        Wall(-2.39f,-2.39f,2.58f,.2f);Wall(2.39f,-2.39f,2.58f,.2f);
        BoxAt(wallsAndRoof,0,2.76f,-2.39f,2.24f,.62f,.22f,0x557268,Wood);
        BoxAt(wallsAndRoof,0,3.15f,0,7.72f,.28f,5.45f,0x54686b,Metal);
        for(int i=-7;i<=7;i++)BoxAt(wallsAndRoof,i*.5f,3.31f,0,.061f,.063f,5.4f,0x839697,Metal);
        for(int side=-1;side<=1;side+=2){
            float x=side*2.37f;
            BoxAt(wallsAndRoof,x,1.79f,-2.51f,2.05f,1.22f,.085f,0x51707c,Window,.15f);
            BoxAt(wallsAndRoof,x,1.79f,-2.57f,.075f,1.22f,.081f,0xf5ebca,Wood);
            for(int j=0;j<5;j++)BoxAt(wallsAndRoof,x+(j-2)*.44f,2.52f,-2.92f,.44f,.14f,1,j%2==0?0xc5573e:0xf7dfaf,Paint);
        }
        // A little fictional type shop: checkerboard lino, movable type cabinet,
        // table with fresh cards and a hand press. All furniture has collision.
        for(int y=0;y<10;y++)for(int x=0;x<14;x++)
            BoxAt(furniture,(x-6.5f)*.5f,.113f,(y-4.5f)*.48f,.5f,.034f,.48f,(x+y)%2==0?0xc8b699:0xe4d8c0,Tile);
        Stop(0,1.83f,6.52f,.81f);
        BoxAt(furniture,0,.65f,1.83f,6.52f,1.06f,.81f,0x794329,Wood);
        for(int x=-5;x<=5;x++)for(int y=0;y<4;y++){
            BoxAt(furniture,x*.579f,.31f+y*.24f,1.41f,.556f,.212f,.041f,0xb47642,Wood);
            BoxAt(furniture,x*.579f,.33f+y*.24f,1.38f,.123f,.058f,.044f,0xd5ad69,Metal);
        }
        Stop(2.43f,-.21f,1.46f,1.98f);
        BoxAt(furniture,2.43f,.64f,-.21f,1.46f,1.06f,1.98f,0x924e32,Wood);
        foreach(int i in new[]{0,1,2,3,4,5}){
            float x=2.09f+i%2*.64f,z=-.83f+i/2*.62f;
            BoxAt(furniture,x,1.23f,z,.48f,.14f,.46f,0xf4eee3);
            BoxAt(furniture,x,1.31f,z,.36f,.019f,.28f,i%2==0?0x236f72:0xd0563e,Paint);
        }
        Stop(-2.55f,-.21f,1.28f,1.7f);
        BoxAt(furniture,-2.55f,.49f,-.21f,1.28f,.8f,1.7f,0x35473f,Metal);
        BoxAt(furniture,-2.55f,.946f,-.21f,1.12f,.1f,1.45f,0xd5c3a5);
        for(int i=-1;i<=1;i++)furniture.Rod(P(Local(-3.12f,-.21f+i*.29f),1.11f),P(Local(-1.97f,-.21f+i*.29f),1.11f),.135f,0x33404a,0,12);
        BoxAt(furniture,.36f,1.235f,1.78f,.81f,.1f,.42f,0x97392d,Wood);
        BoxAt(furniture,.36f,1.37f,1.78f,.12f,.19f,.15f,0x402c28,Wood);
        Dab(printCentre,5.2f,1,.75f);
        furniture.Drape(Grade);furniture.Finish("Tisk pod kaštany • dílna");
        wallsAndRoof.Drape(Grade);
        var sheet=wallsAndRoof.Finish("Tisk • střecha",null,false,false).GetComponent<Renderer>();
        sheet.sharedMaterial=new Material(roof);
        canopyList.Add((printCentre,dx,new(3.71f,2.55f),sheet));
        RegisterDiscovery("centrum.kastany.tisk",printCentre,"Tisk pod kaštany");
    }
}
