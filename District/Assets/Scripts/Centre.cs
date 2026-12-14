using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    const int CentreJoin=336,EastLimit=906,SurveyEast=932;
    static bool ClassicMap=>System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-classicMap")>=0;
    static float ZoneEdge(V p){
        float ground=Max(Max(BaseZoneEdge(p),CentreNorthWalkEdge(p)),Max(SportovniWalk(p),BrezWalkEdge(p)));
        if(HasCepkovRiver)ground=Max(ground,CepkovRiverEdge(p));
        return vrsava==null?ground:Max(ground,Max(TrailEdge(p),StredovaWalkEdge(p)));
    }
    static float BaseZoneEdge(V p){
        float south=Min(p.y+169,Min(Max(p.y+150,p.x-CentreJoin),Max(p.y+22,p.x-86)));
        float centre=Min(Min(EastLimit-p.x,p.x+124),Min(south,328-p.y));
        if(p.y<312)return centre;
        // The west path fans out before Čepkov opens at 552; at the
        // opposite landing the footway curves east before town opens at
        // 328. Follow both kerbs, keeping the rail and river out of bounds.
        float dx=p.x-BridgeX(p.y);
        float fan=Clamp((p.y-544)/8,0,1);
        float east=9.87f+.8f*Max(0,336-p.y);
        float bridge=Min(Min(east-dx,9.87f+dx+fan*(1.2f+4.8f*fan)),Min(p.y-312,570-p.y));
        float eastHill=646-p.x;
        if(slunecnaBlock)
            eastHill=Max(eastHill,Min(SlunecnaFrontier-p.x,Min(p.y-SlunecnaSouth,SlunecnaNorth-p.y)));
        if(okruzniBlock)
            eastHill=Max(eastHill,Min(Min(p.x-OkruzniStart,OkruzniEast-p.x),
                                      Min(p.y-OkruzniSouth,OkruzniNorth-p.y)));
        if(svahySouth)
            eastHill=Max(eastHill,Min(798-p.x,Min(p.y-784,908-p.y)));
        float hillside=Min(Min(eastHill,p.x+124),Min(p.y-552,NorthLimit-p.y));
        return Max(centre,Max(bridge,hillside));
    }

    // Centre lines from the survey in the site's rotated metric frame.
    static readonly V[] westStreet={
        new(360,63.14f),new(374.7f,67.1f),new(396.4f,72.6f),new(416.4f,79),new(576.2f,122.8f),
        new(594.9f,128),new(605.7f,130.2f),new(612.7f,130.8f),new(619.9f,131),new(627.5f,130.5f),
        new(635.5f,129.3f),new(642.6f,127.8f),new(649.4f,126.1f),new(660,122.8f),new(670.9f,118.9f),
        new(674.7f,117.1f),new(714.3f,99.8f),new(783.2f,70.7f),new(815.2f,57.6f),new(846,43.5f),
        new(861.1f,36.8f),new(905.1f,17.6f),new(950,-1.2f)
    };
    static readonly V[] eastStreet={
        new(365,-24.34f),new(375.2f,-28.3f),new(388.3f,-33.5f),new(401.5f,-38.5f),
        new(454.4f,-57),new(508.4f,-74.9f),new(583.5f,-100.1f),new(697.6f,-138.5f),
        new(733,-149.9f),new(755,-157),new(771.6f,-162.4f),new(811,-174)
    };
    static float Lane(float x,V[] path){
        for(int i=1;i<path.Length;i++)
            if(x<=path[i].x)return Lerp(path[i-1].y,path[i].y,InverseLerp(path[i-1].x,path[i].x,x));
        return path[^1].y;
    }
    static float CentreWest(float x)=>Lane(x,westStreet);
    static float CentreEast(float x)=>Lane(x,eastStreet);
    static V FactoryGahurova(float s){
        // Vavrečkova curls south, then traffic runs off the southern apron,
        // never wrapping in view on the old x=334 edge.
        var join=new V(377.36f,166.6975f);
        float a=Min(s,21.73f)/12.67f;
        V bend=join+F(85.3f)*12.67f*Sin(a)+F(175.3f)*12.67f*(1-Cos(a));
        if(s<21.73f)return bend;
        float z=bend.y-(s-21.73f);
        float x=z>69.6f?Lerp(396.4f,bend.x,(z-69.6f)/(bend.y-69.6f)):
            z> -36.4f?396.4f-(z-69.6f)*.048f:401.5f-(z+36.4f)*.024f;
        return new V(x,z);
    }

    static string CentreName(V p){
        if(BrezWalkEdge(p)>0&&BaseZoneEdge(p)<-.12f)return "Březnická · pěší spojka";
        if(PrintDepth(p)>=0)return "Tisk pod kaštany";
        if(p.x<410)return p.y> -36?"Gahurova":"náměstí T. G. Masaryka";
        if(Abs(p.y-BusZ(p.x)+3)<9)return "třída Tomáše Bati";
        if(p.x<776&&Abs(p.y-EastZ(p.x)-2)<9)return "Štefánikova";
        if(p.y<38&&p.x>770)return p.x>848?"Městské divadlo":"Osvoboditelů";
        if(p.x>855&&p.y>44)return "Dlouhá";
        if(p.y< -62&&p.x<510)return "Kongresové centrum";
        if(p.x<615&&p.y<BusZ(p.x))return "Park Komenského";
        if(p.x<590&&p.y<153)return "Pod kaštany";
        if(p.x<565&&p.y<315)return "Sad Svobody · zámek";
        if(p.x>705&&p.y>139&&p.y<236)return "náměstí Míru";
        if(p.y>230)return "Zarámí";
        if(p.x>700&&p.y>86)return "Park u náměstí Míru";
        if(p.x>620&&p.y<26)return "Sadová";
        return "Centrum";
    }

    // Facets rather than a six-sided box per metre of curb. Shared survey
    // elevations are used on both sides of each 1.1 m subdivided section.
    void TownCurb(V a,V b){
        if((b-a).sqrMagnitude<.000001f)return;
        V e=Right((b-a).normalized)*.095f;
        town.Triangle(P(a+e,.168f),P(a-e,.168f),P(b-e,.168f),0xb3a99b,Stone);
        town.Triangle(P(b-e,.168f),P(b+e,.168f),P(a+e,.168f),0xb3a99b,Stone);
    }
    void TownTree(V p,Forms cluster){
        float scale=R(.79f,1.36f);
        trees.Add(new(p.x,scale,p.y));
        Block(p.x,p.y,.44f,.44f);Dab(p,4.3f*scale,0,.68f);
        cluster.Rod(P(p),P(p,scale*4.55f),.2f*scale,0x44332b,0,8,.54f);
        int color=Random.value<.35f?0xb27c35:Random.value<.54f?0x5c6e35:0x375132;
        for(int k=0;k<4;k++){
            V branch=p+F(120*k+p.x)*scale*(k==3?0:1.04f);
            float h=(k==3?6.24f:R(3.88f,5.08f))*scale;
            cluster.Rod(P(p,scale*2.7f),P(branch,h),.09f*scale,0x493729,0,6,.46f);
            cluster.Orb(branch.x,h,branch.y,1.65f*scale,1.96f*scale,1.64f*scale,color,Leaf,0,7,4,.21f);
        }
    }

    void CentreStreets(){
        BuildSkolniCrossings();
        Random.InitState(41212);
        // Keep the square clear through its centre for performances and future events.
        AddRoute(746,191,16,19,4,true);
        AddRoute(792,193,12,15,3,true,true);
        AddRoute(495,119,24,1.7f,3,true);
        foreach(var p in new V[]{new(733,211),new(740,225),new(738,177),new(755,171),new(771,164),
                  new(789,157),new(808,194),new(445,107),new(476,115),new(515,124),
                  new(541,131),new(453,171),new(500,225),new(442,210)})
            if(!Solid(p,.62f))Lamp(p.x,p.y);
        void Mark(V a,V b,float w){
            int n=CeilToInt(D(a,b)/1.3f);
            V offset=Right((b-a).normalized)*(w*.5f);
            for(int j=0;j<n;j++){
                V s=V.Lerp(a,b,(float)j/n),e=V.Lerp(a,b,(j+1f)/n);
                // Clockwise in local X/Z = upward face.
                town.Triangle(P(s+offset,.135f),P(s-offset,.135f),P(e-offset,.135f),0xdfd7bf,Paint);
                town.Triangle(P(e-offset,.135f),P(e+offset,.135f),P(s+offset,.135f),0xdfd7bf,Paint);
            }
        }
        void Avenue(V[] path,float offset,int phase){
            float next=2;int index=0;
            for(int j=1;j<path.Length;j++){
                V d=(path[j]-path[j-1]).normalized,n=Right(d);
                float len=D(path[j],path[j-1]);
                for(;next<len;next+=9,index++){
                    V p=path[j-1]+next*d+offset*n;
                    if(Surface(p)!=137)continue;
                    foreach(float margin in new[]{-1.55f,1.55f}){
                        V a=p+margin*n,b=a+3*d;
                        if(Surface(a)==137&&(path!=eastStreet||PassOsvWestDivider(a,b))&&
                            (path!=westStreet||(GahEastDivider(a,b)&&MiruZebraDivider(a,b))))Mark(a,b,.136f);
                    }
                    if(index%3!=phase)continue;
                    V lamp=p+n*(index%2==0?7.34f:-7.34f);
                    if(!Solid(lamp,1.12f)&&Surface(lamp)!=137)RoadLamp(lamp,p-lamp);
                }
                next-=len;
            }
        }
        Avenue(westStreet,2.96f,0);Avenue(eastStreet,-2.16f,1);
        Avenue(new V[]{new(404,-156),new(401.5f,-36.4f),new(396.4f,69.6f),new(390.5f,168.7f),new(385,326)},0,1);
        Avenue(new V[]{new(771.6f,-160.3f),new(796.5f,-80.1f),new(823,-9),new(846,40.5f),new(881.7f,106.4f)},0,2);
        // Parallel stalls on the surveyed north-side Zarámí lot (66889143).
        // Use the survey road normal: no divider over asphalt, verge or paving.
        V parkStart=new(639.0025f,257.1876f),bend=new(660.7454f,247.9754f);
        V parkEnd=new(726.0814f,220.6074f);
        float first=D(parkStart,bend);
        for(float d=2;d<first+D(bend,parkEnd)-3;d+=6.15f){
            V t=(d<first?bend-parkStart:parkEnd-bend).normalized,n=-Right(t);
            V q=d<first?parkStart+t*d:bend+t*(d-first);
            V edge=q+n*2.8f,back=q+n*(5.45f-Max(0,d-32)*.019f);
            if(Surface(q+n*3.65f)!=56||Surface((edge+back)*.5f)!=56)continue;
            Mark(edge,back,.088f);
            Mark(edge-.34f*t,edge+.34f*t,.088f);
        }
        // Three short pedestrian crossings, not a fictional road across the square.
        foreach(float x in new[]{423,640,760}){
            if(x==423&&gahEastReady){gahEastOld++;continue;}
            if(x==760&&miruZebraReady){miruZebraOld++;continue;}
            V t=new V(2,BusZ(x+1)-BusZ(x-1)).normalized,n=Right(t);
            V mid=new V(x,BusZ(x))+n*3;
            for(int j=-3;j<=3;j++)Mark(mid+j*.81f*t-n*4.3f,mid+j*.81f*t+n*4.3f,.39f);
        }
        foreach(var p in new V[]{new(344,127),new(353,127),new(370,114),new(362,107),
                    new(582,218),new(589,214),new(634,238),new(658,242),new(648,-29)})
            if(Surface(p)==56&&!Solid(p,2.75f))Park(((int)p.x)%6,p.x,p.y,p.y<126);
        foreach(var p in new V[]{new(792.9f,151.1f),new(806.3f,185.1f)}){
            town.Box(p.x,.39f,p.y,1.7f,.63f,1.7f,0xcac1ab,Stone);
            town.Box(p.x,1.37f,p.y,.96f,1.45f,.96f,0xa59376,Stone);
            town.Rod(P(p,2.1f),P(p,3.8f),.34f,0xd4cdb9,0,9,.56f);
            town.Orb(p.x,3.91f,p.y,.23f,.25f,.23f,0xd3cbb6,Stone);
            Block(p.x,p.y,1.7f,1.7f);
        }
        // Fountain in the park by the square, with a round basin and low water veil.
        V fountain=new(760.1f,118.4f);
        town.Rod(P(fountain,.08f),P(fountain,.69f),2.95f,0xbfb5a4,0,24);
        town.Rod(P(fountain,.7f),P(fountain,.74f),2.63f,0x427a83,.056f,24);
        for(int n=0;n<12;n++){
            V v=fountain+1.54f*F(30*n);
            town.Rod(P(v,.74f),P(v,1.48f),.047f,0xa0c9cc,.17f,5,.36f);
        }
        RoundBase(fountain,2.95f);
        CentreShelters();
    }

    void CentreShelters(){
        // Authored Náměstí Míru canopy and its exact entrance/cutaway; the
        // other named stands use the surveyed footprints in TransitStops.
        V p=new(589,136),axis=new(.965f,.26f);
        var sheet=new Forms();
        bool market=LoadMarketArt(sheet,p,axis);
        if(!market){
            sheet.Box(p.x,3.05f,p.y,26,.22f,2.16f,0x858f97,Metal,0,-Atan2(axis.y,axis.x)*Rad2Deg);
            sheet.Drape(Grade);
        }
        var mesh=sheet.Finish("Zastávka • Náměstí Míru",null,false,false).GetComponent<Renderer>();
        var finish=market?Resources.Load<Shader>("MarketShelter"):null;
        mesh.sharedMaterial=finish?new Material(finish):new Material(roof);
        canopyList.Add((p,axis,new(13,1.08f),mesh));
        foreach(int s in new[]{-1,1}){
            V a=p+axis*(s*12.75f)-Right(axis)*.7f;
            town.Rod(P(a,.1f),P(a,3),.104f,graphite,0,8);
            Block(a.x,a.y,.22f,.22f);
            Dab(a,5,1,.6f);
        }
    }
}
