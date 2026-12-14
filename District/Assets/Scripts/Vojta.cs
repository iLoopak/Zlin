using UnityEngine;
using static UnityEngine.Mathf;

// Hero head, in millimetres. This is a sculpt in cross sections, not a projected
// image: a continuous surface runs from the philtrum to the back of the skull.
// The control columns below follow bridge, ala, eye, cheek and temporal ridge.
public partial class District {
    static class Vojta {
        // y, half-width, rear, then the depth of each control column
        static readonly float[] columns={0,5,10,15,20,26,32,40,47,54,60,66,71,75,78};
        static readonly float[,] sections={
            {-3,  9,  56,  74,74,74,74,73,73,73,72,72,71,70,69,69,68,67},
            { 0, 20,  35,  90,90,90,90,90,89,89,89,88,87,85,81,77,71,65},
            { 5, 33,  11,  98,98,98,98,97,96,96,94,91,88,84,78,70,59,48},
            {12, 47, -11, 100,101,101,101,100,99,97,94,90,85,78,70,57,45,36},
            {18, 54, -20, 101,102,102,101,100,98,94,90,83,75,67,57,45,32,23},
            {25, 62, -37,  98,99,99,99,97,95,91,85,77,67,58,50,40,29,17},
            {31, 64, -45,  97,98,99,99,97,95,92,86,79,69,58,49,39,26,13},
            {36, 65, -54, 102,103,103,101,99,96,94,89,83,72,61,51,39,25,11},
            {41, 66, -60, 106,106,105,104,101,98,96,90,84,75,62,52,40,24,10},
            {46, 67, -67, 107,108,107,105,103,99,96,91,85,77,65,54,41,23, 9},
            {52, 68, -74, 106,108,107,104,102,99,95,92,87,77,65,55,42,21, 7},
            {60, 69, -79, 104,107,106,102,100,97,95,93,89,80,68,56,41,23, 5},
            {65, 69, -82, 105,107,104,101,99,97,95,94,90,82,72,57,39,21, 4},
            {68, 70, -84, 111,110,105,105,101,97,96,95,92,84,74,60,41,22, 3},
            {71, 71, -85, 119,116,112,112,105,99,97,97,94,86,76,62,43,23, 2},
            {75, 72, -86, 125,123,116,114,106,99,98,98,96,89,79,65,46,24, 1},
            {79, 73, -89, 128,126,116,111,103,99,98,99,97,90,82,69,48,25, 1},
            {83, 74, -91, 126,123,112,106,100,98,99,99,97,92,84,72,51,26, 0},
            {91, 76, -95, 119,116,107,100,97,96,97,98,97,94,86,74,55,29, 0},
            {96, 77, -98, 116,113,104, 97,94,94,95,97,96,93,84,73,54,30, 0},
            {101,78,-101, 113,110,101, 95,93,94,94,93,92,90,82,70,53,30, 0},
            {106,78,-103, 110,106, 98, 93,93,94,95,93,89,85,78,67,51,30, 0},
            {111,78,-105, 107,103, 96, 93,94,95,96,93,89,83,74,63,49,29, 0},
            {116,77,-106, 105,103, 97, 95,93,93,94,92,89,84,74,62,48,29, 0},
            {121,77,-106, 106,106,104,102,99,98,97,95,92,87,77,64,48,29, 0},
            {126,77,-106, 108,109,110,108,106,105,103,100,95,89,78,65,47,29, 0},
            {132,77,-106, 109,109,108,107,105,104,102,98,94,89,79,65,47,28, 0},
            {141,77,-105, 107,107,107,106,104,102,100,96,92,86,77,63,46,27, 0},
            {152,77,-103, 104,104,104,103,101,99,97,94,89,83,74,62,45,27, 0},
            {167,75, -98,  97,97,97,96,95,93,90,87,82,76,68,56,42,25, 0},
            {179,72, -92,  90,90,90,89,88,86,83,78,73,67,60,51,39,23, 0},
            {194,65, -83,  77,77,76,75,74,72,70,65,61,56,50,43,32,20, 0},
            {207,51, -69,  59,59,58,58,56,55,53,49,46,42,38,33,26,16, 0},
            {218,34, -47,  38,38,37,37,36,36,35,32,30,28,25,21,16,10, 0},
            {224,10, -18,  10,10,10,10,10,10, 9, 9, 8, 8, 7, 6, 5, 4, 0}
        };
        static float Cubic(float a,float b,float c,float d,float t)=>
            b+.5f*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a)));
        static float At(float y,int col){
            int end=sections.GetLength(0)-1;
            int lo=0,hi=end;
            while(hi-lo>1){
                int k=(lo+hi)>>1;
                if(sections[k,0]<y)lo=k;else hi=k;
            }
            return Cubic(sections[Max(0,lo-1),col],sections[lo,col],sections[hi,col],
                sections[Min(end,hi+1),col],InverseLerp(sections[lo,0],sections[hi,0],y));
        }
        static float Falloff(float v){float k=Clamp01(1-v*v);return k*k;}
        static float Mark(float x,float y,float a,float b,float w,float h)=>
            Falloff((x-a)/w)*Falloff((y-b)/h);
        static float Grain(float x,float y)=>Sin(x*66.823f+y*12.47f+37.721f*Sin((x*1.4181f+y)*318.3f));
        static float Mouth(float x)=>43+.032f*x+.86f*Sin(Abs(x)*.24f)+.0027f*x*x-.21f*Sin(.06f*x);
        static float Eye(float x)=>109+.08f*(Abs(x)-32)+(x<0?-1.5f:.25f);
        static float Angle(float x,float y)=>x-19.2f-.48f*(72-y)+.005f*(60-y)*(60-y);
        static float Depth(float x,float y){
            float q=Abs(x),u=q*78/At(y,1);
            int k=0;
            while(k<columns.Length-2&&columns[k+1]<u)k++;
            float t=InverseLerp(columns[k],columns[k+1],u);
            float z=Cubic(At(y,3+Max(0,k-1)),At(y,3+k),At(y,4+k),At(y,3+Min(k+2,columns.Length-1)),t);
            float dy=y-Eye(x),dm=y-Mouth(x);
            float crease=Angle(q,y);
            // Lower orbital edge, tear trough and upper lid. The lip rolls forward
            // from the same skin, then folds under the lower edge into a chin shelf.
            z+=1.2f*Mark(q,dy+Sin((q-17)*.095f)*4.7f,30,-4,20,4)
               -.68f*Mark(q,dy-Sin((q-17)*.086f)*5,29,4,19,3)
               -1.1f*Mark(crease,y,0,56,3,20)
               +1.4f*Mark(crease,y,5,58,6,25)
               -1.3f*Mark(q,y,10,71,6,3)
               -1.1f*Mark(q,y,6+(.23f*(y-129)),131,2,11)
               +4.6f*Mark(q,dm,2,-3.3f,26,6)+2.9f*Mark(q,dm,2,2.4f,29,5)
               -1.3f*Mark(q,dm,12,0,21,1.43f)-1.4f*Mark(q,dm,26,0,5,6);
            z+=3.8f*Mark(q,y,1,77,12,16) +1.4f*Mark(q,y,7,90,8,21);
            z+=1.5f*Mark(q,y,14,118,17,9)-3*Mark(q,y,47,83,23,16);
            z+=2.6f*Mark(q,y,14,75,8,7)+1.4f*Mark(x,y,6,93,4,8)
                -1.65f*Mark(q,dy,32,1,18,8);
            return z;
        }
        static Vector3 On(float x,float y,float lift)=>new(x,y,Depth(x,y)+lift);
        static int Pigment(float x,float y,bool street){
            float q=Abs(x),dy=y-Eye(x),dm=y-Mouth(x);
            float grain=Grain(x,y),plane=.09f*Sin(.44f*x+.17f*y)+.037f*Sin(.81f*y+.61f*x);
            if(VojtaFit.Active){
                // Pigment follows the wrap into the cheek instead of stretching
                // one stipple across several centimetres of the side of the jaw.
                float wrap=InverseLerp(30,67,q);
                grain=Grain(q+.64f*wrap*(96-Depth(x,y)),y)*.73f;
                plane*=.57f;
            }
            if(street){grain*=.32f;plane*=.68f;}
            int c=CastMix(0xc98e69,0x71443a,.13f+plane+grain*.074f);
            c=CastMix(c,0xaf5740,.29f*Mark(q,y,46,83,31,20)+.38f*Mark(q,y,2,77,16,8));
            // Warm cheekbone and a cooler, almost ink-dark socket beneath a heavy brow.
            c=CastMix(c,0xedb77b,.19f*Mark(q,y,52,92,21,10)+.22f*Mark(q,y,4,95,6,22));
            c=CastMix(c,0x392521,.96f*Mark(q,dy,32,6,29,16)+.65f*Mark(q,dy,30,-7,26,10)
                +.27f*Mark(q,y,14,92,6,24)+.34f*Mark(Angle(q,y),y,0,55,3,20));
            float lids=Sin((q-17)*.086f);
            c=CastMix(c,0x6a3728,.73f*Mark(q,dy-lids*5,30,4,20,2.3f)
                +.44f*Mark(q,dy+lids*8,34,-4,23,2.4f)+.53f*Mark(q,y,6+.23f*(y-129),131,2,11));
            c=CastMix(c,0x472922,.99f*Mark(q,y+.24f*(q-11),10.7f,71,6,3.8f)+.4f*Mark(q,y,7,68,12,5));
            float edge=21+.62f*q+Sin(q*.11f)*5;
            float beard=SmoothStep(0,1,InverseLerp(edge+8,edge-11,y));
            beard=Max(beard,.68f*Mark(q,y+q*.38f,9,62,24,14));
            beard=Max(beard,Mark(q,y,67,70,13,44));
            if(VojtaFit.Active){
                float side=SmoothStep(0,1,InverseLerp(54,75,q));
                grain*=.84f-.39f*side;
                beard=Max(beard,.87f*Mark(q,y,70,88,10,35));
                c=CastMix(c,0x663723,.31f*Mark(q,y,57,58,18,30)+.12f*side);
                c=CastMix(c,0x312c29,(.49f+.24f*grain+.27f*plane)*beard);
            }else c=CastMix(c,0x39322a,(.42f+.18f*grain+.24f*plane)*beard);
            float lip=Falloff((dm+.65f)/(8.6f*Max(0,1-q*q/915)+.02f))*Clamp01((30-q)*.42f);
            c=CastMix(c,dm<0?0xc9765a:0x7d4138,lip*.92f);
            c=CastMix(c,0x35201b,Mark(q,dm,14,0,23,1.9f)+.84f*Mark(q,dm,26,-1,6,5));
            c=CastMix(c,0x312922,.53f*Mark(q,y,5,30,19,6)+.83f*InverseLerp(6,-2,y));
            return c;
        }
        public static Transform Sculpt(Figure f){
            var b=new Forms(f.streetCast);
            int face=f.streetCast?64:144,back=f.streetCast?16:24,rows=f.streetCast?47:126;
            var p=new Vector3[face+back,rows+1];
            for(int j=0;j<=rows;j++){
                float row=j*126f/rows;
                float y=row<9?-3+row*2:row<106?15+(row-9)*1.5f:160.5f+(row-106)*3.175f;
                float r=At(y,1),center=At(y,17);
                for(int i=0;i<face+back;i++){
                    if(i<=face){
                        float t=i*2f/face-1;
                        if(VojtaFit.Active)t=Lerp(t,Sin(t*PI*.5f),.81f);
                        p[i,j]=On(r*t,y,0);
                    }
                    else{
                        float a=(i-face)*PI/back;
                        p[i,j]=new(r*Cos(a),y,center+(At(y,2)-center)*Sin(a));
                    }
                }
            }
            int Complexion(int i,int j){
                Vector3 v=p[i,j];
                if(i<=face)return Pigment(v.x,v.y,b.StreetCast);
                if(!VojtaFit.Active)return 0x9d694e;
                float nape=SmoothStep(0,1,InverseLerp(6,-21,v.z));
                return CastMix(Pigment(v.x,v.y,true),CastMix(0x865538,0xb27550,.46f+.22f*Sin(v.y*.072f)),nape);
            }
            b.CastGrid(Skin,face+back,rows,(i,j)=>p[i,j],Complexion,true,resample:false);
            foreach(int s in new[]{-1,1}){
                // Gaze back towards the viewer. The wetline, iris and sclera lie on
                // one bulging surface under the hooded lid, never separate beads.
                Vector3 Lid(int i,int j){
                    float t=i/36f,x=s*(16.5f+31.5f*t),v=j/12f;
                    float y=Eye(x)+Pow(Max(0,Sin(PI*t)),.77f)*(v*8.15f-4.1f)+.43f*Sin(2*PI*t);
                    return On(x,y,1.38f+1.28f*Sin(PI*t)*Sin(PI*v));
                }
                int Iris(int i,int j){
                    var pt=Lid(i,j);
                    float dx=pt.x-s*32-4.1f,dy=pt.y-Eye(pt.x)-.24f;
                    float r=Sqrt(dx*dx+dy*dy);
                    int c=r>6.1f?0xaa8e78:r>5?0x26272a:r>2.65f?0x52626c:0x121417;
                    if(VojtaFit.Active){
                        float f=InverseLerp(-4,3,dy);
                        c=r>6.1f?CastMix(0xbcb19c,0x785643,f):r>5?0x20242a
                            :r>2.65f?CastMix(0x64838a,0x354558,f):0x0c1218;
                    }
                    if(j>=10||i==0||i==36)c=0x291913;
                    if(j==0)c=0x733a30;
                    if(Abs(dx-1.95f)<1f&&Abs(dy-1.85f)<1f)c=0xf3e9d8;
                    return CastMix(c,0x39211b,.55f*InverseLerp(6,11,j));
                }
                b.CastGrid(Skin,36,12,Lid,Iris,false,s<0);
                if(!b.StreetCast)Detail(b,0xe0ded2,On(s*32+5.9f,Eye(s*32+5.9f)+1.4f,2.74f),.73f,.74f,.52f);
                for(int j=0;j<2;j++){
                    int upper=j;
                    b.CastGrid(Skin,36,5,(i,k)=>{
                        float t=i/36f;var ledge=Lid(i,12*upper);
                        float y=ledge.y+(upper==0?-1:1)*k*1.14f*Sin(t*PI);
                        return On(ledge.x,y,Lerp(1.33f,.03f,k*.2f)+Sin(k*PI/5)*Sin(t*PI)*2.1f);
                    },(i,k)=>CastMix(upper==0?0x613326:0x291910,upper==0?0xb67857:0x794736,k*.24f),false,upper==0?s>0:s<0);
                }
                float Brow(float u)=>118+7*Sin(u*PI*.95f)-1.84f*u+(s>0?.5f:-1)+.84f*Sin(u*9);
                b.CastGrid(Skin,44,7,(i,j)=>{
                    float t=i/44f,v=j/7f;
                    float x=s*(9+51*t),y=Brow(t)+(v-.48f)*(9+4*Sin(t*PI))*(1-.69f*t)+.43f*Grain(i,j);
                    return On(x,y,.81f+1.6f*Sin(v*PI));
                },(i,j)=>{
                    if(s<0&&Abs(i-21-j*.39f)<1.02f)return 0xc98d68;
                    int c=CastMix(0x2d201b,0x83573d,.39f+.18f*Grain(i,j)+.44f*InverseLerp(6,0,i));
                    return j==7||j==0?CastMix(c,0x915736,.57f):c;
                },false,s<0);
                if(!b.StreetCast)for(int k=0;k<4;k++){
                    float y=109+k*2;
                    b.Stroke(0x915b43,Skin,.54f,.43f,On(46*s,y,.21f),
                        On(52*s,y-.8f,1.7f),On(58*s,y-4+k*1.9f,.04f));
                }
                // Visible nostril opening, tapered into the wing.
                b.Stroke(0x3e231d,Skin,1.51f,.79f,On(s*5,70,1.12f),
                    On(s*10,74,1.38f),On(s*15,70,.46f),.14f,.32f);
                if(VojtaFit.Active)FoldedEar(b,s);else Ear(b,s);
            }
            if(!b.StreetCast)for(int i=0;i<3;i++){
                float y=138+i*5;
                b.CastGrid(Skin,42,1,(k,j)=>{
                    float u=k/21f-1,x=u*(34+7*i);
                    return On(x,y+.53f*Sin((x+i*4)*.32f)+j*.65f+.0017f*x*x,.45f);
                },(k,j)=>CastMix(0xc78b66,0x965837,Sin(PI*k/42)*.74f));
            }
            b.CastGrid(Skin,55,3,(i,j)=>{
                float x=i-27.5f;
                return On(x,Mouth(x)+(j-1)*.91f,.23f);
            },(i,j)=>j==0?0x7d4138:j==3?0x653425:0x301b18);
            // Several moles on the near cheek and irregular flecks in the beard.
            if(!b.StreetCast)foreach(var m in new[]{(52,87,1.4f),(48,69,1.12f),(42,80,.72f),(58,76,.88f),(-54,87,1.1f)})
                Detail(b,0x74422d,On(m.Item1,m.Item2,.35f),m.Item3,m.Item3,m.Item3);
            if(!b.StreetCast)for(int i=0;i<(VojtaFit.Active?322:200);i++){
                float x=Sin(i*429.75f)*63;
                float y=8+34*(1+Sin(i*131.14f))*.5f+.54f*Abs(x);
                if(Abs(x)>At(y,1)-2||y>32+.58f*Abs(x)||Mark(x,y,0,45,38,12)>.03f)continue;
                int c=CastMix(0x483126,0xb87f5a,.3f+.23f*Grain(i,x));
                if(VojtaFit.Active){
                    float slope=x*.018f+.25f*Grain(x,y),len=1.6f+.71f*Grain(y,x);
                    b.Stroke(c,Skin,.26f,.22f,On(x,y,.21f),On(x-.32f*slope,y-len*.5f,.39f),
                        On(x-.52f*slope,y-len,.01f),.1f,.56f,default,2);
                    continue;
                }
                b.Stroke(c,Skin,.36f,.26f,On(x,y,.23f),On(x-.45f,y-1.8f,.42f),
                    On(x+.09f,y-2.9f,0),.1f,.56f,default,2);
            }
            Locks(b);
            b.Gaze(.5f,5.5f);
            var head=b.Finish("Head",f.chest);
            head.localPosition=new(.007f,.624f,.048f);
            return head;
        }
        // A single rolled shell from tragus through helix into the temple. The
        // old supporting strokes would appear detached from the ear in profile.
        static void FoldedEar(Forms b,int s){
            int steps=b.StreetCast?26:44,rows=b.StreetCast?12:22;
            float radius=0,u=0,v=0,well=0,rim=0,fold=0;
            Vector3 Cartilage(int i,int j){
                float a=i*2*PI/steps,t=j/(float)rows;
                radius=Sin(.008f+PI*.5f*Min(1,t*1.375f));
                u=Cos(a)*radius;v=Sin(a)*radius;
                float back=InverseLerp(.724f,1,t);
                well=Mark(u+.19f*v,v,.09f,-.08f,.43f,.36f)+.45f*Mark(u,v,.24f,.25f,.31f,.29f);
                rim=Falloff((radius-.827f)/.184f)*SmoothStep(0,1,InverseLerp(-.69f,.22f,v-u*.25f));
                float line=-.384f-.19f*Sin(v*5-.34f);
                fold=Mark(u,v,line,.02f,.22f,.75f)+.87f*Mark(u-.65f*v,v,-.485f,.35f,.2f,.24f)
                    +.69f*Mark(u,v,.49f,-.11f,.19f,.23f);
                float y=94+v*(28+2.6f*v)+u*1.7f;
                float z=21+u*(16+3*v)-5*v+2*Mark(u,v,-.72f,-.51f,.44f,.42f);
                float x=81.3f+5.9f*v-6*u-2.1f*radius*radius+3.7f*rim
                    +2.6f*fold-3.1f*well+1.5f*Mark(u,v,0,-.7f,.44f,.30f);
                return new(s*(x-19*back*back),y-v*4*back,z+1.6f*rim-u*2*back);
            }
            b.CastGrid(Skin,steps,rows,Cartilage,(i,j)=>{
                int c=CastMix(0xaf6b50,0x4c281d,.86f*well+.37f*Falloff((radius-.66f)/.19f));
                return CastMix(c,0xecac7c,.31f*rim+.24f*fold+.11f*Max(-v,0));
            },true,s<0,false);
        }

        // Follow the same control sections as the forehead. The previous
        // ellipsoid cap allowed scalp-coloured slits between distinct locks.
        static Vector3 HairBase(float a,float t,float lift){
            float x=Sin(a),z=Cos(a);
            float start=72+87*SmoothStep(0,1,InverseLerp(-.60f,.71f,z));
            start+=3*Sin(7*a)+2*Sin(13*a)-32*Mark(Abs(x),z,.90f,.44f,.14f,.155f)
                +4*Mark(Abs(x),z,.991f,.125f,.10f,.22f);
            float y=Lerp(start,223.9f,Sin(t*PI*.5f));
            float width=At(y,1),h=width*x;
            float depth=z>=0?Depth(h,y):At(y,17)+(At(y,2)-At(y,17))*(-z);
            float r=lift+2.6f+4.3f*Sin(PI*t*.75f);
            float up=InverseLerp(155,226,y);
            return new(h+x*r+5*t, y+r*up,depth+z*r);
        }
        public static void Ear(Forms b,int s,float offset=0,int skin=0){
            // A pinna turns back against the mastoid. The front rim buries into
            // the temple, the lower lobe merges into the jaw. Sculpt the hollow
            // into this surface, rather than hanging a separate loop in front.
            float[] x={68,72,74,75,75,75,75,75,76,77,78,79,79,78,72};
            float[] r={1,5,7,8,8,8,8,8,9,10,10,10,9,6,2};
            float[] z={30,30,30,30,29,28,27,26,26,24,23,22,22,21,19};
            float[] w={1,6,10,12,14,16,17,18,19,19,19,18,15,12,6};
            float Sample(float[] v,int j){
                int k=j/3;
                return Cubic(v[Max(k-1,0)],v[k],v[Min(k+1,14)],v[Min(k+2,14)],(j%3)/3f);
            }
            float Shade(float v,float y)=>Mark(v,y,-.29f,91,.59f,12)
                +.63f*Mark(v+.04f*(y-93),y,-.32f,104,.48f,11);
            b.CastGrid(Skin,32,42,(i,j)=>{
                float a=i*PI/16,c=Cos(a),v=Sin(a),y=66+1.31f*j;
                float arch=.33f+.28f*Sin((y-86)*.116f);
                float soft=Max(0,c)*(1.43f*Mark(v,y,arch,102,.29f,18)
                    +1.24f*Mark(v,y,.08f,98,.24f,10)-4.5f*Shade(v,y));
                float rx=Sample(x,j)+Sample(r,j)*c+v*5f+soft;
                return new(s*(rx+offset),y,Sample(z,j)-v*Sample(w,j)+soft*.46f);
            },(i,j)=>{
                float v=Sin(i*PI/16),y=66+1.31f*j;
                int c=CastMix(0xb67857,0x552c25,.14f+.74f*Shade(v,y)+.26f*InverseLerp(86,70,y));
                if(skin!=0)c=CastMix(c,skin,.22f);
                return CastMix(c,0xd18d67,.45f*Mark(v,y,.79f,102,.18f,18));
            },true,s<0);
            if(b.StreetCast)return;
            b.Stroke(0xc5835e,Skin,2.4f,2,new((73+offset)*s,104,40),new((92+offset)*s,131,31),
                new((89+offset)*s,108,14),.88f,.1f,new(.65f*s,0,.76f));
            b.Stroke(0xb47552,Skin,2,2,new((89+offset)*s,108,14),new((88+offset)*s,92,11),
                new((80+offset)*s,72,23),.09f,.95f,new(.65f*s,0,.76f));
            b.Stroke(0xb27151,Skin,1.8f,1.54f,new((81+offset)*s,82,35),new((89+offset)*s,92,17),
                new((82+offset)*s,109,34),.22f,.11f,new(.65f*s,0,.76f));
        }
        static void Locks(Forms b){
            // Underpainting never reaches the forehead. Locks sweep from the left
            // part over the right temple and taper to a close trim behind the ear.
            Vector3 Cap(float a,float t,float lift){
                if(VojtaFit.Active)return HairBase(a,t,lift);
                float x=Sin(a),z=Cos(a);
                float fringe=164-9*x*x-4*Sin(a*6)+3*Sin(17*a);
                float start=Lerp(62,fringe,SmoothStep(0,1,InverseLerp(-.65f,.8f,z)))+6*Sin(a*8);
                start-=30*Mark(Abs(x),z,.85f,.52f,.18f,.21f);
                float lat=Lerp((start-120)*.0097f,PI*.5f,t);
                float r=4+1.5f*t+lift+(b.StreetCast?2.75f:0);
                return new(x*(79+r)*Cos(lat)+5*t,120+(104+r)*Sin(lat),z*(112+r)*Cos(lat)-2);
            }
            // The hairline under the larger locks cannot be a coarse polygon
            // fan: its inside edge would poke through the curved temple.
            b.CastGrid(Cloth,96,16,(i,j)=>Cap(i*PI/48,j/16f,.66f*Grain(i,j)),
                (i,j)=>CastMix(0x2d1f1b,0x7c5032,.21f+.13f*Grain(i,j)),true,resample:false);
            void Lock(Vector3 a,Vector3 c,Vector3 d,Vector3 e,Vector3 normal,float width,float height,int light,int seg=9){
                Vector3 center=default,u=default,v=default;
                int sides=b.StreetCast?6:7;
                b.CastGrid(Cloth,sides,seg,(i,j)=>{
                    if(i==0){
                        float t=j/(float)seg;
                        var p=Vector3.Lerp(a,c,t);var q=Vector3.Lerp(c,d,t);var r=Vector3.Lerp(d,e,t);
                        var left=Vector3.Lerp(p,q,t);var right=Vector3.Lerp(q,r,t);
                        center=Vector3.Lerp(left,right,t);
                        var dir=(right-left).normalized;
                        float size=.42f*(1-t)+.096f+.785f*Sin(PI*Pow(t,.88f));
                        u=Vector3.Cross(dir,normal).normalized;
                        v=Vector3.Cross(dir,u)*(size*height);
                        u*=width*size;
                    }
                    float angle=i*2*PI/sides;
                    return center+u*Cos(angle)+v*Sin(angle);
                },(i,j)=>{
                    float high=(i==4||i==5||i==6)?.47f:i==0?.32f:.16f;
                    return CastMix(0x231b19,light,high+.11f*Grain(i,j));
                },true);
            }
            // Uneven layers around the crown. Each lock ends on the scalp
            // rather than extending a straight blade behind the head.
            for(int i=0;i<92;i+=b.StreetCast?2:1){
                float a=i*2*PI/92;
                if(Cos(a)>.76f)continue;
                float q=Grain(i,4),p=Grain(i,10),t=.46f+.22f*p;
                Vector3 n=new(Sin(a),.3f,Cos(a));
                var end=Cap(a+.04f*q,0,1)-Vector3.up*((VojtaFit.Active?1.8f:3.8f)+4.4f*q);
                int tone=CastMix(0x513527,0x97633c,.47f+.44f*q);
                Lock(Cap(a-.19f,t,-3),Cap(a-.12f,t*.63f,7+q*4),Cap(a-.01f,t*.37f,5+3*p),
                    end,n,5+p*3,3+q,tone,6);
                if(!b.StreetCast&&i%3==1)Lock(Cap(a-.33f,t+.26f,-2),Cap(a-.28f,t*.9f,12+q*4),Cap(a-.13f,t*.54f,5+6*p),
                    end+Vector3.up*(5+19*t),n,.92f,.8f,CastMix(tone,0xd19a67,.41f),6);
            }
            for(int i=0;i<52;i+=b.StreetCast?2:1){
                float a=i*2*PI/52,p=Grain(i,5),q=Grain(i,12);
                Vector3 n=new(Sin(a),.8f,Cos(a));
                var end=Cap(a,.17f+p*.124f,4+4*q);
                int tone=CastMix(0x5a3826,0xc9945a,.31f+.26f*q);
                Lock(Cap(a-.35f,.83f,1),Cap(a-.41f,.72f,4+q*7),Cap(a-.27f,.3f,19+7*p),
                    end,n,8+p*3,3+q*2,tone);
                if(!b.StreetCast)Lock(Cap(a-.4f,.94f,-4),Cap(a-.23f,.72f,8+q*9),Cap(a-.23f,.3f,15+8*p),
                    end+Vector3.up*3,n,1.07f,.77f,CastMix(tone,0xe8a969,.42f));
            }
            for(int i=0;i<29;i+=b.StreetCast?2:1){
                float a=PI-1+i*.067f,q=Grain(i,99),p=Grain(i,17);
                Vector3 n=new(Sin(a),.25f,Cos(a));
                var end=Cap(a,.085f+.058f*p,4+3*q);
                Lock(Cap(a-.4f,.62f,2),Cap(a-.22f,.48f,11+4*q),
                    Cap(a+.02f,.27f,15+5*p),end,n,6+3*q,3+p,CastMix(0x513620,0xa56f44,.4f+.32f*p),8);
            }
            for(int i=0;i<35;i+=b.StreetCast?2:1){
                float k=i/34f,q=Grain(i,3),p=Grain(i,8);
                Vector3 a=new(-31+19*q,162+k*25,67-102*k);
                Vector3 c=new(-31+26*k+17*p,202+48*k-23*k*k+q*15,117-109*k);
                Vector3 d=new(5+64*k+23*p,178+65*k+q*20,101-102*k);
                Vector3 e=new(16+62*k+23*p,156+32*k+15*q,94-116*k);
                if(k<.34f){d.z+=k*75;e.z+=k*67;}
                int colour=CastMix(0x5b3928,0xc7844c,.38f+.25f*p);
                Lock(a,c,d,e,new(0,1,1),8+4*q,6+p*3,colour,12);
                Vector3 shift=new(5*q,5+4*p,4+7*k);
                if(!b.StreetCast)Lock(a+shift*.2f,c+shift,d+shift,Vector3.Lerp(d,e,.72f)+shift*.55f,new(0,1,1),1.39f,1.12f,
                    CastMix(colour,0xdfb07b,.47f),11);
            }
            for(int i=0;i<21;i+=b.StreetCast?3:1){
                float k=i/20f,l=Grain(i,42),q=Grain(i,56);
                var a=new Vector3(-36+17*l,169+18*k,66-19*k);
                var c=new Vector3(-18+36*k,186+25*q+37*k,110-29*k);
                var d=new Vector3(-6+52*k,175+21*q+30*k,109-28*k);
                var e=new Vector3(8+65*k+12*l,154+14*k+11*q,99-57*k*k);
                int tone=CastMix(0x5d3520,0xcc965c,.54f+.4f*q);
                Lock(a,c,d,e,new(0,1,1),2.3f+1.1f*q,1.5f+.45f*q,tone,11);
                if(!b.StreetCast&&i%3==0)Lock(a,c+Vector3.up*6,d+Vector3.up*5,e+Vector3.up*5,new(0,1,1),1.31f,.92f,0xa37243);
            }
            if(VojtaFit.Active){
                // Directional wisps break up the temple cut without running behind
                // the ear. The crown and fringe keep Vojta's familiar loose part.
                foreach(int s in new[]{-1,1})for(int i=0;i<13;i+=b.StreetCast?2:1){
                    float t=i/12f,q=Grain(i,7),a=s*(.88f+.22f*t);
                    var end=new Vector3(s*(65+7*t+1.6f*q),127-19*t+7*q,55-14*t+1.6f*q);
                    var n=new Vector3(s,.08f,.51f);
                    Lock(Cap(a-.2f*s,.38f,-4),Cap(a-.12f*s,.24f,6),Cap(a,.045f,3),
                        end,n,2.1f+q,1.3f+.64f*q,0x764b32,8);
                }
                if(!b.StreetCast)for(int i=0;i<16;i++){
                    float t=i/15f,q=Grain(i,13);
                    Lock(new(-33+3*q,175+27*t,62-45*t),new(-27+22*t,203+20*t+10*q,116-76*t),
                        new(13+57*t,181+49*t+14*q,110-61*t),new(22+55*t,153+32*t+12*q,103-93*t),
                        new(0,1,1),.98f,.54f,CastMix(0x7d5230,0xcc945a,.40f+.34f*q),12);
                }
            }
            for(int i=0;i<24;i+=b.StreetCast?2:1){
                float q=Grain(i,7),k=i/23f;
                Vector3 a=new(-34,163+31*k,63-68*k);
                Vector3 c=new(-62,196+15*k+q*9,99-81*k);
                Vector3 d=new(-88-9*q,175+16*k,69-111*k);
                Vector3 e=new(-80,118+58*k+q*22,33-87*k);
                if(VojtaFit.Active)e.y=Max(145+7*q,e.y);
                Lock(a,c,d,e,new(-1,.35f,.2f),6+3*q,3+2*k,0x77523e);
            }
        }
    }
}

sealed partial class Forms {
    // At rest he listens with his left ear slightly lower, even when tracking.
    public void Gaze(float pitch,float tilt){
        var lean=Quaternion.Euler(pitch,0,tilt);
        for(int i=0;i<pos.Count;i++){
            pos[i]=lean*pos[i];
            norm[i]=lean*norm[i];
        }
    }
}
