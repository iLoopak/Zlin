using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    const string CepkovRiverSlopeSha="5fafa07410b6dec5b30b4ed6dc344f34021df814f04afa51149e657a516ccba5";
    static V[][] cepkovRiverRings;
    bool cepkovRiverCheck;
    int cepkovRiverInk;
    static bool HasCepkovRiver=>cepkovRiverRings!=null;
    static bool WantsCepkovRiver=>Array.IndexOf(Environment.GetCommandLineArgs(),"-cepkovRiver")>=0;
    // Existing 3D terrain; this deliberately does not enter DriveZoneEdge,
    // move the bridge, or add a new bus/car route behind the walk.
    static float CepkovRiverEdge(V p){
        if(!HasCepkovRiver||p.x<255||p.x>365||p.y<501||p.y>563)return float.NegativeInfinity;
        bool pass=false;float d=40000;
        foreach(V[] ring in cepkovRiverRings){
            pass^=Touches(p,0,ring);
            V a=ring[^1];
            foreach(V b in ring){
                V v=b-a;float k=v.sqrMagnitude;
                if(k>1e-8f){
                    V n=p-a;d=Min(d,(n-v*Clamp01(V.Dot(n,v)/k)).sqrMagnitude);
                }
                a=b;
            }
        }
        return Sqrt(d)*(pass?1:-1);
    }
    static bool OnCepkovRiver(V p)=>p.y<552&&CepkovRiverEdge(p)>=0;
    void LoadCepkovRiver(byte[] slope){
        cepkovRiverRings=null;cepkovRiverInk=0;
        if(!WantsCepkovRiver||referenceDistrict)return;
        var asset=Resources.Load<TextAsset>("CepkovRiverBank");
        if(!asset||chartBytes==null){Debug.LogWarning("CEPKOV RIVER: pilot data missing; keeping old playable area.");return;}
        using var sha=SHA256.Create();
        if(BitConverter.ToString(sha.ComputeHash(slope)).Replace("-","").ToLowerInvariant()!=CepkovRiverSlopeSha){
            Debug.LogWarning("CEPKOV RIVER: changed survey; keeping old playable area.");return;
        }
        try{
            using var f=new BinaryReader(new MemoryStream(asset.bytes));
            if(f.ReadInt32()!=0x3142435a)throw new InvalidDataException("header");
            int x=f.ReadInt32(),z=f.ReadInt32(),w=f.ReadInt32(),h=f.ReadInt32(),n=f.ReadInt32();
            if(x!=255||z!=501||w!=220||h!=124||n<1||n>8)throw new InvalidDataException("extent");
            var rings=new V[n][];int points=0;
            for(int i=0;i<n;i++){
                int count=f.ReadInt32();points+=count;
                if(count<3||count>255||points>255)throw new InvalidDataException("ring size");
                var ring=rings[i]=new V[count];
                for(int j=0;j<count;j++){
                    V p=new(f.ReadSingle(),f.ReadSingle());
                    if(!(p.x>=x&&p.x<=x+w*.5f&&p.y>=z&&p.y<=z+h*.5f))throw new InvalidDataException("ring point");
                    ring[j]=p;
                }
            }
            var tint=f.ReadBytes(w*h);
            if(tint.Length!=w*h||f.BaseStream.Position!=f.BaseStream.Length)throw new InvalidDataException("chart length");
            foreach(byte c in tint)if(c is not (0 or 27 or 54 or 56 or 137 or 213))throw new InvalidDataException("chart index");
            // Validate before writing any cells. Keep all existing water,
            // rail and physical surfaces. Remove only the obsolete chart
            // border where it would run across the opened north entrances.
            cepkovRiverRings=rings;
            V origin=Chart(new(x,z));
            for(int j=0;j<h;j++){
                int start=(int)origin.x+((int)origin.y+j)*mapW;
                float row=z+.25f+.5f*j;
                for(int i=0;i<w;i++){
                    byte ink=tint[j*w+i];int at=4*(start+i);
                    if(ink==0)continue;
                    byte old=chartBytes[at];
                    bool formerRim=old==213&&ink!=213&&row>=551.5f&&row<=553f&&
                        CepkovRiverEdge(new(x+.25f+.5f*i,row))>.65f;
                    if(old!=0&&old!=16&&!formerRim)continue;
                    chartBytes[at]=ink;cepkovRiverInk++;
                }
            }
        }catch(Exception e) when(e is IOException||e is InvalidDataException){Debug.LogWarning($"CEPKOV RIVER: {e.Message}; keeping old playable area.");}
    }

    // Way vertices retained from the projected OSM source, not teleports.
    static readonly V[] CepkovRiverWalk={
        new(294.6771f,560.2428f),new(309.1798f,551.3757f),new(362.023f,514.3575f),
        new(357.3465f,507.6648f),new(355.0689f,503.6175f),new(329.9212f,520.1559f),
        new(306.2265f,535.191f),new(288.7295f,543.3155f),new(272.5094f,549.7317f),new(257.9773f,555.3889f)
    };
    void CepkovRiverFrames(){
        if(delay-->0)return;
        void Fail(string hint){Debug.LogError("CEPKOV RIVER: "+hint);Application.Quit(2);}
        var low=new V(329.9212f,520.1559f);
        var oldBridge=new V(BridgeX(460),460);
        var water=new V(368,471);
        if(stage==0){
            bool want=WantsCepkovRiver&&!referenceDistrict;
            if(want!=HasCepkovRiver||want&&cepkovRiverInk==0){Fail("pilot/atlas mode mismatch");return;}
            if(Solid(oldBridge,.32f)||DriveZoneEdge(oldBridge)<5||ZoneEdge(water)>=0||DriveZoneEdge(low)>=0){Fail("bridge, water or drive boundary changed");return;}
            if(!want){
                if(!Solid(low,.32f)){Fail("pilot walk open by default");return;}
                Debug.Log("ROUTE PASS – Čepkov river baseline remains closed.");Application.Quit();return;
            }
            if(Solid(low,.32f)){Fail("original path is not clear");return;}
            foot=focus=CepkovRiverWalk[0];velocity=V.zero;below=false;Draw(2);
            Checkpoint("01-vstup-z-cepkova");return;
        }
        int last=CepkovRiverWalk.Length-1;
        if(stage>last*2){
            Debug.Log($"ROUTE PASS – Čepkov walk both ways, {clock:F2}s, atlas {cepkovRiverInk} cells; bridge/car limits retained.");
            Application.Quit();return;
        }
        for(int i=0;i<18;i++){
            V target=CepkovRiverWalk[stage<=last?stage:last*2-stage];V delta=target-foot;
            if(++ticks>90*31){Fail($"walk blocked at {foot}, target={target}");return;}
            if(delta.magnitude<.20f){
                ticks=0;
                if(stage==3||stage==4||stage==last||stage==last*2){
                    Draw(2);
                    Checkpoint(stage==3?"02-spojka-u-vyletni":stage==4?"03-nabrezi":stage==last?"04-vystup-zezdola":"05-zpet-v-cepkove");
                }else{stage++;}
                return;
            }
            Sim(new Controls{axes=delta.normalized});
        }
        Draw(2);
    }
}
