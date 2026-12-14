using System;
using System.IO;
using System.Security.Cryptography;
using System.Collections.Generic;
using UnityEngine;
using static Forms;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    sealed class ProspektData {
        public V origin,along,cross;
        public float[] stations,offsets;
        public float[,] lift;
        public readonly Dictionary<int,ProspektFace[]> patch=new();
        public V At(float s,float q=0)=>origin+s*along+q*cross;
    }
    readonly struct ProspektFace {
        public readonly V a,b,c;public readonly bool poured;
        public ProspektFace(V first,V second,V last,bool slab){a=first;b=second;c=last;poured=slab;}
    }
    static ProspektData prospekt;
    static bool ProspektArg(string name)=>Array.IndexOf(Environment.GetCommandLineArgs(),name)>=0;
    static readonly bool ProspektCheck=ProspektArg("-prospektCheck");
    const int ProspektPour=0xc4bdaf,ProspektWall=0xb6b0a3,ProspektCap=0xc6c0b5,ProspektJoint=0x9f988c;
    int prospektFaces,prospektWalls,prospektWalkTicks;

    void ReadProspekt(Stream centre){
        prospekt=null;
        if(referenceDistrict||ProspektArg("-prospektOriginal"))return;
        var art=Resources.Load<TextAsset>("Prospekt");
        if(!art){Debug.LogWarning("PROSPEKT: pilot not installed; using stock terrain.");return;}
        try{
            using var f=new BinaryReader(new MemoryStream(art.bytes));
            if(f.ReadInt32()!=0x3150475a)throw new InvalidDataException("header");
            using var sha=SHA256.Create();long at=centre.Position;
            byte[] expected;
            try{centre.Position=0;expected=sha.ComputeHash(centre);}finally{centre.Position=at;}
            foreach(byte c in expected)if(f.ReadByte()!=c)throw new InvalidDataException("source survey differs");
            V Read()=>new(f.ReadSingle(),f.ReadSingle());
            V a=Read(),b=Read(),along=(b-a).normalized;
            if(!(D(a,new(346.8184f,-70.0793f))<.002f&&D(b,new(395.8884f,-57.2147f))<.002f))
                throw new InvalidDataException("axis");
            var study=new ProspektData{origin=a,along=along,cross=-Right(along)};
            int m=f.ReadByte(),n=f.ReadByte();
            if(m!=8||n!=10)throw new InvalidDataException("grid");
            float[] ReadAxis(int count,float lo,float hi){
                var list=new float[count];float prev=lo;
                for(int i=0;i<count;i++){
                    float x=f.ReadSingle();if(!(x>prev&&x<=hi))throw new InvalidDataException("bounds");
                    list[i]=x;prev=x;
                }
                return list;
            }
            study.stations=ReadAxis(m,7.2f,46);study.offsets=ReadAxis(n,-4.7f,4.7f);
            study.lift=new float[m,n];
            for(int i=0;i<m;i++)for(int j=0;j<n;j++){
                float d=f.ReadSingle();
                if(!(d>=-.16f&&d<=.64f)||(i==0||j==0||i==m-1||j==n-1)&&d!=0)throw new InvalidDataException("grade");
                study.lift[i,j]=d;
            }
            int replace=f.ReadUInt16();
            if(replace<100||replace>250)throw new InvalidDataException("strip size");
            int total=0;
            for(int k=0;k<replace;k++){
                int surface=f.ReadByte(),id=f.ReadInt32(),nFaces=f.ReadUInt16();total+=nFaces;
                if(surface is not (1 or 3)||id<0||id>=350000||nFaces<1||nFaces>140||total>3600)throw new InvalidDataException("surface record");
                var faces=new ProspektFace[nFaces];
                V Point(){V p=Read();if(!(p.x>=350&&p.x<=396&&p.y>=-76&&p.y<=-49))throw new InvalidDataException("surface position");return p;}
                for(int j=0;j<nFaces;j++){
                    byte ink=f.ReadByte();if(ink>1||ink==1&&surface!=1)throw new InvalidDataException("finish");
                    faces[j]=new(Point(),Point(),Point(),ink==1);
                }
                if(!study.patch.TryAdd(surface*350000+id,faces))throw new InvalidDataException("duplicate face");
            }
            if(f.BaseStream.Position!=f.BaseStream.Length)throw new InvalidDataException("length");
            prospekt=study;
        }catch(Exception e)when(e is IOException||e is InvalidDataException){Debug.LogWarning("PROSPEKT: "+e.Message+"; using stock terrain.");}
    }
    static float ProspektLift(float x,float z){
        // Sample the identical triangulated displacement table used to split
        // the DMR mesh. A sum of two planes is still plane-exact on each join.
        var p=prospekt;
        if(p==null||x<351||x>395||z< -75||z> -52)return 0;
        V at=new V(x,z)-p.origin;
        float s=V.Dot(at,p.along),q=V.Dot(at,p.cross);
        var a=p.stations;var b=p.offsets;
        if(s<=a[0]||s>=a[^1]||q<=b[0]||q>=b[^1])return 0;
        int i=0,j=0;
        while(a[i+1]<s)i++;
        while(b[j+1]<q)j++;
        float u=(s-a[i])/(a[i+1]-a[i]),v=(q-b[j])/(b[j+1]-b[j]);var h=p.lift;
        return u+v<=1?h[i,j]*(1-u-v)+h[i+1,j]*u+h[i,j+1]*v:
            h[i+1,j+1]*(u+v-1)+h[i+1,j]*(1-v)+h[i,j+1]*(1-u);
    }
    bool DressProspekt(Forms target,int layer,int index,int ink,int material){
        if(prospekt==null||!prospekt.patch.TryGetValue(layer*350000+index,out var detail))return false;
        foreach(var f in detail){
            target.Triangle(Ground(f.a),Ground(f.b),Ground(f.c),f.poured?ProspektPour:ink,f.poured?0:material);
            prospektFaces++;
        }
        return true;
    }
    void BuildProspektWalls(){
        var p=prospekt;if(p==null)return;
        float start=p.stations[0],end=p.stations[^1];
        var knots=new SortedSet<float>(p.stations);
        const float slab=2.45f;
        for(float s=start+.42f;s<end;s+=.42f)knots.Add(s);
        for(float s=start+slab;s<end-.008f;s+=slab){knots.Add(s-.004f);knots.Add(s+.004f);}
        var art=new Forms();
        foreach(int sign in new[]{-1,1}){
            float inner=sign<0?-1.25f:1.18f,outer=sign<0?-1.6f:1.49f;
            (Vector3 low,Vector3 cap,Vector3 far,Vector3 heel) Row(float s){
                V front=p.At(s,inner),back=p.At(s,outer);
                Vector3 low=Ground(front,.09f),heel=Ground(back,.085f);
                // Upper faces continue the lawn edge; the exposed drop is
                // at the inner line, not a raised rail on the grass side.
                float h=Max(Ground(front).y,Ground(back).y)+.031f*Ramp(start,start+2.6f,s)*Ramp(end,end-2.6f,s);
                Vector3 top=new(front.x,h,front.y),far=new(back.x,h-.004f,back.y);
                return(low,top,far,heel);
            }
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color){
                if(sign>0)(b,d)=(d,b);
                art.Triangle(a,b,c,color,0);art.Triangle(a,c,d,color,0);
            }
            float previous=start;var row=Row(start);
            foreach(float s in knots){
                if(s<=previous+.0003f)continue;
                var next=Row(s);float mid=(previous+s)*.5f;
                bool seam=Abs((mid-start)/slab-Round((mid-start)/slab))*slab<.0055f;
                int panel=FloorToInt((mid-start)/slab),wall=ProspektWall+(panel%3==1?0x030303:0);
                Quad(row.low,next.low,next.cap,row.cap,seam?ProspektJoint:wall);
                Quad(row.cap,next.cap,next.far,row.far,seam?ProspektJoint:ProspektCap);
                Quad(row.far,next.far,next.heel,row.heel,seam?ProspektJoint:wall);
                row=next;previous=s;
            }
            // Exactly the retaining strip, not a collider over either open
            // end or across the neighboring X. Kerb ends feather below step height.
            const float hardFrom=10.2f,hardTo=42.4f;
            parcels.Add(new[]{p.At(hardFrom,inner),p.At(hardTo,inner),p.At(hardTo,outer),p.At(hardFrom,outer)});
            prospektWalls++;
        }
        art.Finish("Gahurův prospekt • lité chodníky a sklocementové hrany",null,false,false);
    }

    static V ProspektHub=>new(346.8184f,-70.0793f);
    static V ProspektEast=>new(395.8884f,-57.2147f);
    static V ProspektAt(float s,float q=0){V n=(ProspektEast-ProspektHub).normalized;return ProspektHub+s*n-q*Right(n);}
    static readonly V[] ProspektQA={new(332.12f,-73.737f),ProspektHub,ProspektEast};
    void ProspektFrames(){
        if(delay-->0)return;
        void Fail(string why){Debug.LogError("PROSPEKT: "+why);Application.Quit(2);}
        bool dressed=!ProspektArg("-prospektOriginal")&&!referenceDistrict;
        if(stage==0){
            if(dressed ? prospekt==null||prospektFaces<1500||prospektWalls!=2 : prospekt!=null||prospektFaces!=0||prospektWalls!=0){Fail("pilot state");return;}
            if(Solid(ProspektQA[0],.32f)||Solid(ProspektQA[2],.32f)||Solid(ProspektHub,.32f)){Fail("existing junction closed");return;}
            for(float s=10.6f;s<42.1f;s+=.6f){
                if(Solid(ProspektAt(s),.52f)){Fail($"walk centre not clear, s={s:F1}");return;}
                if(dressed&&(!Solid(ProspektAt(s,1.30f),.12f)||!Solid(ProspektAt(s,-1.45f),.12f))){Fail($"retaining face not solid, s={s:F1}");return;}
            }
            foreach(float s in new[]{1f,5.5f,47.5f,50.2f}){
                for(float q=-3;q<=3;q+=.4f)if(ProspektLift(ProspektAt(s,q).x,ProspektAt(s,q).y)!=0){Fail("transition modified a junction");return;}
            }
        }
        if(stage<3){
            var (name,s,q,h,target,tq,ty)=stage switch{
                0=>("01-k-obchodnimu-domu",33f,.28f,1.57f,4.2f,-1.25f,.66f),
                1=>("02-od-krizeni",12.2f,-.19f,1.55f,41.3f,.1f,.46f),
                _=>("03-nadhled-na-park",28.5f,6.6f,8.5f,26.8f,-.3f,.07f)
            };
            velocity=walkMotion=V.zero;driving=below=false;hideHud=true;
            foot=focus=ProspektAt(12.1f);Draw(1);
            Vector3 SameCamera(V v,float above)=>Ground(v,above-ProspektLift(v.x,v.y));
            Vector3 eye=SameCamera(ProspektAt(s,q),h),aim=SameCamera(ProspektAt(target,tq),ty);
            cam.fieldOfView=51;cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye,Vector3.up));
            Checkpoint(name);
            if(stage==3){foot=focus=ProspektQA[0];velocity=walkMotion=V.zero;}
            return;
        }
        int pass=stage-3;
        if(pass>=4){
            Debug.Log($"ROUTE PASS – PROSPEKT: both directions through the original X, retaining edges {prospektWalls}, replacement faces {prospektFaces}, {clock:F2}s.");
            Application.Quit();return;
        }
        V goal=ProspektQA[pass==1?2:pass==3?0:1];
        for(int i=0;i<18;i++){
            V delta=goal-foot;
            if(delta.magnitude<.20f){stage++;prospektWalkTicks=0;break;}
            if(++prospektWalkTicks>2000){Fail($"walk blocked at {foot}, goal {goal}");return;}
            Sim(new Controls{axes=delta.normalized});
        }
        Draw(2);
    }
}
