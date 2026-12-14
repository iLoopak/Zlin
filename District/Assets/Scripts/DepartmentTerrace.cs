using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

// Visual variant for the existing department-store frontage only.
// Coordinates are on the current survey ring; p increases toward the pavement.
public partial class District {
    static bool DepartmentTerraceRequested=>DepartmentFacadeRequested&&
        System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-departmentTerraceBase")<0;
    DepartmentTerrace terrace;

    sealed class DepartmentTerrace {
        const float CanopyDepth=3.84f,PostLine=3.53f,Head=9.18f,Fall=.29f;
        const int Iron=0x323a3c,Flashing=0x545e5d,Foot=0x454947;
        const int Oak=0xa7754e,Walnut=0x795940,Pale=0xd4c4ae,Olive=0x5f7164;
        readonly District district;
        Forms solid=new(),glass=new();
        readonly LandmarkRoom room;
        readonly Frame north,west;
        readonly float width;
        public int Sections{get;private set;}
        public int Posts{get;private set;}
        public int Planters{get;private set;}
        public int Tables{get;private set;}
        public int Chairs{get;private set;}
        public int GlassQuads{get;private set;}
        public int Solids{get;private set;}
        // This always follows the latest measured outline; it does not depend on global axes.
        struct Frame {
            public readonly V a,t,n;
            public readonly float angle;
            public Frame(V a,V b){
                this.a=a;t=(b-a).normalized;n=-Right(t);
                angle=-Atan2(t.y,t.x)*Rad2Deg;
            }
            public V At(float x,float p)=>a+t*x+n*p;
            public Vector3 Point(float x,float y,float p)=>P(At(x,p),y);
            public float Soil(float x,float p){V v=At(x,p);return Grade(v.x,v.y)+.103f;}
        }
        public DepartmentTerrace(District district,LandmarkRoom room,V[] ring){
            this.district=district;this.room=room;
            north=new Frame(ring[0],ring[1]);west=new Frame(ring[^1],ring[0]);
            width=D(ring[0],ring[1]);
        }
        public V North(float x,float p)=>north.At(x,p);
        public V West(float x,float p)=>west.At(x,p);
        public float Width=>width;
        void Box(Frame f,float x,float y,float p,float w,float h,float l,int c,int k=0,float glow=0,float turn=0){
            V q=f.At(x,p);solid.Box(q.x,y,q.y,w,h,l,c,k,glow,f.angle+turn);
        }
        void Shape(Vector3 from,Vector3 to,float w,float d,int c,int kind=Metal){
            var v=(to-from).normalized;
            var up=Vector3.up;
            var u=Vector3.Cross(v,Abs(v.y)>.96f?Vector3.right:up).normalized*(w*.5f);
            var p=Vector3.Cross(v,u).normalized*(d*.5f);
            var a=from-u-p;var b=from-u+p;var k=from+u+p;var m=from+u-p;
            var n=to-u-p;var g=to-u+p;var r=to+u+p;var s=to+u-p;
            solid.DepartmentFace(n,g,b,a,c,kind,0);solid.DepartmentFace(g,r,k,b,c,kind,0);
            solid.DepartmentFace(r,s,m,k,c,kind,0);solid.DepartmentFace(s,n,a,m,c,kind,0);
            solid.DepartmentFace(a,b,k,m,c,kind,0);solid.DepartmentFace(s,r,g,n,c,kind,0);
        }
        void Solid(Frame f,float x,float p,float w,float d,float turn=0){
            float a=turn*Deg2Rad,c=Cos(a),s=Sin(a);
            V q=f.At(x,p),u=(f.t*c-f.n*s)*(w*.5f),v=(f.t*s+f.n*c)*(d*.5f);
            district.parcels.Add(new[]{q-u-v,q-u+v,q+u+v,q+u-v});Solids++;
        }
        void Glaze(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int tint){
            // The existing street-glass pass is one-sided, so reverse a second
            // face in place rather than doubling alpha on the visible side.
            glass.DepartmentFace(a,b,c,d,tint,Window,0);
            glass.DepartmentFace(d,c,b,a,tint,Window,0);
            GlassQuads++;
        }
        float Roof(float p)=>Head-Fall*p/CanopyDepth;
        void Canopy(Frame f,float lo,float hi,int bays,bool mitreStart,bool mitreEnd){
            Sections++;
            float x0(float p)=>mitreStart?lo-p:lo;
            float x1(float p)=>mitreEnd?hi+p:hi;
            Vector3 Q(float x,float p,float dy=0)=>f.Point(x,Roof(p)+dy,p);
            const float edge=CanopyDepth;
            Shape(Q(x0(edge),edge,-.015f),Q(x1(edge),edge,-.015f),.123f,.113f,Iron);
            Shape(Q(x0(edge),edge+.033f,.052f),Q(x1(edge),edge+.033f,.052f),.043f,.046f,Flashing);
            Shape(Q(lo,.033f,.008f),Q(hi,.033f,.008f),.089f,.136f,Iron);
            for(int i=1;i<=2;i++){
                float p=.09f+i*edge*.278f;
                Shape(Q(x0(p),p,-.045f),Q(x1(p),p,-.045f),.048f,.069f,Iron);
            }
            for(int i=0;i<=bays;i++){
                float x=Lerp(lo,hi,i/(float)bays);
                if(i==0||i==bays){
                    // The miter stays on the angle bisector as the two slopes converge.
                    if(i==0||!mitreEnd)Shape(Q(x,.03f),Q(i==0?x0(edge):x1(edge),edge),.065f,.081f,Iron);
                }else Shape(Q(x,.035f),Q(x,edge),.058f,.077f,Iron);
                if(!(i==bays&&mitreEnd)){
                    float postX=i==0&&mitreStart?x0(PostLine):x;
                    Post(f,postX,PostLine);
                    if(!(i==0&&mitreStart))Shape(Q(x,.08f,-.395f),Q(x,1.63f,-.023f),.043f,.048f,Iron);
                }
                if(i==bays)continue;
                float right=Lerp(lo,hi,(i+1)/(float)bays);
                for(int r=0;r<3;r++){
                    float a=.066f+r*1.234f,b=a+1.191f;
                    float leftA=i==0?x0(a):x;
                    float leftB=i==0?x0(b):x;
                    float rightA=i==bays-1?x1(a):right;
                    float rightB=i==bays-1?x1(b):right;
                    // Even glass panels are grouped into three purlin rows, with
                    // narrower secondary bars so near and distant glints agree.
                    for(int j=0;j<2;j++){
                        float l=j*.5f+.009f,h=(j+1)*.5f-.009f;
                        Glaze(Q(Lerp(leftA,rightA,l),a,.022f),Q(Lerp(leftB,rightB,l),b,.022f),
                              Q(Lerp(leftB,rightB,h),b,.022f),Q(Lerp(leftA,rightA,h),a,.022f),0x6f9692);
                    }
                    Shape(Q((leftA+rightA)*.5f,a,.007f),Q((leftB+rightB)*.5f,b,.007f),.033f,.039f,Flashing);
                }
                float xm=(x+right)*.5f;
                Box(f,xm,Roof(1.89f)-.091f,1.89f,1.03f,.044f,.058f,0xedc896,0,.84f);
            }
        }
        void Post(Frame f,float x,float p){
            float y=f.Soil(x,p)-.011f,h=Roof(p)-y;
            Box(f,x,y+h*.5f,p,.105f,h,.105f,Iron,Metal);
            Box(f,x,y+.035f,p,.208f,.07f,.222f,Foot,Metal);
            // The foot plate is flush; only the real column stops a walker.
            Solid(f,x,p,.108f,.108f);Posts++;
        }

        static readonly int[] Hedge={0x4a633e,0x557447,0x668552,0x54713d,0x6a8248,0x788e55,0x395635,0x8c9d63};
        void Shrub(Frame f,float x,float y,float p,float w,float depth,int seed){
            // Clipped boxwood with a softer rectangular cross-section. The dark
            // core carries the silhouette and hand-built leaf pairs catch light.
            const int N=24,Tiers=6;
            uint Key(int i,int j){
                uint k=(uint)(seed*4471+i*27449+j*68711+1);
                k=(k^(k>>13))*2654435761u;return k^(k>>16);
            }
            float Vary(int i,int j)=>(Key(i,j)&1023)/1023f;
            Vector3[][] levels=new Vector3[Tiers][];
            for(int j=0;j<Tiers;j++){
                levels[j]=new Vector3[N];
                float shape=j==0?.79f:j==1?.97f:j==2||j==3?1:j==4?.93f:.68f;
                for(int i=0;i<N;i++){
                    float a=2*PI*i/N,ux=Cos(a),uz=Sin(a);
                    float scale=shape*(.957f+.073f*Vary(i,j));
                    levels[j][i]=f.Point(x+Sign(ux)*Pow(Abs(ux),.52f)*w*.5f*scale,
                        y+j*.099f+.046f*Vary(i,j+2),p+Sign(uz)*Pow(Abs(uz),.55f)*depth*.5f*scale);
                }
            }
            void LeafShape(Vector3 at,Vector3 n,Vector3 side,int i,int j){
                float scale=.037f+.031f*Vary(i+7,j+1);
                var axis=(Vector3.up*.71f+side*(Vary(i,j+9)*2-1)+n*.32f).normalized*scale;
                var across=Vector3.Cross(axis,n).normalized*(scale*.48f);
                var rib=at+n*.014f;
                int col=Hedge[(int)(Key(i,j+3)%Hedge.Length)];
                solid.Triangle(at-axis,at+across,rib+axis,col,Leaf);
                solid.Triangle(at-axis,rib+axis,at-across,Hedge[(int)(Key(i+1,j+3)%Hedge.Length)],Leaf);
            }
            for(int j=0;j<Tiers-1;j++)for(int i=0;i<N;i++){
                int k=(i+1)%N;var a=levels[j][i];var b=levels[j+1][i];var c=levels[j+1][k];var d=levels[j][k];
                solid.Triangle(a,b,c,Hedge[(int)(Key(i,j)%6)],Leaf);
                solid.Triangle(a,c,d,Hedge[(int)(Key(i+1,j)%6)],Leaf);
                if(j==0||(i+j+seed)%5==0)continue;
                var side=(d-a).normalized;
                var n=Vector3.Cross(b-a,d-a).normalized;
                float u=Vary(i,j)*.59f+.16f,v=.32f+.42f*Vary(i+3,j);
                var m=Vector3.Lerp(Vector3.Lerp(a,d,u),Vector3.Lerp(b,c,u),v)+n*.012f;
                LeafShape(m,n,side,i,j);
            }
            var top=f.Point(x,y+.559f,p);
            for(int i=0;i<N;i++){
                var a=levels[Tiers-1][i];var b=levels[Tiers-1][(i+1)%N];
                solid.Triangle(top,b,a,Hedge[(int)(Key(i,9)%Hedge.Length)],Leaf);
                if(i%2==0)LeafShape(Vector3.Lerp(top,a,.53f+.36f*Vary(i,8))+Vector3.up*.009f,
                    Vector3.up,(b-a).normalized,i,6);
            }
        }
        void Planter(Frame f,float x,float p,int seed,float w=.65f,float depth=.61f){
            float y=f.Soil(x,p)-.01f,h=.72f+.097f*(seed%3);
            // Folded dark steel with a recessed soil box and a thin folded rim.
            // There is no hitbox across a planter-to-planter gap.
            Box(f,x,y+.047f,p,w-.083f,.093f,depth-.077f,Foot,Metal);
            Box(f,x,y+h*.5f+.032f,p,w-.035f,h,depth-.03f,0x303638,Metal);
            foreach(float s in new[]{-1f,1f}){
                Box(f,x+s*(w*.5f-.024f),y+h+.029f,p,.048f,.088f,depth,Iron,Metal);
                Box(f,x,y+h+.029f,p+s*(depth*.5f-.026f),w-.12f,.088f,.052f,Iron,Metal);
            }
            Box(f,x,y+h+.011f,p,w-.116f,.091f,depth-.12f,0x655a45,Stone);
            Shrub(f,x,y+h+.052f,p,w+.037f,depth+.019f,seed);
            Solid(f,x,p,w,depth);Planters++;
        }

        void Chair(Frame f,float x,float p,int style,float rotate){
            float y=f.Soil(x,p)-.005f;
            float a=rotate*Deg2Rad,c=Cos(a),s=Sin(a);
            Vector3 Q(float u,float v,float l)=>f.Point(x+c*u+s*l,y+v,p-s*u+c*l);
            void Plate(float u,float v,float l,float w,float h,float d,int col,int kind=Metal)=>
                Box(f,x+c*u+s*l,y+v,p-s*u+c*l,w,h,d,col,kind,0,rotate);
            int legs=style==2?0xa9aea4:Iron,cloth=style==0?Pale:style==1?Walnut:Olive;
            foreach(float side in new[]{-.187f,.187f}){
                Shape(Q(side,0,.186f),Q(side,.436f,.173f),.029f,.029f,legs);
                Shape(Q(side,0,-.193f),Q(side,.835f,-.174f),.033f,.035f,legs);
                Shape(Q(side,.398f,-.174f),Q(side,.398f,.173f),.028f,.033f,legs);
            }
            Plate(0,.427f,.01f,.395f,.072f,.397f,cloth,style==1?Wood:0);
            if(style==1){
                for(int i=0;i<3;i++)Plate(0,.626f+i*.077f,-.181f,.376f,.055f,.049f,cloth,Wood);
            }else{
                Plate(0,.717f,-.182f,.389f,.236f,.043f,cloth,0);
                Plate(0,.826f,-.182f,.396f,.035f,.055f,legs);
            }
            Solid(f,x,p,.401f,.414f,rotate);Chairs++;
        }
        void Table(Frame f,float x,float p,int style,int seed,bool pair=false){
            float y=f.Soil(x,p)-.007f,w=pair?1.12f:style==1?.75f:.65f,l=style==2?.672f:.72f;
            Box(f,x,y+.075f,p,w*.63f,.107f,.472f,Foot,Metal);
            Box(f,x,y+.371f,p,.069f,.642f,.069f,Iron,Metal);
            Box(f,x,y+.71f,p,w+.013f,.073f,l+.013f,style==1?Walnut:Oak,Wood);
            int grain=style==1?0x9b7856:0xbc8a58;
            foreach(float z in new[]{-.23f,0,.23f})Box(f,x,y+.748f,p+z,w-.028f,.003f,.006f,grain,Wood);
            if(seed%3!=0){
                float at=x+((seed%4)-1.5f)*.108f;
                Box(f,at,y+.792f,p+.07f,.091f,.081f,.082f,style==2?0xadc2aa:0xc9ae8e);
                Box(f,at,y+.833f,p+.07f,.056f,.008f,.058f,0x666051);
                if(seed%2==0){
                    Box(f,x-.168f,y+.773f,p+.129f,.126f,.043f,.087f,0x959b92);
                    Box(f,x-.168f,y+.795f,p+.129f,.12f,.004f,.083f,0xd7d3b3);
                }
            }
            Solid(f,x,p,w+.013f,l+.013f);Tables++;
        }
        void Dining(Frame f,float x,float p,int style,int seed,bool big=false){
            Table(f,x,p,style,seed,big);
            if(big){
                foreach(float d in new[]{-.31f,.31f}){
                    Chair(f,x+d,p-.64f,style,178f+d*7);
                    Chair(f,x+d,p+.64f,style,1f-d*9);
                }
            }else if(seed%4==0){
                Chair(f,x-.55f,p,style,93);
                Chair(f,x+.55f,p+.043f,style,-92);
            }else {
                Chair(f,x+.06f,p-.61f,style,177f+(seed%4)*2);
                Chair(f,x-.064f,p+.62f,style,-3f+(seed%5)*2);
            }
        }

        void Screen(Frame f,float start,float end,float p){
            float y1=f.Soil(start,p),y2=f.Soil(end,p),h=1.27f;
            const float w=.039f;
            Vector3 A(float u,float v)=>f.Point(Lerp(start,end,u),Lerp(y1,y2,u)+v,p);
            Shape(A(0,0),A(0,h),.075f,.058f,Iron);
            Shape(A(1,0),A(1,h),.075f,.058f,Iron);
            Shape(A(0,.105f),A(1,.105f),.041f,.058f,Iron);
            Shape(A(0,h),A(1,h),.052f,.058f,Flashing);
            Glaze(A(.012f,.137f),A(.988f,.137f),A(.988f,h-w),A(.012f,h-w),0x97b1a3);
            Solid(f,(start+end)*.5f,p,end-start+.072f,.059f);
        }
        void Chalkboard(Frame f,float x,float p,int style){
            float y=f.Soil(x,p);
            int stripe=style==0?0xc99a60:style==1?0xab6d4f:0x608a80;
            void B(float u,float h,float d,float w,float k,float l,int c,int shader=0)=>
                Box(f,x+u,y+h,p+d,w,k,l,c,shader);
            for(int j=-1;j<2;j+=2){
                Shape(f.Point(x+j*.228f,y,p-.202f),f.Point(x+j*.228f,y+1.02f,p),.046f,.059f,Iron);
                Shape(f.Point(x+j*.228f,y,p+.221f),f.Point(x+j*.228f,y+1.02f,p),.046f,.059f,Iron);
            }
            Shape(f.Point(x,y+.19f,p+.181f),f.Point(x,y+.998f,p+.035f),.421f,.042f,0x434a46);
            B(0,.629f,.183f,.36f,.548f,.012f,0x423e38);
            B(0,.845f,.191f,.343f,.093f,.007f,stripe);
            // Chalk linework, not readable menu text copied from the reference.
            for(int i=0;i<5;i++){
                B(-.042f,.754f-i*.068f,.192f,.17f+(i%3)*.035f,.014f,.009f,0xcdc0a3);
                B(.127f,.754f-i*.068f,.194f,.048f,.013f,.008f,stripe);
            }
            Solid(f,x,p,.504f,.384f);
        }

        public void Build(Transform parent){
            // Two long roofs separated by the actual open central apron.
            // Corner return only on the already-paved west side. No side door to imply access.
            Canopy(north,0,27.46f,9,true,false);
            Canopy(north,53.42f,width-.36f,9,false,false);
            Canopy(west,8.52f,18.7267f,4,false,true);
            foreach(float x in new[]{2.16f,6.21f,10.22f,15.4f,19.51f,24.12f,27.03f})
                Planter(north,x,x==6.21f?3.14f:3.34f,(int)x,.68f);
            foreach(float x in new[]{54.41f,57.22f,61.42f,65.34f,69.91f,74.28f,78.97f})
                Planter(north,x,3.29f,(int)x,.69f);
            foreach(float x in new[]{9.34f,13.63f,17.92f})Planter(west,x,3.38f,(int)x,x>11?.76f:.63f);
            Planter(north,33.23f,2.52f,5,.88f);
            Planter(north,49.12f,2.82f,1,.92f);
            Screen(west,9.78f,13.18f,3.376f);
            Screen(west,14.01f,17.53f,3.376f);
            Screen(north,.692f,1.72f,3.38f);
            // Café / sweets at the west corner, a small uncovered bistro deck,
            // and the longer restaurant setup. Every group fits the same pavement.
            Dining(west,10.22f,1.75f,2,6);Dining(west,12.67f,1.47f,2,10,true);Dining(west,16.91f,1.59f,2,3);
            Dining(north,2.8f,1.66f,2,9);Dining(north,6.14f,1.65f,0,4);Dining(north,9.42f,1.87f,0,18,true);
            Dining(north,13.86f,1.86f,0,13);Dining(north,17.78f,1.76f,0,15);Dining(north,22.69f,1.92f,0,2,true);
            Dining(north,25.48f,1.77f,0,18);Chalkboard(north,28.27f,2.85f,0);
            Dining(north,29.83f,1.62f,2,8);Dining(north,34.92f,1.32f,2,10);
            Chalkboard(north,35.63f,2.39f,2);Chalkboard(north,51.25f,3.18f,1);
            Dining(north,48.81f,1.33f,1,16);Dining(north,55.37f,1.86f,1,7,true);
            Dining(north,59.86f,1.63f,1,14);Dining(north,63.85f,1.75f,1,11,true);
            Dining(north,68.67f,1.93f,1,18);Dining(north,72.59f,1.72f,1,20);
            Dining(north,76.66f,1.92f,1,21,true);
            solid.Finish("Obchodní dům · vybavení teras",parent);
            glass.Finish("Obchodní dům · markýzy a větrolam",parent,false,false).GetComponent<Renderer>().sharedMaterial=district.roomGlass;
            solid=glass=null; // mesh buffers do not have to survive for the route check
        }

        public bool Clear(District game){
            // Query the same static collision path as the walker. Keep a continuous
            // band of clearance, jogging around the existing lamp at (273,-96).
            for(int i=0;i<=320;i++){
                float x=width*i/320f;
                float p=4.73f+1.50f*Ramp(27.5f,31.25f,x)*(1-Ramp(32.75f,38f,x));
                for(int j=-4;j<=4;j++)if(game.Solid(North(x,p+j*.107f),.32f)){
                    Debug.LogWarning($"TERRACE north blocked x={x:F2} p={(p+j*.107f):F2}");return false;
                }
            }
            float w=D(west.a,north.a);
            for(int i=0;i<=41;i++)for(int j=-4;j<=4;j++)
                if(game.Solid(West(Lerp(8.15f,w,i/41f),5.46f+j*.107f),.32f)){Debug.LogWarning($"TERRACE west {i}/{j} blocked");return false;}
            for(int i=0;i<=20;i++)for(int j=-4;j<=4;j++){
                if(game.Solid(North(-i*.257f,4.73f+j*.107f),.32f)){Debug.LogWarning($"TERRACE north corner {i}/{j} blocked");return false;}
                if(game.Solid(West(w+i*.235f,5.46f+j*.107f),.32f)){Debug.LogWarning($"TERRACE west corner {i}/{j} blocked");return false;}
            }
            // Keep the entire turn into the threshold open. The 1.51 m throat
            // and its side panes are already checked by the main walk script.
            for(int i=-8;i<=8;i++)for(int j=0;j<=28;j++)
                if(game.Solid(room.At(i*.42f,-.91f-j*.2225f),.32f)){Debug.LogWarning($"TERRACE entry apron {i}/{j} blocked");return false;}
            for(int j=0;j<=32;j++)if(game.Solid(room.At(0,-.54f+j*.059f),.32f)){Debug.LogWarning($"TERRACE doorway {j} blocked");return false;}
            // Negative controls ensure a visible foot/planter cannot be ghosted.
            bool planter=game.Solid(North(2.16f,3.34f),.025f);
            bool post=game.Solid(North(27.46f,PostLine),.025f);
            bool screen=game.Solid(West((9.78f+13.18f)*.5f,3.376f),.025f);
            if(!planter||!post||!screen)Debug.LogWarning($"TERRACE solids planter={planter} post={post} screen={screen}");
            return planter&&post&&screen;
        }
    }
}
