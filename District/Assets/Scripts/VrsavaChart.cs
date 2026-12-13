using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // One 64 × 64 texture per occupied sheet, not a 6k × 4k replacement
    // of the legacy map. Geographic units match Chart() exactly.
    float PlanWidth=>vrsava!=null?Max(mapW,Chart(new V(vrsava.x1+28,0)).x):mapW;
    float PlanHeight=>vrsava!=null?Max(mapH,Chart(new V(0,vrsava.z1+28)).y):mapH;
    void BuildVrsavaChart(){
        if(vrsava==null)return;
        if(stredovaDrive is StredovaSlice road){
            var tex=new Texture2D((int)road.Span.x,(int)road.Span.y,TextureFormat.RGBA32,true);
            var col=new Color32[road.ink.Length];
            for(int i=0;i<col.Length;i++)col[i]=road.ink[i]==137?Ink(0x9ab0b1):
                road.ink[i]==54?Ink(0x536768,177):new Color32(14,25,33,0);
            tex.SetPixels32(col);tex.Apply(true,true);tex.wrapMode=TextureWrapMode.Clamp;road.map=tex;
        }
        foreach(var tile in vrsava.tiles){
            var tex=new Texture2D(TrailCell,TrailCell,TextureFormat.RGBA32,true);
            var col=new Color32[tile.ink.Length];
            for(int i=0;i<col.Length;i++)col[i]=tile.ink[i] switch{
                0=>new Color32(14,25,33,0),27=>Ink(0x243b35),35=>Ink(0x39464e),
                36=>Ink(0xa58d64),50=>Ink(0x405e4b),54=>Ink(0x81988b),
                80=>Ink(0x2d3c43),88=>Ink(0x338599),137=>Ink(0x627779),_=>Ink(0x335852)
            };
            tex.SetPixels32(col);tex.Apply(true,true);tex.wrapMode=TextureWrapMode.Clamp;tile.map=tex;
        }
    }
    void DrawMapSheets(Rect view,float left,float bottom,float ratio){
        if(vrsava==null){
            GUI.DrawTextureWithTexCoords(view,chart,new(left/mapW,bottom/mapH,view.width/(ratio*mapW),view.height/(ratio*mapH)));
            return;
        }
        Fill(view,Ink(0x0e1921,237));
        float right=left+view.width/ratio,top=bottom+view.height/ratio;
        void Sheet(Texture2D tex,float ox,float oz,float w,float h){
            float a=Max(ox,left),b=Max(oz,bottom),c=Min(ox+w,right),d=Min(oz+h,top);
            if(a>=c||b>=d)return;
            GUI.DrawTextureWithTexCoords(new(view.x+(a-left)*ratio,view.yMax-(d-bottom)*ratio,(c-a)*ratio,(d-b)*ratio),
                tex,new((a-ox)/w,(b-oz)/h,(c-a)/w,(d-b)/h));
        }
        Sheet(chart,0,0,mapW,mapH);
        foreach(var tile in vrsava.tiles){
            var p=Chart(new V(tile.x,tile.z));
            Sheet(tile.map,p.x,p.y,TrailCell*2,TrailCell*2);
        }
        if(stredovaDrive is StredovaSlice road && road.map){
            var p=Chart(road.Origin);
            Sheet(road.map,p.x,p.y,road.Span.x*2,road.Span.y*2);
        }
    }
}
