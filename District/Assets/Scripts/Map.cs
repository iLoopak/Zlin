using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    Texture2D chart,arrow,disc;
    byte[] chartBytes;
    const int mapW=960,mapH=636;
    static V Chart(V p)=>new(270+p.x*2,322+p.y*2);
    void BakeChart(){
        var pixels=new Color32[mapW*mapH];
        for(int i=0;i<pixels.Length;i++)pixels[i]=new(chartBytes[4*i],chartBytes[4*i+1],chartBytes[4*i+2],255);
        chartBytes=null;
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
        const float width=226,ratio=width/mapW;
        float bottom=h-29;
        V At(V p){var v=Chart(p)*ratio;return new(22+v.x,bottom-v.y);}
        GUI.DrawTexture(new(22,bottom-mapH*ratio,width,mapH*ratio),chart);
        var tower=At(new(46,52));Caption(new(tower.x-12,tower.y-9,24,18),"21",11,paper,true);
        var store=At(new(271,-109));Caption(new(store.x-11,store.y-8,22,16),"OD",10,paper,true);
        Icon(disc,At(new(-8,40)),8,amber);
        if(!driving)Icon(disc,At(car),8,Ink(0xff6047));
        var p=At(Target);float angle=driving?yaw:facing;
        Icon(arrow,p,23,Ink(0x0c1721),angle);Icon(arrow,p,17,paper,angle);
        Caption(new(22,bottom+1,width,20),"© OpenStreetMap contributors · ČÚZK",10,paper);
    }
}
