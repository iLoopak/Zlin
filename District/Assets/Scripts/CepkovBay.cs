using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    const string CepkovBayStop="24/2";
    const int CepkovBayMarker=2;
    static readonly V ceRoad=new(364.290f,586.192f),ceOut=new(.90828f,.41837f);
    V[] ceConcrete;
    bool HasCepkovBay=>ceConcrete!=null;
    void ReadCepkovBay(){
        var rings=ReadBayRings("CepkovBay",0x31304243,ceRoad,42,1);
        if(rings!=null)ceConcrete=rings[0];
    }
    static bool NearCeBay(V p)=>Abs(p.x-ceRoad.x)<41&&Abs(p.y-ceRoad.y)<36;
    int CeBayInk(V p,int original,int material)=>
        HasCepkovBay&&NearCeBay(p)&&material==Road&&original==0x494850&&InPodRing(p,ceConcrete)?0x767a78:original;
    bool CeBayKerb(V a,V b){
        if(!HasCepkovBay)return false;
        V centre=(a+b)*.5f;
        return NearCeBay(centre)&&V.Dot(centre-ceRoad,ceOut)>5.8f&&NearBayEdge(centre,ceConcrete);
    }
}
