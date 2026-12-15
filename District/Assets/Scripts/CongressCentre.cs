using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
using W=UnityEngine.Vector3;

sealed partial class Forms {
    // All coordinates are in the same world frame as the surveyed town meshes.
    // No new parcel, physical wall, entrance, tenant, light or Random sample.
    public static bool InstallCongress(V[] ring,V[] triangles,float top,float floor,System.Func<float,float,float> grade){
        // A new survey can change the order/simplification of the three lobes.
        // Fall back to the original shell rather than spanning the forecourt.
        if(ring.Length!=68||Abs(top-19.5f)>.05f||
           !At(0,419.42f,-80.08f)||!At(17,472.61f,-95.92f)||!At(30,477.46f,-110.71f)||
           !At(31,477.31f,-115.07f)||!At(52,467.62f,-126.41f)||!At(60,429.56f,-109.85f))
            return false;
        bool At(int index,float x,float z)=>(ring[index]-new V(x,z)).sqrMagnitude<.0025f;
        var root=new GameObject("Zlín / město / 40671845");
        var group=root.AddComponent<LODGroup>();
        Renderer Layer(bool close){
            var shell=new CongressShell(ring,triangles,top,floor,close,grade);
            return shell.mesh.Finish(close?"Kongresové centrum / Near":"Kongresové centrum / Far",root.transform)
                .GetComponent<MeshRenderer>();
        }
        group.fadeMode=LODFadeMode.None;
        group.SetLODs(new[]{new LOD(.82f,new[]{Layer(true)}),new LOD(0,new[]{Layer(false)})});
        group.RecalculateBounds();
        return true;
    }

    // One opaque Dusk mesh per level, no transparent shells or extra textures.
    sealed class CongressShell {
        public readonly Forms mesh=new();
        readonly V[] ring;
        readonly bool close;
        readonly System.Func<float,float,float> grade;
        readonly float top,baseY;
        const int Steel=0xbdc8cf,White=0xe6e5df,Frame=0x374853;
        static readonly V Centre=new(448.12f,-98.62f),Axis=new(.72968f,-.68379f),Across=new(-Axis.y,Axis.x);
        static readonly V Rotunda=new(476.58f,-132.0f);
        static W P(V a,float y)=>new(a.x,y,a.y);
        static V Left(V a)=>new(-a.y,a.x);
        static V Polar(float a)=>new(Cos(a),-Sin(a));
        static V Oval(float angle)=>Centre+35.25f*Cos(angle)*Axis+21.15f*Sin(angle)*Across;

        public CongressShell(V[] outline,V[] triangles,float attic,float floor,bool detailed,System.Func<float,float,float> ground){
            ring=outline;top=attic;baseY=floor-1.6f;close=detailed;grade=ground;
            // Small hall and restaurant terrace: keep the exact footprint, but
            // drop the five fictional office storeys above the rounded annexes.
            float terrace=top-9.78f;
            // Only the two back lobes need this lid. A full-size footprint
            // here would slice through the recessed glass folds on the west.
            for(int i=0;i<triangles.Length;i+=3){
                V a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                if(Max(a.x,Max(b.x,c.x))>=ring[17].x)
                    mesh.Triangle(P(a,terrace),P(b,terrace),P(c,terrace),0xa4a8a6,Stone);
            }
            for(int i=17;i<52;i++)Bay(ring[i],ring[i+1],baseY,terrace,true,i==50||i==51);
            for(int i=52;i<60;i++)Bay(ring[i],ring[i+1],baseY,top,false,i==54);
            for(int i=60;i<65;i++)Fold(ring[i],ring[i+1]);
            for(int i=65;i<75;i+=2)Fold(ring[i%68],ring[(i+2)%68],ring[(i+1)%68]);
            for(int i=7;i<17;i++)Fold(ring[i],ring[i+1]);
            // Behind the two lower volumes the upper hall continues its oval.
            V prev=ring[17];
            for(int j=1;j<=10;j++){
                V a=j switch{
                    4=>ring[30],5=>ring[31],10=>ring[52],
                    _=>Oval(Lerp(62.8f,-19.2f,j*.1f)*Deg2Rad)
                };
                Bay(prev,a,terrace-.32f,top,false,false);
                prev=a;
            }
            Restaurant(terrace);
            Canopy();
        }

        // Open ends terminate in nodes, not coincident fans of end caps.
        void Spar(W a,W b,float radius,int ink,int sides=4){
            var d=(b-a).normalized;
            var u=W.Cross(d,Abs(d.y)>.9f?W.right:W.up).normalized*radius;
            var v=W.Cross(d,u);var x=u;
            for(int i=1;i<=sides;i++){
                float angle=2*PI*i/sides;
                W y=i==sides?u:Cos(angle)*u+Sin(angle)*v;
                mesh.Face(a+x,a+y,b+y,b+x,ink,Metal,0);
                x=y;
            }
        }
        void Band(V a,V b,float lo,float hi,int ink,int kind=0,float light=0)=>
            mesh.Elevation(P(a,lo),P(b,lo),hi-lo,ink,kind,light);

        // A pair of sandblasted glass-block panels forms a shallow V. Folds
        // point INTO the footprint: the bike rack and footpaths stay clear.
        void Fold(V a,V b,V? shoulder=null){
            float sill=top-16.2f;
            V m=(shoulder??((a+b)*.5f))-.74f*Left((b-a).normalized);
            // A continuous stone footing follows the actual collision ring,
            // including the five two-segment corners. Keep the recess above it.
            float Height(V p)=>Max(sill,grade(p.x,p.y)+.56f);
            float cap=Height(m);
            if(shoulder.HasValue){
                Skirt(a,shoulder.Value);Skirt(shoulder.Value,b);
            }else Skirt(a,b);
            void Skirt(V p,V q){
                W left=P(p,Height(p)),right=P(q,Height(q));
                mesh.Face(P(p,baseY),P(q,baseY),right,left,0xb7b4aa,Stone,0);
                mesh.Triangle(left,right,P(m,cap),White,Stone);
            }
            Half(a,m,true);Half(m,b,false);
            if(close){
                Spar(P(a,baseY),P(a,top+.07f),.095f,Steel,6);
                Spar(P(m,sill),P(m,top),.064f,White);
            }
            void Half(V p,V q,bool forward){
                V n=Left((q-p).normalized);
                int frost=forward?0xb7c5c6:0x9cadb2;
                if(!close){
                    // Retain every major seam after the 13 x 13 joints
                    // disappear. Their average tint is baked into the panel.
                    frost=forward?0xadbdc0:0x96a6ac;
                    V line=p+n*.045f;
                    Band(line,line+(q-p).normalized*.13f,sill,top,White);
                }
                for(int row=0;row<6;row++){
                    float y=sill+row*2.7f;
                    int variation=row==2||row==4?0x0d0e0e:0;
                    Band(p,q,y,y+2.7f,frost-variation,0,.053f);
                    Band(p+n*.022f,q+n*.022f,y,y+.095f,Steel,Metal);
                    Band(p+n*.027f,q+n*.027f,y+.095f,y+.161f,0x637079);
                    if(!close)continue;
                    // Shallow, low-contrast joints; one continuous vertical
                    // strip across six tiers, never individual block meshes.
                    for(int j=1;j<13;j++){
                        float h=y+j*2.7f/13;
                        Band(p+n*.009f,q+n*.009f,h,h+.025f,0x798e97);
                    }
                }
                if(close)for(int j=1;j<13;j++){
                    V x=V.Lerp(p,q,j/13f)+n*.014f;
                    Band(x,x+.025f*(q-p).normalized,sill,top,0x718992);
                }
                Band(p+n*.03f,q+n*.03f,top-.12f,top,Steel,Metal);
                mesh.Triangle(P(Centre,top),P(p,top),P(q,top),0x889299,Roof);
            }
        }

        // Mullioned foyer glazing and the comparatively dark band of blinds.
        // The narrow metal head stays above eye level. Doors remain closed.
        void Bay(V a,V b,float lo,float hi,bool low,bool doors){
            V n=Left((b-a).normalized);
            int count=Max(1,RoundToInt((b-a).magnitude/1.53f));
            float sill=lo<top-12?top-10.54f:lo;
            if(lo<sill){
                Band(a,b,lo,sill,0x475f69,Window,.045f);
                Band(a+n*.018f,b+n*.018f,top-13.29f,top-13.13f,0x707877,Metal);
            }
            if(low){
                Band(a,b,sill,hi-.38f,Frame);
                Band(a,b,hi-.38f,hi,White,Metal);
            }else{
                float middle=top-5.77f;
                Band(a,b,sill,middle,close?0x17222c:0x21303b);
                Band(a,b,middle,hi,0x233440,Metal);
                Band(a+n*.018f,b+n*.018f,middle-.055f,middle+.047f,0x101d29);
                Band(a+n*.028f,b+n*.028f,sill,sill+.105f,Steel,Metal);
                mesh.Triangle(P(Centre,top),P(a,top),P(b,top),0x889299,Roof);
                if(close)for(int j=0;j<count*4;j++){
                    V start=V.Lerp(a,b,j/(4f*count))+.035f*n;
                    Band(start,start+(b-a)*(.28f/(4*count)),sill,middle,0x384651);
                }
            }
            for(int j=0;j<count;j++){
                V p=V.Lerp(a,b,(float)j/count),q=V.Lerp(a,b,(j+1f)/count);
                if(close){
                    Spar(P(p+.041f*n,lo),P(p+.041f*n,hi),.052f,low?0x52636c:Frame);
                    if(lo<sill){
                        Band(p+n*.026f,q+n*.026f,sill-.28f,sill-.22f,0x969f9e,Metal);
                        if(doors){
                            V handle=V.Lerp(p,q,j%2==0?.86f:.14f)+n*.058f;
                            Spar(P(handle,top-12.72f),P(handle,top-11.81f),.038f,White);
                            Band(p+n*.024f,q+n*.024f,top-12.14f,top-12.08f,0xe3e1c4);
                        }
                    }
                }else Band(p+.024f*n,p+.024f*n+.06f*(q-p),lo,hi,Frame);
            }
            V over=n*(low?.15f:.11f);
            Band(a+over,b+over,hi-.17f,hi+.018f,White,Metal);
            mesh.Face(P(a+over,hi+.018f),P(b+over,hi+.018f),P(b,hi),P(a,hi),Steel,Metal,0);
            mesh.Face(P(a,hi-.17f),P(b,hi-.17f),P(b+over,hi-.17f),P(a+over,hi-.17f),Frame,Metal,0);
        }

        void Restaurant(float y){
            // 16 m circular glazed crown on its own oval terrace, not the
            // neighbouring library atrium. 24 ribs share the upper ring.
            const int bays=24;
            int rows=close?5:3;
            for(int j=0;j<bays;j++){
                V p=Polar(2*PI*j/bays),q=Polar(2*PI*(j+1)/bays);
                W Dome(V v,float t){
                    float a=1.425f*t;
                    return P(Rotunda+v*(8*Cos(a)),y+.31f+3.68f*Sin(a));
                }
                Band(Rotunda+p*8,Rotunda+q*8,y,y+.31f,Frame,Metal);
                W a=Dome(p,0),b=Dome(q,0);
                for(int row=1;row<=rows;row++){
                    W c=Dome(q,(float)row/rows),d=Dome(p,(float)row/rows);
                    int ink=row==1?0x25424c:row==2?0x315563:0x547381;
                    mesh.Face(a,b,c,d,ink,Metal,0);
                    if(close){
                        Spar(a,d,.049f,0x223844);
                        if(row==2||row==4)Spar(c,d,.037f,Frame);
                    }
                    a=d;b=c;
                }
                mesh.Triangle(a,b,P(Rotunda,y+4),0x657681,Metal);
            }
        }

        void Canopy(){
            // Twin shallow arches, then a set of independently bowed ribs.
            // Fixed perimeter nodes keep the silhouette stable across LOD.
            const int bays=16;
            W Spine(float t,float side){
                float bow=1-t*t;
                return P(Centre+Axis*(32*t)+Across*(side*(.42f+2.32f*bow)),top+.32f+6.87f*bow);
            }
            float Angle(float t)=>PI*t+.117f*Sin(2*PI*t);
            W Edge(float t,float side,float outset,float h){
                float a=side*Angle(t);
                V n=(21.15f*Cos(a)*Axis+35.25f*Sin(a)*Across).normalized;
                return P(Oval(a)+outset*n,top+h);
            }
            for(int side=-1;side<=1;side+=2)
            for(int j=0;j<bays;j++){
                float u=(float)j/bays,v=(j+1f)/bays,m=(u+v)*.5f;
                W l=Spine(1-2*u,side),r=Spine(1-2*v,side);
                Spar(l,r,.305f,Steel,close?8:4);
                if(close&&side==1){
                    Spar(l,Spine(1-2*u,-1),.093f,Steel);
                    Spar(l,Spine(1-2*v,-1),.085f,Steel);
                }
                W root=W.Lerp(l,r,.5f);
                W foot=Edge(u,side,-.93f,.15f),end=Edge(v,side,-.93f,.15f);
                W tip=Edge(m,side,1.05f,2.16f);
                W lower=Edge(m,side,-1.7f,.13f);
                // Recessed silver veil leaves daylight through the truss tips.
                // Winding follows each side separately.
                W Veil(float s,float t){
                    float a=side*Angle(s);
                    return P(Centre+t*(Oval(a)-Centre),top+.14f+4.16f*(1-t*t));
                }
                int layers=close?4:2;
                for(int k=0;k<layers;k++){
                    float x=.95f*k/layers,y=.95f*(k+1)/layers;
                    float a=side==1?v:u,b=side==1?u:v;
                    W w=Veil(a,y),z=Veil(b,y);
                    int ink=j%3==0?0xcad3da:0xd9dfe1;
                    if(k==0)mesh.Triangle(Veil(a,0),w,z,ink,Metal);
                    else mesh.Face(Veil(a,x),w,z,Veil(b,x),ink,Metal,0);
                }
                Spar(root,tip,.097f,White);
                Spar(foot,tip,.077f,Steel);
                Spar(end,tip,.077f,Steel);
                if(!close)continue;
                Spar(foot,end,.082f,Steel);
                Spar(W.Lerp(foot,tip,.45f),W.Lerp(end,tip,.45f),.044f,Frame);
                Spar(tip,lower,.061f,Steel);
                // A light triangular frame between the high projecting
                // chord and each curved lower chord, not a row of spikes.
                void Bow(W anchor){
                    W prev=root;
                    for(int step=1;step<=3;step++){
                        float w=step/3f;
                        W a=W.Lerp(root,anchor,w)+W.up*(3.28f*w*(1-w));
                        Spar(prev,a,.079f,Steel);
                        if(step<3)Spar(a,W.Lerp(root,tip,w),.049f,0xaab5be);
                        prev=a;
                    }
                }
                Bow(foot);Bow(end);
                Spar(tip,Edge(m,side,-.28f,0),.041f,0xa6b2b8);
            }
        }
    }
}
