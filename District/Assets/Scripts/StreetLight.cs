using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
using Zlin.Atmosphere;
public partial class District {
    // Same metric frame as DMR. One field shared by static and moving meshes.
    const int density=2,sx=(SurveyEast+144)*density,sz=(SurveyTop+176)*density;
    Color32[] field=new Color32[sx*sz];
    Color32[] lampDirections=new Color32[sx*sz];
    void Dab(V p,float r,int layer,float amount=1,StreetLamp owner=null){
        var mark=new LightMark(p,r,amount,owner);
        RectInt b=mark.Area;
        if(layer==1){
            lampDabs.Add(mark);
            mark.Paint(b,field,lampDirections,0,0,sx);
            return;
        }
        for(int j=b.yMin;j<b.yMax;j++)
        for(int i=b.xMin;i<b.xMax;i++){
            float v=mark.Weight(i,j);
            if(v<=0)continue;
            int k=j*sx+i;
            field[k][layer]=(byte)Max(field[k][layer],RoundToInt(255*amount*v*v*v));
        }
    }
    void Trace(V a,V b,float radius,int channel,float value=1){
        int n=Max(1,CeilToInt(D(a,b)/Min(radius*.33f,1.3f)));
        for(int i=0;i<n;i++)Dab(V.Lerp(a,b,i/(float)n),radius,channel,value);
    }
    AtmosphereDirector atmosphere;
    void FinishLight(){
        foreach(var ring in parcels){
            V a=ring[^1];
            foreach(var b in ring){Trace(a,b,3.8f,0,.65f);Trace(a,b,1.45f,0);a=b;}
        }
        foreach(var w in walls){
            if(parked.Contains(w))continue; // Movable cars already carry a contact shadow.
            var d=w.width>w.height?V.right:V.up;
            var extent=d*Max(0,Max(w.width,w.height)*.5f-.25f);
            Trace(w.center-extent,w.center+extent,Min(3,Min(w.width,w.height)+.83f),0,.87f);
        }
        foreach(float x in new[]{-18,-14,-10,-7.7f,-5})Dab(new(x,39.6f),4.3f,1,.84f);
        // Two existing alpha channels carry the low and high byte; interpolate
        // linearly before combining them. No 16 m saturation on the hillside.
        for(int y=0;y<sz;y++)for(int x=0;x<sx;x++){
            int h=Clamp(RoundToInt(16384+128*Grade((x+.5f)/density-144,(y+.5f)/density-176)),0,65535);
            field[y*sx+x].a=(byte)(h&255);lampDirections[y*sx+x].a=(byte)(h>>8);
        }
        Shader.SetGlobalVector("_StreetExtent",new Vector4(SurveyEast+144,SurveyTop+176,3*density,0));
        BakeStreetTextures();
        // The lab scene already owns a director. Reuse its clock and rain field.
        atmosphere=AtmosphereDirector.Active;
        if(!atmosphere)atmosphere=FindFirstObjectByType<AtmosphereDirector>(FindObjectsInactive.Include);
        if(!atmosphere)atmosphere=gameObject.AddComponent<AtmosphereDirector>();
        foreach(var c in canopyList){
            float ground=Grade(c.center.x,c.center.y);
            atmosphere.shelters.Add(new Shelter{name="Zastávka",min=P(c.center-c.half,ground-2),max=P(c.center+c.half,ground+4.3f),
                yaw=Angle(-Right(c.tangent)),roofObject=c.sheet.name});
        }
        // This is the upper pedestrian gate, not the vehicular underpass.
        if(fittedGateOne)atmosphere.shelters.Add(new Shelter{name="Průchod 1",min=new(202.1f,-4,61.65f),max=new(206.9f,1.18f,74.55f)});
        atmosphere.shelters.Add(new Shelter{name="Podchod",min=new(204,-8,-11),max=new(210,40,32)});
        RegisterLandmarkWeather();
        // Shelter only below the soffit: the Gahurova carriageway stays wet.
        atmosphere.shelters.Add(new Shelter{name="Podchod Gahurova",yaw=-4.93f,
            min=new(GhWest-.04f,-12,263.808f-GhWidth),max=new(GhEast+.04f,-8.32f,263.808f+GhWidth)});
        var args=System.Environment.GetCommandLineArgs();
        if(System.Array.IndexOf(args,"-streetTest")>=0)atmosphere.paused=true;
        matched=System.Array.IndexOf(args,"-bench")>=0;
        atmosphere.Refresh();
    }
}
