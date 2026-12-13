using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector2;
using static UnityEngine.Mathf;
using static Forms;

public partial class District {
    static bool slunecnaBlock;
    const float SlunecnaFrontier=778,SlunecnaSouth=904,SlunecnaNorth=1090;
    sealed class SlunecnaBook {
        public int offsetX,offsetZ,width,rows;
        public byte[] chart;
        public readonly List<(int id,float top,int levels,V[] ring,V[] triangles)> lots=new();
    }
    SlunecnaBook slunecnaBook;
    void FindSlunecna(){
        slunecnaBlock=false;slunecnaBook=null;
        var args=Environment.GetCommandLineArgs();
        if(Array.IndexOf(args,"-streetTest")>=0&&Array.IndexOf(args,"-slunecnaBase")>=0)return;
        var mask=Resources.Load<TextAsset>("SlunecnaPlay");
        var apron=Resources.Load<TextAsset>("SlunecnaRunout");
        if(!mask||!apron)return;
        try{
            using(var h=new BinaryReader(new MemoryStream(apron.bytes,false))){
                if(h.ReadUInt32()!=0x31304c5a||h.ReadInt32()!=808||h.ReadInt32()!=912
                   ||h.ReadInt32()!=924||h.ReadInt32()!=1112)
                    throw new InvalidDataException("Mismatched east apron.");
            }
            using var r=new BinaryReader(new MemoryStream(mask.bytes,false));
            if(r.ReadUInt32()!=0x3230505a)throw new InvalidDataException("Expected ZP02.");
            var book=new SlunecnaBook{offsetX=r.ReadInt32(),offsetZ=r.ReadInt32(),width=r.ReadInt32(),rows=r.ReadInt32()};
            if(book.offsetX!=644||book.offsetZ!=902||book.width!=272||book.rows!=380)
                throw new InvalidDataException("Wrong chart view rectangle.");
            book.chart=r.ReadBytes(book.width*book.rows);
            if(book.chart.Length!=book.width*book.rows)throw new InvalidDataException("Short chart.");
            if(r.ReadInt32()!=3)throw new InvalidDataException("Expected three selected parcels.");
            var ids=new HashSet<int>();
            V[] Read(int max){
                int n=r.ReadInt32();
                if(n<3||n>max)throw new InvalidDataException("Invalid plot point count.");
                var array=new V[n];
                for(int i=0;i<n;i++){
                    float x=r.ReadSingle(),z=r.ReadSingle();
                    if(!(x>=651&&x<=731&&z>=914&&z<=1048))throw new InvalidDataException("Plot outside slope block.");
                    array[i]=new V(x,z);
                }
                return array;
            }
            for(int i=0;i<3;i++){
                int id=r.ReadInt32();float top=r.ReadSingle();int levels=r.ReadInt32();
                if(!IsSlunecnaLot(id)||!ids.Add(id)||!(top>48&&top<65)||levels<2||levels>6)
                    throw new InvalidDataException("Invalid roof or duplicate parcel.");
                var ring=Read(64);var triangles=Read(192);
                if(triangles.Length%3!=0)throw new InvalidDataException("Roof triangulation missing.");
                book.lots.Add((id,top,levels,ring,triangles));
            }
            if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Extra bytes.");
            slunecnaBook=book;slunecnaBlock=true;
        }catch(Exception e) when(e is IOException||e is InvalidDataException){
            Debug.LogWarning($"Slunečná: {e.Message} Existing terrain and reach retained.");
        }finally{
            Resources.UnloadAsset(mask);Resources.UnloadAsset(apron);
        }
    }
    static bool IsSlunecnaLot(int id)=>id==55976034||id==55976048||id==55976049;

    void FinishSlunecna(){
        if(!slunecnaBlock)return;
        SurveyTile("SlunecnaRunout");
        var book=slunecnaBook;slunecnaBook=null;
        V offset=Chart(new V(book.offsetX,book.offsetZ));
        for(int j=0;j<book.rows;j++){
            int i=((int)offset.y+j)*mapW+(int)offset.x;
            for(int u=0;u<book.width;u++)chartBytes[4*(i+u)]=book.chart[book.width*j+u];
        }
        foreach(var lot in book.lots)SlunecnaTerrace(lot.id,lot.top,lot.levels,lot.ring,lot.triangles);
    }

    // The survey facade moves around the actual single parcel, not around
    // clipped pieces or a rectangular proxy. All finishes are stylization.
    void SlunecnaTerrace(int id,float top,int levels,V[] ring,V[] roofs){
        parcels.Add(ring);
        Rect lot=ParcelBounds(parcels.Count-1);
        float lo=999,hi=-999;
        foreach(V point in ring){
            float g=Grade(point.x,point.y);lo=Min(lo,g);hi=Max(hi,g);
        }
        top=Max(top,hi+2.55f);
        Obstacle(lot.center.x,lot.center.y,lot.width,lot.height,top-lo+.8f);
        var b=new Forms();
        const int paintedPanel=0xded7c7,trim=0xb9b4a9,graphiteRail=0x465754,upright=0x788780,soot=0x333837;
        int wood=id==55976048?0x946650:id==55976034?0x8d7465:0x9d694d;
        int insert=id==55976048?0x70827e:id==55976034?0xb5a087:0x947f6f;
        float storey=(top-hi-.41f)/levels;
        for(int i=0;i<roofs.Length;i+=3)b.Triangle(P(roofs[i],top),P(roofs[i+1],top),P(roofs[i+2],top),0x637277,Roof);
        for(int edge=0;edge<ring.Length;edge++){
            V a=ring[edge],d=ring[(edge+1)%ring.Length];
            float len=D(a,d);if(len<.02f)continue;
            V t=(d-a)/len,n=-Right(t);
            float angle=-Atan2(t.y,t.x)*Rad2Deg;
            void Panel(float x,float w,float y,float height,float from,int color,int kind=0,float light=0){
                V p=a+x*t+n*from;
                b.Elevation(P(p,y),P(p+w*t,y),height,color,kind,light);
            }
            void Bar(float x,float w,float y,float h,float from,float dep,int color,int kind=0,float light=0){
                V p=a+x*t+n*from;
                b.Box(p.x,y,p.y,w,h,dep,color,kind,light,angle);
            }

            Panel(0,len,lo-.47f,top-lo+.69f,0,paintedPanel,Stone); // one solid plane
            // Base terrace follows the actual change of grade on long sides.
            int divisions=CeilToInt(len/3.6f);
            for(int j=0;j<divisions;j++){
                float s=len*j/divisions,e=len*(j+1)/divisions;
                V q=a+s*t,r=a+e*t;
                q+=n*.035f;r+=n*.035f;
                float y=Grade(q.x,q.y),h=Grade(r.x,r.y);
                b.Triangle(P(q,y-.22f),P(r,h-.22f),P(r,h+.61f),0x777872,Stone);
                b.Triangle(P(r,h+.61f),P(q,y+.61f),P(q,y-.22f),0x777872,Stone);
            }
            Bar(len*.5f,len,top+.079f,.23f,.077f,.215f,0x697b7b,Metal);
            Panel(0,len,top-.25f,.28f,.021f,trim,Stone);
            if(len<5.1f)continue;
            int windows=Max(1,RoundToInt(len/(id==55976048?4.26f:3.26f)));
            float bay=len/windows;
            bool garden=id==55976048&&n.y<-.27f;
            for(int j=0;j<windows;j++){
                float x=(j+.5f)*bay;
                V at=a+x*t;
                float y=Grade(at.x,at.y);
                Panel(x-bay*.5f+.026f,.117f,Max(y+.22f,lo),top-Max(y+.22f,lo)-.15f,.031f,trim,Stone);
                bool doorway=garden&&(j==3||j==9)||!garden&&id!=55976048&&len>13&&j==windows/2&&edge%3==0;
                for(int k=0;k<levels;k++){
                    float h=top-.35f-(k+1)*storey;
                    float pad=Min(.22f,storey*.12f);
                    float baseY=Max(y+.27f,h+pad);
                    float tall=Min(1.81f,storey-pad*2)-(baseY-(h+pad));
                    if(tall<.49f||(doorway&&k==levels-1))continue;
                    float w=bay*(j%3==1?.66f:.58f);
                    Panel(x-w/2-.07f,w+.14f,baseY-.06f,tall+.15f,.043f,soot,Metal);
                    bool lit=((edge*19+j*11+k*5+id)%11)==2;
                    Panel(x-w/2,w,baseY,tall,.061f,lit?0xddaa73:0x426071,Window,lit?.68f:.042f);
                    Bar(x, .054f, baseY+tall*.5f,tall,.098f,.088f,upright,Metal);
                    Panel(x-w*.5f,w,baseY+tall*.73f,.063f,.101f,trim,Metal);
                    Bar(x,w+.22f,baseY-.075f,.098f,.117f,.208f,0xbbb2a2,Stone);
                    if(j%3==1)Panel(x+w*.16f,w*.33f,baseY+tall*.48f,tall*.50f,.087f,0xbbac8e);
                    bool balcony=garden&&(j%4==0||j%4==1)&&k<2&&baseY>y+1.91f;
                    if(!balcony)continue;
                    float level=baseY-.391f;
                    Bar(x,w+.278f,level,.164f,.394f,.80f,trim,Stone);
                    Bar(x,w+.227f,level+.781f,.066f,.779f,.068f,graphiteRail,Metal);
                    for(int picket=-4;picket<=4;picket++){
                        if(j%4==0&&picket>-3&&picket<3)continue;
                        Bar(x+picket*w*.116f,.035f,level+.385f,.721f,.778f,.042f,graphiteRail,Metal);
                    }
                    if(j%4==0)Bar(x,w*.51f,level+.395f,.642f,.766f,.05f,insert,Metal);
                }
                if(doorway){
                    // Fixed, legible recessed door, not a fictional enterable home.
                    Bar(x,1.73f,y+1.201f,2.38f,.085f,.171f,0x65655b,Stone);
                    Bar(x,1.45f,y+1.137f,2.18f,.186f,.106f,wood,Wood);
                    Panel(x-.58f,1.16f,y+1.22f,.817f,.244f,0x597475,Window,.47f);
                    Bar(x,1.934f,y+2.46f,.156f,.398f,.801f,graphiteRail,Metal);
                    Bar(x,1.243f,y+2.365f,.043f,.494f,.115f,0xe3bc7f,0,1.39f);
                    Bar(x,1.92f,y+.088f,.131f,.126f,.285f,0x8b8b81,Stone);
                    Bar(x-.719f,.048f,y+1.48f,.78f,.223f,.041f,graphiteRail,Metal);
                }
            }
        }
        if(Touches(lot.center,-1,ring)){
            V p=lot.center;
            b.Box(p.x,top+.285f,p.y,3.54f,.56f,1.40f,0x6f7776,Metal);
            b.Box(p.x,top+.631f,p.y,3.69f,.14f,1.54f,0x506365,Roof);
            foreach(float x in new[]{-.98f,1.04f}){
                b.Rod(P(p+V.right*x,top+.50f),P(p+V.right*x,top+.98f),.138f,graphiteRail,0,9);
            }
        }
        b.Finish("Slunečná • obytná terasa "+id);
    }

    void SlunecnaPlanting(){
        if(!slunecnaBlock)return;
        // Narrow drifts on the uphill grass between corresponding surveyed
        // paths and balconies. No scatter or obstacles on the pedestrian surface.
        var b=new Forms();
        var beds=new (V p,float x,float z)[]{
            (new(675,1007),3.7f,2.4f),(new(683.5f,1007.1f),4.8f,1.9f),
            (new(712.9f,1007.8f),4.1f,2.3f),(new(759,1007),5.2f,2.7f),
            (new(769.1f,1010.2f),3.7f,2.2f)
        };
        for(int bank=0;bank<beds.Length;bank++){
            var (p,w,d)=beds[bank];
            for(int j=0;j<70;j++){
                float angle=j*2.399963f,r=Sqrt((j+.5f)/70f);
                V q=p+new V(w*r*Cos(angle),d*r*Sin(angle));
                if(Surface(q)!=27||Surface(q+new V(.61f,.39f))!=27||Surface(q-new V(.61f,.39f))!=27||
                   Surface(q+new V(.53f,-.41f))!=27||Surface(q-new V(.53f,-.41f))!=27||Solid(q,.52f))continue;
                for(int k=0;k<8;k++){
                    float a=angle+k*2.046f;
                    V n=new V(Cos(a),Sin(a)),baseAt=q+n*(.034f+.027f*(k%4));
                    float h=.173f+.053f*((3*j+7*k+bank)%7);
                    V u=Right(n)*(.026f+.009f*(k%4));
                    V mid=baseAt+n*h*.22f;
                    b.Facet(P(baseAt-u,.10f),P(baseAt+u,.10f),P(mid+u*.53f,.09f+h*.62f),
                       P(mid-u*.41f,.09f+h*.62f),k%3==0?0x7d7a47:0x59663f);
                    b.Triangle(P(mid-u*.41f,.09f+h*.62f),P(mid+u*.53f,.09f+h*.62f),
                       P(mid+n*h*.43f,h+.065f),k%7==0?0xa38d4b:0x798657,Leaf);
                }
            }
        }
        b.Drape(Grade);b.Finish("Slunečná • traviny nad pěšinou",null,false,false);
    }

    static readonly V[] slunecnaFoot={
        new(641.4f,987.1f),new(651.0f,986.55f),new(662.9f,986.91f),
        new(678.9f,988.45f),new(694.2f,989.91f),new(701.7f,990.81f),
        new(712.8f,992.72f),new(724.1f,994.71f),new(740.5f,998.88f),
        new(757.68f,1003.32f),new(771.44f,1007.48f)
    };
    void SlunecnaWalkers(){
        if(!slunecnaBlock)return;
        SlunecnaPlanting();
        V[] route={new(662.9f,986.9f),new(680.4f,988.53f),new(694.2f,989.9f),
                   new(701.7f,990.8f),new(704.3f,997.4f),new(706.1f,1001.6f),
                   new(693.7f,1006.7f),new(673.1f,1015.3f),new(664.9f,992.5f),new(662.9f,986.9f)};
        float length=0;
        for(int i=1;i<route.Length;i++){
            float l=D(route[i],route[i-1]);length+=l;int steps=CeilToInt(l/.30f);
            for(int j=0;j<=steps;j++){
                V p=V.Lerp(route[i-1],route[i],(float)j/steps);
                if(Solid(p,.42f)||Surface(p)!=54)return;
            }
        }
        for(int i=0;i<3;i++){
            var passer=new Agent{travel=length*(i+.22f)/3,route=route,length=length,person=true,rate=1.12f+.066f*i};
            passer.Place();crowd.Add(passer);
        }
    }
}
