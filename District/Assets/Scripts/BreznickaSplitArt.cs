using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly bool brezSplitBase=Array.IndexOf(Environment.GetCommandLineArgs(),"-brezSplitBase")>=0;
    static readonly V[] brezLooseTriangle={new(132,-3),new(136,-8),new(142,-4)};
    bool brezSplitRestored;
    int brezSplitChartPixels;

    static bool IsLooseBrezFace(V a,V b,V c){
        // Evaluate the known detached fill, not the other two islands in
        // the same material layer. Bind to its metre-space edges, not name.
        V mid=(a+b+c)/3;
        return mid.x>132&&mid.x<142&&mid.y> -8&&mid.y< -3&&Touches(mid,0,brezLooseTriangle);
    }

    bool FitLooseBrez(V[] faces){
        if(referenceDistrict||brezSplitBase)return false;
        int n=0;float area=0;
        for(int i=0;i<faces.Length;i+=3){
            V a=faces[i],b=faces[i+1],c=faces[i+2];
            if(!IsLooseBrezFace(a,b,c))continue;
            if(!Touches(a,.002f,brezLooseTriangle)||!Touches(b,.002f,brezLooseTriangle)||
               !Touches(c,.002f,brezLooseTriangle))return false;
            V u=b-a,v=c-a;
            area+=.5f*Abs(u.x*v.y-u.y*v.x);n++;
        }
        // If a future survey already corrects this piece, do not recolour
        // its furniture, materials, or chart to force a stale correction.
        return n==13&&Abs(area-23f)<.004f;
    }

    void ColourBrezSplitPlan(Color32[] display,Color32[] palette){
        if(!brezSplitRestored||chartBytes==null)return;
        // Only the rendered plan changes. Preserve raw semantic samples
        // for movement, the debug atlas and the pedestrian/drive checks.
        V lo=Chart(new(131.5f,-8.5f)),hi=Chart(new(142.5f,-2.5f));
        for(int y=(int)lo.y;y<=hi.y;y++)
        for(int x=(int)lo.x;x<=hi.x;x++){
            int i=y*mapW+x;
            if(chartBytes[4*i]!=50)continue;
            display[i]=palette[137];
            brezSplitChartPixels++;
        }
    }

    bool BrezSplitPaintCheck(){
        // Using the stock survey, the independent baseline must leave the
        // atlas unchanged and the normal build must clear all old cells.
        return brezSplitRestored==!brezSplitBase&&brezSplitChartPixels==(brezSplitBase?0:101);
    }
}
