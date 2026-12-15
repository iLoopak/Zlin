using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

sealed partial class Forms {
    // Metadata only on explicitly tagged pavement. Stock paint, kit
    // vertices, car paint and upright signs keep their normal material.
    const int RoadPaintWearTag=25;
    List<Vector4> roadPaintUv;
    public readonly struct PaintStroke {
        public readonly float low,high,down,up,wear;
        public PaintStroke(float low,float high,float down,float up,float wear){
            this.low=low;this.high=high;this.down=down;this.up=up;this.wear=Clamp01(wear);
        }
        public bool Contains(V st)=>st.x>=low-.004f&&st.x<=high+.004f&&st.y>=down-.004f&&st.y<=up+.004f;
        public Vector4 At(V st)=>new(st.x,st.y,(2*st.x-low-high)/(high-low),(2*st.y-down-up)/(up-down));
    }

    public int FitRoadWear(V anchor,V along,V across,PaintStroke[] strokes,Action<int> onStroke){
        int Match(V st){
            for(int j=0;j<strokes.Length;j++)if(strokes[j].Contains(st))return j;
            return -1;
        }
        V Local(int i){
            V offset=new V(pos[i].x,pos[i].z)-anchor;
            return new(V.Dot(offset,along),V.Dot(offset,across));
        }
        // Validate every paint triangle first. If a replacement kit has
        // moved its contours, leave this tile exactly as its author made it.
        int triangles=0;
        var mapped=new Dictionary<int,int>();
        for(int i=0;i<indices.Count;i+=3){
            int a=indices[i],b=indices[i+1],c=indices[i+2];
            if(props[a].x!=Paint&&props[b].x!=Paint&&props[c].x!=Paint)continue;
            if(props[a].x!=Paint||props[b].x!=Paint||props[c].x!=Paint)return 0;
            if(norm[a].y<.93f||norm[b].y<.93f||norm[c].y<.93f)return 0;
            int k=Match(Local(a));
            if(k<0||Match(Local(b))!=k||Match(Local(c))!=k)return 0;
            mapped[a]=mapped[b]=mapped[c]=k;
            triangles++;
        }
        if(triangles==0)return 0;
        roadPaintUv=new List<Vector4>(new Vector4[pos.Count]);
        foreach(var entry in mapped){
            var stroke=strokes[entry.Value];
            roadPaintUv[entry.Key]=stroke.At(Local(entry.Key));
            if(stroke.wear>0)props[entry.Key]=new(RoadPaintWearTag,stroke.wear);
            onStroke(entry.Value);
        }
        return triangles;
    }
}

public partial class District {
    static readonly bool miruPaintWear=Array.IndexOf(Environment.GetCommandLineArgs(),"-miruPaintOriginal")<0;
    static readonly bool miruPaintProof=Array.IndexOf(Environment.GetCommandLineArgs(),"-miruPaintCheck")>=0;
    static readonly Forms.PaintStroke[] miruPaintStrokes=MiruStrokes();
    int miruWornPaintTriangles,miruWornPaintMask;
    int miruWornStrokeCount {
        get{
            int n=0;
            for(int i=0;i<miruPaintStrokes.Length;i++)if((miruWornPaintMask&(1<<i))!=0)n++;
            return n;
        }
    }
    static Forms.PaintStroke[] MiruStrokes(){
        // Retain every existing stripe silhouette and the stop bar. Only
        // some stripes have obvious wear; this is not a universal grunge pass.
        var strength=new[]{.30f,.77f,.40f,.54f,.26f,.64f,.35f,.83f,.42f,.27f};
        var shape=new Forms.PaintStroke[11];
        for(int i=0;i<10;i++){
            float s=Lerp(-4.14f,4.24f,i/9f);
            shape[i]=new(-2.10f,.95f,s-.225f,s+.225f,strength[i]);
        }
        shape[10]=new(3.55f,3.98f,-4.33f,4.36f,.61f);
        return shape;
    }
    void WearMiruPaint(Forms geometry){
        miruWornPaintTriangles+=geometry.FitRoadWear(miruZebraCentre,miruZebraAlong,miruZebraNorth,
            miruPaintStrokes,stroke=>miruWornPaintMask|=1<<stroke);
    }
}
