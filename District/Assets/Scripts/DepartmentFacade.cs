using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

// Exposed faces use the existing solid shader. No independent renderer survives a cut.
sealed partial class Forms {
    public void DepartmentFace(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color,int kind,float glow){
        Face(a,b,c,d,color,kind,glow);
    }
}

public partial class District {
    // Opt-in comparison. Never fit a fixed crown to a closed, simplified or reordered footprint.
    static bool DepartmentFacadeRequested=>System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-departmentOriginal")<0;
    static bool DepartmentFacadeFits(V[] ring,float top,LandmarkRoom s){
        if(s==null||!s.store||s.edge!=1||ring.Length!=8||Abs(top-44.20f)>.03f
           ||!DepartmentFacadeRequested)return false;
        V a=ring[0],along=(ring[1]-a).normalized,back=Right(along);
        V[] profile={new(0,0),new(80.23f,0),new(80.23f,18.86f),new(55.80f,18.86f),
                     new(55.80f,33.52f),new(24.47f,33.52f),new(24.47f,18.73f),new(0,18.73f)};
        for(int i=0;i<ring.Length;i++)
            if(D(a+along*profile[i].x+back*profile[i].y,ring[i])>.12f)return false;
        return Abs(s.along-41.48f)<.03f&&Abs(s.Surface(s.origin)-5.886f)<.08f;
    }

    sealed class DepartmentFront {
        // X follows the measured edge; positive projection faces the street.
        readonly District game;
        readonly Forms b;
        readonly LandmarkRoom room;
        readonly V a,t,n;
        readonly float angle,len,pitch,deck,lip;
        readonly int edge,bays;
        const int Chalk=0xefece1,Enamel=0x26373e,Alloy=0x566367,Glint=0xb7bbb4;
        const float Drop=4.5f;
        public static float Cornice(float top)=>top-Drop;

        public DepartmentFront(District game,Forms b,LandmarkRoom room,V a,V t,float len,int edge,int bays,float top){
            this.game=game;this.b=b;this.room=room;this.a=a;this.t=t;this.len=len;this.edge=edge;this.bays=bays;
            n=-Right(t);angle=-Atan2(t.y,t.x)*Rad2Deg;
            pitch=len/bays;lip=Cornice(top);deck=room.deck;
        }
        Vector3 Point(float x,float y,float p)=>P(a+x*t+n*p,y);
        void Box(float x,float y,float p,float w,float h,float z,int ink,int kind=0,float glow=0){
            V c=a+x*t+n*p;
            b.Box(c.x,y,c.y,w,h,z,ink,kind,glow,angle);
        }
        void Sheet(float x,float y,float p,float w,float h,int ink,int kind=0,float glow=0){
            float l=x-w*.5f,r=x+w*.5f,bottom=y-h*.5f,head=y+h*.5f;
            b.DepartmentFace(Point(l,bottom,p),Point(r,bottom,p),Point(r,head,p),Point(l,head,p),ink,kind,glow);
        }

        // Two tall shop windows, four office rows, three unusually thin top rows.
        // Narrow stair slots only on the recessed flanks of the southern return.
        public void Build(bool patio){
            bool front=edge==room.edge,stair=edge==4||edge==6,rear=edge==5;
            Box(len*.5f,lip+.112f,-.07f,len+.05f,.28f,.42f,Chalk);
            Box(len*.5f,lip+.298f,-.011f,len+.31f,.10f,.56f,Glint,Metal);
            Box(len*.5f,lip-.075f,.125f,len+.12f,.076f,.20f,0x928e84);
            for(int i=0;i<bays;i++){
                float x=(i+.5f)*pitch;
                V centre=a+t*x;
                float floor=Grade(centre.x,centre.y);
                // Keep exactly the existing nine warm-room choices and ranges per bay:
                // subsequent trees, fixtures and vehicles must not get a different seed.
                for(int j=0;j<9;j++){
                    int level=8-j;bool shop=level<2;
                    bool warm=Random.value<(shop?.73f:.14f);
                    float glow=warm?game.R(.34f,.93f):.028f;
                    if(front&&level==0&&Abs(x-len*.517f)>8&&warm)game.Dab(centre+n*.58f,5.25f,1,.41f);
                    if(front&&level==0&&i==6){Entrance();continue;}
                    if(stair&&i==(edge==4?1:0))continue;
                    float h=level>=6?1f:level>=2?1.86f:3.47f;
                    if(stair||rear&&level>=2)h=level<2?1.42f:1.04f;
                    float y=level==0?deck+.81f:level==1?deck+MallRise+1.04f:lip-1.82f-(8-level)*3.405f;
                    if(level==0){
                        float top=y+h*.5f,baseY=Max(y-h*.5f,floor+.19f);
                        if(baseY>top-.35f)continue;
                        y=(baseY+top)*.5f;h=top-baseY;
                    }
                    float w=stair?pitch*.79f:pitch-.586f;
                    int variation=(edge*37+i*7+level*3)%11;
                    int pane=stair?0x253139:variation==3||variation==6?0x526d73:variation==1?0x405862:0x354956;
                    // Inset slate-colored lights, an undercut lintel and a folded sill.
                    // Daylit windows remain cool, not rows of uniformly orange panels.
                    Sheet(x,y,.031f,w,h,Enamel);
                    Sheet(x,y,.047f,w-.104f,h-.112f,pane,Window,glow);
                    Sheet(x,y+.27f*h,.054f,w-.127f,h*.31f,variation==4?0x586e75:0x425968,Window,glow*.84f);
                    Box(x,y-h*.5f,.075f,w+.077f,.065f,.182f,Alloy,Metal);
                    if(stair)continue;
                    if(variation==5||variation==8)
                        Sheet(x+w*.12f,y+h*.32f,.063f,w*.228f,h*.235f,0x918a7c,Metal);
                    for(int m=-1;m<=1;m++)Sheet(x+m*w*.25f,y,.074f,.064f,h,Enamel);
                    if(front&&level==0)WindowDressing(x,y-h*.5f,i,w,h,patio);
                }
                // Independent vertical reveals rather than drainpipes on a smooth façade.
                Box(i*pitch+.002f,lip-14.35f,.036f,.34f,28.57f,.088f,Chalk);
                if(!stair&&(!front||i!=6)){
                    Box(x,6.01f,.012f,pitch-.02f,.248f,.133f,0x737371,Stone);
                    if(front)Box(x,9.886f,.039f,pitch-.052f,.47f,.14f,Chalk);
                }
            }
            if(front){
                // The two lean projecting strips flank the open centre. No posts on the approach.
                if(!patio)foreach(float x in new[]{2*pitch,len-2*pitch}){
                    Box(x,9.04f,1.08f,4*pitch,.117f,2.18f,Alloy,Metal);
                    Box(x,9.00f,2.138f,4*pitch+.07f,.189f,.11f,Enamel,Metal);
                    Box(x,9.112f,2.151f,4*pitch+.12f,.031f,.12f,Glint,Metal);
                    for(int k=-4;k<=4;k++){
                        float rib=x+k*pitch*.49f;
                        Box(rib,8.94f,1.075f,.067f,.118f,2.12f,Enamel,Metal);
                        Stay(Point(rib,9.84f,.062f),Point(rib,9.08f,1.962f),.035f);
                    }
                }
                string[] words={"KNIHY","DÁRKY","PAPÍR","KÁVA","BISTRO","TEXTIL","PASÁŽ","OBUV","KVĚTINY","ŠPERKY","MASÁŽE","DÍLNA","HRAČKY"};
                for(int i=0;i<words.Length;i++)Word((i+.5f)*pitch,deck+3.625f+MallRise,.118f,words[i],.53f,false);
                if(patio){
                    void Plaque(float x,float w,string copy){
                        Box(x,8.887f,.149f,w,.345f,.091f,Enamel,Metal);
                        Word(x,8.887f,.214f,copy,.212f,true);
                    }
                    Plaque(15.37f,2.52f,"KAVÁRNA");
                    Plaque(32.34f,3.01f,"BISTRO ASIE");
                    Plaque(68.05f,3.02f,"RESTAURACE");
                }
            }
        }

        // Flat-sided stays enter the two solid supports, so there is no visible end cap.
        void Stay(Vector3 from,Vector3 to,float half){
            var along=P(t*half,0);
            var side=Vector3.Cross((to-from).normalized,along);
            Vector3 U(int i)=>i==0?along:i==1?side:i==2?along*(-1):side*(-1);
            for(int i=0;i<4;i++){
                var a=U(i);var v=U((i+1)%4);
                b.Facet(from+a,from+v,to+v,to+a,Alloy);
            }
        }
        void WindowDressing(float x,float y,int bay,float w,float h,bool patio){
            // Four shop lights. Front inserts stay within 22 cm of the wall and
            // outside the door bay. Dressed by use, not by the district random seed.
            const int Brass=0xc39c5d,Walnut=0x774938,Bone=0xefdec0,Blue=0x639498,Rust=0xb85535;
            Box(x,y+.137f,.115f,w,.235f,.196f,0x645d51,Stone);
            for(int m=0;m<4;m++){
                float j=x+(m-1.5f)*w*.25f;
                int col=(bay+m)%3==0?Rust:(bay+m)%3==1?Brass:Blue;
                float high=y+.43f+((bay*7+m*3)%5)*.117f;
                void Shelf(float up){
                    Box(j,up,.122f,1.221f,.056f,.13f,Walnut,Wood);
                    Sheet(j,up+.032f,.194f,1.23f,.028f,Brass);
                }
                int dining=patio&&(bay==1||bay==2||bay==3)?1:patio&&(bay==4||bay==5)?2:
                    patio&&(bay==9||bay==11||bay==12)?3:0;
                if(dining!=0){
                    float bench=high+.238f;
                    int tint=dining==1?Walnut:dining==2?0x527471:0xc2a17d;
                    Sheet(j,bench-.184f,.108f,1.127f,.574f,tint,dining==1?Wood:0);
                    Shelf(bench);
                    if(dining==1){
                        for(int r=-1;r<=1;r++){
                            float u=j+r*.312f;
                            Sheet(u,bench+.223f,.119f,.273f,.086f,Bone);
                            Sheet(u,bench+.162f,.122f,.09f,.126f,Brass);
                            Sheet(u-r*.022f,bench+.274f,.128f,.175f,.071f,m%3==0?Rust:0xc99d80);
                        }
                    }else if(dining==2){
                        for(int r=-1;r<=1;r++){
                            float u=j+r*.322f;
                            Sheet(u,bench+.129f,.124f,.249f,.053f,Brass);
                            Sheet(u,bench+.173f,.128f,.216f,.093f,m%2==0?Blue:Bone);
                            Sheet(u-.032f,bench+.234f,.124f,.082f,.035f,col);
                        }
                    }else{
                        Sheet(j-.37f,bench+.315f,.134f,.237f,.398f,0x977257,Wood);
                        Sheet(j+.34f,bench+.315f,.134f,.237f,.398f,0x977257,Wood);
                        Sheet(j,bench+.166f,.146f,.872f,.146f,Bone);
                        Sheet(j,bench+.275f,.147f,.08f,.106f,0xecc097);
                    }
                    float lamp=y+h-.744f+(bay+m*2)%3*.091f;
                    Sheet(j,lamp+.204f,.119f,.027f,.523f,Enamel);
                    Sheet(j,lamp,.14f,.38f,.152f,tint);
                    Sheet(j,lamp-.084f,.148f,.337f,.034f,0xffdba0,0,.92f);
                }else if(bay==5||bay==7){
                    // Two middle shops: hung coats opposite staggered pairs of shoes.
                    if(bay==5){
                        Sheet(j,y+2.32f,.11f,w*.25f,.047f,Brass);
                        Sheet(j,y+2.19f,.11f,.031f,.26f,Brass);
                        void Cut(float u,float v,float u2,float v2,float u3,float v3,float u4,float v4,int c){
                            b.Facet(Point(j+u,y+v,.128f),Point(j+u2,y+v2,.128f),
                                Point(j+u3,y+v3,.128f),Point(j+u4,y+v4,.128f),c);
                        }
                        Cut(-.33f,.92f,.33f,.92f,.252f,1.96f,-.252f,1.96f,m==1?Bone:col);
                        Cut(-.449f,1.35f,-.278f,1.35f,-.191f,1.94f,-.312f,1.88f,col);
                        Cut(.278f,1.35f,.449f,1.35f,.312f,1.88f,.191f,1.94f,col);
                        Sheet(j,y+1.47f,.14f,.023f,.988f,Enamel);
                        Sheet(j,y+1.855f,.14f,.192f,.152f,Enamel);
                    }else for(int r=0;r<3;r++){
                        float s=high+r*.522f;Shelf(s);
                        foreach(float dx in new[]{-.29f,.29f}){
                            Sheet(j+dx,s+.134f,.121f,.465f,.121f,r==0?Rust:r==1?Blue:Bone);
                            Sheet(j+dx-.11f,s+.205f,.123f,.227f,.164f,r==0?Rust:r==1?Blue:Bone);
                            Sheet(j+dx,s+.08f,.166f,.486f,.035f,Brass);
                        }
                    }
                }else if(bay==8||bay==10){
                    Shelf(high);
                    Sheet(j,high+.198f,.112f,.465f,.314f,Walnut);
                    Sheet(j,high+.342f,.124f,.526f,.073f,Bone);
                    for(int i=-2;i<=2;i++){
                        float d=i*.117f,stem=.565f+.131f*((bay+m+i+3)%4);
                        Sheet(j+d,high+stem*.5f+.348f,.131f,.027f,stem,0x7d9a64);
                        Sheet(j+d,high+stem+.342f,.146f,.134f,.168f,i%2==0?col:Bone);
                    }
                }else if(bay==3||bay==4){
                    Sheet(j,high+.105f,.105f,1.132f,.511f,Walnut,Wood);Shelf(high+.379f);
                    for(int r=-1;r<=1;r++){
                        Sheet(j+r*.303f,high+.514f,.119f,.196f,.172f,Bone);
                        Sheet(j+r*.303f+.093f,high+.545f,.113f,.112f,.067f,Brass);
                    }
                    Sheet(j,y+h-.484f,.109f,.032f,.873f,Enamel);
                    Sheet(j,y+h-.926f,.125f,.48f,.204f,col);
                    Sheet(j,y+h-1.04f,.131f,.437f,.051f,0xffdba0,0,.98f);
                }else{
                    // Stepped book and gift shelves.
                    for(int r=0;r<(bay%2==0?3:2);r++){
                        float v=high+r*.53f;Shelf(v);
                        for(int k=-3;k<=3;k++){
                            float tall=.198f+((k+4)*(bay+1)+r+m)%6*.042f;
                            Sheet(j+k*.151f,v+.038f+tall*.5f,.116f,.13f,tall,
                                k==0?Bone:k==1?Blue:k==-2?Walnut:col);
                        }
                    }
                }
                if(bay!=3&&bay!=4)Sheet(j,y+h-.436f,.108f,.637f,.067f,0xffdba0,0,.89f);
            }
            for(int m=-1;m<=1;m++)Box(x+m*w*.25f,y+h*.5f,.16f,.059f,h,.084f,Enamel,Metal);
        }

        void Entrance(){
            float cx=room.along,y=room.Surface(room.origin);
            // Do not re-centre the 1.51 m throat on the pier grid; they differ by 1.36 m.
            float west=6*pitch+.23f,east=7*pitch-.23f;
            void Pane(float lo,float hi){
                if(hi-lo<.08f)return;
                float x=(lo+hi)*.5f;
                Box(x,y+1.906f,.062f,hi-lo,3.73f,.11f,0x36595c,Window,.73f);
                Box(x,y+.17f,.109f,hi-lo,.149f,.18f,Alloy,Metal);
                Box(x,y+2.449f,.134f,hi-lo,.065f,.069f,Enamel,Metal);
            }
            Pane(west,cx-1.39f);Pane(cx+1.39f,east);
            Box(cx,y+3.181f,.089f,2.783f,.97f,.17f,0x506969,Window,.67f);
            Box(cx,y+3.124f,.263f,3.183f,.72f,.249f,Enamel,Metal);
            Word(cx,y+3.124f,.409f,"VSTUP",.368f,true);
            for(int j=-1;j<=1;j+=2){
                Box(cx+1.525f*j,y+1.363f,.131f,.065f,2.693f,.139f,0xa27b54,Metal);
                Box(cx+1.525f*j,y+1.59f,.209f,.037f,1.73f,.048f,0xffdc9a,0,1.12f);
            }
        }
        public void Crown(float top,bool patio){
            // Long inset glass lantern. The sampled central roof stays at +44.2 m;
            // it is the outer ledge that steps down, not a new storey stacked on top.
            float mid=len*.5f,w=len-10.06f;
            Box(mid,lip+2.23f,-9.41f,w,4.49f,12.61f,0x36515e,Window,.087f);
            Box(mid,patio?top-.13f:top-.49f,-9.41f,w+.08f,patio?.274f:.951f,12.69f,0x273b44,Metal);
            Box(mid,top-.052f,-9.41f,w+.168f,.132f,12.78f,0x394751,Roof);
            Box(mid,lip+.238f,-9.41f,w+.125f,.45f,12.753f,0x263b43,Metal);
            for(int k=-19;k<=19;k++){
                float x=mid+k*w/38;
                Box(x,lip+(patio?2.32f:1.982f),-9.41f,.062f,patio?3.858f:3.18f,12.72f,Enamel,Metal);
                if(k<19){
                    float xc=x+w/76;
                    Sheet(xc,lip+(patio?2.36f:2.01f),-3.089f,w/38-.07f,patio?3.70f:3f,k%7==3?0x5c767b:0x415e6e,Window,k%5==1?.34f:.095f);
                    if(k%8==0)Sheet(xc,lip+2.92f,-3.078f,w/38-.08f,1.09f,0x668086,Window,.11f);
                }
            }
            for(int k=-3;k<=3;k++)Box(mid,lip+(patio?2.32f:1.982f),-9.41f+1.63f*k,w+.087f,patio?3.858f:3.18f,.064f,Enamel,Metal);
            // The orthogonal southern projection ends in an open, five-bay concrete crown.
            Box(mid,lip+2.24f,-22.929f,31.25f,4.493f,14.46f,Chalk);
            Box(mid,top-.105f,-22.94f,31.4f,.244f,14.55f,0x8e9694,Roof);
            Box(mid,lip+1.82f,-30.175f,29.89f,2.93f,.071f,0x31464b,Window,.103f);
            Box(mid,lip+.451f,-33.358f,31.327f,.164f,.324f,0x8a908e,Metal);
            Box(mid,lip+1.444f,-33.4f,31.327f,.083f,.084f,0x566268,Metal);
            Box(mid,top-.183f,-33.355f,31.327f,.366f,.366f,Chalk);
            for(int k=0;k<=5;k++){
                float x=mid+6.165f*(k-2.5f);
                Box(x,lip+2.18f,-33.355f,.389f,4.28f,.389f,Chalk);
                Box(x,top-.183f,-31.68f,.362f,.366f,3.421f,Chalk);
                if(k<5)for(int m=1;m<=5;m++)Box(x+m*1.02f,lip+.936f,-33.4f,.043f,1,.047f,Alloy,Metal);
            }
            for(int j=-1;j<=1;j++)Box(mid,top+1.06f+j*.52f,-3.53f,29.42f,.049f,.061f,Alloy,Metal);
            for(int i=-7;i<=7;i++){
                float x=mid+i*2.045f;
                Box(x,top+.881f,-3.586f,.069f,1.771f,.093f,Alloy,Metal);
                Stay(Point(x,top+1.346f,-3.573f),Point(x,top,-4.73f),.042f);
            }
            Word(mid,top+(patio?1.103f:.986f),-3.402f,"OBCHODNÍ DŮM",1.615f,!patio,1.43f);
        }

        // Original sign shop alphabet. Each XY pair is a point in an eight-unit cap;
        // spaces start a new stroke. Draw into the hull rather than 15 TextMeshes.
        static string Stroke(char c)=>c switch {
            'A'=>"003860 1353", 'B'=>"00085867655404 5463615000", 'C'=>"6758180701105061",
            'D'=>"00084867615000", 'E'=>"60000868 0454", 'F'=>"000868 0454",
            'H'=>"0008 6068 0464", 'I'=>"1050 3038 1858", 'K'=>"0008 0168 2460",
            'L'=>"080060", 'M'=>"0008346860", 'N'=>"00086068", 'O'=>"105061675818070110",
            'P'=>"00085867655404", 'R'=>"00085867655404 3460", 'S'=>"675818070514546361501001",
            'T'=>"0868 3830", 'U'=>"080110506168", 'V'=>"083068", 'X'=>"0860 0068",
            'Y'=>"083468 3430", 'Z'=>"08680060", _=>""
        };
        void Word(float x,float y,float p,string word,float h,bool backlit,float stretch=1){
            float scale=h*.125f,pitch=scale*9.15f*stretch;
            for(int i=0;i<word.Length;i++){
                char c=word[i];
                float origin=x+pitch*((word.Length-1)*.5f-i);
                Vector3 Glyph(float u,float v,float z)=>Point(origin-(u-3)*scale*stretch,y+(v-4)*scale,p+z);
                void Mark(float u,float v,float s,float r){
                    V delta=new((s-u)*stretch,r-v);
                    V normal=Right(delta.normalized)*.49f;
                    Vector3 Change(V d)=>P(-t*(d.x*scale),d.y*scale);
                    var width=Change(normal);var tip=Change(delta.normalized*.24f);
                    var left=Glyph(u,v,0)-tip;var right=Glyph(s,r,0)+tip;
                    var a0=left-width;var a1=right-width;var a2=right+width;var a3=left+width;
                    b.DepartmentFace(a0,a1,a2,a3,backlit?0xfff1ce:0x26373e,0,backlit?1.52f:0);
                    if(h<1)return;
                    var d=P(n*-.093f,0);
                    b.Facet(a3+d,a2+d,a1+d,a0+d,Alloy);
                    b.Facet(a1,a0,a0+d,a1+d,Glint);
                    b.Facet(a3,a2,a2+d,a3+d,Glint);
                }
                char bare=c switch {'Á'=>'A','Í'=>'I','Č'=>'C','Š'=>'S','Ž'=>'Z','Ě'=>'E','Ů'=>'U',_=>c};
                foreach(string line in Stroke(bare).Split(' '))
                    for(int j=2;j<line.Length;j+=2)Mark(line[j-2]-'0',line[j-1]-'0',line[j]-'0',line[j+1]-'0');
                if(c=='Á'||c=='Í')Mark(2.5f,9.3f,4.2f,10.6f);
                else if(c=='Č'||c=='Š'||c=='Ž'||c=='Ě'){Mark(1,10.6f,3,9.3f);Mark(3,9.3f,5,10.6f);}
                else if(c=='Ů'){Mark(2,10,3,11);Mark(3,11,4,10);Mark(4,10,3,9);Mark(3,9,2,10);}
            }
        }
    }
}
