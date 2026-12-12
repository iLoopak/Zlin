using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    Texture2D chart,arrow,disc;
    const int mapW=704,mapH=382;
    static V Chart(V p)=>new(280+p.x*2,66+p.y*2);
    void BakeChart(){
        var pixels=new Color32[mapW*mapH];
        void Parcel(float x0,float z0,float x1,float z1,int col){
            V a=Chart(new(x0,z0)),b=Chart(new(x1,z1));
            for(int y=Max(0,(int)a.y);y<Min(mapH,b.y);y++)
            for(int x=Max(0,(int)a.x);x<Min(mapW,b.x);x++)pixels[y*mapW+x]=Ink(col);
        }
        void Link(V start,V end,float width,int col){
            var a=Chart(start);var b=Chart(end);V d=b-a;
            for(int j=Max(0,FloorToInt(Min(a.y,b.y)-width));j<Min(mapH,Max(a.y,b.y)+width+1);j++)
            for(int i=Max(0,FloorToInt(Min(a.x,b.x)-width));i<Min(mapW,Max(a.x,b.x)+width+1);i++){
                V v=new V(i,j)-a;
                if((v-d*Clamp01(V.Dot(v,d)/d.sqrMagnitude)).sqrMagnitude<width*width)pixels[j*mapW+i]=Ink(col);
            }
        }
        Parcel(-140,-33,130,158,0x132331);
        for(int j=0;j<mapH;j++)for(int i=0;i<mapW;i++){
            V pt=new((i-280)*.5f,(j-66)*.5f);
            foreach(var ring in parcels)if(Touches(pt,0,ring)){pixels[j*mapW+i]=Ink(0x354c5c);break;}
        }
        Parcel(-21,40,-2,65,0x354c5c);Parcel(-19.7f,39.85f,-4.7f,48.85f,0xf2bb6d);
        for(int i=0;i<streets.Length;i++){
            var row=streets[i];
            for(int j=i==2?2:1;j<(i==2?4:row.Length);j++)Link(row[j-1],row[j],i==0?9:5,0x92acb2);
        }
        void Route(params V[] v){for(int i=1;i<v.Length;i++)Link(v[i-1],v[i],4,0x92acb2);}
        Route(new(105.9f,83.3f),new(105.4f,157));
        Route(new(-91.5f,2.8f),new(-90,19),new(-86,23),new(0,22),new(0,0));
        Route(new(-62,22),new(-62,42));Route(new(-78,22),new(-78,43));
        Route(new(0,22),new(24,25));Route(new(115,-33),new(128,0),new(128,9),new(224,6));
        for(int i=0;i<pixels.Length;i++){
            int u=i%mapW,v=i/mapW;
            float dx=Min(u,mapW-u),dy=Min(v,mapH-v);
            float edge=17-new V(Max(0,17-dx),Max(0,17-dy)).magnitude;
            if(edge<0)pixels[i]=Color.clear;
            else if(edge<2)pixels[i]=Ink(0xffead1,166);
            else pixels[i].a=237;
        }
        chart=new Texture2D(mapW,mapH,TextureFormat.RGBA32,true);
        chart.SetPixels32(pixels);chart.Apply(true,true);chart.wrapMode=TextureWrapMode.Clamp;
        Texture2D Symbol(bool circle){
            var tex=new Texture2D(72,72,TextureFormat.RGBA32,true);
            for(int y=0;y<72;y++)for(int x=0;x<72;x++){
                float u=Abs(x-35.5f),v=y-35.5f;
                bool on=circle?u*u+v*v<1160:u<(34-v)*.405f&&v> -14-u*.54f;
                tex.SetPixel(x,y,on?Color.white:Color.clear);
            }
            tex.Apply(true,true);return tex;
        }
        disc=Symbol(true);arrow=Symbol(false);
    }
    void Icon(Texture2D tex,V p,float size,Color32 col,float angle=0){
        var old=GUI.matrix;
        GUI.matrix=old*Matrix4x4.TRS(p,Quaternion.Euler(0,0,angle),Vector3.one);
        GUI.color=col;GUI.DrawTexture(new Rect(-size/2,-size/2,size,size),tex);GUI.color=Color.white;
        GUI.matrix=old;
    }
    void Map(float w,float h){
        const float width=204,ratio=width/mapW;
        float bottom=h-29;
        V At(V p){var v=Chart(p)*ratio;return new(22+v.x,bottom-v.y);}
        GUI.DrawTexture(new(22,bottom-mapH*ratio,width,mapH*ratio),chart);
        var tower=At(new(46,52));Caption(new(tower.x-12,tower.y-9,24,18),"21",11,paper,true);
        Icon(disc,At(new(-8,40)),8,amber);
        float pulse=.5f+.5f*Sin(clock*5);
        if(job==Job.None)Icon(disc,At(new(-8,40)),8+pulse*7,Ink(0xffbd60,(byte)(120*(1-pulse))));
        foreach(var r in rides){
            if(driving&&r==ride)continue;
            Color32 col=r.mission?Ink(0x5fd0c4):Ink(0xff6047);
            if(!r.Alive)col=Ink(0x6e767e);
            if(job==Job.Active&&carrying&&jobRide==null&&r.mission&&r.Alive)Icon(disc,At(r.p),9+pulse*6,Ink(0x5fd0c4,(byte)(150*(1-pulse))));
            Icon(disc,At(r.p),7,Ink(0x0c1721));Icon(disc,At(r.p),5.5f,col);
        }
        if(job==Job.Active||job==Job.Results&&porterOn){
            var goal=At(doorway);
            Icon(disc,goal,12+pulse*8,Ink(0xffbd60,(byte)(170*(1-pulse))));
            Icon(disc,goal,10,Ink(0x0c1721));Icon(disc,goal,7,amber);
        }
        if(patrol!=null){
            bool blink=FloorToInt(clock*4)%2==0&&!patrol.leaving;
            Icon(disc,At(patrol.p),8,Ink(0x0c1721));Icon(disc,At(patrol.p),6,blink?Ink(0xff5a3c):Ink(0x3fd2e0));
        }
        var p=At(Target);float angle=driving?yaw:facing;
        Icon(arrow,p,23,Ink(0x0c1721),angle);Icon(arrow,p,17,paper,angle);
        Caption(new(22,bottom+1,width,20),"© OpenStreetMap contributors · ČÚZK",10,paper);
    }
}
