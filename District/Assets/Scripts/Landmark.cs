using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    void Obstacle(float x,float z,float w,float l,float top){
        blocks.Add(new Bounds(new(x,top/2,z),new(w,top+3,l)));
    }
    void Building(int id,float top,V[] ring,V[] triangles,LandmarkRoom entrance){
        var b=new Forms();
        bool tower=id==34334173,atlas=id==55729300,deck=id==37977005;
        bool store=id==33903936,market=id==33903934,hall=id==71289004;
        bool pale=store||market||hall||id==36994962;
        int cladding=store?0xe3ded0:market?0xb37857:hall?0xb5907e:id==36994962?0xa9a5a1:deck||id==55729281?0xa9a6a0:atlas?0xc88060:0xb8593d;
        float low=100,high=-100,left=300,right=-300;
        foreach(V v in ring){left=Min(left,v.x);right=Max(right,v.x);low=Min(low,v.y);high=Max(high,v.y);}
        int firstObstacle=blocks.Count;
        Renderer canopyRoof=null;
        var entranceSigns=(market||store)&&entrance!=null?new System.Collections.Generic.List<Transform>(3):null;
        if(tower){
            Obstacle(45.5f,49.3f,81,19,68);Obstacle(42.4f,68,25.3f,18.7f,72);
            Obstacle(8.5f,61.5f,6.6f,6,71);Obstacle(82.5f,60,7,4,71);
        }else Obstacle((left+right)/2,(low+high)/2,right-left,high-low,top);
        bool departmentFront=store&&DepartmentFacadeFits(ring,top,entrance);
        bool departmentPatio=departmentFront&&DepartmentTerraceRequested;
        float eaves=departmentFront?DepartmentFront.Cornice(top):top;
        for(int i=0;i<triangles.Length;i+=3)b.Triangle(P(triangles[i],eaves),P(triangles[i+1],eaves),P(triangles[i+2],eaves),deck?0x87858a:0x747580,Roof);
        V a=ring[^1];
        for(int edge=0;edge<ring.Length;edge++){
            V end=ring[edge];
            float len=D(a,end);
            if(len<.01f){a=end;continue;}
            V t=(end-a)/len,n=-Right(t);
            float angle=-Atan2(t.y,t.x)*Rad2Deg;
            void Panel(float along,float y,float inset,float width,float height,float depth,int col,int kind=0,float glow=0){
                V c=a+along*t+n*inset;
                b.Box(c.x,y,c.y,width,height,depth,col,kind,glow,angle);
            }
            bool south=t.x<-.96f,front=tower&&south&&len>70;
            bool stair=tower&&a.y>76&&end.y>76;
            bool narrow=tower&&Abs(t.y)>.9f;
            int bays=front?13:Max(1,RoundToInt(len/(deck?5:6.15f)));
            float pitch=front?6.15f:len/bays,offset=(len-bays*pitch)/2;
            // This edge runs east to west. Four western bays, including their
            // parapet, come from Blender. Keep a recessed backing behind the glass.
            int drawn=atlasKit&&atlas&&south&&bays==13?9:bays;
            float span=drawn<bays?drawn*pitch:len;
            // Four display cases flanking the two mouths of Building 1.
            // Keep the backing wall, pier lines and upper-storey RNG.
            bool gateBay=gateOne!=null&&id==55729297&&Abs(t.x)>.99f&&len>4&&len<5
                &&Abs((a.x+end.x)*.5f-204.5f)<6;
            bool door=entrance!=null&&entrance.edge==edge;
            float split=door?entrance.along:0;
            int face=pale?0:Brick;
            void Wall(float from,float to,float bottom,float ceiling){
                if(to>from&&ceiling>bottom)Panel((from+to)*.5f,(ceiling+bottom)*.5f,-.18f,to-from,ceiling-bottom,.36f,cladding,face);
            }
            if(drawn<bays){
                Panel((span+len)*.5f,(top-9)/2,-.68f,len-span+.03f,top+9,.36f,cladding,Brick);
                // The three occupied shop windows baked into the Atlas frontage.
                foreach(float x in new[]{-106.72f,-94.31f,-88.10f})Dab(new(x,44.37f),5.7f,1,.46f);
            }
            if(door){
                float sill=entrance.Surface(entrance.origin),lo=split-RoomDoorHalf,hi=split+RoomDoorHalf;
                Wall(-.015f,lo,-9,eaves);Wall(hi,span+.015f,-9,eaves);
                Wall(lo,hi,sill+2.55f,eaves);Wall(lo,hi,-9,sill-.022f);
            }else Panel(span/2,(eaves-9)/2,-.18f,span+.03f,eaves+9,.36f,cladding,face);
            if(departmentFront){
                var facade=new DepartmentFront(this,b,entrance,a,t,len,edge,bays,top);
                facade.Build(departmentPatio);
                if(door)facade.Crown(top,departmentPatio);
                a=end;continue;
            }
            Panel(span/2,top+.26f,-.08f,span+.09f,.64f,.28f,concrete,Stone);
            Panel(span/2,top+.61f,-.08f,span+.23f,.09f,.39f,silver,Metal);
            Panel(span/2,top-.24f,0,span+.19f,.32f,.48f,concrete);
            int levels=store?9:market?2:hall?3:tower?16:atlas?5:id==55729303?11:id==55729298||id==741216199||id==55729307?3:deck?4:Max(1,RoundToInt((top-Grade(a.x,a.y))/3.7f));
            float storey=store?4.22f:market?5.4f:hall?4.03f:tower?3.96f:atlas?3.55f:(top-Grade((a.x+end.x)/2,(a.y+end.y)/2)-.45f)/levels;
            // Edge flashings, pilaster returns, service pipes and splash courses follow each real wall.
            if(len>4.5f&&!gateBay){

                for(int bay=0;bay<drawn;bay++){
                    float along=offset+pitch*(bay+.5f);
                    V point=a+t*along;
                    float floor=Grade(point.x,point.y);
                    void BasePanel(float from,float to){
                        if(to<=from)return;
                        Panel((from+to)*.5f,floor+.21f,.048f,to-from,.52f,.18f,0x72695f,Stone);
                        Panel((from+to)*.5f,floor+.5f,.088f,to-from,.082f,.27f,0xb6aaa0);
                    }
                    float bayMin=along-pitch*.5f,bayMax=along+pitch*.5f;
                    if(door){
                        BasePanel(bayMin,Min(bayMax,split-RoomDoorHalf));BasePanel(Max(bayMin,split+RoomDoorHalf),bayMax);
                    }else BasePanel(bayMin,bayMax);
                    if(bay%4==0&&!tower){
                        float pipe=along-pitch*.5f+.31f;
                        Panel(pipe,(top+floor)/2,.196f,.132f,top-floor,.139f,0x6a6360);
                        Panel(pipe,floor+.51f,.192f,.183f,1.02f,.224f,iron);
                        Panel(pipe,top-.47f,.21f,.31f,.58f,.29f,0x867c73);
                    }
                    if(!deck&&!tower&&bay%3==1&&south){
                        Panel(along,top+.33f,-1.69f,2.12f,.62f,1.44f,0x6a7074);
                        Panel(along,top+.66f,-1.69f,2.23f,.096f,1.56f,silver);
                        for(int j=-3;j<=3;j++)Panel(along+j*.24f,top+.72f,-1.69f,.14f,.041f,1.17f,iron);
                    }
                }
            }
            if(store||market){
                bool main=store?len>72&&t.x>0:len>32&&t.x<0;
                float cx=store?len*.517f:len*.56f;
                for(int i=0;i<bays;i++){
                    float x=(i+.5f)*pitch,w=pitch-.55f;
                    if(w<.5f)continue;
                    if(!door||Abs(x-pitch*.5f-split)>RoomDoorHalf+.217f)
                        Panel(x-pitch*.5f,top*.5f,.035f,.43f,top,.26f,store?0xede8db:concrete);
                    for(int j=0;j<levels;j++){
                        bool shop=j>=levels-2;
                        float y=top-(j+.56f)*storey,h=shop?storey*.86f:j<3?1.18f:2.16f;
                        bool warm=Random.value<(shop?.73f:.14f);
                        float glow=warm?R(.34f,.93f):.028f;
                        if(door&&j==levels-1&&Abs(x-split)<w*.5f+RoomDoorHalf+.085f)continue;
                        Panel(x,y,.021f,w,h,.083f,warm?0xffbe71:0x435972,Window,glow);
                        Panel(x,y-h/2,.116f,w,.092f,.16f,iron);
                        Panel(x,y+h/2,.116f,w,.092f,.16f,iron);
                        for(int k=0;k<=5;k++)Panel(x+(k/5f-.5f)*w,y,.12f,.081f,h,.13f,iron);
                        if(shop)Panel(x,y+.67f,.121f,w,.074f,.131f,iron);
                        if(!referenceDistrict&&main&&j==levels-1&&Abs(x-cx)>8){
                            V center=a+x*t;
                            float floor=Max(y-h*.5f,Grade(center.x,center.y)+.11f);
                            new StreetBay(b,center,t,angle).Shop(market,i,floor,y+h*.5f,warm);
                            if(warm)Dab(center+n*.58f,5.25f,1,.41f);
                        }
                    }
                }
                if(main){
                    V entry=a+cx*t;
                    float baseY=door?entrance.Surface(entrance.origin):
                        referenceDistrict?(store?5.7f:3.1f):Grade(entry.x,entry.y)+.1f;
                    if(door){
                        foreach(float s in new[]{-1f,1f}){
                            Panel(cx+s*2.37f,baseY+1.93f,.255f,2.13f,3.83f,.21f,0xc58b57,Window,.84f);
                            Panel(cx+s*3.47f,baseY+1.94f,.431f,.085f,4.08f,.1f,iron);
                        }
                        Panel(cx,baseY+3.28f,.255f,6.93f,1.21f,.21f,0x698b78,Window,.72f);
                    }else Panel(cx,baseY+2,.26f,7,4.2f,.34f,0xffb452,Window,1.37f);
                    Panel(cx,baseY+4.14f,1.93f,10,.21f,4.1f,0x697d82,Metal);
                    for(int j=-3;j<=3;j++){
                        if(!door||j!=0)Panel(cx+j,baseY+2,.49f,.096f,4.08f,.18f,iron);
                        Panel(cx+j*1.52f,baseY+4.24f,1.99f,.09f,.17f,4.23f,concrete);
                    }
                    Panel(cx,baseY+5.23f,.27f,15,1.19f,.32f,0x28333b);
                    V label=a+cx*t+n*.485f;
                    var sign=Letter(store?"O B C H O D N Í   D Ů M":"T R Ž N I C E",label.x,baseY+5.24f,label.y,.83f);
                    sign.rotation=Quaternion.Euler(0,angle+180,0);
                    entranceSigns?.Add(sign);
                    if(store){
                        V roofSign=a+len*.5f*t+n*.35f;
                        var signAbove=Letter("O B C H O D N Í   D Ů M",roofSign.x,top+1.81f,roofSign.y,2.1f);
                        signAbove.rotation=Quaternion.Euler(0,angle+180,0);
                        entranceSigns?.Add(signAbove);
                        for(int j=-6;j<=6;j++)Panel(len*.5f+j*2.35f,top+1.16f,-.1f,.089f,2.36f,.15f,iron);
                    }
                }
                a=end;continue;
            }
            if(len>2){
                for(int i=0;i<=drawn;i++)Panel(offset+i*pitch,top*.5f-3,.048f,tower?.56f:.38f,top+6,.31f,concrete);
                for(int i=0;i<bays;i++){
                    if(front&&(i==0||i==12)||stair&&i!=0&&i!=bays-1||narrow&&len>15&&i>0&&i<bays-1)continue;
                    float x=offset+(i+.5f)*pitch,w=pitch-(tower?.62f:.42f);
                    for(int j=0;j<levels;j++){
                        if(front&&i==6&&j>=14)continue;
                        float y=top-(j+.48f)*storey,h=storey*(deck?.47f:tower?.625f:.61f);
                        bool light=!deck&&Random.value<(j>levels-3?.51f:.19f);
                        float glow=light?R(.34f,1.08f):.036f;
                        if(i>=drawn||gateBay&&j==levels-1)continue; // Keep the deterministic RNG stream.
                        Panel(x,y,.019f,w,h,.067f,light?0xffbe71:deck?0x303342:0x668299,Window,glow);
                        Panel(x,y-h/2,.12f,w+.04f,.103f,.31f,concrete);
                        if(deck)continue;
                        if(j>=levels-2){
                            if(!referenceDistrict&&!pale&&(!front||Abs(i-6)>1)){
                                int key=id%97+i*37+j*19;
                                new StreetBay(b,a+x*t,t,angle).Office(key,y,w,h);
                            }
                            Panel(x,y+h/2,.095f,w,.11f,.26f,0x8c8173);
                            Panel(x,y-h/2+.11f,.124f,w,.12f,.188f,0x554f4a);
                            foreach(int jamb in new[]{-1,1})Panel(x+jamb*(w*.5f-.092f),y,.087f,.184f,h,.24f,0x605955);
                            if(light){
                                V lamp=a+x*t+n*.53f;
                                Dab(lamp,j==levels-1?5.7f:4.2f,1,j==levels-1?.46f:.19f);
                                Panel(x,y+h*.32f,.074f,w*.83f,.073f,.041f,0xffd48c,0,1.62f);
                            }
                        }
                        for(int k=-1;k<=1;k+=2)Panel(x+k*w/6,y,.11f,.098f,h,.113f,concrete);
                        Panel(x,y+h*.195f,.105f,w,.081f,.094f,concrete);
                        if(tower)Panel(x,y-h*.19f,.091f,w,.058f,.086f,silver);
                    }
                }
            }
            a=end;
        }
        void PlantRoom(float x,float z,float y,float w,float l,float h){
            b.Box(x,y+h/2,z,w,h,l,0x93949a,Metal);
            b.Box(x,y+h,z,w+.35f,.2f,l+.36f,concrete,Stone);
            for(int i=1;i<5;i++)b.Box(x,y+h*i/5,z-l/2,w*.93f,.08f,.1f,iron);
        }
        if(store){
            // Pitched row of skylights, stair heads and recessed plant on the south return.
            const float turn=25.2f;
            V t=Right(F(turn)),n=F(turn);
            V center=new(274.3f,-112.85f);
            if(!departmentFront)for(int j=-5;j<=5;j++){
                V c=center+t*(j*6.11f);
                b.Box(c.x,top+.31f,c.y,5.51f,.51f,3.8f,0x87919b,Metal,0,turn);
                b.Box(c.x,top+.64f,c.y,5.19f,.31f,3.36f,0x587583,Metal,0,turn,.91f);
                for(int i=-2;i<=2;i++){
                    V bar=c+t*i;
                    b.Box(bar.x,top+.83f,bar.y,.071f,.105f,3.49f,silver,Metal,0,turn);
                }
            }
            if(!departmentFront)for(int j=-2;j<=2;j++){
                V vent=center+t*(j*5)-n*15;
                b.Box(vent.x,top+1.08f,vent.y,4.3f,2.14f,6.41f,0xa6a7a5,Metal,0,turn);
                foreach(int i in new[]{-1,1}){
                    V m=vent+n*(1.4f*i);
                    b.Rod(P(m,top+2.1f),P(m,top+2.35f),1.28f,iron,0,12);
                    b.Rod(P(m,top+2.32f),P(m,top+2.43f),.49f,silver);
                }
            }
            for(int i=-5;i<=5;i++){
                V q=center+t*(6.15f*i)+n*13.9f;
                town.Box(q.x,.121f,q.y,.22f,.029f,8,0xcbab91,Stone,0,turn);
            }
        }else if(market){
            for(int i=0;i<5;i++){
                float x=237+i*14.1f;
                PlantRoom(x,-43+(x-237)*.206f,top,i%2==0?7:4,6,i%2==0?2.36f:1.04f);
            }
        }else if(hall){
            PlantRoom(258,116,top,29.8f,10.7f,3.79f);
            Portal(b,258,96.32f,Grade(258,96),false);
            float y=Grade(258,95)+4.71f;
            b.Box(258,y,96.04f,11.06f,1.43f,.39f,0x513332);
            Letter("D Ů M   K U L T U R Y",258,y,95.82f,.72f);
            for(int i=0;i<9;i++){
                float x=219.4f+3.46f*i;
                b.Box(x,1.53f,103.53f,.28f,11.58f,1.12f,0xcac0a6,Stone);
            }
        }else if(tower){
            // Terrace, plant screen, end towers and the rear service core.
            b.Box(42.4f,67.5f,67.8f,13.3f,7.1f,18.45f,0xc0bcb6,Stone);
            PlantRoom(42.4f,68,71,13.6f,18.6f,.63f);
            PlantRoom(43.1f,49,64,31.9f,10.4f,4.23f);
            foreach(float x in new[]{8.57f,82.34f}){
                b.Box(x,66,50.1f,6.32f,4,19.5f,0xc0bcb6,Stone);
                PlantRoom(x,54,68,6.5f,11.4f,3.3f);
                for(int j=0;j<5;j++)b.Box(x,69.47f+j*.26f,48.25f,6.25f,.148f,.22f,glass);
                b.Rod(new(x,71,54),new(x,77.5f,54),.081f,iron);
                b.Orb(x,77.5f,54,.173f,.17f,.17f,0xff483a,0,3);
            }
            for(int i=0;i<9;i++){
                float x=28+i*3.78f;
                PlantRoom(x,56.6f,64,3.27f,2.38f,1.28f);
                b.Rod(new(x,65.41f,56.6f),new(x,65.49f,56.6f),.86f,iron);
            }
            for(int i=0;i<7;i++){
                float x=15+i*9.52f;
                b.Rod(new(x,64,42),new(x,67.5f,42),.34f,concrete);
            }
            if(entrance!=null){
                var soffit=new Forms();
                soffit.Box(45.5f,67.55f,42.66f,67.7f,.28f,5.08f,concrete);
                canopyRoof=soffit.Finish("Jednadvacítka · střešní markýza").GetComponent<Renderer>();
            }else b.Box(45.5f,67.55f,42.66f,67.7f,.28f,5.08f,concrete);
            b.Box(8.55f,33,64.7f,5.98f,66,.66f,0x567c8d,Window,.15f);
            for(int i=0;i<6;i++)b.Box(5.58f+i*1.18f,33,65.08f,.1f,66,.12f,silver);
            for(int i=0;i<17;i++)b.Box(8.55f,i*3.96f,65.08f,6,.12f,.15f,silver);
            Portal(b,45.46f,39.76f,4.31f,true,entrance!=null);
        }else if(atlas){
            foreach(float x in new[]{-98,-60,-36})PlantRoom(x,55,top,10,9,2.42f);
            for(int i=0;i<4;i++){
                float z=60-i*.68f;
                b.Rod(new(-98,18,z),new(-60,18,z),.23f,silver);
                b.Rod(new(-79+i*.72f,18,49),new(-79+i*.72f,18,z),.21f,silver);
            }
            Portal(b,-73.6f,45,Grade(-73.6f,45),false);
        }else if(id==55729303){
            foreach(float x in new[]{-89,-33})PlantRoom(x,111,top,10,18,4);
            b.Box(-67,top+.13f,110,19,.22f,7,0x526946,Grass);
        }else if(deck){
            PlantRoom(147,54.7f,top,70,8,2.82f);
            for(int j=0;j<24;j++){
                float x=113+2.69f*j;
                b.Box(x,top+.026f,69.45f,.085f,.044f,5,concrete);
                if(j%3==1||j%7==0)Vehicle(j%6,alternate[j%6]).position=new(x+1.32f,top+.03f,69.4f);
            }
        }else if(id==55729307||id==741216199){
            float x=id==55729307?152:46;
            Portal(b,x,low,Grade(x,low),false);
            float y=Grade(x,low);
            b.Box(x-4.92f,y+2.16f,low-.33f,2.4f,2.92f,.27f,0x842f22);
            Letter(id==55729307?"12":"22",x-4.92f,y+2.12f,low-.51f,1.45f);
            b.Box(x+5,y+2.84f,low-.36f,3.8f,.77f,.19f,0x313e53);
            Letter("J. A. BATI",x+5,y+2.85f,low-.51f,.37f);
            PlantRoom(x,low+7,top,10,8,2.4f);
        }
        if(entrance!=null)LandmarkEntry(b,entrance);
        var exterior=b.Finish("Svit • OSM "+id);
        if(entrance!=null){
            entrance.soffit=canopyRoof;
            FitLandmarkRoom(entrance,exterior,firstObstacle,entranceSigns);
            if(departmentPatio){
                terrace=new DepartmentTerrace(this,entrance,ring);
                terrace.Build(exterior);
            }
            if(tower)PrepareTower(entrance,ring);
        }
    }
    void Portal(Forms b,float x,float z,float y,bool landmark,bool enter=false){
        if(enter){
            for(int leaf=-1;leaf<=1;leaf+=2)b.Box(x+leaf*2.3f,y+1.82f,z-.24f,1.91f,3.78f,.24f,0xffb354,Window,1.05f);
            b.Box(x,y+3.14f,z-.24f,2.8f,1.13f,.24f,0xffb354,Window,1.05f);
        }else b.Box(x,y+1.82f,z-.24f,6.51f,3.78f,.24f,0xffb354,Window,1.05f);
        for(int i=-3;i<=3;i++)if(!enter||i!=0)b.Box(x+i*1.05f,y+1.78f,z-.41f,.081f,3.61f,.1f,iron);
        float depth=landmark?7.3f:2.8f;
        b.Box(x,y+3.68f,z-depth/2,6.88f,.16f,depth,0x89a1a5,Metal);
        for(int i=-3;i<=3;i++)b.Box(x+i*1.11f,y+3.58f,z-depth/2,.085f,.29f,depth,silver);
        for(int i=1;i<=6;i++)b.Box(x,y+3.61f,z-i*depth/6,6.82f,.29f,.08f,concrete);
        Dab(new(x,z-depth*.62f),7,1);
        b.Box(x,y+3.83f,z-depth,7.03f,.32f,.14f,iron);
        b.Box(x,y+3.56f,z-depth+.08f,6.91f,.062f,.17f,lit,0,1.9f);
        for(int i=-2;i<=2;i++){
            b.Box(x+i*1.22f,y+3.826f,z-depth*.5f,.096f,.143f,depth,silver);
            if(!enter||i!=0)b.Box(x+i*1.22f,y+1.26f,z-.503f,.058f,.79f,.083f,0xd1a262,Metal);
        }
        if(!landmark)return;
        foreach(float side in new[]{-1,1}){
            b.Rod(new(x+3.24f*side,y,z-6.7f),new(x+3.24f*side,y+3.66f,z-6.7f),.108f,silver);
            Block(x+3.24f*side,z-6.7f,.22f,.22f);
            for(int i=0;i<6;i++){
                float u=x+side*(5.6f+i*1.31f);
                b.Box(u,y+.19f,z-2.57f,1.29f,.3f,2.68f,0x566426,Grass);
                for(int j=0;j<14;j++)b.Orb(u+R(-.58f,.58f),y+.51f,z-2.6f+R(-1,1),.16f,.19f,.16f,0xf5b12e,Leaf,.21f,5,3,.1f);
            }
            Block(x+side*8.9f,z-2.6f,7.9f,2.6f);
        }
        // Free-standing metal numerals on the forecourt.
        float s=z-8.8f;
        b.Box(x,y+.13f,s,3.04f,.23f,.87f,silver);
        void Numeral(params Vector2[] path){
            for(int i=1;i<path.Length;i++){
                var a=path[i-1];var v=path[i]-a;
                b.Box(x+a.x+v.x*.5f,y+a.y+v.y*.5f,s,.382f,Max(.04f,v.y+.027f),.393f,0xe8e5db,Metal,.22f,90,1,v.x);
            }
        }
        Numeral(new(.92f,.26f),new(.92f,2.52f));
        Numeral(new(.36f,1.81f),new(.93f,2.52f));
        Numeral(new(-1.28f,.42f),new(-1.27f,.61f),new(-1.19f,.81f),new(-.29f,1.74f),new(-.24f,1.99f),new(-.28f,2.18f),new(-.46f,2.38f),new(-.73f,2.44f));
        Numeral(new(-1.22f,1.96f),new(-1.17f,2.18f),new(-.99f,2.38f),new(-.73f,2.44f));
        b.Box(x-.76f,y+.42f,s,1.42f,.34f,.39f,0xe8e5db,Metal,.22f);
        for(int i=-3;i<=3;i++)town.Box(x+2.88f*i,.119f,25.9f,.27f,.022f,14,0xd1bca6,Stone);
        for(int i=0;i<5;i++)town.Box(x,.119f,20.2f+i*2.88f,17.1f,.022f,.26f,0xd1bca6,Stone);
        Block(x,s,3.11f,.8f);
    }
}
