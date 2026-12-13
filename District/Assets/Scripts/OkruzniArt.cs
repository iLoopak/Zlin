using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly V courtOrigin=new(835.4902f,939.3106f);
    static readonly V courtU=new(.9158672f,-.4014814f);
    static readonly V courtW=new(.4014814f,.9158672f);
    static V Court(float u,float v)=>courtOrigin+u*courtU+v*courtW;
    const int firedClay=0xae7056, mortarStone=0x8c8275;
    const int pearlRender=0xdedbc8, patinaZinc=0x536768, bronzeAnodized=0x726655, sillWarm=0xb8a995;

    // Original shape language at a measured parcel. The roof/folded lantern,
    // doors and glazing are a game interpretation, not a reconstruction of
    // the parish interior, tower, art or other individually authored details.
    void OkruzniLandmark(V[] ring,V[] triangles){
        parcels.Add(ring);
        // Camera clearance uses only enclosed mass, not the rectangular
        // footprint of the whole lot (which would incorrectly cover the
        // empty V of the court at walking height).
        foreach(var q in new[]{(-20.9f,6.21f,19f,20.5f,11.4f),
                              (3.15f,14.4f,30.5f,19.1f,16.3f),
                              (13.58f,41.92f,14.3f,23.1f,11.5f),
                              (6.2f,19.3f,8.0f,9.7f,21.5f)}){
            V p=Court(q.Item1,q.Item2);
            Obstacle(p.x,p.y,q.Item3,q.Item4,q.Item5);
        }
        var masonry=new Forms();
        var upper=new Forms();
        const float slab=54.23f;
        for(int i=0;i<triangles.Length;i+=3)
            masonry.Triangle(P(triangles[i],slab),P(triangles[i+1],slab),P(triangles[i+2],slab),0x6d7069,Roof);
        for(int e=0;e<ring.Length;e++){
            V a=ring[e],b=ring[(e+1)%ring.Length],t=(b-a).normalized,n=-Right(t);
            float L=D(a,b), angle=-Atan2(t.y,t.x)*Rad2Deg;
            if(L<.035f)continue;
            V mid=(a+b)*.5f;
            float facing=V.Dot(n,courtW),wing=V.Dot(mid-courtOrigin,courtU);
            bool faceCourt=mid.x>830&&mid.x<850&&mid.y>963&&mid.y<979&&n.y>.58f&&L>12;
            int w0=wing<=-11?0xb57960:facing<-.6f?0xaa684e:firedClay;
            // Dimensions between actual mortar corners, not repeat intervals
            // along a box: the entry faces the surveyed pedestrian forecourt.
            int bays=Max(1,RoundToInt(L/(faceCourt?3.75f:wing<-12?4.12f:3.72f)));
            float bay=L/bays;
            void Panel(float x,float w,float y,float h,float depth,int tone,int material,float glow=0){
                if(w<.001f||h<.001f)return;
                V q=a+t*x+n*depth;
                masonry.Elevation(P(q,y),P(q+t*w,y),h,tone,material,glow);
            }
            void Bar(float x,float w,float y,float h,float depth,float thick,int tone,int material){
                V q=a+t*x+n*depth;
                masonry.Box(q.x,y,q.y,w,h,thick,tone,material,0,angle);
            }
            void Surround(float x,float z,float w,float h,bool door,bool warm){
                const float reveal=.24f;
                V u=a+t*x,v=u+t*w,d=n*reveal;
                // The window sits behind the plane of the masonry. Lintel,
                // sill and both jambs have the correct inward-facing normals.
                var A=P(u,z);var B=P(v,z);var C=P(v,z+h);var D=P(u,z+h);
                Vector3 off=P(d,0);
                masonry.Triangle(A,A-off,D-off,0x795b49,Stone);masonry.Triangle(A,D-off,D,0x795b49,Stone);
                masonry.Triangle(B,C,C-off,0x775b4c,Stone);masonry.Triangle(B,C-off,B-off,0x775b4c,Stone);
                masonry.Triangle(A,B,B-off,0x807467,Stone);masonry.Triangle(A,B-off,A-off,0x807467,Stone);
                masonry.Triangle(D,D-off,C-off,0x72594c,Stone);masonry.Triangle(D,C-off,C,0x72594c,Stone);
                Panel(x,w,z,h,-reveal,warm?0xccaf89:0x303a3e,Metal);
                Panel(x+.058f,w-.116f,z+.067f,h-.134f,-reveal+.018f,warm?0xf9c286:0x526e79,
                    Window,warm?.83f:.082f);
                Panel(x+w*.48f,.068f,z+.055f,h-.111f,-reveal+.041f,bronzeAnodized,Metal);
                Panel(x+.047f,w-.094f,z+h*(door?.64f:.77f),.053f,-reveal+.046f,0x819191,Metal);
                if(door){
                    Panel(x+.12f,w-.24f,z+.126f,.53f,-reveal+.024f,0x665b52,Metal);
                    Bar(x+w*.5f,w+.12f,z-.068f,.134f,-.011f,.57f,0xa59582,Stone);
                    Bar(x+w*.5f-.102f,.035f,z+1.12f,.29f,-reveal+.082f,.063f,0xc0ad8e,Metal);
                    Bar(x+w*.5f+.09f,.035f,z+1.12f,.29f,-reveal+.082f,.063f,0xc0ad8e,Metal);
                }else{
                    Bar(x+w*.5f,w+.137f,z-.071f,.098f,.033f,.277f,sillWarm,Stone);
                    if(warm)Panel(x+w*.77f,w*.151f,z+.095f,h*.52f,-reveal+.024f,0xd3be9e,Wood);
                }
            }

            Bar(L/2,L,slab+.131f,.19f,.032f,.13f,0x687571,Metal);
            Panel(0,L,slab-.33f,.175f,.016f,0x766c60,Metal);
            for(int j=0;j<bays;j++){
                float s=j*bay,end=(j+1)*bay;
                V loc=a+t*(s+bay*.5f);
                float y=Grade(loc.x,loc.y);
                int tone=j%6==4?w0+0x040201:w0;
                float baseLevel=40f;
                var bands=new (float y,float h,float w,bool door,bool warm)[3];
                float foyer=Min(y+.10f,slab-3.59f);
                bool doorway=faceCourt&&(j==bays/2||bays>=5&&j==bays/2-1);
                // Emphasis on fewer tall light openings and the paired door
                // recess. A southern plinth step omits fake windows below grade.
                bands[0]=(doorway?foyer:45.47f,doorway?2.45f:1.04f,doorway?.86f:.56f,
                          doorway,doorway);
                bands[1]=(j%5==1?47.91f:47.71f,faceCourt?1.02f:1.44f,
                          j%4==0?.58f:.64f,false,j%5==1&&faceCourt);
                bands[2]=(50.96f,facing>.6f?1.38f:1.58f,j%5==2?.59f:.65f,false,j%6==3);
                foreach(var pane in bands){
                    if(bay<1.6f||pane.y<baseLevel+.078f||pane.y+pane.h>slab-.38f||pane.y<y+(pane.door?-.12f:.52f))continue;
                    float w=bay*pane.w,left=s+(bay-w)*.5f;
                    Panel(s,bay,baseLevel,pane.y-baseLevel,0,tone,Brick);
                    Panel(s,left-s,pane.y,pane.h,0,tone,Brick);
                    Panel(left+w,end-left-w,pane.y,pane.h,0,tone,Brick);
                    Surround(left,pane.y,w,pane.h,pane.door,pane.warm);
                    baseLevel=pane.y+pane.h;
                }
                Panel(s,bay,baseLevel,slab-baseLevel,0,tone,Brick);
                // Grade-following precast foundation, with section shadows.
                V p=a+t*s+n*.027f,q=a+t*end+n*.027f;
                float pY=Grade(p.x,p.y),qY=Grade(q.x,q.y);
                masonry.Triangle(P(p,pY-.19f),P(q,qY-.19f),P(q,qY+.42f),mortarStone,Stone);
                masonry.Triangle(P(q,qY+.42f),P(p,pY+.42f),P(p,pY-.19f),mortarStone,Stone);
                if(j%4==0&&L>8){
                    V pipe=loc+t*(bay*.46f)+n*.058f;
                    masonry.Rod(P(pipe,y+.53f),P(pipe,slab-.31f),.041f,0x646a61,0,6);
                }
            }
            if(faceCourt){
                V door=a+t*(bays/2+.5f)*bay;
                float ground=Grade(door.x,door.y);
                float w=Min(8.7f,L-.88f);
                V awning=door+n*.89f;
                masonry.Box(awning.x,ground+3.26f,awning.y,w,.19f,1.91f,patinaZinc,Metal,0,angle);
                masonry.Box(awning.x,ground+3.115f,awning.y,w-.10f,.085f,1.83f,0x988771,Wood,0,angle);
                V gutter=door+n*1.86f;
                masonry.Box(gutter.x,ground+3.24f,gutter.y,w+.024f,.21f,.133f,0x526569,Metal,0,angle);
                foreach(float u in new[]{-.416f,-.21f,.0f,.21f,.416f}){
                    V p=awning+t*w*u;
                    masonry.Box(p.x,ground+3.375f,p.y,.055f,.065f,1.87f,0x889896,Metal,0,angle);
                    V lamp=door+t*w*u+n*.69f;
                    masonry.Box(lamp.x,ground+3.048f,lamp.y,.35f,.036f,.23f,0xf5c58b,0,1.19f,angle);
                }
                foreach(int side in new[]{-1,1}){
                    V end=door+t*(w*.464f*side),brace=end+n*1.92f;
                    masonry.Rod(P(end+n*.082f,ground+2.66f),P(brace,ground+3.14f),.094f,0x474d4d,0,8);
                    masonry.Rod(P(end+n*.104f,ground+2.63f),P(end+n*.104f,ground+3.23f),.116f,bronzeAnodized,0,7);
                }
                Dab(door+n*1.7f,5.25f,1,.76f);
            }
        }

        // A deep, seven-sided clerestory with three height steps and a split
        // zinc roof. Plan stays within the surveyed shell but unlike the
        // real building the upper volume is angular, lower and asymmetrical.
        var envelope=new (float u,float v)[]{
            (-10.9f,2.4f),(-10.9f,15.2f),(-6.51f,24.3f),(2.8f,30.2f),
            (16.4f,29.3f),(17.65f,6.35f),(11.3f,2.4f)
        };
        float Cap(float u,float v)=>58.48f+Min(v,15.2f)*.077f-u*.052f-Max(0,v-15.2f)*.103f;
        const float ridge=60.356f;
        V saddle=new(3.2f,15.2f);
        float Skin(float u,float v){
            V p=new(u,v);
            for(int i=0;i<envelope.Length;i++){
                var a=envelope[i];var b=envelope[(i+1)%envelope.Length];
                V edge=new V(a.u,a.v)-saddle,next=new V(b.u,b.v)-saddle,l=p-saddle;
                float det=edge.x*next.y-edge.y*next.x;
                float w=(l.x*next.y-l.y*next.x)/det,r=(edge.x*l.y-edge.y*l.x)/det;
                if(w>=-.0005f&&r>=-.0005f&&w+r<=1.0005f)
                    return (1-w-r)*ridge+w*Cap(a.u,a.v)+r*Cap(b.u,b.v);
            }
            return 0;
        }
        for(int i=0;i<envelope.Length;i++){
            var (u,v)=envelope[i];var (d,e)=envelope[(i+1)%envelope.Length];
            V a=Court(u,v),b=Court(d,e),t=(b-a).normalized,n=-Right(t);
            float top=Cap(u,v),next=Cap(d,e),L=D(a,b),angle=-Atan2(t.y,t.x)*Rad2Deg;
            void Wall(float l,float r,float low,float high,int color,int kind){
                V p=a+t*l,q=a+t*r;
                var d0=P(p,low);var d1=P(q,low);
                upper.Triangle(d0,d1,P(q,high),color,kind);upper.Triangle(d0,P(q,high),P(p,high),color,kind);
            }
            const float bottom=54.177f,glassBase=56.62f,glassTop=57.44f;
            int slots=i==1||i==2?3:i==4?8:Max(2,RoundToInt(L/2.29f));
            float bay=L/slots;
            for(int j=0;j<slots;j++){
                float start=j*bay,end=(j+1)*bay,mid=(start+end)*.5f;
                bool blank=i==4&&j%3==2||i==0&&j==0;
                float w=blank?0:Min(bay*.58f,1.62f);
                Wall(start,end,bottom,glassBase,pearlRender,Stone);
                Wall(start,mid-w/2,glassBase,glassTop,pearlRender,Stone);
                Wall(mid+w/2,end,glassBase,glassTop,pearlRender,Stone);
                if(w>.02f){
                    V u0=a+t*(mid-w/2),u1=u0+t*w,back=-n*.272f;
                    V p=u0+back;
                    void Return(V front,V behind,bool left){
                        var h=glassBase;var H=glassTop;
                        var A=P(front,h);var B=P(behind,h);var C=P(behind,H);var D=P(front,H);
                        if(left){upper.Triangle(A,B,C,sillWarm,Stone);upper.Triangle(A,C,D,sillWarm,Stone);}
                        else{upper.Triangle(A,C,B,sillWarm,Stone);upper.Triangle(A,D,C,sillWarm,Stone);}
                    }
                    Return(u0,p,true);Return(u1,u1+back,false);
                    upper.Triangle(P(u0,glassTop),P(p,glassTop),P(u1+back,glassTop),0xa49982,Stone);
                    upper.Triangle(P(u0,glassTop),P(u1+back,glassTop),P(u1,glassTop),0xa49982,Stone);
                    upper.Elevation(P(p,glassBase),P(p+t*w,glassBase),glassTop-glassBase,
                        j%3==1?0xebc99b:0x52757b,Window,j%3==1?.68f:.067f);
                    for(int k=-1;k<=1;k++){
                        V q=a+t*(mid+k*w*.35f)-n*.108f;
                        upper.Box(q.x,(glassBase+glassTop)/2,q.y,.047f,glassTop-glassBase+.061f,.255f,0x586967,Metal,0,angle);
                    }
                    V q0=a+t*mid+n*.013f;
                    upper.Box(q0.x,glassBase-.049f,q0.y,w+.191f,.098f,.29f,0xaab3ad,Stone,0,angle);
                }
            }
            upper.Triangle(P(a,glassTop),P(b,glassTop),P(b,next),pearlRender,Stone);
            upper.Triangle(P(a,glassTop),P(b,next),P(a,top),pearlRender,Stone);
            upper.Rod(P(a+n*.027f,top),P(b+n*.027f,next),.102f,0x677c79,0,6);
            upper.Triangle(P(a,top),P(b,next),P(Court(saddle.x,saddle.y),ridge),0x526766,Roof);
        }
        // Light-receiving metal flashing/standing seams at visible scale.
        for(int j=0;j<=15;j++){
            float u=-9.2f+j*1.68f;
            for(int k=0;k<8;k++){
                float s=Lerp(4.1f,14.01f,k/8f),t=Lerp(4.1f,14.01f,(k+1)/8f);
                float y=Skin(u,s),h=Skin(u,t);
                if(y<55||h<55)continue;
                upper.Rod(P(Court(u,s),y+.041f),P(Court(u,t),h+.041f),.037f,0x80918b,0,5);
            }
        }
        // An offset, open stair lantern splits into tapered fins above the
        // roof; asymmetrical spacing reads as design, not another cube tower.
        const float lanternAngle=23.668f;
        V core=Court(-.95f,17.4f);
        upper.Box(core.x,58.81f,core.y,6.27f,.43f,4.35f,0x777d70,Stone,0,lanternAngle);
        upper.Box(core.x,61.97f,core.y,3.98f,6.51f,2.73f,0x607e81,Window,.28f,lanternAngle);
        foreach(var blade in new[]{(-2.87f,64.45f),(2.15f,66.03f),(3.1f,65.45f)}){
            V p=core+blade.Item1*courtU;
            upper.Box(p.x,(blade.Item2+58.85f)*.5f,p.y,.46f,blade.Item2-58.85f,4.32f,
                      pearlRender,Stone,0,lanternAngle,.77f);
            upper.Box(p.x,blade.Item2+.05f,p.y,.40f,.098f,3.31f,sillWarm,Metal,0,lanternAngle);
        }
        for(int i=-5;i<=5;i++){
            V p=core+courtU*(i*.354f);
            upper.Box(p.x,62.01f,p.y,.043f,6.65f,2.801f,0x4d615d,Metal,0,lanternAngle);
        }
        for(int k=0;k<4;k++)
            upper.Box(core.x,59.42f+k*1.614f,core.y,4.13f,.084f,2.835f,0x849890,Metal,0,lanternAngle);
        V pitched=core+courtW*.12f;
        upper.Box(pitched.x,65.385f,pitched.y,4.65f,.157f,3.27f,patinaZinc,Roof,0,lanternAngle);
        // Distinct rooftop plant details, low and within the footprint.
        foreach(var q in new[]{(-24.6f,7.88f,1.69f),(12.47f,39.4f,1.57f),(13.1f,46.24f,1.29f)}){
            V p=Court(q.Item1,q.Item2);
            upper.Box(p.x,slab+.278f,p.y,q.Item3,.56f,1.08f,0x7d8b83,Metal,0,lanternAngle);
            upper.Box(p.x,slab+.622f,p.y,q.Item3+.19f,.167f,1.22f,0x4e6766,Roof,0,lanternAngle);
            for(int k=-3;k<=3;k++){
                V a=p+courtU*(k*.173f)+courtW*.553f;
                upper.Box(a.x,slab+.55f,a.y,.041f,.335f,.062f,0x67716c,Metal,0,lanternAngle);
            }
        }
        // Narrow service walk, drainage ribs and the low panel rake scale
        // down on camera instead of reading as another tall rooftop block.
        foreach(var v in new[]{2.1f,11.8f}){
            V a=Court(-29.9f,v),d=Court(-12.2f,v);
            upper.Rod(P(a,slab+.04f),P(d,slab+.04f),.048f,0x82918b,0,6);
        }
        for(int i=0;i<8;i++){
            V p=Court(-29.05f+1.53f*i,4.55f);
            upper.Box(p.x,slab+.051f,p.y,1.49f,.096f,.89f,0x90938a,Stone,0,lanternAngle);
        }
        for(int r=0;r<3;r++)for(int k=0;k<4;k++){
            float u=8.5f+k*2.15f,v=35.1f+r*2.48f;
            V a=Court(u,v),d=Court(u+2.01f,v),l=Court(u,v+1.69f),h=Court(u+2.01f,v+1.69f);
            upper.Triangle(P(a,slab+.325f),P(l,slab+.148f),P(h,slab+.148f),0x466165,Metal);
            upper.Triangle(P(a,slab+.325f),P(h,slab+.148f),P(d,slab+.325f),0x466165,Metal);
            upper.Rod(P(a,slab+.325f),P(d,slab+.325f),.033f,0x929c97,0,5);
            upper.Rod(P(l,slab+.148f),P(h,slab+.148f),.027f,0x8c9994,0,5);
            for(int j=1;j<=3;j++){
                V a0=V.Lerp(a,d,j*.25f),a1=V.Lerp(l,h,j*.25f);
                upper.Rod(P(a0,slab+.329f),P(a1,slab+.155f),.012f,0x758785,0,5);
            }
        }
        masonry.Finish("Okružní • dvůr • průčelí, ostění a vstup");
        upper.Finish("Okružní • dvůr • zalomená střecha a lucerna");
        Debug.Log($"OKRUZNI landmark surface vertices {masonry.VertexCount}+{upper.VertexCount}.");
    }

    void OkruzniStreets(){
        if(!okruzniBlock)return;
        var state=Random.state;
        try{
            Random.InitState(758381);
            OkruzniRoadFinish();
            OkruzniCourtFinish();
            OkruzniGarden();
            OkruzniPeople();
        }finally{Random.state=state;}
    }

    void OkruzniRoadFinish(){
        var axis=okruzni.axis;
        V Edge(int i)=>Right((axis[Min(i+1,axis.Length-1)]-axis[Max(0,i-1)]).normalized);
        // Three surveyed lanes; two in the forward direction. No fictional
        // crossing. Use the same triangulated surface and cap paint off road.
        float station=0;
        var line=new Forms();
        for(int i=1;i<axis.Length;i++){
            V a=axis[i-1],b=axis[i];
            float l=D(a,b);
            int k=CeilToInt(l/1.34f);
            for(int j=0;j<k;j++){
                float f=(float)j/k,t=(j+1f)/k,s=station+l*(j+.5f)/k;
                V q=V.Lerp(a,b,f),u=V.Lerp(a,b,t),v=V.Lerp(Edge(i-1),Edge(i),f),w=V.Lerp(Edge(i-1),Edge(i),t);
                if(q.x<771.4f||u.x>914.4f)continue;
                foreach(float d in new[]{-4.25f,-1.575f,1.575f,4.25f}){
                    if(d==1.575f&&Repeat(s+2,9f)>3.31f||d==-1.575f&&Repeat(s+2,13f)>6.53f)continue;
                    V p=q+v*d,r=u+w*d;
                    if(Surface((p+r)*.5f)!=137)continue;
                    V h=v*(Abs(d)<2?.078f:.057f),g=w*(Abs(d)<2?.078f:.057f);
                    line.Triangle(Ground(p+h,.134f),Ground(p-h,.134f),Ground(r-g,.134f),0x99978c,Paint);
                    line.Triangle(Ground(r-g,.134f),Ground(r+g,.134f),Ground(p+h,.134f),0x99978c,Paint);
                }
            }
            station+=l;
        }
        line.Finish("Okružní • vlastní profil značení",null,false,false);
    }

    void OkruzniCourtFinish(){
        var finish=new Forms();
        // Sawn border stones follow authored bands in the mapped pedestrian
        // area; sample both ends and the border instead of paving the grass.
        for(int k=0;k<10;k++)for(int j=0;j<20;j++){
            float u=-19.68f+1.37f*j,v=37.95f+1.69f*k;
            if(k%2==1&&(j<3||j>17))continue;
            V a=Court(u,v),b=Court(u+1.348f,v);
            V q=V.Lerp(a,b,.5f);
            if(Surface(a)!=54||Surface(b)!=54||Surface(q)!=54||
               Surface(q+courtW*.307f)!=54||Surface(q-courtW*.307f)!=54||Solid(q,.31f))continue;
            V n=courtW*(k%3==0?.045f:.026f);
            int colour=k%3==0?0xa29380:0xa69b8a;
            finish.Triangle(P(a+n,.126f),P(a-n,.126f),P(b-n,.126f),colour,Stone);
            finish.Triangle(P(b-n,.126f),P(b+n,.126f),P(a+n,.126f),colour,Stone);
        }
        Stripe(new V(814.64f,987.73f),new V(823.77f,983.92f),.075f,0x8b7b68,.148f,.016f);
        Stripe(new V(828.98f,996.19f),new V(838.16f,992.43f),.087f,0xa19386,.151f,.018f);
        // Surveyed objects only. Signage is intentionally brand-free.
        foreach(V p in okruzni.lamps)if(!Solid(p,.39f)&&Surface(p)!=137)
            Lamp(p.x,p.y);
        foreach(V p in okruzni.bins)if(!Solid(p,.37f)&&Surface(p)!=137){
            finish.Rod(P(p,.13f),P(p,.58f),.201f,0x455754,0,9,.85f);
            finish.Rod(P(p,.61f),P(p,.714f),.214f,0x657871,0,9,.89f);
            finish.Rod(P(p,.719f),P(p,.725f),.137f,0x302f2b,0,9);
            RoundBase(p,.21f);
        }
        foreach(V p in okruzni.racks)if(!Solid(p,.39f)&&Surface(p)!=137){
            for(int j=-1;j<=1;j++){
                V a=p+courtU*j*.43f,b=a+courtW*.552f;
                finish.Rod(P(a,.1f),P(a,.699f),.043f,bronzeAnodized,0,7);
                finish.Rod(P(b,.11f),P(b,.699f),.043f,bronzeAnodized,0,7);
                finish.Rod(P(a,.699f),P(b,.699f),.043f,bronzeAnodized,0,7);
            }
            Block(p.x+courtW.x*.276f,p.y+courtW.y*.276f,.86f,.68f);
        }
        var wall=okruzni.wall;
        for(int i=1;i<wall.Length;i++){
            V a=wall[i-1],b=wall[i],t=(b-a).normalized,n=Right(t);
            float len=D(a,b);
            int splits=CeilToInt(len/1.72f);
            for(int j=0;j<splits;j++){
                V r=V.Lerp(a,b,(float)j/splits),q=V.Lerp(a,b,(j+1f)/splits),p=(r+q)*.5f;
                // A few centimetres behind the mapped crown line, no
                // intrusion into the paved path at the short stair.
                const float width=.327f;
                finish.Box(p.x,.302f,p.y,width,.89f,len/splits-.016f,
                    j%4==1?0x9b9790:0xa8a295,Stone,0,Angle(t));
                finish.Box(p.x,.784f,p.y,.466f,.067f,len/splits+.006f,0xb7afa3,Stone,0,Angle(t));
                parcels.Add(new V[]{r-.19f*n,r+.19f*n,q+.19f*n,q-.19f*n});
            }
        }
        finish.Drape(Grade);finish.Finish("Okružní • lampy, stojany, opěrná zeď");
        OkruzniCourtPitch();
    }

    const int PitchColumns=24,PitchRows=15,PitchSubdivision=3;
    const float PitchLift=.187f,PitchEdgeBottom=-.096f,PitchStripeWidth=.082f;

    static void OkruzniPitchSurface(Forms g,V[] poly){
        V a=poly[0],b=poly[1],c=poly[2],d=poly[3];
        int columns=PitchColumns*PitchSubdivision,rows=PitchRows*PitchSubdivision;
        float lineHalf=PitchStripeWidth/(D(a,b)+D(d,c));
        float west=.5f-lineHalf,east=.5f+lineHalf;
        var marks=new float[columns+3];
        for(int i=0,k=0;i<=columns;i++){
            if(i==columns/2)marks[k++]=west;
            marks[k++]=(float)i/columns;
            if(i==columns/2)marks[k++]=east;
        }

        // Separate the 24 x 15 paint bands from their terrain tessellation.
        // Match all shared edges, including the line itself. A few nearly
        // horizontal chords across the bare DMR let pieces of the older
        // terrain mesh show through even though every corner cleared it.
        V At(float u,float v)=>V.Lerp(V.Lerp(a,b,u),V.Lerp(d,c,u),v);
        void Edge(V p,V q){
            // Short buried trim seals the entire visible apron edge, so the
            // finish does not expose a gap from a low camera under the fence.
            g.Triangle(P(p,PitchLift),P(p,PitchEdgeBottom),P(q,PitchEdgeBottom),0x876651,Stone);
            g.Triangle(P(p,PitchLift),P(q,PitchEdgeBottom),P(q,PitchLift),0x876651,Stone);
        }
        for(int i=1;i<marks.Length;i++){
            float u=marks[i-1],v=marks[i];
            int column=FloorToInt((u+v)*.5f*PitchColumns);
            bool line=u>=west&&v<=east;
            for(int j=0;j<rows;j++){
                int row=j/PitchSubdivision;
                float lo=(float)j/rows,hi=(j+1f)/rows;
                V A=At(u,lo),B=At(v,lo),C=At(v,hi),D=At(u,hi);
                bool apron=row==0||row==PitchRows-1||column==0||column==PitchColumns-1;
                int color=line?0xb8b8a4:apron?0x9a7260:((row+column)%7==1?0x718365:0x768765);
                int material=line?Paint:apron?Stone:Grass;
                g.Triangle(P(A,PitchLift),P(B,PitchLift),P(C,PitchLift),color,material);
                g.Triangle(P(A,PitchLift),P(C,PitchLift),P(D,PitchLift),color,material);
                if(j==0)Edge(A,B);
                if(j==rows-1)Edge(C,D);
                if(i==1)Edge(D,A);
                if(i==marks.Length-1)Edge(B,C);
            }
        }
    }

    void OkruzniCourtPitch(){
        var g=new Forms();
        var poly=okruzni.field;
        OkruzniPitchSurface(g,poly);
        for(int i=0;i<4;i++){
            V p=poly[i],q=poly[(i+1)%4],t=(q-p).normalized,n=Right(t);
            float span=D(p,q),height=i%2==0?2.1f:2.81f;
            int count=CeilToInt(span/3.15f);
            // Galvanised open fences, with thin exterior contact footprints.
            for(int j=0;j<count;j++){
                V u=V.Lerp(p,q,(float)j/count),v=V.Lerp(p,q,(j+1f)/count);
                g.Rod(P(u,.132f),P(u,height+.055f),.047f,0x4d625a,0,7,.89f);
                g.Rod(P(u,.25f),P(v,.25f),.025f,0x667568,0,6);
                g.Rod(P(u,height),P(v,height),.03f,0x52665d,0,7);
                for(int s=1;s<9;s++){
                    V x=V.Lerp(u,v,s*.1f),y=V.Lerp(u,v,(s+1)*.1f);
                    g.Rod(P(x,.25f),P(y,height),.011f,0x68766b,0,5);
                }
                parcels.Add(new V[]{u-.071f*n,u+.071f*n,v+.071f*n,v-.071f*n});
            }
        }
        g.Drape(Grade);g.Finish("Okružní • hřiště pod dvorem, plot a lem");
    }

    void OkruzniGarden(){
        var bed=new Forms();
        // Lower mixed foliage at the sunlit edges, never between the queue
        // and existing benches. Beds are an authored interpretation.
        var spots=new (V p,float len,float depth)[]{
            (new(808.6f,978.1f),2.14f,1.61f),(new(818.3f,990.6f),2.85f,1.81f),
            (new(825.91f,987.0f),2.43f,.98f),(new(838.01f,999.5f),3.21f,1.8f),
            (new(848.6f,1005.9f),2.43f,1.21f),(new(857.28f,998.05f),3.37f,1.61f),
            (new(873.6f,972.6f),4.6f,1.38f),(new(853.4f,938.35f),4.6f,1.87f),
            (new(839.1f,934.37f),2.94f,1.54f),(new(875.8f,1003.7f),3.1f,1.96f)
        };
        foreach(var (p,l,w) in spots)
        for(int n=0;n<40;n++){
            float a=n*2.399963f,r=Sqrt((n+.5f)/40f);
            V q=p+courtU*(Cos(a)*r*l)+courtW*(Sin(a)*r*w);
            if(Surface(q)!=27||Surface(q+courtU*.39f)!=27||Surface(q-courtU*.39f)!=27
                ||Surface(q+courtW*.43f)!=27||Surface(q-courtW*.43f)!=27||Solid(q,.46f))continue;
            bool seed=n%8==6;
            for(int j=0;j<(seed?13:7);j++){
                float t=j*2.2981f+a;
                V normal=new(Cos(t),Sin(t));
                V side=Right(normal)*(seed?.076f:.037f);
                float h=.16f+R(.035f,seed?.73f:.31f),flare=R(.093f,.236f);
                V u=q+(R(.018f,.099f)*normal),v=u+normal*(flare+.044f);
                int tone=j%4==0?0x858862:j%4==1?0x626e53:j%4==2?0x777a58:0x466343;
                bed.Facet(P(u+side*.37f,.1f),P(u-side*.37f,.1f),P(v-side,.12f+h*.67f),P(v+side,.12f+h*.67f),tone);
                bed.Triangle(P(v+side,.12f+h*.67f),P(v-side,.12f+h*.67f),P(v+normal*flare,h+.09f),tone,Leaf);
                if(seed&&j%5==0)bed.Orb(v.x,h+.057f,v.y,.059f,.036f,.069f,0xb8a075,Leaf,0,5,3,.04f);
            }
        }
        bed.Drape(Grade);bed.Finish("Okružní • traviny a keřové lemy dvora",null,false,false);
    }

    static readonly V[] okruzniPeopleRoute={
        new(815.36f,986.13f),new(816.16f,985.81f),new(836.66f,976.82f),
        new(849.22f,971.35f),new(858.18f,991.08f),new(857.46f,991.40f),
        new(845.44f,996.89f),new(836.66f,976.82f),new(831.95f,979.02f),
        new(816.16f,985.81f),new(815.36f,986.13f)
    };
    void OkruzniPeople(){
        var route=okruzniPeopleRoute;
        float length=0;
        for(int i=1;i<route.Length;i++){
            float l=D(route[i],route[i-1]);length+=l;int steps=CeilToInt(l/.30f);
            for(int j=0;j<=steps;j++){
                V p=V.Lerp(route[i-1],route[i],(float)j/steps);
                if(Solid(p,.39f)||Surface(p)!=54){Debug.Log($"OKRUZNI walkers: route omitted {p}.");return;}
            }
        }
        for(int i=0;i<2;i++){
            var walker=new Agent{travel=length*(i+.22f)/2,route=route,length=length,person=true,rate=1.09f+.16f*i};
            walker.Place();crowd.Add(walker);
        }
    }
}
