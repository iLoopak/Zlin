using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // All profile positions are world metres. Read the paint masks from the
    // same generator as the two insets, not from a separate Unity spline.
    const string PodBayStop="73/2";
    const int PodBayMarker=3;
    static readonly V podRoad=new(90.949f,985.603f),podFront=new(.4701f,.8826f);
    static readonly V podOut=new(.8826f,-.4701f);
    V[] podConcrete,podWarning;
    bool HasPodBay=>podConcrete!=null;
    bool podBabouTest;

    void ReadPodBabou(){
        var data=Resources.Load<TextAsset>("PodBabou");
        if(!data)return;
        try{
            using var f=new BinaryReader(new MemoryStream(data.bytes,false));
            if(f.ReadInt32()!=0x31304250)throw new InvalidDataException("PB01 signature");
            V[] Ring(){
                int n=f.ReadInt32();
                if(n<3||n>500)throw new InvalidDataException("PB01 ring size");
                var points=new V[n];
                for(int i=0;i<n;i++){
                    var p=new V(f.ReadSingle(),f.ReadSingle());
                    if(!(D(p,podRoad)<42))throw new InvalidDataException("PB01 position");
                    points[i]=p;
                }
                return points;
            }
            var concrete=Ring();var warning=Ring();
            if(f.BaseStream.Position!=f.BaseStream.Length)throw new InvalidDataException("PB01 trailing bytes");
            podConcrete=concrete;podWarning=warning;
        }catch(Exception e) when (e is IOException || e is InvalidDataException){Debug.LogWarning("Pod Babou artwork unavailable: "+e.Message);}
    }
    static bool NearPod(V p)=>Abs(p.x-podRoad.x)<38&&Abs(p.y-podRoad.y)<36;
    static bool InPodRing(V p,V[] ring){
        bool inside=false;
        for(int i=0,j=ring.Length-1;i<ring.Length;j=i++){
            V a=ring[i],b=ring[j];
            if((a.y>p.y)!=(b.y>p.y)&&p.x<a.x+(b.x-a.x)*(p.y-a.y)/(b.y-a.y))
                inside=!inside;
        }
        return inside;
    }
    int PodInk(V p,int original,int material){
        if(!HasPodBay||!NearPod(p))return original;
        if(material==Road&&original==0x494850&&InPodRing(p,podConcrete))return 0x77746b;
        return material==Stone&&InPodRing(p,podWarning)?0xa49483:original;
    }

    bool PodBoardingKerb(V a,V b){
        if(!HasPodBay)return false;
        V p=(a+b)*.5f,offset=p-podRoad;
        if(!NearPod(p)||V.Dot(offset,podOut)<3.48f)return false;
        // The serialized road boundary owns the kerb. Match its real outer
        // edge, excluding the inboard seam and transition to unaltered kerbs.
        for(int i=0;i<podConcrete.Length;i++){
            V q=podConcrete[i],r=podConcrete[(i+1)%podConcrete.Length],e=r-q;
            if(e.sqrMagnitude<.000001f)continue;
            if(D(p,q+e*Clamp01(V.Dot(p-q,e)/e.sqrMagnitude))<.035f)return true;
        }
        return false;
    }
    void PodKerb(V a,V b){
        // One 11 cm boarding lip, outside the bay. Not a stack of painted
        // planes over the old kerb, and no new wheel collision plane.
        V n=Right((b-a).normalized);
        if(V.Dot(n,podOut)<0)(a,b,n)=(b,a,-n);
        Vector3 A(V p,float d,float h)=>Ground(p+n*d,h);
        Vector3 a0=A(a,-.008f,.101f),b0=A(b,-.008f,.101f);
        float EndLift(V p)=>.168f+.043f*Ramp(3.43f,3.98f,V.Dot(p-podRoad,podOut));
        float aLift=EndLift(a),bLift=EndLift(b);
        Vector3 a1=A(a,.038f,aLift),b1=A(b,.038f,bLift);
        Vector3 a2=A(a,.207f,aLift-.014f),b2=A(b,.207f,bLift-.014f);
        Vector3 a3=A(a,.279f,.102f),b3=A(b,.279f,.102f);
        GhFace(town,a0,b0,b1,a1,0x93908a,Stone);
        GhFace(town,a1,b1,b2,a2,0xbfb8ab,Stone);
        GhFace(town,a2,b2,b3,a3,0xa9a49a,Stone);
    }
}
