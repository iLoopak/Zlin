using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
using Zlin.Atmosphere;
public partial class District {
    // Same metric frame as DMR. One field shared by static and moving meshes.
    const int density=2,sx=(SurveyEast+144)*density,sz=(SurveyTop+176)*density;
    Color32[] field=new Color32[sx*sz];
    Color32[] lampDirections=new Color32[sx*sz];
    void Dab(V p,float r,int layer,float amount=1){
        float x=(p.x+144)*density-.5f,z=(p.y+176)*density-.5f;
        float radius=r*density, inv=1/(radius*radius);
        int right=Min(sx-1,(int)(x+radius)),up=Min(sz-1,(int)(z+radius));
        for(int j=Max(0,(int)(z-radius));j<=up;j++)
        for(int i=Max(0,(int)(x-radius));i<=right;i++){
            float v=1-((x-i)*(x-i)+(z-j)*(z-j))*inv;
            if(v<=0)continue;
            int k=j*sx+i;
            if(layer==1 && 255*amount*v*v*v>field[k].g){
                lampDirections[k]=new Color32((byte)(128+(x-i)*3),(byte)(128+(z-j)*3),(byte)(amount*255),255);
            }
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
        var map=new Texture2D(sx,sz,TextureFormat.RGBA32,false,true){name="Grade • lamps • drainage • occlusion",wrapMode=TextureWrapMode.Clamp};
        map.SetPixels32(field);map.Apply(false,true);field=null;
        Shader.SetGlobalTexture("_StreetField",map);
        var lights=new Texture2D(sx,sz,TextureFormat.RGBA32,false,true){name="Local light vectors",wrapMode=TextureWrapMode.Clamp};
        lights.SetPixels32(lampDirections);lights.Apply(false,true);lampDirections=null;
        Shader.SetGlobalTexture("_StreetDirections",lights);
        // The lab scene already owns a director. Reuse its clock and rain field.
        atmosphere=AtmosphereDirector.Active;
        if(!atmosphere)atmosphere=FindFirstObjectByType<AtmosphereDirector>(FindObjectsInactive.Include);
        if(!atmosphere)atmosphere=gameObject.AddComponent<AtmosphereDirector>();
        foreach(var c in canopyList){
            float ground=Grade(c.center.x,c.center.y);
            atmosphere.shelters.Add(new Shelter{name="Zastávka",min=P(c.center-c.half,ground-2),max=P(c.center+c.half,ground+4.3f),
                yaw=Angle(-Right(c.tangent)),roofObject=c.sheet.name});
        }
        atmosphere.shelters.Add(new Shelter{name="Podchod",min=new(204,-8,-11),max=new(210,40,32)});
        RegisterLandmarkWeather();
        var args=System.Environment.GetCommandLineArgs();
        if(System.Array.IndexOf(args,"-streetTest")>=0)atmosphere.paused=true;
        matched=System.Array.IndexOf(args,"-bench")>=0;
        atmosphere.Refresh();
    }
}
