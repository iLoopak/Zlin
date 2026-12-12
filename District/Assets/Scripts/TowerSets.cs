using UnityEngine;
using Zlin.Atmosphere;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    void BuildTowerCab(TowerSpace t){
        const int frame=0x465854,wood=0x876745,steel=0xa1a397;
        const float span=LiftBack-LiftLeft;
        var b=new Forms();
        b.Box(span*.5f,-.062f,0,span,.129f,2*LiftHalfZ,0x697368,0,.24f);
        b.Box(span*.5f,.007f,0,span-.065f,.026f,1.71f,0x898c79,0,.23f);
        b.Box(.051f,.014f,0,.102f,.035f,1.75f,steel,Metal,.22f);
        b.Box(span-.034f,1.166f,0,.093f,2.38f,1.78f,wood,Wood,.28f);
        b.Box(span-.101f,1.266f,0,.051f,2.10f,1.52f,0x6f8274,0,.24f);
        b.Box(span-.163f,1.16f,0,.065f,.059f,1.36f,steel,Metal,.26f);
        foreach(int sign in new[]{-1,1}){
            float z=sign*LiftHalfZ;
            b.Box(span*.5f,.59f,z,span,1.213f,.082f,wood,Wood,.21f);
            b.Box(span*.5f,1.265f,z,span-.07f,.068f,.085f,steel,Metal,.21f);
            b.Box(.041f,1.243f,z,.078f,2.464f,.085f,frame,Metal,.20f);
            b.Box(span-.039f,1.243f,z,.083f,2.468f,.088f,frame,Metal,.19f);
            b.Box(span*.5f,2.447f,z,span,.082f,.114f,frame,Metal,.22f);
            b.Box(span*.5f,2.401f,z-.068f*sign,span-.163f,.039f,.074f,0xffd49b,0,1.37f);
        }
        b.Box(span-.075f,2.438f,0,.153f,.103f,1.85f,frame,Metal,.2f);
        b.Box(.039f,2.459f,0,.142f,.123f,1.86f,frame,Metal,.22f);
        // The narrow metal head frame is open to the elevated camera; no
        // opaque slab hiding the passenger throughout the elevator ride.
        b.Box(span-.122f,1.387f,.612f,.072f,.479f,.343f,steel,Metal,.21f);
        for(int i=0;i<3;i++)b.Box(span-.164f,1.247f+.131f*i,.613f,.034f,.062f,.129f,i==0?0xc1aa6d:0x575958,0,.30f);
        t.cab=b.Finish("Jednadvacítka · kabina",t.root);
        t.cab.localPosition=new(LiftLeft,t.lift.Level(0),LiftCenterZ);
        Transform Door(string name){
            var d=new Forms();
            d.Box(.006f,1.219f,0,.071f,2.405f,.84f,frame,Metal,.21f);
            d.Box(-.038f,.611f,0,.017f,1.14f,.788f,wood,Wood,.24f);
            d.Box(-.040f,1.692f,0,.022f,.991f,.77f,0x708c8a,Window,.15f);
            d.Box(-.052f,1.194f,0,.039f,.066f,.802f,steel,Metal,.23f);
            return d.Finish(name,t.cab,false,false);
        }
        t.doorA=Door("Výtah · levé dveře");t.doorB=Door("Výtah · pravé dveře");
        TowerStageBlock(t,null);
        TowerStageBlock(t,t.archive);TowerStageBlock(t,t.roof);

        var portal=new Forms();
        float y=t.lift.Level(0);
        Frame(portal,y,frame,steel);
        portal.Finish("Výtah · přízemní portál",t.shell.group);
        var plate=RoomLetter(t.shell,LiftLeft-.08f,y+2.704f,LiftCenterZ,"VÝTAH",.19f);
        plate.localRotation=Quaternion.Euler(0,90,0);

        var shaft=new Forms();
        float top=t.lift.Level(2)+2.67f;
        foreach(float x in new[]{LiftLeft-.132f,LiftBack+.19f})foreach(int sign in new[]{-1,1}){
            float z=LiftCenterZ+sign*(LiftHalfZ+.185f);
            shaft.Box(x,(top+y)*.5f,z,.099f,top-y,.104f,0x708080,Metal,.18f);
            for(float floor=y+1.66f;floor<top-.8f;floor+=3.96f){
                shaft.Box(x,floor,LiftCenterZ,.097f,.122f,2*LiftHalfZ+.39f,frame,Metal,.19f);
                shaft.Box((LiftLeft+LiftBack)*.5f,floor,z,LiftBack-LiftLeft+.43f,.122f,.089f,frame,Metal,.20f);
            }
        }
        t.guide=shaft.Finish("Výtah · řez vodicím rámem",t.root,false,false);
    }

    static void Frame(Forms b,float y,int frame,int silver){
        foreach(float z in new[]{LiftCenterZ-LiftHalfZ-.057f,LiftCenterZ+LiftHalfZ+.057f}){
            b.Box(LiftLeft-.027f,y+1.216f,z,.147f,2.43f,.123f,frame,Metal,.22f);
            b.Box(LiftLeft-.032f,y+.079f,z,.183f,.139f,.143f,silver,Metal,.2f);
        }
        b.Box(LiftLeft-.053f,y+2.49f,LiftCenterZ,.162f,.174f,1.99f,frame,Metal,.25f);
        b.Box(LiftLeft-.147f,y+2.419f,LiftCenterZ,.039f,.078f,1.79f,0xffd4a0,0,1.83f);
        b.Box(LiftLeft-.098f,y+1.274f,LiftCenterZ+.998f,.092f,.217f,.21f,silver,Metal,.28f);
        b.Box(LiftLeft-.153f,y+1.262f,LiftCenterZ+.998f,.033f,.072f,.064f,0xc0ad62,0,.44f);
    }

    Transform TowerLetter(TowerSpace s,Transform parent,float x,float y,float z,string text,float size,float yaw=0){
        var t=Letter(text,x,y,z,size);t.SetParent(parent,false);t.localRotation=Quaternion.Euler(0,yaw,0);return t;
    }

    void BuildArchive(TowerSpace t){
        const int oak=0x8c6b4d,ink=0x354549,plaster=0xbeb9a7,green=0x597366,bronze=0xad956b;
        float y=t.lift.Level(1);
        var parent=new GameObject("21 · oddělení plánů").transform;parent.SetParent(t.root,false);
        t.archive.model=parent;
        var b=new Forms();var glasses=new Forms();var falloff=new Forms();
        float shaftNear=LiftCenterZ-LiftHalfZ-.045f,shaftFar=LiftCenterZ+LiftHalfZ+.045f;
        void Slab(float left,float right,float lo,float hi){
            float x=(left+right)*.5f,z=(lo+hi)*.5f,w=right-left,d=hi-lo;
            b.Box(x,y-.124f,z,w,.25f,d,plaster,0,.15f);
            b.Box(x,y-.019f,z,w,.039f,d,green,0,.25f);
        }
        Slab(-10.72f,LiftLeft,1.08f,15.46f);Slab(LiftBack,17.18f,1.08f,15.46f);
        Slab(LiftLeft,LiftBack,1.08f,shaftNear);Slab(LiftLeft,LiftBack,shaftFar,15.46f);
        // Cut floor rim and daylight window course face the square. No
        // upper opaque ceiling hiding the playable archive from either orbit.
        b.Box(3.23f,y+.44f,1.051f,28.04f,.894f,.219f,0xb7af99,Stone,.20f);
        for(int i=0;i<5;i++){
            float x=-8.36f+i*5.79f;
            b.Box(x,y+1.67f,1.112f,.116f,2.56f,.127f,ink,Metal,.24f);
            float w=Min(5.78f,17.18f-x);
            b.Box(x+w*.5f,y+2.955f,1.111f,w,.116f,.141f,bronze,Metal,.21f);
            b.Box(x+w*.5f,y+1.918f,1.111f,w,.076f,.119f,ink,Metal,.23f);
            glasses.Facet(new(x+.061f,y+.905f,1.102f),new(x+.061f,y+2.906f,1.102f),
                new(Min(17.18f,x+5.73f),y+2.906f,1.102f),new(Min(17.18f,x+5.73f),y+.905f,1.102f),0xffffff);
        }
        b.Box(3.23f,y+.85f,15.46f,28.03f,1.69f,.214f,plaster,0,.18f);
        foreach(float x in new[]{-10.72f,17.18f})b.Box(x,y+.46f,8.22f,.211f,.92f,14.46f,plaster,0,.18f);
        Frame(b,y,ink,bronze);
        TowerLetter(t,parent,LiftLeft-.169f,y+2.693f,LiftCenterZ,"2   /   VÝTAH",.19f,90);
        // Three broader drawing zones, well separated by the circulation
        // spine. The original ground exhibit remains a separate stop.
        for(int i=0;i<7;i++){
            float x=-8.52f+3.68f*i;
            b.Box(x,y+1.14f,14.67f,2.75f,2.285f,1.03f,ink,Wood,.22f);
            for(int j=0;j<5;j++){
                float height=.341f+.387f*j;
                b.Box(x,y+height,14.104f,2.53f,.296f,.092f,oak,Wood,.23f);
                b.Box(x,y+height+.046f,14.048f,.396f,.049f,.041f,bronze,Metal,.26f);
                b.Box(x-.82f,y+height+.026f,14.047f,.23f,.093f,.021f,0xd4c196,0,.32f);
            }
            t.archive.Block(x,14.67f,2.78f,1.08f);
        }
        foreach(float x in new[]{-7.75f,2.33f,12.21f}){
            b.Box(x,y+.995f,12.64f,3.54f,.146f,1.47f,oak,Wood,.26f);
            foreach(float sign in new[]{-1f,1f}){
                b.Box(x+sign*1.387f,y+.49f,12.64f,.161f,.947f,1.19f,ink,Metal,.22f);
                b.Box(x+sign*.661f,y+1.092f,12.67f,.931f,.05f,.853f,0xd8cdaa,0,.33f,sign*6);
                for(int l=0;l<4;l++)b.Box(x+sign*.658f,y+1.121f,12.47f+l*.121f,.55f,.009f,.018f,0x647b79,0,.16f);
            }
            falloff.Spot(x,y+.025f,12.64f,4.4f,2.6f,0x272b27,.43f);
            t.archive.Block(x,12.64f,3.61f,1.56f);
        }
        // Oversized tiled plate and model provide the optional inspection.
        b.Box(-6.14f,y+.98f,11.98f,1.08f,.127f,.86f,ink,Metal,.28f);
        b.Box(-6.14f,y+1.064f,11.98f,.992f,.052f,.779f,0xcfbd94,0,.40f);
        for(int i=-2;i<=2;i++){
            b.Box(-6.14f+i*.189f,y+1.10f,11.98f,.019f,.027f,.635f,0x557174);
            b.Box(-6.14f,y+1.10f,11.98f+i*.14f,.857f,.027f,.023f,0x557174);
        }
        b.Box(-6.14f,y+1.147f,11.979f,.305f,.091f,.236f,0x42605a,Metal,.26f);
        t.archive.Block(-6.14f,11.98f,1.10f,.91f);
        b.Box(2.61f,y+2.183f,15.283f,5.76f,1.28f,.128f,ink,0,.26f);
        TowerLetter(t,parent,2.61f,y+2.338f,15.207f,"ODDĚLENÍ PLÁNŮ",.36f);
        TowerLetter(t,parent,2.61f,y+1.993f,15.207f,"STAVEBNÍ MODUL  /  6,15 × 6,15 M",.152f);
        for(int i=0;i<5;i++){
            float x=-8.29f+i*5.71f;
            foreach(float z in new[]{5.76f,10.06f}){
                b.Box(x,y+3.065f,z,2.93f,.106f,.194f,ink,Metal,.19f);
                b.Box(x,y+2.989f,z,2.86f,.055f,.169f,0xffdfaa,0,1.58f);
                falloff.Spot(x,y+.024f,z,5.7f,4.13f,0xffc781,.22f);
            }
        }
        b.Finish("Archiv • řez a vybavení",parent);
        falloff.Finish("Archiv • světlo",parent,true);
        glasses.Finish("Archiv • jižní průčelí",parent,false,false).GetComponent<Renderer>().sharedMaterial=roomGlass;
        var center=t.shell.At(3.23f,8.27f);
        t.archiveCover=new Shelter{
            name="21 · archiv",min=P(center-new V(13.95f,7.19f),y-.24f),
            max=P(center+new V(13.95f,7.19f),y+3.56f),yaw=t.shell.yaw,roofObject=t.shell.hull.name
        };
    }

    void BuildTerrace(TowerSpace t){
        const int stone=0xb6b0a1,iron=0x3c5053,wood=0xa18158;
        float y=t.lift.Level(2);
        var parent=new GameObject("21 · terasa").transform;parent.SetParent(t.root,false);
        t.roof.model=parent;
        var b=new Forms();
        b.Box(5.6f,y-.048f,1.94f,43.60f,.103f,3.20f,stone,0,.2f);
        b.Box(21.425f,y-.048f,8.97f,11.95f,.103f,10.86f,stone,0,.21f);
        V a=TerraceEdge[^1];
        foreach(V end in TerraceEdge){
            V mid=(a+end)*.5f,edge=end-a;float span=edge.magnitude,angle=-Atan2(edge.y,edge.x)*Rad2Deg;
            b.Box(mid.x,y+.301f,mid.y,span,.607f,.198f,0xbdb6a4,Stone,.12f,angle);
            b.Box(mid.x,y+.615f,mid.y,span+.16f,.091f,.258f,0xc9c5b7,Stone,.15f,angle);
            b.Rod(P(a,y+.991f),P(end,y+.991f),.036f,iron,.15f,7);
            int n=Max(1,CeilToInt(span/1.49f));
            for(int i=0;i<n;i++){
                V p=V.Lerp(a,end,i/(float)n);
                b.Rod(P(p,y+.62f),P(p,y+1.002f),.029f,iron,.16f,7);
            }
            a=end;
        }
        // Existing canopy posts are real obstacles on this deck, not
        // decorations which a raised character could walk through.
        for(int i=0;i<7;i++){
            V local=t.shell.Local(new V(15+i*9.52f,42));
            if(Touches(local,0,TerraceEdge))t.roof.Block(local.x,local.y,.58f,.58f);
        }
        for(float x=-15.3f;x<27.4f;x+=2.16f)b.Box(x,y+.011f,1.94f,.031f,.013f,3.14f,0x908679,0,.16f);
        for(float z=4.34f;z<14.4f;z+=1.36f)b.Box(21.425f,y+.009f,z,11.84f,.012f,.026f,0x958978,0,.16f);
        Frame(b,y,iron,stone);
        TowerLetter(t,parent,LiftLeft-.155f,y+2.679f,LiftCenterZ,"16   /   VÝTAH",.20f,90);

        foreach(float z in new[]{5.15f,9.81f,13.19f}){
            b.Box(16.45f,y+.297f,z,1.36f,.601f,2.68f,0x716757,Stone,.17f);
            b.Box(16.45f,y+.612f,z,1.395f,.073f,2.74f,0xa99a83,Stone,.18f);
            b.Box(16.45f,y+.663f,z,1.235f,.067f,2.467f,0x4c5c37,Grass,0);
            for(int j=-2;j<=2;j++){
                float v=z+j*.38f;
                b.Box(16.45f,y+.832f+.027f*j,v,.819f,.388f,.472f,j%2==0?0x597145:0x6c7950,Leaf,.10f,0,.61f);
            }
            t.roof.Block(16.45f,z,1.43f,2.77f);
        }
        foreach(float z in new[]{5.94f,12.04f}){
            b.Box(26.39f,y+.419f,z,.619f,.128f,1.92f,wood,Wood,.15f);
            b.Box(26.66f,y+.817f,z,.09f,.541f,1.91f,wood,Wood,.13f);
            foreach(float v in new[]{z-.7f,z+.7f})b.Box(26.39f,y+.236f,v,.529f,.442f,.098f,iron);
            t.roof.Block(26.39f,z,.71f,1.96f);
        }
        // Compass and survey-viewing stand: face the square from an open
        // viewing pad, without faking the exact real terrace arrangement.
        float xLook=25.952f,zLook=8.48f;
        b.Box(xLook,y+.122f,zLook,1.135f,.246f,.899f,stone,Stone,.18f);
        b.Rod(new(xLook,y+.21f,zLook),new(xLook,y+1.37f,zLook),.128f,iron,.16f,12,.76f);
        b.Rod(new(xLook-.311f,y+1.394f,zLook-.197f),new(xLook+.307f,y+1.546f,zLook+.192f),
            .129f,0x65746f,.23f,11,1.19f);
        b.Box(xLook,y+.468f,zLook-.63f,.99f,.94f,.172f,iron,0,.24f);
        TowerLetter(t,parent,xLook,y+.729f,zLook-.741f,"VÝHLED  /  ZLÍN",.141f);
        t.roof.Block(xLook,zLook-.129f,1.17f,1.32f);
        b.Finish("Terasa • slunné předpolí a podesta",parent);
    }
}
