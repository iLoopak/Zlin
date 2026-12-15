using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    static SportovniSheet sportovni;
    const int SportovniShellId=55976047;
    const int SportovniChartX=640,SportovniChartZ=1086,SportovniChartW=140,SportovniChartH=372;
    sealed class SportovniSheet{
        public V[] walk,drive,home,roof;
        public float top;
        public byte[] chart;
    }

    // Only the stated geographic apron can be enabled by this pack. Parse
    // all blocks before altering a chart pixel or replacing a visible shell.
    static bool ValidSportovniApron(TextAsset asset){
        using var r=new BinaryReader(new MemoryStream(asset.bytes,false));
        if(r.BaseStream.Length>550000||r.ReadUInt32()!=0x31304c5a||
           r.ReadInt32()!=668||r.ReadInt32()!=1196||r.ReadInt32()!=728||r.ReadInt32()!=1280)return false;
        for(int i=0;i<16*22;i++)if(!(r.ReadSingle() is >30 and <52))return false;
        bool Points(int hi,int stride){
            int count=r.ReadInt32();
            if(count<0||count>hi||count%stride!=0)return false;
            for(int j=0;j<count;j++){
                float x=r.ReadSingle(),z=r.ReadSingle();
                if(!(x>=667.998f&&x<=728.002f&&z>=1195.998f&&z<=1280.002f))return false;
            }
            return true;
        }
        int lots=r.ReadInt32();
        if(lots!=1||r.ReadInt32()!=630681253||!(r.ReadSingle() is >36 and <59)||
           r.ReadInt32()!=1||!Points(45,1)||!Points(129,3))return false;
        for(int i=0;i<4;i++)if(!Points(21000,3))return false;
        if(!Points(900,2)||!Points(35,1)||!Points(35,1))return false;
        return r.ReadInt32()==668&&r.ReadInt32()==1196&&r.ReadInt32()==0&&
               r.ReadInt32()==0&&r.BaseStream.Position==r.BaseStream.Length;
    }

    void FindSportovni(){
        sportovni=null;
        if(!slunecnaBlock||!okruzniBlock)return;
        var args=Environment.GetCommandLineArgs();
        if(Array.IndexOf(args,"-streetTest")>=0&&Array.IndexOf(args,"-sportovniBase")>=0)return;
        var sheet=Resources.Load<TextAsset>("SportovniPlay");
        var apron=Resources.Load<TextAsset>("SportovniApron");
        if(!sheet||!apron){
            if(sheet)Resources.UnloadAsset(sheet);
            if(apron)Resources.UnloadAsset(apron);
            return;
        }
        try{
            if(!ValidSportovniApron(apron))throw new InvalidDataException("Neodpovídající výškový výřez.");
            using var r=new BinaryReader(new MemoryStream(sheet.bytes,false));
            if(r.BaseStream.Length>90000||r.ReadUInt32()!=0x3150535a||
               r.ReadInt32()!=SportovniChartX||r.ReadInt32()!=SportovniChartZ||
               r.ReadInt32()!=SportovniChartW||r.ReadInt32()!=SportovniChartH)throw new InvalidDataException("Okraj mapy.");
            var book=new SportovniSheet{chart=r.ReadBytes(SportovniChartW*SportovniChartH)};
            if(book.chart.Length!=SportovniChartW*SportovniChartH)throw new EndOfStreamException();
            foreach(byte c in book.chart)if(c is not (0 or 16 or 27 or 54 or 56 or 80 or 137 or 213))
                throw new InvalidDataException("Kód vrstvy mapy.");
            V[] Read(int lo,int hi,int x0,int x1,int z0,int z1){
                int n=r.ReadInt32();
                if(n<lo||n>hi)throw new InvalidDataException("Velikost plochy.");
                var result=new V[n];
                for(int j=0;j<n;j++){
                    float x=r.ReadSingle(),z=r.ReadSingle();
                    if(!(x>=x0&&x<=x1&&z>=z0&&z<=z1))throw new InvalidDataException("Bod mimo výřez.");
                    result[j]=new V(x,z);
                    if(hi>=24&&j>0&&(result[j]-result[j-1]).sqrMagnitude<1e-10f)
                        throw new InvalidDataException("Nulová hrana.");
                }
                return result;
            }
            book.walk=Read(6,24,640,707,1088,1268);
            book.drive=Read(9,240,633,699,1094,1270);
            book.home=Read(4,22,650,678,1093,1138);
            book.top=r.ReadSingle();
            if(!(book.top>48&&book.top<58))throw new InvalidDataException("Výška domu.");
            int triCount=3*(book.home.Length-2);
            book.roof=Read(triCount,triCount,650,678,1093,1138);
            if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Nadbytečná data.");
            sportovni=book;
        }catch(Exception e)when(e is IOException||e is InvalidDataException){
            Debug.LogWarning("Sportovní: "+e.Message+" Původní hranice zůstává.");
        }finally{
            Resources.UnloadAsset(sheet);
            Resources.UnloadAsset(apron);
        }
    }

    static float SportovniEdge(V p,V[] poly){
        if(poly==null||p.x<627||p.x>714||p.y<1080||p.y>1276)return -999;
        bool inside=false;
        float nearest=1000000;
        V a=poly[^1];
        foreach(V b in poly){
            if((a.y>p.y)!=(b.y>p.y)&&p.x<a.x+(b.x-a.x)*(p.y-a.y)/(b.y-a.y))inside=!inside;
            V e=b-a;
            if(e.sqrMagnitude>1e-10f)nearest=Min(nearest,(p-a-e*Clamp01(V.Dot(p-a,e)/e.sqrMagnitude)).sqrMagnitude);
            a=b;
        }
        return (inside?1:-1)*Sqrt(nearest);
    }
    static float SportovniWalk(V p)=>SportovniEdge(p,sportovni?.walk);
    static float SportovniDrive(V p)=>SportovniEdge(p,sportovni?.drive);
    static string SportovniPlace(V p)=>p.x>642&&p.y>1094&&SportovniWalk(p)>=0?"Sportovní":null;

    void FinishSportovni(){
        var pack=sportovni;
        if(pack==null)return;
        // Tiles loaded earlier keep exactly the same samples at both joins.
        // Restore style RNG so later props and traffic stay reproducible.
        var old=UnityEngine.Random.state;
        try{
            UnityEngine.Random.InitState(298819);
            SurveyTile("SportovniApron");
            SportovniFacade(pack);
            BuildSportStairs();
            V start=Chart(new V(SportovniChartX,SportovniChartZ));
            for(int y=0;y<SportovniChartH;y++){
                int k=((int)start.y+y)*mapW+(int)start.x;
                for(int x=0;x<SportovniChartW;x++){
                    byte code=pack.chart[y*SportovniChartW+x];
                    if(code!=0)chartBytes[4*(k+x)]=code;
                }
            }
        }finally{UnityEngine.Random.state=old;}
        pack.chart=null;pack.roof=null;pack.home=null;
    }
}
