using System.Collections.Generic;
using System.IO;
using UnityEngine;

// The district's existing UV and material model still shades every surface.
// A body is read once per profile, never per actor or per frame. In particular
// no wheel/pivot, contact, light projection or wear is loaded from this file.
sealed partial class Forms {
    public sealed class CityBody {
        readonly Vector3[] points,normals;
        readonly Color32[] inks;
        readonly Vector2[] finish;
        readonly ushort[] triangles;
        readonly int[] ends=new int[6];  // ordinary, LF/RF/LR/RR, optional rack
        readonly int standard;

        public CityBody(byte[] data,int style,float w,float l,float rear,float front,float r,float h,float belt,float cowl){
            using var input=new BinaryReader(new MemoryStream(data,false));
            if(data.Length<72||input.ReadUInt32()!=0x3156435a||input.ReadInt32()!=style)
                throw new InvalidDataException("Expected ZCV1 body for this civilian slot");
            foreach(float reference in new[]{w,l,rear,front,r,h,belt,cowl})
                if(input.ReadSingle()!=reference)throw new InvalidDataException("Fleet stations changed; rebake body");

            for(int j=0;j<ends.Length;j++){
                ends[j]=input.ReadInt32();
                int previous=j==0?0:ends[j-1];
                if(ends[j]<previous||(ends[j]==previous&&j!=5))
                    throw new InvalidDataException("Missing body or lamp vertices");
            }
            int n=ends[5];standard=input.ReadInt32();
            int count=input.ReadInt32();
            if(n>16000||standard<3||count<standard||count>36000||standard%3!=0||count%3!=0||
               data.LongLength!=72L+17L*n+2L*count)
                throw new InvalidDataException("Invalid body length");

            points=new Vector3[n];normals=new Vector3[n];inks=new Color32[n];finish=new Vector2[n];
            Vector3 Read3(float divisor)=>new(input.ReadInt16()/divisor,input.ReadInt16()/divisor,input.ReadInt16()/divisor);
            int group=0;
            for(int j=0;j<n;j++){
                while(j>=ends[group])group++;
                Vector3 p=Read3(10000);points[j]=p;
                normals[j]=Read3(32767);
                inks[j]=new Color32(input.ReadByte(),input.ReadByte(),input.ReadByte(),255);
                int kind=input.ReadByte();
                float glow=input.ReadByte()/64f;
                finish[j]=new Vector2(kind,glow);
                if(Mathf.Abs(p.x)>w+.22f||Mathf.Abs(p.z)>l+.056f||p.y<0||p.y>h+.42f||
                   Mathf.Abs(normals[j].sqrMagnitude-1)>.001f||
                   !(kind==0||kind==12||kind==19||kind==20))
                    throw new InvalidDataException("Body outside profile envelope");
                if(group>=1&&group<=4){
                    if(p.x*(group%2==1?-1:1)<=0||p.z*(group<=2?1:-1)<=.72f*l||p.y>=belt)
                        throw new InvalidDataException("Wrong lamp corner");
                }else if(glow>0)throw new InvalidDataException("Unassigned light");
            }
            triangles=new ushort[count];
            for(int j=0;j<count;j++){
                ushort index=input.ReadUInt16();
                if(j<standard?index>=ends[4]:index<ends[4]||index>=n)
                    throw new InvalidDataException("Invalid body index");
                triangles[j]=index;
            }
        }

        public void Add(Forms dst,int paint,bool rack,bool moving,int[] lamps){
            int first=dst.VertexCount;
            Color32 coat=Ink(paint);
            for(int j=0;j<ends[rack?5:4];j++){
                var ink=inks[j];
                dst.pos.Add(points[j]);dst.norm.Add(normals[j]);
                dst.colors.Add(ink.r==255&&ink.g==0&&ink.b==255?coat:ink);
                dst.props.Add(moving?finish[j]:new Vector2(finish[j].x,0));
            }
            for(int j=0;j<(rack?triangles.Length:standard);j++)dst.indices.Add(first+triangles[j]);
            if(lamps==null)return;
            for(int j=0;j<4;j++){
                lamps[j*2]=first+ends[j];lamps[j*2+1]=ends[j+1]-ends[j];
            }
        }
    }
}

public partial class District {
    static readonly bool cityBodies=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-classicCityBodies")<0;
    readonly Dictionary<int,Forms.CityBody> citySkins=new();

    // Replace just the ordinary two-colour fleet, not the rally cars, patrol,
    // rooftop delivery signs or story-specific cars that use the same style.
    int CityShell(Forms b,int style,int paint,Body f,bool moving,int[] lamps){
        if(!cityBodies||(paint!=colors[style]&&paint!=alternate[style]))return -1;
        string asset=style switch{0=>"CityHatch",1=>"CitySedan",4=>"CityVan",_=>null};
        if(asset==null)return -1;
        if(!citySkins.TryGetValue(style,out var skin)){
            var file=Resources.Load<TextAsset>(asset);
            try{
                if(!file)throw new InvalidDataException("Missing body");
                skin=new Forms.CityBody(file.bytes,style,f.w,f.l,f.rear,f.front,f.r,f.height,f.belt,f.cowl);
            }catch(InvalidDataException e){
                Debug.LogWarning($"{asset}: {e.Message}. Using the original shell.");
            }finally{
                if(file)Resources.UnloadAsset(file);
            }
            citySkins.Add(style,skin);
        }
        if(skin==null)return -1;
        skin.Add(b,paint,style==4&&paint==alternate[4],moving,lamps);
        // Existing 5-spoke, machined 7-spoke or pressed steel wheel drawing.
        // Only the spoke pattern changes; use this slot's original dimensions.
        int rim=style==0?3:style==4?5:2;
        if(!moving)foreach(float at in new[]{f.rear,f.front})Coachwork.Wheels(b,rim,f.w,at,f.r);
        return rim;
    }
}
