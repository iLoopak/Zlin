using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // All bounds are local metres, in the same frame as the old Site and chart.
    const int NorthLimit=1388, SurveyTop=1412, NorthJoin=148;
    const int GradeWidth=(OkruzniGradeEast+144)/4+1, GradeHeight=(SurveyTop+176)/4+1;
    const int OriginalWidth=960, OriginalHeight=636;

    static string NorthName(V p) {
        if(p.x>219 && p.y>259)return "Autobusové nádraží";
        if(p.y>309 && p.x>=98 && p.x<=201)return "Trávník";
        if(p.x>=103 && p.x<=202 && p.y>=207)return "14|15 Baťův institut";
        if(p.x>214 && p.x<303 && p.y>=207)return "Fakulta technologická";
        if(p.x< -20 && p.y>212)return "Staveniště 34";
        if(p.x>305 && p.y<161)return "Trávník";
        if(Abs(p.y-(p.x<100?200:196))<7 || p.x>295 && p.y<201)return "Vavrečkova";
        if(Abs(p.x-(p.y>199?97:105.5f))<6)return "Dvacátá";
        if(p.x>193 && p.x<214)return "Desátá";
        if(p.y<192 && p.x>0 && p.x<92)return "23. budova";
        if(p.y<192 && p.x>=111)return "13. budova";
        return "Areál Svit";
    }

    // Continue the existing J. A. Bati traffic onto Vavrečkova rather than
    // looping vehicles out of existence at the old Trávník backdrop.
    static V FactoryBend(float u) {
        if(u<=369)return new(310.9f,129.5f+u-349);
        float s=u-369;
        if(s<18.9f){
            float a=s/12.7f;
            return new V(310.9f,149.5f)+12.7f*new V(1-Cos(a),Sin(a));
        }
        if(s>73.9f)return FactoryGahurova(s-73.9f);
        return new V(322.55f,162.16f)+new V(.9966f,.0825f)*(s-18.9f);
    }

    static V[] ReadSurveyPoints(BinaryReader file) {
        var points=new V[file.ReadInt32()];
        for(int i=0;i<points.Length;i++)points[i]=new(file.ReadSingle(),file.ReadSingle());
        return points;
    }
    void SurveyTile(string asset) {
        byte[] packed=Resources.Load<TextAsset>(asset).bytes;
        using var f=new BinaryReader(new MemoryStream(packed));
        if(f.ReadInt32()!=0x31304c5a)throw new InvalidDataException(asset+": expected ZL01");
        int x0=f.ReadInt32(),z0=f.ReadInt32(),x1=f.ReadInt32(),z1=f.ReadInt32();
        if(asset=="Centre"){ReadProspekt(f.BaseStream);ReadCastlePaving(packed);}
        bool kucForecourt=asset=="Centre"&&FitsKucForecourt(packed);
        for(int z=z0;z<=z1;z+=4)
        for(int x=x0;x<=x1;x+=4)terrain[(x+144)/4,(z+176)/4]=f.ReadSingle();
        for(int count=f.ReadInt32();count>0;count--){
            int id=f.ReadInt32();float top=f.ReadSingle();int levels=f.ReadInt32();
            var ring=ReadSurveyPoints(f);var triangles=ReadSurveyPoints(f);
            if(asset=="North"){
                parcels.Add(ring);
                SurveyBlock(id,top,levels,ring,triangles);
            }else if((!slunecnaBlock||!IsSlunecnaLot(id))&&(!okruzniBlock||!okruzniWeld.Contains(id)))
                TownParcel(id,top,levels,ring,triangles);
        }
        int layerIndex=-1;
        bool original=asset=="North";
        if(asset=="Slope"){ReadPodBabou();ReadCepkovBay();}
        bool soil=asset=="Slope"&&!VyletniArg("-vyletniOriginal")&&!referenceDistrict;
        var ground=new System.Collections.Generic.Dictionary<int,Forms>();
        foreach(var layer in new[]{(0x494850,Road),(0xb6aca8,Stone),(0x666677,Road),(0x697341,Grass)}){
            layerIndex++;
            var v=ReadSurveyPoints(f);
            bool kuc=kucForecourt&&layerIndex==3&&v.Length==KucGrassVertices;
            int kucRun=0;
            for(int i=0;i<v.Length;i+=3){
                if(original&&!BeforeCentre(v,i))continue;
                // The independent stair and landing meshes occupy the exact
                // pavement islands set aside in Data/Survey/gahurova.py.
                if(asset=="Centre"&&layer.Item2==Stone&&ReplaceGhPaving((v[i]+v[i+1]+v[i+2])/3))continue;
                int key=FloorToInt(v[i].x/96)*100+FloorToInt(v[i].y/96);
                if(!ground.TryGetValue(key,out var g))ground[key]=g=new Forms();
                int ink=layer.Item1;
                if(asset=="Centre"&&DressProspekt(g,layerIndex,i/3,ink,layer.Item2))continue;
                if(asset=="Centre"&&layerIndex==1&&castlePaving?.Draw(g,v,i,ink)==true)continue;
                if(asset=="Slope"){
                    V mid=(v[i]+v[i+1]+v[i+2])/3;
                    ink=CeBayInk(mid,PodInk(mid,ink,layer.Item2),layer.Item2);
                }
                if(soil&&layer.Item2==Grass&&DressVyletniGrass(g,v[i],v[i+1],v[i+2],ink))continue;
                int kind=layer.Item2;
                if(kuc&&KucStoneFace(i/3,ref kucRun)){
                    ink=0xb6aca8;kind=Stone;kucForecourtApplied++;
                }
                g.Triangle(Ground(v[i]),Ground(v[i+1]),Ground(v[i+2]),ink,kind);
            }
        }
        foreach(var chunk in ground)chunk.Value.Finish(asset+" • ČÚZK DMR 5G / OSM "+chunk.Key,null,false,false);
        if(asset=="Centre")BuildProspektWalls();
        var curb=ReadSurveyPoints(f);
        if(asset=="Centre"){
            osvWestReady=BuildOsvWest(curb);
            gahEastReady=BuildGahEast(curb);
            miruZebraReady=PrepareMiruZebra(curb);
        }
        Forms lowerKerbs=null;
        for(int i=0;i<curb.Length;i+=2){
            if(original&&!ClipCurb(ref curb[i],ref curb[i+1]))continue;
            // The Trávník kerbs belong to the street underneath. Clipping
            // them to the deck, or drawing them with Grade(), projects an
            // imaginary intersection onto the bridge.
            if(asset=="Slope"&&curb[i].y>=348&&curb[i].y<405&&Abs(curb[i].x-BridgeX(curb[i].y))<13){
                LowerKerb(lowerKerbs??=new Forms(),curb[i],curb[i+1]);continue;
            }
            // Clip ends at the physical deck face, not the first vertex
            // of a 1.1 m curb segment (its direction is not guaranteed).
            if(Abs(curb[i].x-BridgeX(curb[i].y))<11){
                ref V a=ref curb[i];ref V b=ref curb[i+1];
                float lo=Min(a.y,b.y),hi=Max(a.y,b.y);
                if(lo>=330&&hi<=544)continue;
                if((lo<330&&hi>330)||(lo<544&&hi>544)){
                    float z=lo<330?330:544;
                    V cut=V.Lerp(a,b,(z-a.y)/(b.y-a.y));
                    if(a.y>=330&&a.y<=544)a=cut;else b=cut;
                }
            }
            if(asset=="Centre"&&(DrawOsvWestKerb(curb[i],curb[i+1])||DrawGahEastLip(curb[i],curb[i+1])||
                DrawMiruZebraKerb(curb[i],curb[i+1])))continue;
            Trace(curb[i],curb[i+1],.94f,2);
            if(original)Stripe(curb[i],curb[i+1],.18f,0xa89b8c,.115f,.12f);
            else if(asset=="Slope"&&PodBoardingKerb(curb[i],curb[i+1]))PodKerb(curb[i],curb[i+1]);
            else if(asset=="Slope"&&CeBayKerb(curb[i],curb[i+1]))BayKerb(curb[i],curb[i+1],ceRoad,ceOut,6.42f,7.31f);
            else TownCurb(curb[i],curb[i+1]);
        }
        lowerKerbs?.Finish("Trávník • obrubníky pod mostem");
        var crowns=new System.Collections.Generic.Dictionary<int,Forms>();
        var treePoints=ReadSurveyPoints(f);
        var replacement=asset=="Centre"?InstallParkGrove(treePoints):null;
        if(asset=="Centre"&&(InstallSadCatalog(treePoints,replacement,packed)??InstallCastleCanopy(treePoints)) is { } parkStudy){
            if(replacement==null)replacement=parkStudy;
            else replacement.UnionWith(parkStudy);
        }
        // Run the established registration and random stream unchanged.
        // Old geometry of replaced trees is never uploaded, only built once.
        Forms parkedCrowns=replacement!=null?new Forms():null;
        foreach(var p in treePoints){
            if(original){Tree(p.x,p.y,R(.63f,.91f));continue;}
            if(replacement!=null&&replacement.Contains(p)){TownTree(p,parkedCrowns);continue;}
            int key=FloorToInt(p.x/96)*100+FloorToInt(p.y/96);
            if(!crowns.TryGetValue(key,out var cluster))crowns[key]=cluster=new Forms();
            TownTree(p,cluster);
        }
        foreach(var c in crowns){
            c.Value.Drape(Grade);c.Value.Finish(asset+" • stromy "+c.Key);
        }
        LooseSite source=asset switch{
            "North"=>LooseSite.North,"Centre"=>LooseSite.Centre,"Slope"=>LooseSite.Slope,
            "SlunecnaRunout"=>LooseSite.SlunecnaRunout,"OkruzniVista"=>LooseSite.OkruzniVista,
            _=>LooseSite.Backdrop
        };
        foreach(var p in ReadSurveyPoints(f))RegisterBench(p,source);
        V start=Chart(new(f.ReadInt32(),f.ReadInt32()));
        int width=f.ReadInt32(),height=f.ReadInt32();
        for(int j=0;j<height;j++){
            int first=((int)start.y+j)*mapW+(int)start.x;
            // BakeChart and Surface use red for the semantic terrain index.
            for(int i=0;i<width;i++)chartBytes[4*(first+i)]=f.ReadByte();
        }
        if(f.BaseStream.Position!=f.BaseStream.Length)throw new InvalidDataException(asset+": extra bytes");
        if(asset=="Slope")LoadCepkovRiver(packed);
    }

    void GrowSurvey(BinaryReader site){
        chartBytes=new byte[4*mapW*mapH];
        for(int j=0;j<OriginalHeight;j++)
            if(site.Read(chartBytes,4*mapW*(j+38),4*OriginalWidth)!=4*OriginalWidth)throw new EndOfStreamException();
        var state=Random.state;
        Random.InitState(141523);
        FindSlunecna();
        FindOkruzni();
        FindSvahySouth();
        SurveyTile("North");
        SurveyTile("Centre");
        FindSportovni();
        SurveyTile("Slope");
        SurveyTile("Slunecna");
        LoadCentreNorth();
        FinishSlunecna();
        FinishOkruzni();
        FinishSvahySouth();
        FindVrsavaTrail();LoadStredovaDrive();BuildVrsavaTrail();BuildStredovaDriveArt();
        LoadSlopeDetail();
        BuildGahurovaPassage();
        TravnikCourt();
        FinishSportovni();
        Random.state=state;
    }

    void NorthernStreets(){
        var state=Random.state;
        Random.InitState(151423);
        foreach(var p in new V[]{new(-91,204.7f),new(-47,204.7f),new(-20,195.6f),new(9,204.5f),
                  new(50,204.55f),new(79,204.5f),new(111,192.4f),new(190,191.6f),new(212,199),
                  new(330,170),new(92.6f,223),new(92.8f,274),new(211.8f,230),
                  new(211.1f,280),new(130,320.8f),new(170,320.5f)})
            RoadLamp(p,p.y>212&&p.y<308?(p.x<150?V.right:V.left):V.down);
        foreach(var p in new V[]{new(24,189),new(79,189),new(104,222),new(203,270),
                  new(119,242),new(136,242),new(169,242),new(186,242),
                  new(119,274),new(136,274),new(169,274),new(186,274),new(235,258),new(290,258)})
            Lamp(p.x,p.y);
        for(int i=0;i<6;i++){
            float x=82.7f+.83f*i;
            Stripe(new(x,197.2f),new(x,203.1f),.44f);
            float z=209+.86f*i;
            Stripe(new(93.7f,z),new(99.5f,z),.42f);
        }
        // Avoid the library footpath at z307.6 and the rows of trees south of the platform.
        foreach(var row in new[]{(115f,203.5f,28),(125f,190.45f,21),(118f,311.18f,23),(15f,193.5f,21),(7f,221.7f,24)}){
            for(int j=0;j<=row.Item3;j++){
                float x=row.Item1+2.64f*j,z=row.Item2;
                Stripe(new(x,z-2.37f),new(x,z+2.37f),.075f,0xcac1a3);
                if(j<row.Item3 && j%7==3)Park((j+row.Item3)%6,x+1.32f,z,j%2==0);
            }
        }
        InstituteSquare();
        NorthTerminal();
        // Keep these lanes free of bollards, platform supports and parking.
        AddRoute(148,257.9f,69,11.8f,5,true);
        AddRoute(260,245,39,2.1f,3,true,true);
        AddRoute(51,186,45,1.6f,3,true);
        CentreStreets();
        HillStreets();
        TransitStops();
        InstallPlatformSeats();
        Random.state=state;
    }

    void InstituteSquare(){
        if(!referenceDistrict)InstallCycleRacks();
        for(int x=112;x<=192;x+=4)
            Stripe(new(x,241),new(x,275),.038f,0x927c6a,.114f,.009f);
        for(int j=0;j<8;j++){
            float z=243+4*j;
            Stripe(new(109,z),new(196,z),.038f,0x927c6a,.114f,.009f);
        }
        // Original conveyor suggested by a slender overhead span. Let the transit
        // cutter handle it as the player walks underneath, without an invisible wall.
        var span=new Forms();
        span.Box(145,9,258,1.48f,.47f,36.8f,0x9a8673,Metal);
        for(int j=0;j<19;j++)
            span.Box(145,9.3f,240.55f+1.94f*j,1.61f,.13f,.095f,0xc9c6b6,Metal);
        span.Drape(Grade);
        var deck=span.Finish("14|15 • dopravník",null,false,false).GetComponent<Renderer>();
        deck.sharedMaterial=new Material(roof);
        canopyList.Add((new(145,258),V.up,new(18.4f,1.7f),deck));
        foreach(float x in new[]{109,196}){
            // Openings on the OSM east/west pedestrian axis z=249.6.
            foreach(float z in new[]{243,245,247,252,254,256,258,260,262,264,266,268,270,272,274}){
                town.Rod(new(x,.08f,z),new(x,.91f,z),.087f,iron,0,8);
                town.Rod(new(x,.73f,z),new(x,.83f,z),.09f,lit,1.22f,8);
                Block(x,z,.22f,.22f);
            }
        }
        // Keep the private branch visibly distinct from the through streets.
        foreach(float x in new[]{215,273}){
            town.Box(x,.84f,196, .15f,1.6f,5.6f,0x544f46,Metal);
            town.Box(x,.84f,196, .18f,.32f,5.63f,0xce5942,Paint);
            Block(x,196,.23f,5.65f);
        }
    }

    void NorthTerminal(){
        // Five visible bus islands plus one beyond the edge. Gaps along x306
        // preserve the mapped pedestrian crossings. Roofs fade independently.
        for(int j=0;j<6;j++){
            float z=270.8f+j*11.98f;
            var canopy=new Forms();
            for(int k=0;k<14;k++){
                float x=240.05f+7.82f*k;
                town.Box(x,.169f,z,7.83f,.16f,3.8f,0xb7af9d,Stone);
                town.Box(x,2.08f,z,.18f,4.06f,.19f,iron,Metal);Block(x,z,.28f,.28f);
                canopy.Box(x,4.09f,z,7.85f,.25f,4.61f,j%2==0?0x965843:0x958578,Metal);
                canopy.Box(x,3.91f,z,.16f,.21f,4.65f,concrete,Stone);
                canopy.Box(x,3.83f,z,4.5f,.07f,.16f,lit,0,2.2f);
                Dab(new(x,z),5.8f,1,.71f);
            }
            canopy.Drape(Grade);
            var sheet=canopy.Finish("Nástupiště "+(j+1),null,false,false).GetComponent<Renderer>();
            sheet.sharedMaterial=new Material(roof);
            canopyList.Add((new V(291,z),V.right,new V(55,2.4f),sheet));
            for(int k=0;k<5;k++){
                float zz=z+4.4f+k*.79f;
                Stripe(new(304.5f,zz),new(307.8f,zz),.4f);
            }
        }
    }
}
