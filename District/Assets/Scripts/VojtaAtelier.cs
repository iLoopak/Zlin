using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;

// Fitted costume for Vojta only. All distances are mm in the existing bone spaces.
// The same pattern generates both tiers at dress time; no per-frame mesh work.
public partial class District {
    static partial class VojtaFit {
        // Old -vojta-fit invocations still get the fitted costume. Explicit
        // rollback wins if both flags are present. No save data depends on this.
        internal static readonly bool Active=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-vojta-legacy")<0;
        const int Thread=0xe1b76a,Trim=0x613720,Tooth=0xb99860,Oil=0x35251f,Asphalt=0x19262b;
        static float Press(float value,float radius){
            float f=Clamp01(1-value*value/(radius*radius));
            return f*f;
        }
        // Localised folds. The deep side stays in shade even in the flat inspection light.
        static float Pinch(float value,float width)=>Press(value,width)-.66f*Press(value+width*.93f,width*.79f);
        static int Canvas(float x,float y,float light){
            float grain=.041f*Sin(93*x-41*y+7*Sin(x*67+y*83));
            return CastMix(0x63321d,0xe7a843,.59f+grain+light);
        }
        static float Section(float[] r,float t){
            float row=(r.Length-1)*Clamp01(t);
            int k=Min(r.Length-2,FloorToInt(row));
            float a=r[Max(0,k-1)],b=r[k],c=r[k+1],d=r[Min(k+2,r.Length-1)],u=row-k;
            return b+.5f*u*(c-a+u*(2*a-5*b+4*c-d+u*(3*(b-c)+d-a)));
        }
        static void Snap(Forms b,Vector3 p,float size=5){
            Detail(b,Oil,p,size,size,2.4f,Leather);
            Detail(b,Tooth,p+Vector3.forward*1.6f,size*.74f,size*.74f,1.9f,Metal);
        }

        // Waxed field jacket. Upper chest fabric is held by the diagonal harness;
        // the creases radiate from it. Most of the cloth is deliberately quiet.
        static readonly float[] Chest={177,190,188,171,166,171,179,191,199,210,217,192,87};
        static readonly float[] Rib={119,128,134,124,118,121,129,132,142,143,125,94,75};
        static float Crease(float a,float t){
            float x=Sin(a),z=Cos(a);
            return 7*Pinch(t-.17f-.056f*x-.03f*z,.056f)
                +5*Pinch(t-.245f+.08f*x+.025f*z,.048f)*Press(z-.46f,1.14f)
                +6*Pinch(t-.41f-.14f*x,.056f)*Max(0,z)
                +5*Pinch(t-.58f+.14f*x,.069f)*Max(0,-z)
                +4*Sin(7*a-4*t)*Sin(PI*t);
        }
        static Vector3 Body(float a,float t,float lift=0){
            float x=Sin(a),z=Cos(a),f=Crease(a,t);
            float r=Section(Chest,t)+f+lift,d=Section(Rib,t)+f+lift;
            return new(x*r*(1+.21f*z*z),-82+650*t-14*Pow(Max(0,-z),2)*(1-t)-6*x*Sin(t*PI),z*d*(1+.19f*x*x)-7+9*t);
        }
        public static void Jacket(Forms b){
            b.CastGrid(Cloth,64,52,(i,j)=>Body(i*PI/32,j/52f),(i,j)=>{
                float a=i*PI/32,t=j/52f,z=Cos(a);
                float harness=Press(t-.62f-.34f*Sin(a),.108f)*Max(0,z);
                return Canvas(i,j,.022f*Crease(a,t)+.09f*t-.24f*harness-.15f*Pow(Abs(Sin(a)),6)
                    -.19f*Press(t,.18f)-.15f*Max(-z,0));
            },true);
            // Dropped rear hem, ribbing and dart tape.
            b.CastGrid(Cloth,64,6,(i,j)=>Body(i*PI/32,j*.009f,2+1.6f*Sin(PI*j/6)),
                (i,j)=>j==0||j==6?Oil:j==4?0x906035:0x543520,true);
            b.Loft(Asphalt,Cloth,(-.091f,.152f,-.113f,.091f,.088f),(-.074f,.162f,-.114f,.101f,.092f),(-.049f,.159f,-.11f,.103f,.094f));
            foreach(int s in new[]{-1,1}){
                // Taped side-entry pocket angled across the hip, with a folded welt.
                Vector3 Welt(float u,float v)=>Body(s*(.55f+u*.145f+v*.45f),.10f+v*.235f+.019f*(1-u),4+Sin(u*PI)*4);
                b.CastGrid(Cloth,6,24,(i,j)=>Welt(i/6f,j/24f),(i,j)=>i==0||i==6?Oil:i==2?Thread:Trim,false,s<0);
                // Bias cut from collar to underarm.
                b.CastGrid(Cloth,3,18,(i,j)=>Body(s*(1.12f-.45f*j/18+.018f*i),.57f+.38f*j/18,3),
                    (i,j)=>i==1?Thread:Trim,false,s<0);
            }
            // One navy-lined map pocket; the tab echoes the bag latch, not its arrow.
            Vector3 Map(float u,float t,float h){
                float a=-.91f+.662f*u;
                return Body(a,.493f+t*.194f+.012f*u+.017f*Pow(2*u-1,2),h+4*Sin(PI*u)*Sin(PI*t));
            }
            b.CastGrid(Cloth,16,12,(i,j)=>Map(i/16f,j/12f,4),
                (i,j)=>i==0||i==16||j==0?Trim:Canvas(i,j,-.11f));
            b.CastGrid(Cloth,16,6,(i,j)=>Map(i/16f,.72f+.056f*j,11+Sin(PI*j/6)*3),
                (i,j)=>j==0?Oil:j==1&&i%3!=0?Thread:Canvas(i,j,.02f));
            Snap(b,Map(.5f,.886f,16));
            b.CastGrid(Cloth,8,56,(i,j)=>Body((i-4)*.014f,(.053f+j/56f*.768f),5+Sin(i*PI/8)*2),
                (i,j)=>i==4?j%2==0?Tooth:0x927342:i==0||i==8?Trim:Oil);
            Neck(b);Hood(b);Collar(b);
        }

        static void Neck(Forms b){
            b.Loft(Asphalt,Cloth,(.445f,.051f,-.082f,.12f,.047f),(.511f,.064f,-.071f,.12f,.059f),
                (.553f,.079f,-.07f,.113f,.078f),(.578f,.08f,-.069f,.101f,.081f));
            b.CastGrid(Skin,40,12,(i,j)=>{
                float a=i*PI/20,t=j/12f,x=Sin(a),z=Cos(a);
                float tendon=Press(Abs(x)-.27f-.59f*t,.23f)*Max(0,z);
                return new(x*(57+14*Pow(1-t,3)+tendon*3),537+149*t,22+8*t+z*(62+13*Pow(1-t,3)+tendon*4));
            },(i,j)=>CastMix(0x60392a,0xc88963,.6f+.24f*Cos(i*PI/20)-.38f*SmoothStep(0,1,j/11f)),true);
        }
        // The soft hood collapses to the left: the pack bears on its opposite side.
        static void Hood(Forms b){
            Vector3 Roll(float a,float t,float lift){
                float x=Sin(a),z=Cos(a),u=Sin(PI*t);
                float r=41+67*t+68*u;
                float fold=5*Pinch(t-.41f-.15f*x,.15f)+3*Sin(5*a+2*t);
                return new(-24+(r+lift)*x,298+298*t-34*x*t+18*z*t+fold,
                    -137+33*t+z*(26+54*t+11*u+lift+fold)+30*Max(0,x));
            }
            b.CastGrid(Cloth,52,22,(i,j)=>Roll(i*PI/26,j/22f,0),
                (i,j)=>Canvas(i,j,.11f*Sin(i*.47f+j*.52f)-.095f+.085f*Cos(i*PI/26)),true);
            b.CastGrid(Cloth,52,5,(i,j)=>Roll(i*PI/26,.925f+j*.015f,1.5f+Sin(j*.628f)*3.1f),
                (i,j)=>j==0?Trim:j==5?Oil:Canvas(i,j,.13f),true);
            b.CastGrid(Cloth,52,6,(i,j)=>Roll(i*PI/26,.58f+j*.07f,-1.2f),
                (i,j)=>CastMix(0x2b221f,0x563325,j/7f),true,true);
            b.CastGrid(Cloth,4,22,(i,j)=>Roll(PI+(i-2)*.024f,j*.042f,2.6f),
                (i,j)=>i==1&&j%3!=0?Thread:Trim);
        }

        // One folded stand collar. Front tips flare apart from a shared centre zip;
        // the outside, lining and folded top share an edge all the way around.
        static void Collar(Forms b){
            Vector3 Cut(float u,float t,float h){
                float a=Lerp(.059f+.38f*t,2*PI-.059f-.54f*t,u);
                float x=Sin(a),z=Cos(a);
                float front=Max(0,z),tip=Press(u,.16f)+Press(1-u,.16f);
                float k=Sin(t*PI),r=Lerp(145,103,t)-18*k+tip*28*t;
                float d=Lerp(132,103,t)+8*front*t+3*Sin(4*a+t);
                float y0=498-57*front*front;
                float y1=636-35*front-9*x+6*Sin(4*a)-13*Max(x,0);
                return new(x*(r+h),Lerp(y0,y1,t),19+z*(d+h)+tip*(9-6*t)-27*(1-tip)*(1-t)*front);
            }
            b.CastGrid(Cloth,16,12,(i,j)=>{
                float u=i/16f,t=.78f*j/12f;
                Vector3 p=Vector3.Lerp(Cut(1,t,-2),Cut(0,t,-2),u);
                return p+new Vector3(0,-6*Sin(PI*u)*t,4*Sin(PI*u));
            },(i,j)=>j>10?0x18272a:0x26373b);
            // Roll the undershirt back into the neck. Its top edge and the
            // inside zip share the same points even with the street reduction.
            b.CastGrid(Cloth,16,6,(i,j)=>{
                float u=i/16f,t=j/6f;
                Vector3 p=Vector3.Lerp(Cut(1,.78f,-2),Cut(0,.78f,-2),u);
                p+=new Vector3(0,-4.68f*Sin(PI*u),4*Sin(PI*u));
                return Vector3.Lerp(p,new Vector3(120*u-60,577,78-26*Pow(2*u-1,2)),t);
            },(i,j)=>j==0?0x18272a:Asphalt);
            b.CastGrid(Cloth,68,4,(i,j)=>Cut(i/68f,0,-23+6*j),(_,_)=>Trim);
            b.CastGrid(Cloth,68,16,(i,j)=>Cut(i/68f,j/16f,1),
                (i,j)=>Canvas(i,j,.10f*Sin(i*.48f+j*.24f)-.035f));
            b.CastGrid(Cloth,68,9,(i,j)=>Cut(i/68f,j/9f,-3),
                (i,j)=>CastMix(0x2b2826,0x654638,.54f+.13f*Sin(i*.7f)),false,true);
            b.CastGrid(Cloth,68,4,(i,j)=>Cut(i/68f,1+.012f*Sin(PI*j/4),1-j),
                (i,j)=>j<2?0xdfa859:Oil);
            b.CastGrid(Cloth,68,3,(i,j)=>Cut(i/68f,.89f+.011f*j,2.6f),
                (i,j)=>j==1&&i%3!=0?Thread:Trim);
            foreach(int side in new[]{0,1}){
                int s=side==0?1:-1;
                b.CastGrid(Cloth,4,24,(i,j)=>Cut(side+s*i*.0028f,j/24f,3.8f),
                    (i,j)=>i==1&&j%2!=0?Tooth:Oil,false,s<0);
                b.CastGrid(Cloth,2,16,(i,j)=>Cut(side,j/16f,-3+i*3.4f),(_,_)=>Oil,false,s>0);
                Snap(b,Cut(side+s*.031f,.79f,3));
            }
            b.Box(0,.448f,.161f,.016f,.021f,.011f,Tooth,Metal);
            b.Stroke(Oil,Leather,4,3,new(0,448,167),new(-2,414,174),new(-12,400,159),1,1);
        }

        static readonly float[] LowerSleeve={44,54,57,62,60,63,69,69,68,58};
        static readonly float[] UpperSleeve={55,62,65,66,65,67,72,76,76,73,58,39,7};
        public static void Sleeve(Forms b,int s,bool elbow){
            float Fold(float a,float t){
                float pressure=elbow?1:.64f;
                return pressure*(4*Pinch(t-.21f-.07f*Sin(a),.066f)+6*Pinch(t-.36f-.092f*Cos(a),.078f)
                    +4*Pinch(t-.48f+.076f*Sin(a),.065f)+2.5f*Sin(4*a+5*t))*Sin(PI*t);
            }
            Vector3 At(float a,float t,float h){
                float radius=Section(elbow?LowerSleeve:UpperSleeve,t)+Fold(a,t)+h;
                float y=elbow?Lerp(-255,31,t):Lerp(-332,83,t);
                return new(Sin(a)*radius-(elbow?0:15*s*t*t),y,Cos(a)*radius*1.08f-5*Sin(PI*t));
            }
            b.CastGrid(Cloth,36,32,(i,j)=>At(i*PI/18,j/32f,0),(i,j)=>{
                float a=i*PI/18,t=j/32f;
                return Canvas(i,j,.026f*Fold(a,t)+.11f*s*Sin(a)+.11f*t-.09f);
            },true);
            b.CastGrid(Cloth,3,22,(i,j)=>At(1.86f*s+.042f*i,j/22f*.91f,1.8f),
                (i,j)=>i==1&&j%3!=0?Thread:Trim);
            if(elbow){
                Detail(b,0xaa662a,new(0,-3,0),64,64,69,Cloth);
                // Reinforced outside elbow and fitted snap cuff.
                b.CastGrid(Cloth,18,14,(i,j)=>{
                    float u=i/9f-1;
                    return At(PI-.26f*s+u*1.25f,.42f+.14f*u*u+j*.03f,3.5f);
                },(i,j)=>j==0||i==0||i==18?Oil:j==1&&i%3!=0?Thread:Canvas(i,j,-.31f));
                b.CastGrid(Cloth,36,6,(i,j)=>At(i*PI/18,j*.023f,3+Sin(j*PI/6)*2),
                    (i,j)=>j==0||j==6?Oil:j==5?Thread:0x704128,true);
                Snap(b,At(s*.68f,.064f,7));
            }else{
                // Short double row of faded piping below the weatherproof yoke.
                float Border(float a)=>.644f+.052f*Cos(a)+.04f*s*Sin(a);
                b.CastGrid(Cloth,36,12,(i,j)=>{
                    float a=i*PI/18;
                    return At(a,Lerp(Border(a),1,j/12f),2.6f);
                },(i,j)=>Canvas(i,j,.08f+.065f*Sin(i*.23f+j*.54f)),true);
                b.CastGrid(Cloth,36,6,(i,j)=>At(i*PI/18,Border(i*PI/18)+j*.008f,4.6f),
                    (i,j)=>j==0||j==6?Oil:j==1||j==5?Trim:Thread,true);
            }
        }
        // A padded load path, not two ribbons hanging in space. Each pair is the
        // inside and outside edge, ordered from the hip over the shoulder to the bag.
        static readonly (Vector3 a,Vector3 b)[] Strap={
            (new(-156,125,94),new(-135,87,108)),
            (new(-87,246,136),new(-43,218,139)),
            (new(7,354,155),new(60,313,151)),
            (new(31,412,157),new(117,358,146)),
            (new(67,485,153),new(166,423,112)),
            (new(95,547,133),new(195,496,75)),
            (new(115,571,26),new(211,536,17)),
            (new(106,570,-75),new(206,518,-47)),
            (new(86,537,-161),new(183,459,-131)),
            (new(56,433,-202),new(146,366,-155)),
            (new(13,323,-178),new(78,298,-157)),
            (new(-36,206,-175),new(20,199,-172))
        };
        static Vector3 Shoulder(float u,float row,float lift){
            int k=Min(FloorToInt(row),Strap.Length-2);
            Vector3 At(int n)=>Vector3.Lerp(Strap[n].a,Strap[n].b,u);
            Vector3 a=At(Max(0,k-1)),p=At(k),q=At(k+1),d=At(Min(k+2,Strap.Length-1));
            Vector3 e=2*a-5*p+4*q-d,f=3*(p-q)+d-a;
            float t=row-k;
            Vector3 along=q-a+t*(2*e+3*t*f);
            Vector3 across=Vector3.Lerp(Strap[k].b-Strap[k].a,Strap[k+1].b-Strap[k+1].a,t);
            Vector3 normal=Vector3.Cross(across,along).normalized;
            float arc=Sin(PI*u);
            return p+.5f*t*(q-a+t*(e+t*f))+normal*(lift+arc*(4+9*Press(row-5.3f,1.8f)));
        }
        public static void Kit(Forms b){
            // Thin edge binding over a dense felt pad. Keep a closed underside
            // when the arm swings forward, rather than a view through the shoulder.
            float Depth(float row)=>6+21*Press(row-6,2.4f);
            b.CastGrid(Cloth,18,88,(i,j)=>Shoulder(i/18f,j/8f,.9f*Sin(j*1.52f)),
                (i,j)=>i==0||i==18?0x112023:CastMix(0x102e33,0x315960,.48f+.11f*Sin(2.4f*j)+.045f*Sin(i*13+j*.55f)));
            b.CastGrid(Cloth,8,88,(i,j)=>Shoulder(i/8f,j/8f,-Depth(j/8f)),(_,_)=>Asphalt,false,true);
            foreach(int side in new[]{0,1}){
                b.CastGrid(Cloth,4,88,(i,j)=>Shoulder(side,j/8f,Lerp(.9f*Sin(j*1.52f),-Depth(j/8f),i*.25f)),
                    (i,j)=>i==1?0x324347:Asphalt,false,side==0);
                b.CastGrid(Cloth,2,88,(i,j)=>Shoulder(side+(side==0?1:-1)*(.037f+.019f*i),j/8f,2),
                    (i,j)=>i==1&&j%3!=0?0x938562:0x142127);
            }
            // One cream rally hairpin on each face of the same shoulder guard.
            foreach(int sign in new[]{-1,1}){
                b.CastGrid(Cloth,16,6,(i,j)=>{
                    float u=i/16f;
                    float row=6+sign*(1.025f+.51f*(1-Abs(u*2-1))+j*.084f);
                    return Shoulder(.083f+.834f*u,row,3.8f);
                },(i,j)=>j==0||j==6?0xd4bf8d:0xf4e7c2,false,sign<0);
            }
            // Leather keeper over the transition from padded yoke to plain webbing.
            b.CastGrid(Leather,12,8,(i,j)=>Shoulder(i/12f,2.23f+j*.047f,4+2*Sin(PI*j/8)),
                (i,j)=>j==0||j==8?Oil:j==1||j==7?Tooth:0x875036);
            Snap(b,Shoulder(.5f,2.42f,7));
            b.Piece(0x193038,Cloth,Strap[0].a,Strap[0].b,
                new(-181,123,52),new(-174,80,54),new(-192,125,-32),new(-186,79,-33),
                new(-164,138,-98),new(-159,94,-110),new(-127,159,-160),new(-131,115,-157));
            Bag(b);
        }

        // Document-sized oilskin satchel with curved flap, a gusset and a bent
        // saddle-leather closure. Keep all outer edges inside the old 284 x 213 envelope.
        static void Bag(Forms b){
            b.Loft(Asphalt,Cloth,(.006f,.117f,-.2f,-.118f,.035f),(.035f,.142f,-.222f,-.116f,.044f),
                (.172f,.14f,-.223f,-.112f,.04f),(.219f,.123f,-.206f,-.118f,.038f));
            b.Loft(0x875236,Leather,(.012f,.124f,-.207f,-.117f,.035f),(.03f,.142f,-.224f,-.115f,.044f),
                (.044f,.142f,-.224f,-.115f,.045f));
            Vector3 Flap(float u,float t,float h){
                float x=(u*2-1),corner=Pow(Abs(x),4);
                return new(133*x,87+123*t+12*x*x*(1-t),-227+9*Pow(corner,2)+10*Pow(t,5)-3*Sin(PI*t)-h);
            }
            b.CastGrid(Cloth,26,18,(i,j)=>Flap(i/26f,j/18f,0),(i,j)=>{
                if(i==0||i==26||j==0||j==18)return 0x142a33;
                float t=j/18f;
                return CastMix(0x1b353b,0x53747a,.34f+.38f*t+.056f*Sin(i*39+j*11));
            },false,true);
            b.CastGrid(Cloth,26,4,(i,j)=>Flap(i/26f,1,-j*7)+Vector3.up*(j*2),(_,_)=>0x324d53,false,true);
            foreach(int side in new[]{0,1})b.CastGrid(Cloth,3,18,(i,j)=>Flap(side,j/18f,-i*9),(_,_)=>Asphalt,false,side==1);
            b.CastGrid(Cloth,26,3,(i,j)=>Flap(i/26f,.046f+.011f*j,2.3f),(i,j)=>j==1&&i%3!=0?0xad956b:0x1b3337,false,true);
            b.CastGrid(Leather,8,12,(i,j)=>{
                float u=i/4f-1,t=j/12f;
                return new(24+15*u,57+115*t+5*u*u,-232-3*Sin(PI*t));
            },(i,j)=>i==0||i==8||j==0?Oil:i==1||i==7?Tooth:0x995732,false,true);
            b.Box(.024f,.136f,-.238f,.042f,.031f,.009f,Tooth,Metal);
            b.Box(.024f,.136f,-.243f,.03f,.018f,.004f,Oil,Leather);
            b.Box(.024f,.129f,-.246f,.005f,.017f,.002f,0xdeb876,Metal);
        }
    }
}
