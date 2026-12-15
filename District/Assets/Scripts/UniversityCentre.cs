using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
using W=UnityEngine.Vector3;

sealed partial class Forms {
    // OSM 40671400, Univerzitní centrum. Keep the centre's clipped collision /
    // simulation parcel; only replace its appearance and complete its skyline.
    public static bool InstallUniversity(V[] ring,float top,float floor){
        if(ring.Length!=42||Abs(top-25.7f)>.05f||
           !At(2,497.02f,-168.71f)||!At(4,431.05f,-176f)||!At(12,428.14f,-168.55f)||
           !At(17,426.94f,-165.96f)||!At(25,463.50f,-151.73f)||!At(32,496.79f,-163.41f))return false;
        bool At(int index,float x,float z)=>(ring[index]-new V(x,z)).sqrMagnitude<.0025f;
        var root=new GameObject("Zlín / město / 40671400");
        var group=root.AddComponent<LODGroup>();
        Renderer Layer(bool close){
            var shell=new UniversityShell(floor-1.6f,close);
            return shell.mesh.Finish(close?"Univerzitní centrum / Near":"Univerzitní centrum / Far",root.transform)
                .GetComponent<MeshRenderer>();
        }
        group.fadeMode=LODFadeMode.None;
        group.SetLODs(new[]{new LOD(.82f,new[]{Layer(true)}),new LOD(0,new[]{Layer(false)})});
        group.RecalculateBounds();
        return true;
    }

    sealed class UniversityShell {
        public readonly Forms mesh=new();
        readonly float skirt;
        readonly bool close;
        const int Ceramic=0xb3a99e,Joint=0x938e88,Steel=0xbdc8cf,Frame=0x374853,White=0xe6e5df;
        const float End=34.88f,Core=31.96f,Inner=2.65f,Deck=22.3f,Cap=25.7f;
        static readonly V Origin=new(462,-167.34f),East=new(.999335f,.03646f),North=new(-East.y,East.x);
        static V Plan(float u,float v)=>Origin+East*u+North*v;
        static W Point(V p,float y)=>new(p.x,y,p.y);
        static W P(float u,float v,float y)=>Point(Plan(u,v),y);
        static V Left(V d)=>new(-d.y,d.x);
        static readonly int[] Glass={0x415564,0x354956,0x415663,0x475f69,0x3c505e,0x50636c,0x374d57};

        public UniversityShell(float baseY,bool detail){
            skirt=baseY;close=detail;
            Wing(1);Wing(-1);
            Stair(-1);Stair(1);
            Rooflight();
            if(close)ServiceDeck();
            Entry();
        }
        // Surveyed u/v centreline offsets; the two elevations are deliberately
        // NOT mirrored. South continues beyond the cut of the playable tile.
        static readonly V[] Rectorate={
            new(-End,2.77f),new(-30.07f,6.16f),new(-26.54f,8.20f),new(-17.36f,11.97f),
            new(-12.6f,13.39f),new(-7.71f,14.25f),new(-2.57f,14.64f),new(2.47f,14.64f),
            new(7.16f,14.38f),new(12.06f,13.61f),new(16.59f,12.33f),new(25.91f,8.24f),
            new(31.5f,5.01f),new(End,2.76f)};
        static readonly V[] Library={
            new(-End,2.8f),new(-32.08f,6.65f),new(-28.74f,10.15f),new(-25.02f,13.24f),
            new(-20.98f,15.91f),new(-16.66f,18.07f),new(-12.12f,19.74f),new(-7.42f,20.89f),
            new(-2.61f,21.44f),new(2.22f,21.33f),new(7.04f,20.87f),new(11.76f,19.8f),
            new(16.25f,17.98f),new(20.5f,15.66f),new(24.47f,12.92f),new(28.14f,9.75f),
            new(End,2.8f)};
        static float Depth(float u,int side){
            V[] pts=side>0?Rectorate:Library;
            int k=1;
            while(k<pts.Length-1&&u>pts[k].x)k++;
            V a=pts[k-1],b=pts[k],prev=pts[Max(0,k-2)],next=pts[Min(pts.Length-1,k+1)];
            float w=b.x-a.x,t=Clamp01((u-a.x)/w);
            float ma=w*(b.y-prev.y)/(b.x-prev.x),mb=w*(next.y-a.y)/(next.x-a.x);
            return Lerp(a.y,b.y,t*t*(3-2*t))+t*(1-t)*((1-t)*ma-t*mb);
        }
        void Quad(W a,W b,W c,W d,int shade,int material=Metal)=>mesh.Face(a,b,c,d,shade,material,0);
        void Wall(V a,V b,float lo,float hi,int shade,int material=Metal,float glow=0)=>
            mesh.Elevation(Point(a,lo),Point(b,lo),hi-lo,shade,material,glow);
        void Lid(V a,V b,V c,V d,float y,int shade,int material=Metal)=>
            Quad(Point(a,y),Point(b,y),Point(c,y),Point(d,y),shade,material);
        // Keep the vertex chain of the deck identical to its outer elevation.
        void Wing(int side){
            bool north=side>0;
            float top=north?Deck:Cap,trim=north?25.6f:27.5f;
            int wings=close?8:4,middle=close?40:20;
            float Station(int i){
                if(i<wings)return Lerp(-End,-trim,(float)i/wings);
                if(i<=wings+middle)return Lerp(-trim,trim,(float)(i-wings)/middle);
                return Lerp(trim,End,(float)(i-middle-wings)/wings);
            }
            V Edge(float s)=>Plan(s*side,side*Depth(s*side,side));
            for(int i=0;i<2*wings+middle;i++){
                float s=Station(i),t=Station(i+1);
                V a=Edge(s),b=Edge(t),nearA=Plan(side*s,side*Inner),nearB=Plan(side*t,side*Inner);
                float bevel=side*.09f;
                V ra=a-North*bevel,rb=b-North*bevel;
                int roof=north?0x838484:0xbdb7a9;
                Lid(nearA,ra,rb,nearB,top-.49f,roof,Roof);
                Wall(rb,ra,top-.49f,top,Joint);
                Lid(ra,a,b,rb,top,Frame);
                Wall(a,b,top-.18f,top,Frame);
                if(i<wings||i>=middle+wings){
                    Wall(a,b,skirt,top-.18f,Ceramic,Stone);
                    if(close){
                        V shift=North*(.022f*side);
                        for(float y=6.55f;y<top-.25f;y+=1.46f)Wall(a+shift,b+shift,y,y+.018f,0xa0988f);
                        Wall(a+shift,LerpV(a,b,.018f)+shift,5.6f,top-.18f,0xa69e95);
                    }
                }else{
                    Windows(a,b,north,i-wings);
                    if(i==wings||i==middle+wings-1){
                        V e=i==wings?a:b,inner=e-North*(side*.46f);
                        Wall(i==wings?inner:e,i==wings?e:inner,skirt,top-.18f,Joint);
                    }
                }
            }
            foreach(int sign in new[]{-1,1}){
                V inner=Plan(side*sign*Core,side*Inner),tip=Plan(side*sign*End,side*Inner),outer=Edge(sign*End);
                // Re-entrant slot between the limestone blades, not a solid end wall.
                Wall(sign>0?outer:tip,sign>0?tip:outer,skirt,top,Joint);
                Wall(sign>0?tip:inner,sign>0?inner:tip,skirt,top,0x9c948b,Stone);
                V flank=Plan(side*sign*Core,side*1.36f);
                Wall(sign>0?inner:flank,sign>0?flank:inner,skirt,top,0x535e5f);
            }
            if(north)Medallion(Edge(-31.1f),Edge(-28.1f));
        }
        static V LerpV(V a,V b,float t)=>a+t*(b-a);
        void Windows(V a,V b,bool north,int i){
            V d=(b-a).normalized,n=Left(d),inset=North*(north?.32f:-.22f);
            V l=a-inset,r=b-inset;
            float top=north?Deck:Cap;
            Wall(l,r,skirt,5.79f,0x5c6366,Stone);
            Wall(l,r,5.79f,9.61f,0x233440,Window,.05f);
            if(close){
                Wall(l+n*.062f,l+d*.072f+n*.062f,5.79f,9.61f,0x657785);
                Wall(l+n*.035f,r+n*.035f,8.58f,8.65f,Frame);
            }
            Lid(l,r,b,a,9.61f,Frame);
            for(int k=0;k<(north?3:4);k++){
                float bottom=9.61f+3.83f*k;
                int ix=(i*17+k*5+i*k*2)%Glass.Length;
                Wall(a,b,bottom,bottom+.93f,Ceramic,Stone);
                Lid(l,a,b,r,bottom+.93f,0x918e85);
                Wall(l,r,bottom+.93f,bottom+3.83f,Glass[ix],Window,ix==3?.26f:.055f);
                Lid(l,r,b,a,bottom+3.83f,Frame);
                if(close){
                    V front=n*.038f;
                    Wall(l+front,r+front,bottom+3.1f,bottom+3.17f,Frame);
                    Wall(l+front*1.6f,l+front*1.6f+d*.089f,bottom+.93f,bottom+3.83f,0x81949e);
                    if(ix==1||ix==6)
                        Wall(l+front*.5f,r+front*.5f,bottom+(ix==1?2.36f:1.48f),bottom+3.8f,0x718189);
                }
                if(north&&close){
                    // Two faces of the vertical external glass fin with silver nose.
                    V nose=a+n*.25f;
                    Wall(l,nose,bottom+.09f,bottom+3.7f,0x647e8e);
                    Wall(nose,l,bottom+.09f,bottom+3.7f,0x526978);
                    Wall(nose,nose+d*.058f,bottom+.09f,bottom+3.7f,Steel);
                }
                if(!north){
                    // South is a row of sloping glass brise-soleil, not office fins.
                    V e=a-North*1.02f,f=b-North*1.02f;
                    float h=bottom+3.72f;
                    Quad(Point(l,h),Point(e,h-.53f),Point(f,h-.53f),Point(r,h),0xafd0d2);
                    Quad(Point(r,h),Point(f,h-.53f),Point(e,h-.53f),Point(l,h),0x728a92);
                    Wall(e,f,h-.62f,h-.53f,Steel);
                    if(close){
                        Quad(Point(a,bottom+.47f),Point(a+d*.049f,bottom+.47f),Point(e+d*.049f,h-.59f),Point(e,h-.59f),Frame);
                    }
                }
            }
            Wall(a,b,north?21.10f:24.93f,top-.18f,Ceramic,Stone);
        }
        void Entry(){
            V a=Plan(-2.17f,15.53f),b=Plan(2.08f,15.53f);
            V left=a-North*1.24f,right=b-North*1.24f;
            Wall(left,a,5.67f,9.42f,0x344953,Window);
            Wall(b,right,5.67f,9.42f,0x344953,Window);
            Wall(a,b,5.67f,9.11f,0x475f69,Window,.12f);
            for(int i=0;i<=4;i++){
                V s=a+East*(1.042f*i)+North*.036f;
                Wall(s,s+East*.08f,5.7f,9.42f,Steel);
            }
            Wall(a+North*.064f,b+North*.064f,8.59f,8.72f,Steel);
            if(close){
                Wall(a+North*.021f,b+North*.021f,6.91f,7.01f,0xabb9b8);
                V centre=Plan(0,15.59f);
                foreach(int i in new[]{-1,1}){
                    V c=centre+East*(i*.21f);
                    Wall(c,c+.049f*East,6.22f,7.59f,White);
                }
            }
            Lid(left,a,b,right,9.42f,Steel);Wall(a,b,9.11f,9.42f,Frame);
        }
        // Abstract copper disc in place of any insignia, no lettering or marks.
        void Medallion(V a,V b){
            V d=(b-a).normalized,n=Left(d);
            W c=Point((a+b)*.5f+n*.096f,18.23f);
            int steps=close?32:16;
            W Rad(int i){
                float angle=i*2*PI/steps;
                return Point(Cos(angle)*d,Sin(angle));
            }
            for(int i=0;i<steps;i++){
                W p=Rad(i),q=Rad(i+1);
                Quad(c+p*1.66f,c+q*1.66f,c+q*1.49f,c+p*1.49f,0x777a79);
                mesh.Triangle(c,c+p*.79f,c+q*.79f,0xc45c35,Metal);
            }
        }
        // Inclined atrium glass and north terrace storey. The upper glass
        // plane slopes across the building, not along its 70 m axis.
        static float Ridge(float v)=>26.2f-.139f*v;
        void Rooflight(){
            int count=close?40:20;
            float U(int i)=>Core*(2f*i/count-1);
            float Width(float u)=>Clamp01(1-u*u/(Core*Core));
            W G(float u,float v)=>P(u,v,Ridge(v));
            float South(float u)=>-Inner-7.65f*Width(u)*(.6f+.4f*Width(u));
            W Line(float u,float t)=>G(u,Lerp(South(u),Inner,t));
            for(int i=0;i<count;i++){
                float a=U(i),b=U(i+1);
                W l=Line(a,0),r=Line(b,0),f=Line(a,1),g=Line(b,1);
                Quad(l,f,g,r,i%6==1?0x7296a5:0x789bac);
                Quad(l,r,P(b,South(b),Cap-.49f),P(a,South(a),Cap-.49f),Frame);
                V frontA=Plan(a,Depth(a,1)-1.4f),frontB=Plan(b,Depth(b,1)-1.4f);
                W e=Point(frontA,Ridge(Depth(a,1)-1.4f)),h=Point(frontB,Ridge(Depth(b,1)-1.4f));
                Quad(f,e,h,g,White);
                Quad(Point(frontA,Deck-.49f),Point(frontB,Deck-.49f),h-W.up*.18f,e-W.up*.18f,Glass[(i*3)%Glass.Length],Window);
                Quad(e-W.up*.18f,h-W.up*.18f,h,e,Frame);
                if(close){
                    V d=(frontB-frontA).normalized,n=Left(d)*.035f;
                    Wall(frontA+n,frontA+d*.085f+n,Deck-.49f,e.y-.1f,Frame);
                    W lift=W.up*.034f;
                    Quad(l+lift,f+lift,Line(a+.073f,1)+lift,Line(a+.073f,0)+lift,0x82929a);
                    for(int j=0;j<=8;j++){
                        float v=j/8f;
                        W rib=W.up*.05f;
                        Quad(Line(a,v-.003f)+rib,Line(a,v+.003f)+rib,
                            Line(b,v+.003f)+rib,Line(b,v-.003f)+rib,j==0||j==8?Steel:0x647b88);
                    }
                }
            }
        }
        // Two pairs of low service casings on the flat library roof. Only the
        // small roof cluster is read from the reference, not its engineering.
        void ServiceDeck(){
            for(int i=0;i<2;i++)for(int j=0;j<2;j++){
                V c=Plan(-3.9f+3.85f*i,-14.42f-3.23f*j);
                mesh.Box(c.x,25.55f,c.y,1.58f,.72f,2.77f,Steel,Metal,0,-2.09f);
                mesh.Box(c.x,25.935f,c.y,1.66f,.075f,2.85f,White,Metal,0,-2.09f);
                for(int k=-1;k<=1;k+=2){
                    V vent=c+North*(k*.665f);
                    mesh.Box(vent.x,25.992f,vent.y,1.05f,.06f,1.04f,Frame,Metal,0,-2.09f);
                }
            }
        }
        // Floor returns and metal treads are shallow relief behind glazed strips.
        void Stair(int sign){
            const float Radius=1.58f;
            int n=close?20:10;
            V centre=Plan(sign*32.29f,0);
            V Out(int i){
                float angle=-2*PI*i/n;
                return East*Cos(angle)+North*Sin(angle);
            }
            float Peak(V a)=>29.23f+.45f*V.Dot(a-centre,East)*sign;
            W cap=Point(centre,Peak(centre));
            for(int i=0;i<n;i++){
                V s=Out(i),t=Out(i+1);
                V a=centre+s*Radius,b=centre+t*Radius;
                float high=Peak(a),next=Peak(b);
                int tone=i%5==1?0x557483:i%5==4?0x415e6c:0x38505e;
                Quad(Point(a,skirt),Point(b,skirt),Point(b,next),Point(a,high),tone,Window);
                mesh.Triangle(cap,Point(a,high),Point(b,next),0x526d7c,Metal);
                V l=a+s*.034f,r=b+t*.034f;
                Quad(Point(l,high-.16f),Point(r,next-.16f),Point(r,next),Point(l,high),Steel);
                if(close&&i%2==0)Wall(l+s*.025f,LerpV(l,r,.102f)+s*.025f,5.68f,high-.115f,Frame);
                for(int k=0;k<6;k++){
                    float y=5.78f+3.83f*k;
                    Wall(l,r,y,y+.15f,Frame);
                    if(close){
                        Wall(l,r,y+.15f,y+.235f,Steel);
                        Wall(l,r,y+1.91f,y+2,0x2d434d);
                        float h=y+.27f+i*3.55f/n;
                        V step0=l+s*.018f,step1=r+t*.018f;
                        Quad(Point(step0,h),Point(step1,h+3.55f/n),Point(step1,h+3.55f/n+.145f),Point(step0,h+.145f),0x85969a);
                    }
                }
            }
            V a0=Plan(Core*sign,Inner),a1=Plan(Core*sign,Depth(Core*sign,1)-1.4f);
            V q0=sign>0?a1:a0,q1=sign>0?a0:a1;
            Quad(Point(q0,Deck-.49f),Point(q1,Deck-.49f),Point(q1,Ridge(V.Dot(q1-Origin,North))),Point(q0,Ridge(V.Dot(q0-Origin,North))),Frame);
            foreach(int side in new[]{-1,1}){
                V a=Plan(Core*sign,side*1.58f),b=Plan(28.3f*sign,side*1.58f);
                V l=sign==side?b:a,r=sign==side?a:b;
                float ha=Peak(a),hb=Ridge(1.58f*side);
                Quad(Point(l,Deck-.49f),Point(r,Deck-.49f),Point(r,r==a?ha:hb),Point(l,l==a?ha:hb),0x526c77,Window);
            }
            W v=P(Core*sign,1.58f*sign,29.08f),w=P(Core*sign,-1.58f*sign,29.08f);
            Quad(P(28.3f*sign,1.58f*sign,Ridge(1.58f*sign)),v,w,
                P(28.3f*sign,-1.58f*sign,Ridge(-1.58f*sign)),0x91a9b5);
            // Solid jambs and roof closure in the recessed end.
            V p=Plan(Core*sign,Inner*sign),q=Plan(Core*sign,-Inner*sign);
            Quad(Point(p,skirt),Point(q,skirt),Point(q,Ridge(-Inner*sign)),Point(p,Ridge(Inner*sign)),Frame);
        }
    }
}
