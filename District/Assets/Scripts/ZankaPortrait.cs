using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;

public partial class District {
    static readonly bool ZankaPortraitEnabled=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-zanka-original")<0;
    const int ZankaPetrol=0x304b4a;
    static void ZankaShirt(Forms b,int dye,int skin,bool evening){
        const int brick=0x71443c;
        int shirt=evening?brick:dye;
        // Cut on a real sewn curve. The single open button reveals the upper
        // collarbone, with no second shirt plate floating above it.
        float[] width={170,177,170,152,152,169,185,173,140,80};
        float[] depth={128,136,135,125,124,141,148,132,100,72};
        Vector3 Poplin(float a,float t,float lift=0){
            int k=Min(8,FloorToInt(t*9));
            float u=t*9-k;
            float x=Sin(a),z=Cos(a);
            float seam=Sin(PI*t)*(3*Sin(7*a+19*t)+3.6f*Sin(12*t-3.2f*a));
            float scoop=585-78*Pow(Max(0,z),4.3f)+4.5f*Sin(3*a);
            float w=Lerp(width[k],width[k+1],u),d=Lerp(depth[k],depth[k+1],u);
            float front=Pow(Max(0,z),3);
            float throat=t*t*t*t*front;
            // Only bring the open café neckline in towards the nape. Fade
            // out before the shoulder and leave the open button in place.
            float inset=evening?0:InverseLerp(8f/9,1,t)*InverseLerp(.98f,0,front);
            return new(x*(w+seam+lift-25*inset),Lerp(-84,scoop,t),
                8+z*(d+seam+lift)+38*throat+inset*(14-15*z));
        }
        b.CastGrid(Cloth,72,48,(i,j)=>Poplin(i*PI/36,j/48f),(i,j)=>
            CastMix(shirt,evening?0xa26855:0x7a6362,.15f+.09f*Sin(i*1.4f+j*.52f)+.069f*Sin(j*.93f)),true);
        b.CastGrid(Skin,72,21,(i,j)=>{
            float a=i*PI/36,t=j/21f;
            if(!evening){
                // Meet the exact poplin edge, then roll into the stationary
                // base of the neck (head pivot y=616, centre near z=26 mm).
                float x=Sin(a),z=Cos(a),front=Max(0,z);
                var edge=Poplin(a,1);
                var throat=new Vector3(42*x,605-36*front*front,26+49*z);
                return Vector3.Lerp(edge,throat,t)-new Vector3(8*x,0,7*z)*(t*(1-t));
            }
            Vector3 low=Poplin(a,1,-1.6f),high=new(38*Sin(a),592-22*Max(0,Cos(a)),23+43*Cos(a));
            low.y-=1;
            return Vector3.Lerp(low,high,t)+new Vector3(0,0,(Sin(a*3+1)*1.8f-3)*Sin(PI*t));
        },(i,j)=>{
            float u=i*PI/36,t=j/21f;
            return CastMix(skin,0x583330,.24f-.065f*InverseLerp(.39f,.86f,t)
                -.17f*Cos(u)+.054f*Sin(6*u+3*t)+.06f*Sin(j*.77f)*Sin(PI*t));
        },true);
        b.CastGrid(Cloth,72,4,(i,j)=>Poplin(i*PI/36,1-j*.004f,2.24f),
            (i,j)=>j==0?CastMix(shirt,0xb3907d,.35f):CastMix(shirt,0x9a8b7b,.22f),true,true);
        if(evening){
            // After closing: softly brushed petrol jacket over the brick-toned
            // blouse. Pencil, work trousers and sleeves stay recognisably hers.
            Vector3 Suede(float u,float t,float lift){
                float open=Lerp(.37f,.62f,t)+.065f*Sin(t*PI);
                float a=Lerp(open,2*PI-open+.067f*t,u);
                return Poplin(a,Lerp(.053f,.997f,t),12+lift+4*Sin(t*PI*3+a));
            }
            b.CastGrid(Cloth,56,35,(i,j)=>Suede(i/56f,j/35f,0),(i,j)=>
                CastMix(ZankaPetrol,0x263031,.28f+.24f*Sin(i*.68f+j*.52f)));
            for(int s=-1;s<=1;s+=2){
                float edge=s==1?0:1;
                Vector3 Fold(float u,float t){
                    var open=Suede(Lerp(edge,.5f,(.067f+.015f*Sin(t*PI))*u),Lerp(.37f,.985f,t),1.2f);
                    return open+Vector3.forward*Sin(u*PI)*3.9f;
                }
                b.CastGrid(Cloth,8,18,(i,j)=>Fold(i/8f,j/18f),
                    (i,j)=>CastMix(0x3e585e,0x232e34,.05f+.34f*(1-i/8f)),false,s<0);
                b.CastGrid(Cloth,2,24,(i,j)=>Suede(Lerp(edge,.5f,.007f*i),j/24f,1.51f),
                    (i,j)=>CastMix(0x6c7070,0x344c50,.25f+.57f*(j%3)/2),false,s<0);
                b.Stroke(0x233d46,Cloth,6,3,new(s*74,157,157),new(s*121,169,150),new(s*151,187,125),
                    .45f,.68f);
                if(s==-1)Detail(b,0x9d7861,new(-96,439,150),9.2f,9.3f,3.8f,Metal);
            }
            b.CastGrid(Cloth,56,2,(i,j)=>Suede(i/56f,j*.017f,2.51f),
                (i,j)=>j==2?0x4d6569:0x25383e);
            return;
        }
        for(int sign=-1;sign<=1;sign+=2){
            Vector3 Fold(int i,int j,float lift=0){
                // Follow the poplin around the neck so both sides keep
                // their turn even where the opening rises asymmetrically.
                float u=i/9f,t=j/16f;
                float a=.46f+t*(.81f+1.01f*t)+.06f*u;
                float edge=Lerp(.916f,.969f,SmoothStep(0,1,2*t));
                float row=Lerp(.980f,edge,u);
                float roll=SmoothStep(1,.48f,t);
                return Poplin(sign*a,row,(4+lift+3*Sin(PI*u))*roll)+Vector3.up*(2*roll);
            }
            b.CastGrid(Cloth,9,16,(i,j)=>Fold(i,j),(i,j)=>CastMix(0x443b40,0x6a5752,.12f+.21f*Sin(PI*i/9)),
                false,sign>0);
            b.CastGrid(Cloth,9,16,(i,j)=>Fold(i,j,-1.1f),(_,_)=>0x302b31,
                false,sign<0);
        }
        // Tuck a single off-centre placket under the opening. The buttons sit
        // on the actual chest curve, not a zipper protruding into the neck.
        b.CastGrid(Cloth,6,13,(i,j)=>Poplin(-.053f+.027f*i,.821f+.013f*j,2.7f),
            (i,j)=>i==0||i==6?0x29272b:0x443b3c);
        for(int i=0;i<2;i++){
            Vector3 center=Poplin(.027f,.884f+.071f*i,4.1f);
            Detail(b,0x2a2527,center,5.3f,4.9f,2.2f,Leather);
            Detail(b,0x7d6859,center+Vector3.forward*1.6f,3.6f,3.5f,1.3f,Leather);
        }
    }

    static void ZankaApron(Forms b){
        const int oat=0xc0ad91,binding=0x9e8367;
        Vector3 Linen(float x,float t,float lift=0){
            // A bib taper at the ribs, wrapped waist and a front panel hanging
            // loose over denim. Keep the wash-streaks on the same cloth mesh.
            float below=InverseLerp(.55f,0,t);
            float w=t<.55f?Lerp(194,154,t/.55f):Lerp(154,111,(t-.55f)/.45f);
            float bow=Sin(PI*t)*3.2f*Sin(5*x+13*t)+below*3.1f*Sin(x*16+t*9);
            return new(w*x,Lerp(-222,410,t)-18*x*x*Pow(t,8)+bow*.4f,
                159+lift+bow+(18*below+9*t)*(1-x*x)-x*x*35+22*below*below
                +InverseLerp(.61f,.93f,t)*(12+8*Abs(x)));
        }
        int Dye(int i,int j)=>CastMix(oat,0x735940,.15f+.068f*Sin(i*.33f+j*.97f)
            +.033f*Sin(i*26.87f+j*8.12f)+(i<2||i>26?.09f:0));
        b.CastGrid(Cloth,28,30,(i,j)=>Linen(i/14f-1,j/30f),Dye);
        b.CastGrid(Cloth,28,30,(i,j)=>Linen(i/14f-1,j/30f,-2.5f),(_,_)=>0x9e845e,false,true);
        for(int s=-1;s<2;s+=2){
            b.CastGrid(Cloth,2,28,(i,j)=>Linen(s*(.966f+i*.017f),j/28f,2),
                (i,j)=>i==0?0xd4b89a:binding,false,s>0);
            b.Stroke(oat,Cloth,17,5,new(s*91,384,164),new(s*116,507,155),new(s*118,540,72),
                .98f,.95f,Vector3.forward);
            b.Stroke(oat,Cloth,16,5,new(s*118,540,72),new(s*114,565,-37),new(s*105,431,-143),
                1,.98f,Vector3.up);
            b.Stroke(binding,Cloth,16,4,new(s*105,431,-143),new(s*98,261,-155),new(-s*109,106,-135),.98f,1);
            b.Box(s*.094f,.397f,.163f,.029f,.014f,.009f,0x9c754e,Metal);
        }
        // The narrow tape continues around the waist and under the cross-back.
        for(int s=-1;s<2;s+=2){
            b.CastGrid(Cloth,24,5,(i,j)=>{
                float u=i/24f, a=u*2.441f+.722f;
                var start=Linen(s*.98f,.546f+j*.0078f,2);
                var hip=new Vector3(s*Sin(a)*173,start.y-10*Sin(PI*u)-16*u, 6+Cos(a)*147);
                return Vector3.Lerp(start,hip,InverseLerp(0,.27f,u));
            },(i,j)=>j==0||j==5?binding:CastMix(oat,binding,i/25f),false,s<0);
        }
        b.CastGrid(Cloth,22,3,(i,j)=>Linen(i/11f-1,.546f+j*.013f,3.15f),(i,j)=>j==1?oat:binding);
        b.CastGrid(Cloth,9,13,(i,j)=>Linen(.13f+.725f*i/9,.21f+j*.013f,2.9f+5.6f*Sin(j*PI/26)),
            (i,j)=>j>=11?binding:CastMix(oat,0x95816e,.25f+.13f*Sin(i*.59f+j*.28f)));
        b.Stroke(binding,Cloth,11,5,new(101,123,-145),new(137,113,-183),new(154,57,-167),.53f,.91f);
    }

    // Keep the original shoulder, elbow and wrist transforms. Only the
    // poplin, cuff and turned seam change over their existing motion envelope.
    static void ZankaSleeve(Forms b,int pigment,bool server,int side){
        b.Loft(pigment,Cloth,(-.334f,.052f,-.062f,.052f,.047f),(-.297f,.053f,-.062f,.056f,.052f),
            (-.285f,.057f,-.063f,.056f,.054f),(-.227f,.063f,-.074f,.06f,.055f),
            (-.113f,.061f,-.071f,.066f,.059f),(-.02f,.062f,-.074f,.07f,.062f),
            (.031f,.051f,-.061f,.059f,.050f),(.069f,.032f,-.044f,.058f,.027f));
        b.TurnZankaShoulder(side);
        int hem=CastMix(pigment,0x988078,server?.33f:.16f);
        b.Loft(hem,Cloth,(-.341f,.054f,-.065f,.056f,.052f),(-.331f,.057f,-.068f,.061f,.053f),
            (-.314f,.056f,-.065f,.057f,.053f),(-.304f,.061f,-.066f,.062f,.055f),(-.286f,.06f,-.066f,.058f,.053f));
    }
}

sealed partial class Forms {
    // Fold the head of the sleeve into the torso at the seam. It follows
    // the same shoulder pivot, including the initial reach in the café.
    public void TurnZankaShoulder(int side){
        for(int i=0;i<pos.Count;i++){
            var p=pos[i];var n=norm[i];
            float t=InverseLerp(-.035f,.080f,p.y);
            p.x-=side*(.057f*t*t+.016f*InverseLerp(-.282f,-.057f,p.y));
            pos[i]=p;norm[i]=new Vector3(n.x,n.y+side*(.114f/.115f)*t*n.x,n.z).normalized;
        }
    }

    // The exported face uses the current head pivot, not another animation
    // system. Only the cervical ring blends between chest and head.
    public sealed class ZankaPortrait {
        const int MatteHair=23; // ZP02/Dusk; reserved for this alternate groom.
        static readonly Vector3 pivot=new(0,.616f,.041f);
        readonly Mesh mesh;
        readonly Forms arm;
        ZankaPortrait(Mesh asset,Forms sleeve){mesh=asset;arm=sleeve;}

        public void Hand(Forms target,int side,bool atWork){
            // Bake one forearm, then mirror once, including triangle order.
            int start=target.VertexCount;
            for(int i=0;i<arm.VertexCount;i++){
                var p=arm.pos[i];var n=arm.norm[i];
                p.x*=-side;n.x*=-side;
                target.pos.Add(p);target.norm.Add(n);
                target.colors.Add(arm.colors[i]);target.props.Add(arm.props[i]);
            }
            for(int i=0;i<arm.indices.Count;i+=3){
                target.indices.Add(start+arm.indices[i]);
                target.indices.Add(start+arm.indices[i+(side<0?1:2)]);
                target.indices.Add(start+arm.indices[i+(side<0?2:1)]);
            }
            if(side<0||!atWork)return;
            // Small faded cube house tattoo on the outside of her forearm.
            const int faded=0x705543;
            void Edge(Vector3 p,Vector3 c,Vector3 q)=>target.Stroke(faded,17,.92f,.65f,p,c,q,.83f,.83f,Vector3.right);
            Vector3 a=new(26,-145,-21),b=new(28,-138,-7),c=new(24,-144,2),d=new(22,-163,2),e=new(24.4f,-167,-9),f=new(22.7f,-162,-21);
            Edge(a,new(28,-142,-16),b);Edge(b,new(27,-141,-3),c);Edge(c,new(23.4f,-153,2),d);
            Edge(d,new(24.8f,-165,-3),e);Edge(e,new(25.2f,-165,-15),f);Edge(f,new(24,-154,-21),a);
            Vector3 g=new(26.9f,-151,-10);
            Edge(a,new(27.5f,-148,-14),g);Edge(g,new(25.9f,-147,-3),c);Edge(g,new(25.8f,-159,-10),e);
        }

        public Transform Attach(Transform chest){
            var joint=new GameObject("Head").transform;
            joint.SetParent(chest,false);
            joint.localPosition=pivot;
            var view=joint.gameObject.AddComponent<SkinnedMeshRenderer>();
            view.rootBone=chest;
            view.bones=new[]{chest,joint};
            view.sharedMesh=mesh;
            view.sharedMaterial=solid;
            view.localBounds=new Bounds(pivot+new Vector3(0,.09f,0),new Vector3(.84f,.84f,.84f));
            return joint;
        }

        // Dagmar shares only this two-bone reader. Her DM01 stream is a head
        // without hands; never accept it in place of a complete ZP02 rig.
        public static ZankaPortrait Read(string name,bool headOnly=false){
            var asset=Resources.Load<TextAsset>(name);
            if(!asset)return null;
            var raw=asset.bytes;
            if(raw==null||raw.Length<20)return null;
            using var memory=new System.IO.MemoryStream(raw,false);
            using var r=new System.IO.BinaryReader(memory);
            if(r.ReadUInt32()!=(headOnly?0x31304d44u:0x3230505au))return null; // DM01 or ZP02
            int v=r.ReadInt32(),n=r.ReadInt32(),h=r.ReadInt32(),m=r.ReadInt32();
            if(v<1200||v>65000||n<3||n>390000||n%3!=0||
               (headOnly?(h!=0||m!=0):(h<100||h>6000||m<3||m>36000||m%3!=0))||
               raw.Length!=20+29*(v+h)+2*(n+m))return null;
            var p=new Vector3[v];var norm=new Vector3[v];var col=new Color32[v];
            var tex=new Vector2[v];var weights=new BoneWeight[v];var ind=new int[n];
            var sleeve=new Forms();
            bool Section(bool head,int points,int indices){
                for(int i=0;i<points;i++){
                    var a=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    var b=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    float mag=b.magnitude;
                    if(!(mag>.86f&&mag<1.14f))return false;
                    var dye=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255);
                    int tag=r.ReadByte();
                    float t=r.ReadByte()/255f;
                    if(head){
                        if(!(Abs(a.x)<.22f&&a.y>-.11f&&a.y<.34f&&Abs(a.z)<.22f))return false;
                        if(tag!=15&&tag!=17&&tag!=Metal&&tag!=Wood&&tag!=MatteHair)return false;
                        p[i]=a;norm[i]=b/mag;col[i]=dye;tex[i]=new Vector2(tag,0);
                        weights[i]=t>=.5f
                            ?new BoneWeight{boneIndex0=1,boneIndex1=0,weight0=t,weight1=1-t}
                            :new BoneWeight{boneIndex0=0,boneIndex1=1,weight0=1-t,weight1=t};
                    }else{
                        if(!(Abs(a.x)<.12f&&a.y>-.44f&&a.y<.05f&&Abs(a.z)<.12f&&tag==17))return false;
                        sleeve.pos.Add(a);sleeve.norm.Add(b/mag);sleeve.colors.Add(dye);sleeve.props.Add(new(tag,0));
                    }
                }
                for(int i=0;i<indices;i+=3){
                    int a=r.ReadUInt16(),b=r.ReadUInt16(),c=r.ReadUInt16();
                    if(a>=points||b>=points||c>=points||a==b||b==c||c==a)return false;
                    if(head){ind[i]=a;ind[i+1]=b;ind[i+2]=c;}
                    else{sleeve.indices.Add(a);sleeve.indices.Add(b);sleeve.indices.Add(c);}
                }
                return true;
            }
            if(!Section(true,v,n)||!Section(false,h,m))return null;
            var output=new Mesh{name=name,vertices=p,normals=norm,colors32=col,uv=tex,
                triangles=ind,bindposes=new[]{Matrix4x4.Translate(pivot),Matrix4x4.Translate(Vector3.zero)},
                boneWeights=weights};
            output.RecalculateBounds();
            return new ZankaPortrait(output,sleeve);
        }
    }

    static readonly ZankaPortrait[] zankaPortraits=new ZankaPortrait[2];
    static readonly bool[] triedPortrait=new bool[2];
    public static ZankaPortrait LoadZankaPortrait(bool street){
        int slot=street?0:1;
        if(!triedPortrait[slot]){
            triedPortrait[slot]=true;
            zankaPortraits[slot]=ZankaPortrait.Read(street?"ZankaPortraitStreet":"ZankaPortrait");
        }
        return zankaPortraits[slot];
    }
}
