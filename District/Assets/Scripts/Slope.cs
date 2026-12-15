using System.IO;
using System.Collections.Generic;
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
        if(SportovniPlace(p) is string sportovniName)return sportovniName;
        if(StredovaPlace(p) is string street)return street;
        if(OnVrsavaTrail(p))return TrailPlace(p);
        if(okruzniBlock&&p.x>=778&&p.x<OkruzniEast&&p.y>=OkruzniSouth&&p.y<=OkruzniNorth)
            return OkruzniZoneName(p);
        if(slunecnaBlock&&p.x>646&&p.y>=SlunecnaSouth&&p.y<=SlunecnaNorth)return "Okružní · za Slunečnou";
        if(OnCepkovRiver(p))return "Čepkov · u řeky";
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
        // East footway only, in the final 4 m at Čepkov. SurveyTile draws
        // the lower +.10 skin from packed triangles, and every such
        // triangle lies on one side of its 4 m DMR cell's diagonal.
        // Cut the existing deck triangles on those same lines before
        // reducing the render lift. Lowering the old off-grid triangles
        // lets the lower skin emerge through the paving.
        const int northWalkStart=540,northWalkEnd=544;
        void LandingPaving(Vector3 a,Vector3 b,Vector3 c,int finish,int material){
            static List<Vector3> Clip(IList<Vector3> poly,int nx,int nz,int edge){
                var result=new List<Vector3>(poly.Count+1);
                if(poly.Count==0)return result;
                double Side(Vector3 p)=>nx*(double)p.x+nz*(double)p.z-edge;
                Vector3 prev=poly[poly.Count-1];double prior=Side(prev);
                foreach(var q in poly){
                    double current=Side(q);
                    if((current>=0)!=(prior>=0))
                        result.Add(Vector3.Lerp(prev,q,(float)(prior/(prior-current))));
                    if(current>=0)result.Add(q);
                    prev=q;prior=current;
                }
                return result;
            }
            Vector3 Taper(Vector3 q){
                if(q.z<=northWalkStart)return q; // exact boundary with old paving
                // Six mm above the source prevents coplanar pavement.
                float tip=TerrainHeight(q.x,q.z)+.106f;
                q.y=Lerp(tip,q.y,Ramp(northWalkEnd,northWalkStart,q.z));
                return q;
            }
            void Emit(IList<Vector3> poly){
                if(poly.Count<3)return;
                Vector3 first=Taper(poly[0]),prev=Taper(poly[1]);
                for(int i=2;i<poly.Count;i++){
                    Vector3 next=Taper(poly[i]);
                    if(Vector3.Cross(prev-first,next-first).y>1e-8f)
                        deck.Triangle(first,prev,next,finish,material);
                    prev=next;
                }
            }
            var face=new[]{a,b,c};
            // Every input face here lies in the single Z=540–544 DMR row.
            int firstCell=FloorToInt(Min(a.x,Min(b.x,c.x))*.25f)*4;
            int lastCell=FloorToInt(Max(a.x,Max(b.x,c.x))*.25f)*4;
            for(int x=firstCell;x<=lastCell;x+=4){
                var cell=Clip(Clip(face,1,0,x),-1,0,-x-4);
                Emit(Clip(cell,-1,-1,-x-northWalkEnd));
                Emit(Clip(cell,1,1,x+northWalkEnd));
            }
        }
        void Strip(float west,float east,float z,float lift,int finish,int material,bool eastWalk=false){
            // The broad suspended sections are planar. At the two landings
            // the grade is not: one 13 m chord lets turf poke through and
            // swallows paint. Sample only those short ramps more densely.
            bool joint=z<338||z>=530;
            int rows=joint?4:1,columns=joint?CeilToInt((east-west)/.64f):1;
            for(int j=0;j<rows;j++){
                float s=z+2f*j/rows,n=z+2f*(j+1)/rows;
                Vector3 a=Point(west,s,lift),b=Point(west,n,lift);
                for(int i=1;i<=columns;i++){
                    float x=Lerp(west,east,(float)i/columns);
                    Vector3 c=Point(x,n,lift),d=Point(x,s,lift);
                    if(eastWalk&&z>=northWalkStart){
                        LandingPaving(a,b,c,finish,material);LandingPaving(a,c,d,finish,material);
                    }else{
                        deck.Triangle(a,b,c,finish,material);deck.Triangle(a,c,d,finish,material);
                    }
                    a=d;b=c;
                }
            }
        }
        for(int z=330;z<544;z+=2){
            Strip(-6.42f,6.42f,z,.134f,0x494850,Road);
            Strip(-9.92f,-6.42f,z,.196f,0xb6aca8,Stone);
            Strip(6.42f,9.92f,z,.196f,0xb6aca8,Stone,true);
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
        // Match the short deck-to-survey taper from slope.py. Keep the
        // original trolley path, stops and wires; only paint follows the
        // centre of the wider road mouth rather than the surveyed axis.
        V LandingMark(V p){
            if(p.y<544||p.y>=562||Abs(p.x-BridgeX(p.y))>9)return p;
            float t=(p.y-544)/18;
            float x=Lerp(BridgeX(544),373.19f,t*t*(3-2*t));
            return new(x+18*t*(1-t)*(-.029f*(1-t)+.256f*t),p.y);
        }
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
                    if(u.y>544&&k%3==0)Stripe(LandingMark(u),LandingMark(v),.117f);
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
        SlunecnaWalkers();
        OkruzniStreets();
    }
}
