using UnityEngine;
using static UnityEngine.Mathf;
using Zlin.Vehicles;

// Left/right panels share a drawing; flip winding, never the light normal.
// Everything stays in the car's vertex-colour mesh, including anodised trim.
sealed partial class Forms {
    public void Panel(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outside,int ink,int material=0,float glow=0){
        if(Vector3.Dot(Vector3.Cross(b-a,c-a),outside)<0)Face(d,c,b,a,ink,material,glow);
        else Face(a,b,c,d,ink,material,glow);
    }
}

public partial class District {
    // All stations in metres, relative to the original axles, belt and roof.
    // The rolling hub and parked hub use the same local geometry. No scene
    // queries, transforms or per-frame updates belong to a shell.
    sealed class Coachwork {
        const int Trim=0x141923,Seal=0x0b1118,Light=0xcad4d7,Alloy=0x87939d;
        const int Enamel=12,Pane=19,Satin=20;
        readonly Forms b;
        readonly Body f;
        readonly int style,paint;
        readonly bool suv,hatch,moving,rack;
        readonly int[] lamps;
        readonly float w,l,y,h,q,sill,shoulder,roof,baseGlass;
        static readonly int[] sides={-1,1};
        static readonly float[] columns={0,.161f,.237f,.333f,.57f,.69f,.825f,.886f,.919f,1};

        public Coachwork(Forms b,Body f,int style,int paint,bool moving,int[] lamps){
            this.b=b;this.f=f;this.style=style;this.lamps=lamps;this.moving=moving;
            suv=style==3;hatch=style==5;rack=style==2&&paint==colors[2];
            this.paint=suv&&paint==colors[3]?0xac1e1b:paint;
            w=f.w;l=f.l;y=f.belt;h=f.height;q=f.corner;
            sill=suv?.228f:.164f;shoulder=y-.082f;
            roof=w*(suv?.782f:hatch?.865f:.805f);baseGlass=w*.933f;
        }

        public void Build(){
            b.Box(0,sill+.04f,0,w*1.48f,.08f,(l-q)*2,Seal);
            b.LoftStrip(paint,Enamel,lamps!=null?8:0,(shoulder,w,-l,l,q),
                (y-.049f,w-.009f,-l+.019f,l-.047f,q),
                (y,baseGlass+.009f,f.back-.022f,l-.146f,q*.62f));
            foreach(int sign in sides){
                Flank(sign);
                End(sign);
                Cabin(sign);
            }
            Bonnet();
            Cap();
            if(!moving)foreach(float at in new[]{f.rear,f.front})Wheels(b,style,w,at,f.r);
        }

        // Real apertures: trace the sill over two recessed wheel tubs instead
        // of drawing a black outline and letting the tyre poke through a door.
        void Flank(int s){
            var outwards=Vector3.right*s;
            Vector3 P(float z,float a,float dx=0)=>new(s*(w+dx),a,z);
            float r=f.r,R=r+(suv?.049f:.033f);
            float far=l-q;
            void Skin(float z0,float a0,float z1,float a1,bool arch){
                float lip=arch?(suv?.068f:.027f):suv?.108f:.061f;
                float high=shoulder-.034f;
                int edge=suv||!arch?Trim:paint;
                void Strip(float a,float c,float d,float e,float da,float dc,int col,int finish=0){
                    b.Panel(P(z0,a,da),P(z1,d,da),P(z1,e,dc),P(z0,c,dc),outwards,col,finish);
                }
                Strip(a0,a0+lip,a1,a1+lip,.001f,.024f,edge,suv?0:Enamel);
                Strip(a0+lip,a0+lip+.014f,a1+lip,a1+lip+.014f,.024f,-.004f,suv?0x434954:paint,Enamel);
                float crease=hatch?-.005f:-.012f;
                Strip(a0+lip+.014f,high,a1+lip+.014f,high,-.004f,crease,paint,Enamel);
                Strip(high,shoulder,high,shoulder,crease,0,paint,Enamel);
                b.Panel(P(z0,a0),P(z0,a0,-.253f),P(z1,a1,-.253f),P(z1,a1),-Vector3.up,Seal);
            }
            float last=-far;
            foreach(float axle in new[]{f.rear,f.front}){
                float start=axle-R;
                int steps=start-last>1?8:1;
                for(int i=0;i<steps;i++)Skin(Lerp(last,start,i/(float)steps),sill,Lerp(last,start,(i+1f)/steps),sill,false);
                foreach(int dir in sides){
                    float z=axle+dir*R;
                    b.Panel(P(z,sill),P(z,sill,-.253f),P(z,r,-.253f),P(z,r),new(0,0,-dir),Seal);
                    b.Panel(P(z,sill),P(z,r),P(z+dir*.046f,r),P(z+dir*.046f,sill),outwards,Trim);
                }
                for(int j=0;j<20;j++){
                    float a=PI*j/20,c=PI*(j+1)/20;
                    Skin(axle-R*Cos(a),r+R*Sin(a),axle-R*Cos(c),r+R*Sin(c),true);
                }
                last=axle+R;
            }
            Skin(last,sill,far,sill,false);

            float gap=f.front-f.rear-2*R,mid=(f.front+f.rear)*.5f;
            if(hatch)b.Box(s*(w+.006f),.467f,mid,.025f,.061f,gap,Trim);
            else b.Box(s*(w+.016f),sill+.074f,mid,.022f,.023f,gap-.075f,suv?Alloy:Light);
            float doorBottom=sill+(suv?.139f:.099f),frontSeam=f.cowl-.235f;
            void Seam(float x0,float a0,float x1,float a1)=>
                b.Rod(P(x0,a0,-.004f),P(x1,a1,-.004f),.006f,Trim,0,5);
            Seam(-.19f,doorBottom,-.19f,shoulder);
            Seam(frontSeam-.054f,doorBottom,frontSeam,shoulder);
            float corner=f.rear+R+.093f;
            Seam(corner,doorBottom,corner-.053f,r+.108f);
            Seam(corner-.053f,r+.108f,-1.035f,shoulder);
            Seam(corner,doorBottom,frontSeam-.054f,doorBottom);
            foreach(float z in new[]{-.049f,-.84f}){
                b.Box(s*(w+.005f),y-.121f,z,.019f,.044f,.19f,Trim);
                b.Box(s*(w+.018f),y-.111f,z,.032f,.026f,.163f,hatch?0x535965:Light,Satin);
            }
            float mirror=f.cowl-.356f;
            b.Rod(P(mirror+.069f,y+.028f,-.052f),P(mirror,y+.099f,.102f),.029f,Trim,0,6);
            b.Box(s*(w+.102f),y+.115f,mirror,.208f,.089f,.136f,Trim,0,0,0,.92f);
            b.Box(s*(w+.102f),y+.152f,mirror+.019f,.206f,.058f,.119f,hatch?Trim:paint,Enamel,0,0,.71f);
            b.Box(s*(w+.102f),y+.115f,mirror-.069f,.162f,.055f,.012f,0x61778e,Pane);
        }

        // Draw the grille, lamps and bumper as contours ON the rounded nose
        // and tail. Each strip samples the same corner breaks as the panel.
        void End(int end){
            bool front=end>0;
            float tangent=1-q/w;
            float band=hatch?.388f:suv?.428f:.337f;
            foreach(int s in sides){
                Vector3 Point(float u,float a,float depth){
                    float angle=Clamp01((u-tangent)/(1-tangent))*PI*.5f;
                    return new(s*(Min(u,tangent)*w+Sin(angle)*(q+depth)),a,end*(l-q+Cos(angle)*(q+depth)));
                }
                void Band(float left,float right,float lo,float hi,float depth,int ink,int finish=0,float light=0,float rake=0){
                    if(right<=left)return;
                    float a=left;
                    void To(float c){
                        if(c<=a)return;
                        float t0=(a-left)/(right-left)*rake,t1=(c-left)/(right-left)*rake;
                        b.Panel(Point(a,lo+t0,depth),Point(c,lo+t1,depth),Point(c,hi+t1,depth),Point(a,hi+t0,depth),new(s,0,end),ink,finish,light);
                        a=c;
                    }
                    if(lamps!=null)for(int j=1;j<=4;j++)To(Min(right,j*tangent/5));
                    for(int j=0;j<=8;j++)To(Min(right,tangent+j*(1-tangent)/8));
                    To(right);
                }
                Band(0,1,sill,band,0,Trim);
                Band(0,1,band,shoulder,0,paint,Enamel);
                if(hatch){
                    Band(0,1,band-.071f,band+.069f,.016f,0x2d333b);
                    Band(0,1,band+.028f,band+.048f,.021f,0x656971);
                }else{
                    Band(0,.625f,sill+.011f,sill+.061f,.012f,suv?Alloy:0x3e454f,Satin);
                    Band(.67f,.924f,sill+.08f,sill+.112f,.013f,front?Alloy:0x8c1f22);
                }
                float top=shoulder-(hatch?.045f:.028f);
                if(front){
                    float inner=hatch?.46f:suv?.425f:.468f;
                    Band(0,inner,top-(suv?.238f:.164f),top,.009f,Seal);
                    Band(0,inner,top-.021f,top,.013f,hatch?0x44454b:Alloy,Satin);
                    for(int j=1;j<=3;j++)Band(0,inner-.027f,top-.047f*j-.006f,top-.047f*j+.005f,.016f,suv?0x545e68:Trim);
                    Band(0,.582f,band-.063f,band,.014f,Seal);
                    if(!hatch){
                        Band(0,.539f,band+.022f,band+.179f,.012f,Seal);
                        for(int j=0;j<3;j++)
                            Band(0,.527f,band+.044f+j*.047f,band+.055f+j*.047f,.018f,0x434d59);
                    }
                    if(suv){
                        Band(.655f,.857f,.486f,.724f,.014f,Trim);
                        Band(.721f,.771f,.521f,.665f,.017f,Alloy);
                    }
                }else{
                    Band(0,hatch?.599f:.463f,top-.093f,top-.051f,.009f,Trim);
                    if(suv)Band(0,.463f,top-.084f,top-.066f,.014f,0x811121);
                    Band(0,.36f,top-.275f,top-.111f,.012f,hatch?Trim:0x383a41);
                }
                float baseY=front?(hatch?.379f:suv?.537f:.443f):top-.193f;
                float plate=.234f/w;
                Band(0,plate+.014f,baseY-.067f,baseY+.067f,.028f,Seal);
                Band(0,plate,baseY-.054f,baseY+.054f,.032f,0xe8e5d7);
                if(s==-end)Band(plate-.035f,plate,baseY-.054f,baseY+.054f,.035f,0x1e4585);
                for(int i=0;i<3;i++)Band(.024f+i*.067f,.056f+i*.067f,baseY-.026f,baseY+.026f,.036f,0x54575e);

                float a=front?(hatch?.466f:suv?.417f:.467f):hatch?.569f:suv?.379f:.641f;
                float tall=hatch?.156f:suv?.114f:front?.133f:.238f;
                float rise=hatch?0:suv?.054f:.039f;
                float line=top-rise;
                Band(a-.025f,.964f,line-tall-.02f,line+.021f,.017f,Seal,0,0,rise);
                int lamp=(s<0?BodyWear.LeftHead:BodyWear.RightHead)+(front?0:2),first=b.VertexCount;
                float glow=moving?(front?2.45f:1.75f):0;
                if(hatch){
                    Band(a,.833f,line-tall,line,.023f,front?0xc2b99b:0x9b1820,Satin,glow*.42f);
                    Band(.837f,.95f,line-tall,line,.023f,0xc67316,Satin,glow*.1f);
                    Band(a+.014f,.81f,line-.085f,line-.032f,.029f,front?0xffecb9:0xef332b,0,glow);
                    if(!front)Band(a,.742f,line-tall,line-.101f,.027f,0xbfb8a7);
                }else{
                    Band(a,.927f,line-tall,line,.022f,front?0x364554:0x701125,Satin,0,rise);
                    Band(a,.91f,line-.036f,line,.03f,front?0xe9f9ff:0xff2b21,0,glow,rise);
                    if(front){
                        for(int j=0;j<2;j++){
                            float u=a+.042f+j*.14f,z=line-.082f+j*.017f;
                            Band(u,u+.103f,z,z+.034f,.031f,0xfcf1ce,0,glow);
                        }
                    }else{
                        Band(.813f,.91f,line-tall+rise,line+rise-.022f,.031f,0xf22726,0,glow);
                        Band(a,.806f,line-tall+.005f,line-tall+.038f,.032f,suv?0xff2f26:0xd9c8b7,0,glow*.57f,rise*.55f);
                    }
                }
                if(lamps!=null){lamps[2*lamp]=first;lamps[2*lamp+1]=b.VertexCount-first;}
            }
        }

        // The panes are not blue boxes: a shallow convex windscreen, dark
        // frit borders, cool upper reflection and a continuous pillar reveal.
        void Cabin(int sign){
            float Width(float t)=>Lerp(baseGlass,roof,t);
            float Height(float t)=>Lerp(y,h-.089f,t);
            float edge=hatch?.058f:suv?.145f:.102f;
            float Station(int end,float t)=>end>0?Lerp(f.cowl,f.brow,t):Lerp(f.back,f.tail,t);
            float Bow(float u)=>u*u*(.48f+.52f*u*u);
            Vector3 Window(int end,float u,float t,float depth=0)=>new(
                Width(t)*u,Height(t)+depth,Station(end,t)+end*(depth-edge*Bow(u)));
            bool front=sign==1;
            foreach(int s in sides){
                // Head restraints and dash read as darker shapes IN the
                // curved glazing; no second transparent shell or painted driver.
                void Across(float from,float to,int color,int kind,int seat=0){
                    for(int i=1;i<columns.Length;i++){
                        float a=s*columns[i-1],z=s*columns[i];
                        bool pillar=i==columns.Length-1,mask=i==columns.Length-2;
                        bool silhouette=seat==1&&i>=3&&i<=5||seat==2&&i==4;
                        int pigment=silhouette?0x15222e:color;
                        b.Panel(Window(sign,a,from),Window(sign,z,from),Window(sign,z,to),Window(sign,a,to),
                            new(0,0,sign),pillar?paint:mask?Seal:pigment,pillar?Enamel:mask?0:kind);
                    }
                }
                Across(0,.086f,Seal,0);
                Across(.086f,.22f,front?0x18202d:0x151d27,Pane);
                Across(.22f,.33f,front?0x35485d:0x273446,Pane,1);
                Across(.33f,.492f,front?0x35485d:0x273446,Pane,2);
                Across(.492f,.787f,front?0x35485d:0x273446,Pane);
                Across(.787f,.924f,front?0x253442:0x1d2634,Pane);
                Across(.924f,1,Seal,0);
                if(front){
                    b.Rod(Window(1,s*.14f,.041f,.009f),Window(1,s*.63f,.107f,.012f),.014f,Trim,0,5);
                    b.Rod(Window(1,s*.42f,.088f,.013f),Window(1,s*.812f,.125f,.013f),.012f,Seal,0,5);
                }
            }
            if(front){
                b.Panel(Window(1,-.14f,.753f,.006f),Window(1,.14f,.753f,.006f),
                    Window(1,.119f,.839f,.006f),Window(1,-.119f,.839f,.006f),new(0,0,1),Trim,Pane);
            }else{
                b.Rod(Window(-1,0,.063f,.019f),Window(-1,.372f,.272f,.018f),.02f,Trim,0,5);
                b.Rod(Window(-1,.016f,.169f,.019f),Window(-1,.697f,.329f,.019f),.017f,Seal,0,6);
            }
            Vector3 Side(float u,float t)=>new(sign*Width(t),Height(t),
                Lerp(Station(-1,t)+edge,Station(1,t)-edge,u));
            float back=suv?.112f:hatch?.151f:.077f;
            float post=hatch?.273f:.316f,driver=hatch?.592f:.62f;
            void Panel(float a,float c,int col,int finish,bool window=false){
                void Draw(float lo,float hi,int shade,int kind){
                    b.Panel(Side(a,lo),Side(c,lo),Side(c,hi),Side(a,hi),Vector3.right*sign,shade,kind);
                }
                Draw(0,.047f,hatch?Trim:Alloy,Satin);
                Draw(.047f,.103f,window?Seal:col,window?0:finish);
                Draw(.103f,.873f,col,finish);
                Draw(.873f,.947f,window?Seal:col,window?0:finish);
                Draw(.947f,1,suv?Trim:paint,Enamel);
            }
            Panel(0,back,suv?Trim:paint,Enamel);
            Panel(back,post,0x151e2c,Pane,true);
            Panel(post,post+.033f,hatch?paint:Seal,hatch?Enamel:0);
            Panel(post+.033f,driver,0x243546,Pane,true);
            Panel(driver,driver+.049f,hatch?paint:Seal,hatch?Enamel:0);
            Panel(driver+.049f,.966f,0x344656,Pane,true);
            Panel(.966f,1,paint,Enamel);
            if(hatch){
                for(int i=0;i<3;i++)b.Rod(Side(.033f,.315f+i*.096f)+Vector3.right*(.005f*sign),
                    Side(.113f,.315f+i*.096f)+Vector3.right*(.005f*sign),.012f,Trim,0,4);
            }
        }

        void Bonnet(){
            foreach(int side in sides){
                Vector3 P(float u,float t,float lift){
                    float top=hatch?.032f:suv?.067f:.054f;
                    return new(side*u*Lerp(baseGlass*.88f,baseGlass*(suv?.744f:.823f),t),
                        y+Lerp(top,.013f,t)+lift,Lerp(f.cowl+.026f,l-.172f,t));
                }
                void Plane(float u0,float lift0,float u1,float lift1,int col){
                    b.Panel(P(u0,0,lift0),P(u1,0,lift1),P(u1,1,lift1),P(u0,1,lift0),Vector3.up,col,Enamel);
                    b.Panel(P(u0,0,lift0),P(u1,0,lift1),P(u1,0,lift1)-Vector3.up*.113f,
                        P(u0,0,lift0)-Vector3.up*.113f,new(0,0,-1),Trim);
                    b.Panel(P(u0,1,lift0),P(u1,1,lift1),P(u1,1,lift1)-Vector3.up*.084f,
                        P(u0,1,lift0)-Vector3.up*.084f,new(0,0,1),col,Enamel);
                }
                float crown=hatch?.003f:.018f;
                Plane(0,.003f,.55f,.002f,paint);
                Plane(.55f,.002f,.7f,crown,paint);
                Plane(.7f,crown,.948f,-.004f,paint);
                Plane(.948f,-.004f,.96f,-.004f,Trim);
                Plane(.96f,-.004f,1.08f,-.066f,paint);
                if(hatch){
                    for(int j=0;j<3;j++)b.Rod(P(.095f,.043f+j*.041f,.005f),
                        P(.528f,.043f+j*.041f,.005f),.008f,Trim,0,4);
                }
            }
        }

        void Cap(){
            int cap=suv?0x222836:paint;
            float a=f.tail,z=f.brow;
            b.Loft(cap,Enamel,(h-.105f,roof+.01f,a-.017f,z+.013f,.089f),
                (h-.029f,roof-.024f,a+.017f,z-.013f,.142f),(h,roof-.094f,a+.122f,z-.083f,.147f));
            if(suv){
                b.Loft(Seal,0,(h-.01f,roof-.151f,a+.299f,z-.156f,.116f),(h+.007f,roof-.165f,a+.313f,z-.17f,.103f));
                foreach(var section in new[]{(a+.35f,-.476f),(-.415f,z-.209f)})
                    b.Loft(0x2d3e50,13,(h+.005f,roof-.202f,section.Item1,section.Item2,.058f),
                        (h+.011f,roof-.206f,section.Item1+.004f,section.Item2-.004f,.05f));
            }
            if(!hatch){
                b.Loft(cap,Enamel,(h-.105f,roof-.024f,a-.118f,a+.097f,.053f),
                    (h-.044f,roof-.019f,a-(suv?.201f:.152f),a+.087f,.056f));
                b.Box(0,h-.074f,a-(suv?.177f:.128f),.579f,.026f,.027f,0xbb2422,0,moving?.34f:0);
            }
            foreach(int side in sides){
                float x=(roof-.091f)*side;
                if(hatch)b.Rod(new(x,h-.025f,a+.062f),new(x,h-.025f,z-.043f),.016f,Trim,0,5);
                else{
                    b.Box(x,h+.007f,a+.301f,.083f,.085f,.213f,Trim,0,0,0,.68f);
                    b.Box(x,h+.007f,z-.298f,.083f,.085f,.213f,Trim,0,0,0,.68f);
                    b.Rod(new(x,h+.046f,a+.277f),new(x,h+.046f,z-.281f),.026f,Light,0,7);
                    b.Rod(new(x,h+.046f,a+.277f),new(x,h-.024f,a+.096f),.027f,Alloy,0,6);
                    b.Rod(new(x,h+.046f,z-.281f),new(x,h-.025f,z-.104f),.027f,Alloy,0,6);
                }
            }
            if(hatch)b.Rod(new(0,h-.008f,a+.222f),new(0,h+.309f,a-.083f),.011f,Seal,0,5,.43f);
            else if(!rack)b.Rod(new(0,h-.013f,a+.239f),new(0,h+.124f,a+.131f),.046f,Trim,0,7,.069f);
            if(!rack)return;
            foreach(float at in new[]{-1.39f,-.11f})b.Box(0,h+.068f,at,1.317f,.052f,.085f,Trim);
            b.Loft(Trim,Satin,(h+.086f,.303f,-1.62f,.329f,.173f),(h+.206f,.401f,-1.651f,.44f,.246f));
            b.Loft(0x3c4653,Enamel,(h+.203f,.407f,-1.66f,.452f,.246f),(h+.332f,.389f,-1.601f,.328f,.221f),
                (h+.403f,.303f,-1.457f,.019f,.208f));
            foreach(int side in sides)b.Rod(new(.172f*side,h+.403f,-1.294f),new(.172f*side,h+.403f,-.168f),.014f,Alloy,0,6);
        }

        // Radial cross-sections instead of overlapping cylinders. Tread,
        // sidewall, rolled rim, shadow cavity and machined faces are concentric
        // around the original spin pivot; pitch and dish differ by car.
        public static void Wheels(Forms b,int style,float w,float z,float r){
            bool old=style==5,suv=style==3;
            float rim=old?.605f:suv?.712f:.678f;
            foreach(int side in sides){
                Vector3 axis=Vector3.right*side;
                Vector3 P(float dx,float radius,float t)=>new(side*(w+dx),r+r*radius*Sin(t),z+r*radius*Cos(t));
                void Ring(float x0,float r0,float x1,float r1,int ink,int material=0){
                    for(int i=0;i<28;i++){
                        float a=PI*i/14,c=PI*(i+1)/14;
                        Vector3 normal=axis*(r1-r0)+new Vector3(0,Sin(a),Cos(a))*(x0-x1);
                        b.Panel(P(x0,r0,a),P(x0,r0,c),P(x1,r1,c),P(x1,r1,a),normal,ink,material);
                    }
                }
                Ring(-.192f,1,-.192f,.012f,Seal);
                Ring(-.003f,1,-.192f,1,0x14161b);
                Ring(.027f,.907f,-.003f,1,0x242631);
                Ring(.031f,rim,.027f,.907f,0x1b1e25);
                Ring(.036f,rim-.053f,.031f,rim,Light,Satin);
                Ring(.01f,rim-.065f,.036f,rim-.053f,Alloy,Satin);
                Ring(.01f,.018f,.01f,rim-.065f,Trim);
                float hub=old?.341f:.217f;
                int spokes=old?11:suv?5:7;
                for(int j=0;j<spokes;j++){
                    float a=2*PI*j/spokes,delta=old?0:suv?.267f:.087f;
                    float inner=old?.249f:suv?.383f:.229f,outer=old?.169f:suv?.104f:.073f;
                    float reach=rim-.044f;
                    var edge=P(.047f,hub,a);var tip=P(.035f,reach,a+delta);
                    b.Panel(P(.028f,hub,a-inner),edge,tip,P(.023f,reach,a+delta-outer),axis,old?Alloy:0x687683,Satin);
                    b.Panel(edge,P(.032f,hub,a+inner),P(.032f,reach,a+delta+outer),tip,axis,Light,Satin);
                }
                Ring(.052f,hub-.04f,.04f,hub,Alloy,Satin);
                Ring(.052f,.137f,.052f,hub-.04f,old?Alloy:Light,Satin);
                b.Rod(P(.031f,0,0),P(.056f,0,0),r*.138f,old?Trim:0x495567,0,12);
            }
        }
    }
}
