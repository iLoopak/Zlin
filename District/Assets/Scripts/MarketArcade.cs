using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;

public partial class District {
    // Tenant categories and the bay assignments are fictional. The long
    // public axis and a sided row of distinct shops define the current feel.
    static readonly string[] ArcadeNorth={
        "PAPÍRNICTVÍ","ZDRAVÁ VÝŽIVA","KLÍČE · SERVIS","OBUV","DÁRKY","OPTIKA","DROGERIE","TEXTIL","DOMÁCNOST"
    };
    static readonly string[] ArcadeSouth={
        "OPRAVA OBUVI","DOPLŇKY","ÚPRAVY ODĚVŮ","POTRAVINY","DOMÁCÍ POTŘEBY","PAPÍR A TUŽKY","TAŠKY","BALÍKY","SLUŽBY"
    };
    static readonly int[] ArcadeInk={0x4e6d65,0x6b794b,0x466278,0x7d503a,0x6a556e,0x4a6672,0x884a47,0x61594c,0x6b7663};

    void ShoppingArcade(LandmarkRoom s,Forms b,Forms shade,Forms glasswork){
        float y=s.deck;
        const int gray=0x9e9d8c,stone=0xc9c4b8,frame=0x424e4d,edge=0x5b7972;
        bool renewed=!MarketFabricReference;
        marketFabricApplied=renewed;
        if(renewed)MarketFinishGround(s,b);
        else MarketOriginalGround(s,b);
        // The repeated concrete portals and continuous parallel lamp runs
        // make this a single interior passage, not a row of outdoor booths.
        for(int bay=0;bay<=9;bay++){
            float x=ArcadeWest+bay*ShopModule;
            foreach(float sign in new[]{-1f,1f}){
                float z=ArcadeAxis+sign*(ArcadeAisle+.09f);
                if(sign<0&&Abs(x)<MarketEntryHalf+.04f)continue;
                b.Box(x,y+1.635f,z,.248f,3.241f,.35f,stone,0,.2f);
                b.Box(x,y+.143f,z,.252f,.277f,.357f,frame,Metal,.12f);
                RoomSolid(s,x,z,.27f,.37f);
            }
            if(bay>0&&bay<9)b.Box(x,y+3.52f,ArcadeAxis,.171f,.167f,2*ArcadeAisle+.39f,gray,Metal,.2f);
        }
        for(int i=0;i<9;i++){
            float x=ArcadeWest+ShopModule*(i+.5f);
            foreach(int sign in new[]{-1,1}){
                float z=ArcadeAxis+sign*(ArcadeAisle-.24f);
                b.Box(x,y+3.229f,z,5.72f,.113f,.16f,frame,Metal,.18f);
                b.Box(x,y+3.153f,z,5.62f,.052f,.129f,0xffe2b9,0,1.23f);
                if(i%2==0)shade.Spot(x,y+.026f,z,7.2f,3.96f,0xffd69a,.17f);
            }
            ArcadeShop(s,b,glasswork,i,1);
            ArcadeShop(s,b,glasswork,i,-1);
        }

        if(renewed)MarketFinishVestibule(s,b,shade,glasswork);
        else MarketOriginalVestibule(s,b);
        foreach(float x in new[]{ArcadeWest+.26f,ArcadeEast-.26f}){
            b.Box(x,y+1.58f,ArcadeAxis,.24f,3.02f,2*ArcadeAisle+.03f,0xcfcbc0,0,.21f);
            b.Box(x+Sign((ArcadeWest+ArcadeEast)*.5f-x)*.145f,y+2.29f,ArcadeAxis,.076f,1.02f,1.75f,edge,0,.26f);
            var sign=RoomLetter(s,x+Sign((ArcadeWest+ArcadeEast)*.5f-x)*.209f,y+2.28f,ArcadeAxis,"ZPĚT K VÝCHODU",.176f);
            sign.localRotation=Quaternion.Euler(0,x<0?-90:90,0);
            RoomSolid(s,x,ArcadeAxis,.26f,2*ArcadeAisle+.03f);
        }
    }

    static void MarketOriginalGround(LandmarkRoom s,Forms b){
        float y=s.deck;
        const int stone=0xc9c4b8;
        void Floor(float left,float right,float lo,float hi,float step,int col){
            int nx=Max(1,CeilToInt((right-left)/step)),nz=Max(1,CeilToInt((hi-lo)/step));
            for(int i=0;i<nx;i++)for(int j=0;j<nz;j++)
                SectionFloor(b,s,Lerp(lo,hi,j/(float)nz),Lerp(lo,hi,(j+1f)/nz),
                    Lerp(left,right,i/(float)nx),Lerp(left,right,(i+1f)/nx),col);
        }
        Floor(-RoomDoorHalf,RoomDoorHalf,-.64f,RoomThroat,.25f,0xb9b2a1);
        Floor(-MarketEntryHalf,MarketEntryHalf,RoomThroat,ArcadeNear,.37f,stone);
        Floor(ArcadeWest,ArcadeEast,ArcadeNear,ArcadeFar,1.52f,0xb3ada0);
        for(int i=0;i<36;i++){
            float x=ArcadeWest+(ArcadeEast-ArcadeWest)*(i+.5f)/36f;
            b.Box(x,y+.008f,ArcadeAxis,(ArcadeEast-ArcadeWest)/36f-.018f,.012f,2*ArcadeAisle-.28f,
                i%4==0?0xc2bdb2:i%3==0?0xc9c2b4:0xcec6b7,0,.29f);
            foreach(int side in new[]{-1,1})
                b.Box(x,y+.009f,ArcadeAxis+side*2.35f,(ArcadeEast-ArcadeWest)/36f-.019f,.015f,.22f,
                    i%4==0?0x436a66:0x7a8980,0,.28f);
        }
    }
    void MarketOriginalVestibule(LandmarkRoom s,Forms b){
        float y=s.deck;
        const int stone=0xc9c4b8,frame=0x424e4d,edge=0x5b7972;
        // The entrance spine joins the same material palette on both
        // sides, with an orientation sign at the first interior junction.
        for(int sign=-1;sign<=1;sign+=2){
            float x=sign*(MarketEntryHalf+.058f),z=(ArcadeNear+RoomThroat)*.5f;
            b.Box(x,y+1.13f,z,.145f,2.4f,ArcadeNear-RoomThroat+.17f,stone,0,.15f);
            b.Box(x-sign*.086f,y+.463f,z,.033f,.11f,ArcadeNear-RoomThroat+.1f,edge,0,.2f);
            b.Box(x-sign*.219f,y+2.55f,z,.147f,.157f,ArcadeNear-RoomThroat+.21f,frame,Metal,.23f);
        }
        b.Box(0,y+2.72f,ArcadeNear+.10f,2*MarketEntryHalf,.462f,.161f,edge,0,.24f);
        b.Box(0,y+2.98f,ArcadeNear+.10f,2*MarketEntryHalf+.075f,.076f,.215f,0xd7d1ba,0,.18f);
        RoomLetter(s,0,y+2.728f,ArcadeNear-.004f,"TRŽNICE  /  OBCHODNÍ PASÁŽ",.269f);
    }

    void ArcadeShop(LandmarkRoom s,Forms mesh,Forms glasswork,int bay,int side){
        float lo=ArcadeWest+bay*ShopModule,hi=lo+ShopModule;
        if(side<0&&lo<MarketEntryHalf&&hi>-MarketEntryHalf){
            if(lo<0)hi=-MarketEntryHalf;else lo=MarketEntryHalf;
        }
        float w=hi-lo,x=(lo+hi)*.5f,y=s.deck,front=ArcadeAxis+side*ArcadeAisle;
        bool keys=side>0&&bay==2;
        bool sewing=side<0&&bay==2,health=side>0&&bay==1;
        var title=(side>0?ArcadeNorth:ArcadeSouth)[bay];
        int tint=ArcadeInk[(bay+(side<0?4:0))%ArcadeInk.Length];
        const int alloy=0x485453,wall=0xc6c0b3,floor=0xd9cfbb;
        float z(float depth)=>front+side*depth;
        void Box(float u,float h,float d,float width,float height,float l,int pigment,int kind=0,float glow=.24f){
            mesh.Box(u,y+h,z(d),width,height,l,pigment,kind,glow);
        }
        void Glass(float a,float c,bool panel){
            if(c<=a)return;
            float f=z(.015f),bottom=panel?.16f:.381f;
            var p=new Vector3(a,y+bottom,f);var q=new Vector3(a,y+2.39f,f);
            var r=new Vector3(c,y+2.39f,f);var v=new Vector3(c,y+bottom,f);
            if(side>0)glasswork.Facet(p,q,r,v,0xffffff);
            else glasswork.Facet(v,r,q,p,0xffffff);
        }
        Box(x,.006f,1.81f,w-.12f,.013f,3.56f,floor);
        Box(x,1.39f,3.72f,w-.052f,2.74f,.167f,wall);
        Box(x,2.672f,-.004f,w-.212f,.45f,.13f,tint,0,.37f);
        Box(x,2.921f,-.025f,w-.235f,.058f,.162f,alloy,Metal,.17f);
        Box(x,2.447f,-.054f,w-.295f,.05f,.097f,0xffd7a2,0,1.13f);
        Box(x,2.618f,-.24f,.09f,.365f,.755f,tint,Metal,.29f);
        var fascia=RoomLetter(s,x,y+2.69f,z(-.094f),title,w>4?.325f:.222f);
        if(side<0)fascia.localRotation=Quaternion.Euler(0,180,0);

        foreach(float u in new[]{lo+.074f,hi-.074f}){
            Box(u,1.213f,0,.104f,2.41f,.169f,alloy,Metal);
            Box(u,1.41f,1.96f,.137f,2.8f,3.655f,wall);
        }
        if(keys){
            const float opening=.94f;
            Glass(lo+.12f,x-opening,false);Glass(x+opening,hi-.12f,false);
            foreach(float u in new[]{x-opening-.033f,x+opening+.033f})
                Box(u,1.212f,0,.066f,2.403f,.148f,alloy,Metal);
            foreach(int sign in new[]{-1,1}){
                float bnd=sign>0?hi:lo,jamb=x+sign*opening;
                RoomSolid(s,(bnd+jamb)*.5f,front,Abs(bnd-jamb)+.12f,.16f);
                RoomSolid(s,bnd-sign*.045f,z(1.95f),.15f,3.68f);
            }
            RoomSolid(s,x,z(3.72f),w,.18f);
            Box(x,.48f,3.02f,2.62f,.943f,.81f,0x435857,Metal);
            Box(x,.994f,3.02f,2.74f,.114f,.884f,0xb1a78c,Metal);
            Box(x,1.87f,3.57f,2.51f,1.155f,.127f,0x695f51,Wood);
            for(int i=0;i<5;i++)for(int j=0;j<3;j++){
                float u=x+(i-2)*.37f,h=1.48f+j*.292f;
                mesh.Rod(new(u,y+h,z(3.46f)),new(u,y+h,z(3.39f)),.057f,0x9c9b8a,.16f,8);
                Box(u+.047f,h-.028f,3.381f,.116f,.023f,.046f,0xc3b596,Metal);
                Box(u+.104f,h-.044f,3.385f,.027f,.035f,.038f,0xc3b596,Metal);
            }
            // A cutter and a paper stamp on the customer side of the bench.
            Box(x-.68f,1.214f,3.035f,.69f,.347f,.49f,0x677c6e,Metal,.32f);
            Box(x-.743f,1.402f,3.154f,.44f,.153f,.252f,0xc6b188,Metal);
            Box(x-.74f,1.313f,2.794f,.293f,.056f,.045f,0x354441,Metal);
            Box(x+.297f,1.079f,2.844f,.43f,.026f,.32f,0xf5dfaa,0,.49f);
            mesh.Rod(new(x+.58f,y+1.057f,z(2.824f)),new(x+.58f,y+1.21f,z(2.824f)),.076f,0x8c4a3e,.24f,8);
            RoomLetter(s,x+.52f,y+1.33f,z(2.766f),"OTISK",.168f);
            RoomSolid(s,x,z(3.02f),2.77f,.92f);
            s.stamp=s.At(x+.37f,z(2.015f));
        }else{
            float door=x+(bay%2==0?.34f:-.38f),radius=.526f;
            Glass(lo+.125f,door-radius,false);Glass(door-radius+.043f,door+radius-.043f,true);Glass(door+radius,hi-.125f,false);
            foreach(float u in new[]{door-radius,door+radius}){
                Box(u,1.206f,0,.07f,2.415f,.139f,alloy,Metal);
                Box(u+(u<door?.092f:-.092f),1.142f,-.053f,.033f,.285f,.113f,0xd3c0a1,Metal);
            }
            Box(x,.269f,0,w-.225f,.23f,.128f,tint,0);
            Box(x,2.389f,-.016f,w-.193f,.058f,.178f,alloy,Metal);
            RoomSolid(s,x,z(1.826f),w+.025f,3.832f);
            if(sewing){
                Box(x+.53f,.705f,2.77f,1.42f,1.39f,.53f,0x8b6c4a,Wood);
                Box(x+.53f,1.424f,2.77f,1.53f,.133f,.62f,0xb99770,Wood);
                Box(x+.29f,1.579f,2.76f,.524f,.207f,.303f,0xe9ddd1,0,.3f);
                Box(x+.29f,1.718f,2.883f,.427f,.074f,.14f,0x80776e,Metal);
                mesh.Rod(new(x-.77f,y+.162f,z(2.44f)),new(x-.77f,y+2.117f,z(2.44f)),.08f,0x354643,.17f,8);
                foreach(float d in new[]{2.1f,2.77f})Box(x-.77f,1.351f,d,.322f,.93f,.459f,d<2.5f?0x6b495a:0x3c5960,Cloth,.24f);
                Box(x-.77f,2.101f,2.44f,.115f,.069f,1.12f,alloy,Metal);
            }else{
                float wide=health?w-.58f:Min(w-.39f,3.51f);
                Box(x,1.108f,2.69f,wide,2.18f,.43f,tint);
                for(int row=0;row<3;row++){
                    float h=.465f+row*.548f;
                    Box(x,h,2.461f,wide+.019f,.066f,.306f,0xba9d76,Wood,.25f);
                    for(int j=0;j<(health?8:4);j++){
                        float u=x+((j+.5f)/(health?8:4)-.5f)*(wide-.16f),body=.162f+.035f*((bay*3+row+j)%4);
                        int col=ArcadeInk[(row*2+j+bay*3+(side<0?2:1))%ArcadeInk.Length];
                        Box(u,h+.024f+body*.5f,2.377f,health?.212f:.37f,body,.157f,col);
                        Box(u,h+body*.58f,2.282f,health?.177f:.303f,.084f,.018f,health?0xdeca9f:0xd9d3bb,0,.35f);
                    }
                }
                Box(x-.96f,.491f,1.026f,1.42f,.98f,.77f,tint,Wood);
                Box(x-.96f,1.017f,1.026f,1.51f,.11f,.86f,0xc8bea3,Wood);
                Box(x-.85f,1.084f,1.005f,.401f,.048f,.248f,0x283a40,0,.41f);
            }
        }
    }
}
