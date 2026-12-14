using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    const string CentreNorthCentreSha="53867dc69fbeca2423a023c58a34aa1022ef8e8adf3b7012ac6d98e2909a473d";
    const string CentreNorthSlopeSha="5fafa07410b6dec5b30b4ed6dc344f34021df814f04afa51149e657a516ccba5";
    static V[][] centreNorthFoot;
    bool centreNorthCheck;
    int centreNorthInk;
    static bool CentreNorthArg(string value)=>Array.IndexOf(Environment.GetCommandLineArgs(),value)>=0;
    static float CentreNorthEdge(V p,V[][] rings){
        if(rings==null||p.x<430||p.x>551||p.y<320||p.y>362)return float.NegativeInfinity;
        bool pass=false;float d=40000;
        foreach(V[] ring in rings){
            pass^=Touches(p,0,ring);V a=ring[^1];
            foreach(V b in ring){
                V v=b-a;float k=v.sqrMagnitude;
                if(k>1e-8f){V n=p-a;d=Min(d,(n-v*Clamp01(V.Dot(n,v)/k)).sqrMagnitude);}
                a=b;
            }
        }
        return Sqrt(d)*(pass?1:-1);
    }
    static float CentreNorthWalkEdge(V p)=>CentreNorthEdge(p,centreNorthFoot);
    static bool OnCentreNorth(V p)=>p.y>328&&CentreNorthWalkEdge(p)>=0;
    void LoadCentreNorth(){
        centreNorthFoot=null;centreNorthInk=0;
        if(referenceDistrict||!CentreNorthArg("-centreNorthWedge"))return;
        var package=Resources.Load<TextAsset>("CentreNorthWedge");
        var centre=Resources.Load<TextAsset>("Centre");var slope=Resources.Load<TextAsset>("Slope");
        if(!package||!centre||!slope||chartBytes==null){Debug.LogWarning("CENTRE NORTH: pilot data missing; keeping old boundary.");return;}
        using var sha=SHA256.Create();
        string Sum(byte[] b)=>BitConverter.ToString(sha.ComputeHash(b)).Replace("-","").ToLowerInvariant();
        if(Sum(centre.bytes)!=CentreNorthCentreSha||Sum(slope.bytes)!=CentreNorthSlopeSha){
            Debug.LogWarning("CENTRE NORTH: survey changed; keeping old boundary.");return;
        }
        try{
            using var f=new BinaryReader(new MemoryStream(package.bytes));
            if(f.ReadInt32()!=0x314e435a)throw new InvalidDataException("header");
            int x=f.ReadInt32(),z=f.ReadInt32(),w=f.ReadInt32(),h=f.ReadInt32();
            if(x!=431||z!=321||w!=238||h!=80)throw new InvalidDataException("extent");
            V[][] Rings(){
                int n=f.ReadInt32(),total=0;
                if(n<1||n>8)throw new InvalidDataException("ring count");
                var rings=new V[n][];
                for(int i=0;i<n;i++){
                    int count=f.ReadInt32();
                    if(count<3||count>255||(total+=count)>255)throw new InvalidDataException("ring size");
                    var r=rings[i]=new V[count];
                    for(int j=0;j<count;j++){
                        V p=new(f.ReadSingle(),f.ReadSingle());
                        if(!(p.x>=x&&p.x<=x+w*.5f&&p.y>=z&&p.y<=z+h*.5f))throw new InvalidDataException("ring point");
                        r[j]=p;
                    }
                }
                return rings;
            }
            var foot=Rings();var tint=f.ReadBytes(w*h);
            if(tint.Length!=w*h||f.BaseStream.Position!=f.BaseStream.Length)throw new InvalidDataException("chart length");
            foreach(byte c in tint)if(c is not (0 or 27 or 54 or 56 or 137 or 213))throw new InvalidDataException("chart index");
            centreNorthFoot=foot;
            V origin=Chart(new(x,z));
            for(int j=0;j<h;j++){
                int start=(int)origin.x+((int)origin.y+j)*mapW;
                float row=z+.25f+.5f*j;
                float vodni=Lerp(425.0195f,449.5354f,InverseLerp(317.582f,331.9444f,row));
                for(int i=0;i<w;i++){
                    byte ink=tint[j*w+i];int at=4*(start+i);
                    if(ink==0)continue;
                    byte old=chartBytes[at];
                    // The atlas outline is not a kerb: keep the original
                    // road and remove the old line only at open entrances.
                    V p=new(x+.25f+.5f*i,row);
                    bool rim=old==213&&ink!=213&&row>=327f&&row<=329f&&CentreNorthWalkEdge(p)>.65f;
                    // Slope's old plan begins before its terrain. Restore
                    // the measured Vodní asphalt cells masked by its grass
                    // at this small overlap, not an actual gap in the 3D.
                    bool seam=old==27&&ink==137&&row>=325.5f&&row<328f&&
                        Abs(p.x-vodni)<3.05f&&CentreNorthWalkEdge(p)>.05f;
                    if(old!=0&&old!=16&&!rim&&!seam)continue;
                    chartBytes[at]=ink;centreNorthInk++;
                }
            }
        }catch(Exception e) when(e is IOException||e is InvalidDataException){
            Debug.LogWarning($"CENTRE NORTH: {e.Message}; keeping old boundary.");
        }
    }

    static readonly V[] CentreNorthParkWalk={
        new(496.6378f,316.936f),new(515.6105f,335.1804f),new(518.2377f,337.7105f),
        new(526.7029f,330.5878f),new(534.7921f,324.4657f)
    };
    void CentreNorthFrames(){
        if(delay-->0)return;
        void Fail(string hint){Debug.LogError("CENTRE NORTH: "+hint);Application.Quit(2);}
        var mid=CentreNorthParkWalk[2];var road=new V(481,350.9f);var oldBridge=new V(BridgeX(459),459);
        if(stage==0){
            bool want=CentreNorthArg("-centreNorthWedge")&&!referenceDistrict;
            if(want!=(centreNorthFoot!=null)||want&&centreNorthInk==0){Fail("pilot/atlas mode mismatch");return;}
            if(Solid(oldBridge,.32f)||DriveZoneEdge(oldBridge)<5||ZoneEdge(new(470,415))>=0||
               DriveZoneEdge(new(490.41f,365.75f))>=0||DriveZoneEdge(new(516.41f,358.18f))>=0||DriveZoneEdge(road)>=0){Fail("bridge, railroad, or road mode changed unexpectedly");return;}
            if(Solid(mid,.32f)==want){Fail("footway reach does not match the requested mode");return;}
            if(!want){Debug.Log("ROUTE PASS – Centre north baseline remains closed.");Application.Quit();return;}
            foot=focus=CentreNorthParkWalk[0];velocity=V.zero;below=false;Draw(2);Checkpoint("01-vstup-do-sadu");return;
        }
        int last=CentreNorthParkWalk.Length-1;
        if(stage>last*2){Debug.Log($"ROUTE PASS – Sad Svobody walk both ways, {clock:F2}s, atlas {centreNorthInk} cells.");Application.Quit();return;}
        for(int i=0;i<18;i++){
            V delta=CentreNorthParkWalk[stage<=last?stage:last*2-stage]-foot;
            if(++ticks>90*31){Fail($"walk blocked at {foot}");return;}
            if(delta.magnitude<.20f){
                ticks=0;
                if(stage==2||stage==last||stage==last*2){
                    Draw(2);Checkpoint(stage==2?"02-severni-cip-sadu":stage==last?"03-druhe-napojeni":"04-zpet-v-centru");
                }else{stage++;}
                return;
            }
            Sim(new Controls{axes=delta.normalized});
        }
        Draw(2);
    }
}
