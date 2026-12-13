using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    static bool okruzniBlock;
    const float OkruzniStart=774,OkruzniEast=900,OkruzniSouth=884,OkruzniNorth=1082;
    const int OkruzniGradeEast=1072,OkruzniGradeSouth=864,OkruzniGradeNorth=1168;
    const int CourtLot=46350322;
    static readonly HashSet<int> okruzniWeld=new(){CourtLot,55976051,55976030,55976045,55976053};
    sealed class OkruzniBook {
        public byte[] chart;
        public readonly List<(int id,float top,int levels,V[] ring,V[] triangles)> lots=new();
        public V[] field,wall,lamps,bins,racks,axis;
    }
    OkruzniBook okruzni;
    static string OkruzniZoneName(V p)=>p.x>798&&p.x<884&&p.y>922&&p.y<997?
        "Komunitní dvůr · Okružní":"Okružní · Jižní Svahy";

    void FindOkruzni(){
        okruzniBlock=false;okruzni=null;
        if(!slunecnaBlock)return;
        var args=Environment.GetCommandLineArgs();
        if(Array.IndexOf(args,"-streetTest")>=0&&Array.IndexOf(args,"-okruzniBase")>=0)return;
        var mask=Resources.Load<TextAsset>("OkruzniPlay");
        var vista=Resources.Load<TextAsset>("OkruzniVista");
        if(!mask||!vista)return;
        try{
            using(var h=new BinaryReader(new MemoryStream(vista.bytes,false))){
                if(h.ReadUInt32()!=0x31304c5a||h.ReadInt32()!=808||h.ReadInt32()!=OkruzniGradeSouth
                    ||h.ReadInt32()!=OkruzniGradeEast||h.ReadInt32()!=OkruzniGradeNorth)
                    throw new InvalidDataException("Mismatched forward tile.");
            }
            using var r=new BinaryReader(new MemoryStream(mask.bytes,false));
            if(r.ReadUInt32()!=0x31304f5a||r.ReadInt32()!=772||r.ReadInt32()!=882||
               r.ReadInt32()!=260||r.ReadInt32()!=420)throw new InvalidDataException("Chart signature/bounds.");
            var book=new OkruzniBook{chart=r.ReadBytes(260*420)};
            if(book.chart.Length!=260*420||r.ReadInt32()!=okruzniWeld.Count)
                throw new InvalidDataException("Incomplete courtyard chart.");
            V[] Read(int lo,int hi,float x0=764,float x1=1060,float z0=886,float z1=1197){
                int n=r.ReadInt32();
                if(n<lo||n>hi)throw new InvalidDataException("Geometry count.");
                var array=new V[n];
                for(int i=0;i<n;i++){
                    float x=r.ReadSingle(),z=r.ReadSingle();
                    if(!(x>=x0&&x<=x1&&z>=z0&&z<=z1))throw new InvalidDataException("Point outside stage bounds.");
                    array[i]=new V(x,z);
                }
                return array;
            }
            var declared=new HashSet<int>();
            for(int i=0;i<okruzniWeld.Count;i++){
                int id=r.ReadInt32();float y=r.ReadSingle();int levels=r.ReadInt32();
                if(!okruzniWeld.Contains(id)||!declared.Add(id)||!(y>=41&&y<105)||levels<1||levels>9)
                    throw new InvalidDataException("Incompatible parcel.");
                var ring=Read(3,144);var tris=Read(3,426);
                if(tris.Length%3!=0)throw new InvalidDataException("Roof triangulation.");
                book.lots.Add((id,y,levels,ring,tris));
            }
            book.field=Read(4,4,788,857,886,940);
            book.wall=Read(4,24,873,923,978,1010);
            book.lamps=Read(3,20,779,900,925,1058);
            book.bins=Read(2,20,779,900,925,1058);
            book.racks=Read(1,15,779,900,925,1058);
            book.axis=Read(13,13,746,1051,985,1160);
            for(int i=1;i<book.axis.Length;i++)if(book.axis[i].x<=book.axis[i-1].x)
                throw new InvalidDataException("Turn-back in surveyed main axis.");
            if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Extra data.");
            okruzni=book;okruzniBlock=true;
        }catch(Exception e)when(e is IOException||e is InvalidDataException){
            Debug.LogWarning($"Okružní: {e.Message} Existing Slunečná kept.");
        }finally{
            Resources.UnloadAsset(mask);Resources.UnloadAsset(vista);
        }
    }

    void FinishOkruzni(){
        if(!okruzniBlock)return;
        var stack=UnityEngine.Random.state;
        try{
            UnityEngine.Random.InitState(9546082);
            SurveyTile("OkruzniVista");
            V offset=Chart(new V(772,882));
            for(int j=0;j<420;j++){
                int i=((int)offset.y+j)*mapW+(int)offset.x;
                for(int k=0;k<260;k++)chartBytes[4*(i+k)]=okruzni.chart[260*j+k];
            }
            // Only keep the small surveyed arrays across the startup frame.
            okruzni.chart=null;
            foreach(var lot in okruzni.lots)
                if(lot.id==CourtLot)OkruzniLandmark(lot.ring,lot.triangles);
                else TownParcel(lot.id,lot.top,lot.levels,lot.ring,lot.triangles);
            okruzni.lots.Clear();
        }finally{UnityEngine.Random.state=stack;}
    }

    void ExtendOkruzniService(List<V> route){
        if(!okruzniBlock)return;
        var a=okruzni.axis;
        // Match S1's outer lane. Extension beyond 900 m is visible scenery,
        // never a jump in front of a player, and there is no new stop here.
        for(int i=5;i<a.Length;i++){
            V dir=(a[Min(i+1,a.Length-1)]-a[i-1]).normalized;
            route.Add(a[i]+2.37f*Right(dir));
        }
    }
}
