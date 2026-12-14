using System.IO;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static float[,] terrain;
    readonly List<V[]> parcels=new();
    // Approximate rejection only. The actual collision shape remains the measured ring.
    readonly List<Rect> parcelRects=new();
    Rect ParcelBounds(int i){
        while(parcelRects.Count<=i){
            var ring=parcels[parcelRects.Count];
            float w=ring[0].x,e=w,s=ring[0].y,n=s;
            foreach(V q in ring){w=Min(w,q.x);e=Max(e,q.x);s=Min(s,q.y);n=Max(n,q.y);}
            parcelRects.Add(new Rect(w,s,e-w,n-s));
        }
        return parcelRects[i];
    }
    bool HitsParcels(V p,float r){
        for(int i=0;i<parcels.Count;i++){
            Rect b=ParcelBounds(i);
            if(p.x<b.xMin-r || p.x>b.xMax+r || p.y<b.yMin-r || p.y>b.yMax+r)continue;
            if(Touches(p,r,parcels[i]))return true;
        }
        return false;
    }
    static bool BeforeCentre(V[] v,int i)=>Min(v[i].x,Min(v[i+1].x,v[i+2].x))<CentreJoin;
    static bool ClipCurb(ref V a,ref V b){
        if(a.x>=CentreJoin && b.x>=CentreJoin)return false;
        if(a.x>CentreJoin)a=V.Lerp(a,b,(CentreJoin-a.x)/(b.x-a.x));
        if(b.x>CentreJoin)b=V.Lerp(b,a,(CentreJoin-b.x)/(a.x-b.x));
        return true;
    }
    static float Grade(float x,float z){
        float ground=TerrainHeight(x,z);
        return deckLevels!=null&&z>=330&&z<=544&&Abs(x-BridgeX(z))<10.15f?
            DeckHeight(x,z,ground):ground;
    }
    static float TerrainHeight(float x,float z){
        if(terrain==null)return 0;
        if(BrezPatchGrade(x,z,out float fix))return fix;
        if(ForestGrade(x,z,out float h))return h;
        float lift=ProspektLift(x,z);
        // A wider surveyed tile on the hill does not extend the eastern
        // valley's samples. Preserve the old clamp on all other rows.
        int maxX=okruzniBlock&&z>=OkruzniGradeSouth&&z<=OkruzniGradeNorth?OkruzniGradeEast:SurveyEast;
        x=Clamp((x+144)*.25f,0,(maxX+144)*.25f-.001f);z=Clamp((z+176)*.25f,0,GradeHeight-1.001f);
        int i=(int)x,j=(int)z;float u=x-i,v=z-j;
        float a=terrain[i+1,j],b=terrain[i,j+1];
        float baseHeight=u+v<=1?terrain[i,j]*(1-u-v)+a*u+b*v:terrain[i+1,j+1]*(u+v-1)+a*(1-v)+b*(1-u);
        return lift==0?baseHeight:baseHeight+lift;
    }
    static Vector3 Ground(V p,float lift=.1f)=>P(p,Grade(p.x,p.y)+lift);
    static void PlaceCar(Transform model,V p,V dir){
        var f=Ground(p+dir)-Ground(p-dir);
        var r=Ground(p+Right(dir))-Ground(p-Right(dir));
        model.SetPositionAndRotation(Ground(p),Quaternion.LookRotation(f,Vector3.Cross(f,r)));
    }
    static bool Touches(V p,float r,V[] ring){
        bool inside=false;
        V a=ring[^1];
        foreach(V b in ring){
            V e=b-a;
            if((a.y>p.y)!=(b.y>p.y)&&p.x<a.x+e.x*(p.y-a.y)/e.y)inside=!inside;
            if(r>0&&(p-a-e*Clamp01(V.Dot(p-a,e)/e.sqrMagnitude)).sqrMagnitude<r*r)return true;
            a=b;
        }
        return inside;
    }
    void Survey(){
        LoadCornerKits();
        byte[] site=Resources.Load<TextAsset>("Site").bytes;
        FindBrezWalk(site);
        using var f=new BinaryReader(new MemoryStream(site,false));
        V[] Read(){
            V[] pts=new V[f.ReadInt32()];
            for(int i=0;i<pts.Length;i++)pts[i]=new(f.ReadSingle(),f.ReadSingle());
            return pts;
        }
        deckLevels=null;vrsava=null;
        terrain=new float[GradeWidth,GradeHeight];
        for(int j=0;j<90;j++)for(int i=0;i<129;i++)terrain[i,j]=f.ReadSingle();
        for(int count=f.ReadInt32();count>0;count--){
            int id=f.ReadInt32();float h=f.ReadSingle();
            var ring=Read();var tris=Read();
            if(id==227337152){CafeShell();continue;}
            var entrance=PlanLandmarkRoom(id,ring,h);
            parcels.Add(entrance?.parcel??ring);
            Building(id,h,ring,tris,entrance);
        }
        var ground=new Forms();
        int layerIndex=0;
        foreach(var layer in new[]{(0xab9f90,Stone),(0x494850,Road),(0xd6ac91,Stone),(0xb6aca8,Stone),(0x666677,Road),(0x697341,Grass)}){
            var v=Read();
            bool looseIslandLayer=layerIndex++==0;
            if(looseIslandLayer)brezSplitRestored=FitLooseBrez(v);
            for(int i=0;i<v.Length;i+=3)
                if(BeforeCentre(v,i)&&Min(v[i].y,Min(v[i+1].y,v[i+2].y))<NorthJoin&&
                   !BrezTile(brezWalk,(v[i]+v[i+1]+v[i+2])/3)){
                    bool asphalt=looseIslandLayer&&brezSplitRestored&&IsLooseBrezFace(v[i],v[i+1],v[i+2]);
                    ground.Triangle(Ground(v[i]),Ground(v[i+1]),Ground(v[i+2]),asphalt?0x494850:layer.Item1,asphalt?Road:layer.Item2);
                }
        }
        // The old background extends to z180. Cut at a shared 4 m row, not
        // the former gameplay bound (145), so there is never a second floor.
        var raw=Read();
        var trimmed=new List<V>(raw.Length);
        for(int i=0;i<raw.Length;i+=2){
            V a=raw[i],b=raw[i+1];
            if((a.y>=NorthJoin&&b.y>=NorthJoin)||!ClipCurb(ref a,ref b))continue;
            if(a.y>NorthJoin)a=V.Lerp(a,b,(NorthJoin-a.y)/(b.y-a.y));
            if(b.y>NorthJoin)b=V.Lerp(b,a,(NorthJoin-b.y)/(a.y-b.y));
            trimmed.Add(a);trimmed.Add(b);
        }
        var curb=trimmed.ToArray();
        for(int i=0;i<curb.Length;i+=2)Trace(curb[i],curb[i+1],.94f,2);
        for(int i=0;i<curb.Length;i+=2)Stripe(curb[i],curb[i+1],.18f,0xa89b8c,.115f,.12f);
        foreach(var p in Read()){
            Tree(p.x,p.y,R(.63f,1.02f));
            // Match the surveyed root; do not make a pit if the tree is absent.
            if((p-RanniWalkTree).sqrMagnitude<.0001f)RanniTreeGrate(p);
        }
        foreach(var p in Read())RegisterBench(p,LooseSite.Site);
        foreach(var p in Read()){
            bool north=Abs(p.y-BusZ(p.x))<Abs(p.y-EastZ(p.x));
            float adjacent=north?BusZ(p.x):EastZ(p.x);
            RoadLamp(p,p.y>adjacent?V.down:V.up,2.46f);
        }
        foreach(var p in Read()){
            town.Rod(P(p),P(p,7.2f),.135f,iron,0,10,.64f);
            RoundBase(p,.135f);
            if(p.x>155||p.x<90)RoadLamp(p,p.y>EastZ(p.x)?V.down:V.up,2.56f,true);
            float x=p.x+(p.x<120?4:-3);
            town.Rod(P(p,6.3f),new(x,5.25f,BusZ(x)+2),.024f,iron);
        }
        GrowSurvey(f);
        FinishBrezWalk();
        Margins(curb);
        ground.Finish("ČÚZK • DMR 5G / OSM • Svit",null,false,false);
    }
}
