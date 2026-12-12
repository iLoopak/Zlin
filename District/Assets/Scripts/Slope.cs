using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static V[] deckLevels;
    V[] hillAxis,hillDown,hillStops;
    static float BridgeX(float z)=>384.9f-(z-343.3f)*.029f;
    static float DeckHeight(float x,float z,float ground){
        // The DMR is bare terrain. Follow the DMP surface of the deck above
        // tracks and water. Smooth the short joints into the existing grades.
        float t=Clamp((z-336)*.125f,0,deckLevels.Length-1.0001f);
        int i=(int)t;
        float h=Lerp(deckLevels[i].y,deckLevels[i+1].y,t-i);
        return Lerp(ground,Max(ground,h),Ramp(330,336,z)*Ramp(544,536,z));
    }
    static string HillsideName(V p){
        if(p.y<552)return "Most přes Dřevnici";
        if(p.y<750)return p.x>436?"Čepkov":p.x< -24?"Mladcovská":"Gahurova · Čepkov";
        if(p.x<195)return p.y<941?"K Pasekám":"Pod Babou";
        if(p.y>1260&&p.x<445)return "Okružní";
        if(p.x>522&&p.y>1042&&p.y<1170)return "I. segment";
        if(p.x>473&&p.y>1165)return "Družstevní";
        if(p.x>415&&p.y<1042)return "Slunečná";
        return p.y<960?"Nad Stráněmi":"Okružní";
    }

    void LoadSlopeDetail(){
        // All at-grade survey meshes have now been generated. No other tile
        // needs to know about the elevated road or the lower river section.
        using var f=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("SlopeDetail").bytes));
        if(f.ReadInt32()!=0x3130445a)throw new InvalidDataException("SlopeDetail: expected ZD01");
        deckLevels=ReadSurveyPoints(f);
        var river=ReadSurveyPoints(f);
        var wall=ReadSurveyPoints(f);
        var lower=new Forms();
        Vector3 Water(V p)=>P(p,-16.46f+.00112f*(p.x-380));
        for(int i=0;i<river.Length;i+=3)
            lower.Triangle(Water(river[i]),Water(river[i+1]),Water(river[i+2]),0x3e7781,Window);
        for(int n=f.ReadInt32();n>0;n--){
            var line=ReadSurveyPoints(f);
            Vector3 Track(V p,float lift)=>P(p,TerrainHeight(p.x,p.y)+lift);
            for(int i=1;i<line.Length;i++){
                V a=line[i-1],b=line[i];
                V side=.719f*Right((b-a).normalized);
                int count=CeilToInt(D(a,b)/2.45f);
                for(int j=0;j<count;j++){
                    V p=V.Lerp(a,b,(float)j/count),q=V.Lerp(a,b,(j+1f)/count);
                    lower.Rod(Track(p+side,.23f),Track(q+side,.23f),.088f,0x645d56,0,5);
                    lower.Rod(Track(p-side,.23f),Track(q-side,.23f),.088f,0x645d56,0,5);
                    lower.Rod(Track(p-1.61f*side,.174f),Track(p+1.61f*side,.174f),.126f,0x6a5246,0,4);
                }
            }
        }
        // The surveyed retaining wall north of Čepkov, not a fictional wall
        // around the hairpin. Map its individual bends into collision too.
        for(int i=1;i<wall.Length;i++){
            V a=wall[i-1],b=wall[i];
            V side=.18f*Right((b-a).normalized);
            parcels.Add(new V[]{a-side,b-side,b+side,a+side});
            int count=CeilToInt(D(a,b)/2.4f);
            for(int j=0;j<count;j++){
                V p=V.Lerp(a,b,(j+.5f)/count);
                town.Box(p.x,.69f,p.y,.35f,1.55f,D(a,b)/count+.03f,0x90897e,Stone,0,Angle(b-a));
                town.Box(p.x,1.5f,p.y,.48f,.13f,D(a,b)/count+.03f,0xbfb8a9,Stone,0,Angle(b-a));
            }
        }
        lower.Finish("Dřevnice a trať",null,false,false);
        hillAxis=ReadSurveyPoints(f);hillDown=ReadSurveyPoints(f);
        hillStops=ReadSurveyPoints(f);
        if(f.BaseStream.Position!=f.BaseStream.Length)throw new InvalidDataException("SlopeDetail: extra bytes");
        GahurovaDeck();
    }

    void GahurovaDeck(){
        var deck=new Forms();
        Vector3 Point(float dx,float z,float lift){
            float x=BridgeX(z)+dx;
            return P(new(x,z),Grade(x,z)+lift);
        }
        void Strip(float west,float east,float z,float lift,int finish,int material){
            // Upward face, in X/Z clockwise order.
            var a=Point(west,z,lift);var b=Point(west,z+2,lift);
            var c=Point(east,z+2,lift);var d=Point(east,z,lift);
            deck.Triangle(a,b,c,finish,material);deck.Triangle(a,c,d,finish,material);
        }
        for(int z=330;z<544;z+=2){
            Strip(-6.42f,6.42f,z,.134f,0x53515a,Road);
            Strip(-9.92f,-6.42f,z,.196f,0xaaa79a,Stone);
            Strip(6.42f,9.92f,z,.196f,0xaaa79a,Stone);
            Strip(-.082f,.082f,z,.15f,0xe6e1d4,Paint);
            if(z%10<4){
                Strip(3.12f,3.26f,z,.154f,0xe6e1d4,Paint);
                Strip(-3.26f,-3.12f,z,.154f,0xe6e1d4,Paint);
            }
            foreach(int s in new[]{-1,1}){
                float x=s*9.92f;
                deck.Rod(Point(x,z,.1f),Point(x,z+2,.1f),.21f,0xb7b0a7,0,6);
                if(z<336||z>=540)continue;
                deck.Rod(Point(x,z,.16f),Point(x,z,1.54f),.081f,0x426771,0,6);
                foreach(float h in new[]{.72f,1.51f})
                    deck.Rod(Point(x,z,h),Point(x,z+2,h),.066f,0x4b7583,0,6);
                deck.Rod(Point(s*6.35f,z,.32f),Point(s*6.35f,z+2,.32f),.124f,0xaaa59a,0,6);
                deck.Rod(Point(s*9.4f,z,-.38f),Point(s*9.4f,z+2,-.38f),.63f,0x878889,0,6);
            }
        }
        foreach(float z in new[]{354,382,411,435,452,489,510}){
            float x=BridgeX(z),h=Grade(x,z),baseGrade=TerrainHeight(x,z);
            if(h-baseGrade<1.6f)continue;
            deck.Box(x,h-.63f,z,18,1.27f,2.38f,0x898581,Stone,0,1.66f);
            for(int s=-1;s<=1;s+=2)deck.Box(x+s*4.84f,(h+baseGrade)*.5f-.66f,z,1.51f,h-baseGrade,1.86f,0xb0aba0,Stone,0,1.66f,1.37f);
        }
        deck.Finish("Gahurova • most přes Dřevnici");
    }

    void HillStreets(){
        Random.InitState(914001);
        V Tangent(V[] axis,int i)=>(axis[Min(i+1,axis.Length-1)]-axis[Max(0,i-1)]).normalized;
        void WireAndMark(V[] way,bool divided){
            float next=19;
            for(int j=1;j<way.Length;j++){
                V a=way[j-1],b=way[j],dir=(b-a).normalized,n=Right(dir);
                float len=D(a,b);
                bool split=divided||(a.y>=682&&a.y<=1066.4f&&a.x<=140);
                // Keep the actual split carriageways instead of connecting
                // the one-way streams across the grassy central reservation.
                V sideA=Right(Tangent(way,j-1)),sideB=Right(Tangent(way,j));
                int sections=CeilToInt(len/3.3f);
                for(int k=0;k<sections;k++){
                    float f=k/(float)sections,t=(k+1f)/sections;
                    V u=V.Lerp(a,b,f),v=V.Lerp(a,b,t);
                    V s=V.Lerp(sideA,sideB,f),e=V.Lerp(sideA,sideB,t);
                    if(u.y>544&&k%3==0)Stripe(u,v,.117f);
                    foreach(float track in split?new[]{1.37f}:new[]{-2.37f,2.37f})
                    foreach(float dt in new[]{-.39f,.39f})
                        town.Rod(P(u+s*(track+dt),5.1f),P(v+e*(track+dt),5.1f),.028f,0x493e38,0,5);
                }
                for(;next<len;next+=31.5f){
                    V p=a+dir*next;
                    bool bridge=p.y<544;
                    float dist=bridge?9.49f:split?4.54f:7.7f;
                    V where=p+n*dist;
                    if(!Solid(where,.21f)&&Surface(where)!=137){
                        RoadLamp(where,-n);
                        town.Rod(P(where,6.3f),P(p,5.25f),.045f,iron,0,5);
                    }
                }
                next-=len;
            }
        }
        WireAndMark(hillAxis,false);WireAndMark(hillDown,true);
        AddHillService();
        // Northbound positions from OSM stops, rendered as yellow/blue flags.
        for(int i=0;i<hillStops.Length;i++){
            V p=hillStops[i];
            if(Solid(p,.24f))continue;
            Block(p.x,p.y,.21f,.21f);
            town.Rod(P(p),P(p,3.44f),.073f,graphite,0,7);
            town.Box(p.x,3.17f,p.y,.76f,.76f,.111f,0xffcb30,Paint);
            town.Box(p.x,3.17f,p.y,.61f,.48f,.122f,0x254690,Paint);
            town.Box(p.x,1.67f,p.y,.47f,.7f,.116f,concrete,Paint);
            for(int k=0;k<4;k++)town.Box(p.x,1.48f+k*.08f,p.y,.36f,.023f,.12f,graphite);
            Dab(p,6.4f,1,.65f);
        }
        foreach(var q in new[]{(199f,659f,5.6f,6f),(99.3f,979.9f,4.7f,63f),(522.6f,1284.5f,5.58f,66f),
                             (599f,972f,22.5f,-11f),(639.4f,990.5f,42.4f,-3.3f)}){
            V p=new(q.Item1,q.Item2),axis=F(90-q.Item4);
            var sheet=new Forms();
            sheet.Box(p.x,3.08f,p.y,q.Item3,.21f,2.55f,0x587282,Metal,0,-q.Item4);
            sheet.Drape(Grade);
            var mesh=sheet.Finish("Zastávka • Jižní Svahy",null,false,false).GetComponent<Renderer>();
            mesh.sharedMaterial=new Material(roof);
            canopyList.Add((p,axis,new(q.Item3/2,1.275f),mesh));
            int spans=CeilToInt(q.Item3/5.91f);
            for(int j=0;j<=spans;j++){
                V a=p+axis*(q.Item3*(j/(float)spans-.5f));
                town.Rod(P(a,.1f),P(a,3.06f),.093f,iron,0,7);Block(a.x,a.y,.22f,.22f);
                Dab(a,4.2f,1,.49f);
            }
        }
    }
}
