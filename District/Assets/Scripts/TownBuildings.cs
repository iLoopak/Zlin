using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

sealed partial class Forms {
    // One front-facing panel, no hidden back or sides on windows and trim.
    public void Elevation(Vector3 a,Vector3 b,float h,int finish,int kind,float light=0){
        Face(a,b,b+h*Vector3.up,a+h*Vector3.up,finish,kind,light);
    }
}

public partial class District {
    static readonly int[] renderColours={0xd8be9f,0xe8dfce,0xbd8668,0xd8c19a,0xe6d6aa,0xb19278,0xb4bfbd,0xccc6bc};
    void TownParcel(int id,float top,int levels,V[] ring,V[] triangles){
        if(id==38303995){TravnikGarage(top,ring,triangles);return;}
        if(id==70679826){PrintShop();return;}
        if(id is 1220000549 or 1220000550 or 1220000556 or 1220000557)return; // Open transit shelters, see TransitStops.cs
        parcels.Add(ring);
        Rect lot=ParcelBounds(parcels.Count-1);
        var b=new Forms();
        float floor=1000,high=-1000;
        foreach(V point in ring){
            float g=Grade(point.x,point.y);
            floor=Min(floor,g);high=Max(high,g);
        }
        // Low DMP outliers on narrow buildings and sloped parcels must not
        // leave a roof under the uphill pavement.
        top=Max(top,high+2.55f);
        var tenant=DressTenant(id,top,ring,b);
        // Keep the procedural random stream and registration identical. For a
        // replacement shell only its uploaded geometry changes.
        Forms wholeShop=tenant!=null&&id==Orchard?b:null;
        if(wholeShop!=null)b=new Forms();
        float rise=top-floor;
        bool hall=id==33903889,castle=id==33891034,church=id==36987654;
        // ARCHITECTURE:BEGIN kc-parcel
        bool congress=id==40671845,cinema=id==44744902,theatre=id==33893999;
        // ARCHITECTURE:END kc-parcel
        bool modern=cinema||theatre||congress;
        bool panel=levels>=6 && lot.width>12 && lot.height>12;
        bool tile=!modern&&!panel&&levels>1&&(church||castle||hall||id%3!=0);
        int face=hall?0xb85b43:castle?0xede4c4:church?0xf1dfb6:modern?0x90a7ad:panel?0xc7ccc1:renderColours[id%renderColours.Length];
        int trim=hall?0xddba8d:modern?0x445464:panel?0x778783:0xeee1c8;
        int covering=tile?(id%2==0?0x99533c:0xa05d40):modern?0x8c949d:0x686b67;
        float parapet=tile?.78f:.18f;
        bool villa=id==55971402&&InstallBataVilla(lot);
        if(!villa)Obstacle(lot.center.x,lot.center.y,lot.width,lot.height,rise+(church?24:hall||theatre?8:1));
        for(int i=0;i<triangles.Length;i+=3)
            b.Triangle(P(triangles[i],top),P(triangles[i+1],top),P(triangles[i+2],top),covering,Roof);
        V start=ring[^1];
        foreach(V end in ring){
            float l=D(start,end);
            if(l<.015f){start=end;continue;}
            V axis=(end-start)/l,normal=-Right(axis);
            bool shopWall=tenant!=null&&wholeShop==null&&start==ring[tenant.edge];
            void Slice(float offset,float wide,float y,float height,float lift,int color,int kind=0,float glow=0){
                if(shopWall&&y<tenant.cut){
                    height-=tenant.cut-y;
                    if(height<=.001f)return;
                    y=tenant.cut;
                }
                V a=start+offset*axis+lift*normal;
                b.Elevation(P(a,y),P(a+wide*axis,y),height,color,kind,glow);
            }
            Slice(0,l,floor-1.6f,rise+1.6f,0,face,hall?Brick:Stone);
            Slice(0,l,top-.24f,.24f,.018f,trim,Stone);
            if(tile && l>2){
                V n=normal*Min(1.46f,l*.14f);
                var a=P(start,top-.016f);var e=P(end,top-.016f);
                var p=P(start-n,top+parapet);var q=P(end-n,top+parapet);
                b.Triangle(a,e,q,covering,Roof);b.Triangle(q,p,a,covering,Roof);
                b.Triangle(P(start-n,top),p,q,covering,Roof);
                b.Triangle(q,P(end-n,top),P(start-n,top),covering,Roof);
            }
            if(l>2.32f){
                int windows=Max(1,RoundToInt(l/(modern?3.68f:hall?2.77f:panel?4.18f:3.34f)));
                float bay=l/windows,storey=(rise-.24f)/levels;
                for(int j=0;j<windows;j++){
                    V mid=start+axis*bay*(j+.5f);
                    float g=Grade(mid.x,mid.y);
                    // Window rows and lit details are authored, not in the survey.
                    for(int k=0;k<levels;k++){
                        float y=top-.29f-storey*(k+1);
                        bool shop=k==levels-1&&levels>=2&&!castle&&!church&&!panel;
                        float bottom=Max(g+(shop?.17f:.65f),y+storey*(modern?.08f:shop?.055f:.24f));
                        float h=y+storey*(modern?.97f:.81f)-bottom;
                        if(h<.41f)continue;
                        float w=bay*(modern?.934f:shop?.86f:panel?.69f:.55f);
                        float left=bay*(j+.5f)-w/2;
                        bool warm=Random.value<(shop?.62f:.15f);
                        int pane=warm?0xffbe7c:modern?0x4c6a79:0x384759;
                        Slice(left,w,bottom,h,.046f,pane,Window,warm?R(.28f,.68f):.018f);
                        Slice(left+w*.49f,.077f,bottom,h,.073f,trim);
                        Slice(left-.07f,w+.14f,bottom-.116f,.116f,.072f,trim,Stone);
                        if(panel||hall||castle||shop)
                            Slice(left,w,bottom+h*.72f,.09f,.074f,trim);
                        if(shop){
                            Slice(left,w,bottom+h+.04f,.31f,.1f,id%2==0?0x9d3e2e:0x226361,Metal);
                            if(!villa&&warm&&j%3==0)Dab(mid+normal*.6f,4.07f,1,.48f);
                        }
                    }
                    if(id==46350320&&j%3!=0&&l>9&&bay>=2.6f){
                        // Shallow, repeating loggias on the curved façade of I. segment.
                        for(int k=1;k<levels;k++){
                            float y=top-.29f-storey*k;
                            if(y<g+1.9f)continue;
                            float turn=-Atan2(axis.y,axis.x)*Rad2Deg;
                            V sill=mid+.4f*normal;
                            b.Box(sill.x,y,sill.y,bay-.12f,.15f,.84f,0xe5e2d4,Stone,0,turn);
                            Slice(bay*j+.09f,bay-.18f,y+.06f,.81f,.81f,j%4==1?0xb98268:0xc9d1c7,Stone);
                        }
                    }
                    if(modern||panel)Slice(j*bay,.155f,floor,rise,.083f,trim,Metal);
                    if(tile && j==1 && l>8){
                        V u=mid-normal*1.52f;
                        b.Box(u.x,top+.74f,u.y,.76f,1.56f,.59f,0x956858,Brick);
                        b.Box(u.x,top+1.53f,u.y,.88f,.11f,.68f,0x65443e,Roof);
                    }
                }
            }
            start=end;
        }
        // Preserve the procedural window RNG sequence for the next streets.
        if(villa)return;
        // ARCHITECTURE:BEGIN zamek-shell-parcel
        if(castle&&InstallCastleShell(ring,top,floor))return;
        // ARCHITECTURE:END zamek-shell-parcel
        if(sportovni!=null&&id==SportovniShellId)return;
        // ARCHITECTURE:BEGIN u13-install
        if(id==40671400&&InstallUniversity(ring,top,floor))return;
        // ARCHITECTURE:END u13-install
        if(hall){
            b.Box(715,top+1.66f,208,6.8f,3.35f,6.52f,0xa95742,Brick,0,23);
            b.Box(715,top+4.32f,208,7.3f,2.1f,7,0x6a4840,Roof,0,23,.54f);
            V faceAt=new V(715,208)+F(113)*3.42f;
            b.Rod(P(faceAt,top+1.68f),P(faceAt+F(113)*.18f,top+1.68f),1.25f,0xf2e5c4,.08f,20);
            var centre=P(faceAt+F(113)*.22f,top+1.68f);
            b.Rod(centre,centre+Vector3.up*.89f,.065f,iron);
            b.Rod(centre,P(faceAt+F(113)*.22f+F(23)*.62f,top+1.91f),.078f,iron);
        }else if(church){
            b.Box(783.5f,top+4,-15.7f,6.39f,8,6.4f,0xf0dfbb,Stone,0,23);
            b.Box(783.5f,top+9.87f,-15.7f,7.41f,4,7.41f,0x4c625f,Roof,0,23,.49f);
            b.Rod(new(783.5f,top+11.7f,-15.7f),new(783.5f,43.35f,-15.7f),2,0x596c66,0,8,.021f);
        // ARCHITECTURE:BEGIN kc-install
        }else if(congress){
            if(Forms.InstallCongress(ring,triangles,top,floor,Grade))return;
            V middle=new(446,-100),d=F(-43),n=Right(d);
            for(int j=-13;j<=13;j++){
                V a=middle+2.16f*j*d;
                float r=Sqrt(1-j*j/196f);
                var ridge=P(a,top+4.63f*r+.11f);
                foreach(int s in new[]{-1,1})
                    b.Rod(ridge,P(a+n*(r*s*16.3f),top+.1f),.203f,0xf0ead8,0,7);
                if(j<13)b.Rod(ridge,P(a+2.16f*d,top+4.63f*Sqrt(1-(j+1)*(j+1)/196f)+.11f),.27f,0xdad7d0);
            }
        // ARCHITECTURE:END kc-install
        }else if(theatre){
            b.Box(895.5f,top+4.89f,-26.1f,17.4f,10,19.1f,0x9d9b8e,Stone,0,23);
        }else if(cinema){
            b.Box(859,top+1.86f,128.2f,26,3.91f,13,0x655f60,Metal,0,23);
        }else if(castle){
            // OSM 33899660: recess suggested by the parapet and dark centre.
            b.Box(474.8f,top+.06f,202.3f,12.41f,.12f,17.1f,0x423e38,Roof,0,-10.7f);
            for(int i=-1;i<=1;i+=2){
                V c=new V(474.8f,202.3f)+F(79.3f)*(6.1f*i);
                b.Box(c.x,top+.77f,c.y,1.21f,1.54f,17.12f,0x9a4f3e,Roof,0,-10.7f,.28f);
            }
        }else if(!tile&&levels>=3&&Touches(lot.center,-1,ring)){
            V p=lot.center;
            b.Box(p.x,top+.42f,p.y,2.7f,.84f,1.72f,0x9d9c96,Metal);
            b.Box(p.x,top+.88f,p.y,2.44f,.13f,1.51f,0x2d3e44,Metal);
        }
        // The intact south shells span the Slunečná terrain cut. Discard
        // only the clipped drawing, preserving registration and window RNG.
        if(svahySouth&&System.Array.IndexOf(southHouseIds,id)>=0)return;
        (wholeShop??b).Finish("Zlín / město / "+id);
    }
}
