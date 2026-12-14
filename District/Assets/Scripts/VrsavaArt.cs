using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

sealed partial class Forms {
    // Keep the hill shading continuous across 4 m terrain tessellation
    // and 64 m frustum-culling cells, including triangulated road margins.
    public void TrailFacet(Vector3 a,Vector3 b,Vector3 c,int material,System.Func<V,int> tint){
        Triangle(a,b,c,0xffffff,material);
        colors[^3]=Ink(tint(new V(a.x,a.z)));
        colors[^2]=Ink(tint(new V(b.x,b.z)));
        colors[^1]=Ink(tint(new V(c.x,c.z)));
    }
}

public partial class District {
    static int TrailBlend(int a,int b,float t){
        t=Clamp01(t);
        int Mix(int k)=>RoundToInt(Lerp((a>>k)&255,(b>>k)&255,t));
        return Mix(16)<<16|Mix(8)<<8|Mix(0);
    }
    static float Grain(V p,float size)=>.5f+.31f*Sin((p.x+.78f*p.y)*size)*Cos((p.y-p.x*.32f)*size*.8f)
        +.15f*Sin(p.x*size*.61f-p.y*size*1.83f);
    static int TrailTint(int k,V p){
        float large=Grain(p,.11f),small=Grain(p,.74f);
        return k switch{
            1=>TrailBlend(0x4c493b,0x626046,.65f*large+.35f*small), // leaf duff, damp pockets
            2=>TrailBlend(0x66573e,0x887557,.57f*large+.43f*small), // compacted ground, never asphalt
            3=>TrailBlend(0x697341,0x76814d,.70f*large+.30f*small),
            4=>TrailBlend(0xaba091,0xc3b9a2,large),
            5=>TrailBlend(0x64645b,0x79796d,large),
            6=>TrailBlend(0x494850,0x56545a,large),
            7=>TrailBlend(0x395756,0x58777a,large),
            _=>0x777152
        };
    }
    // Keep distinct from Tržnice (21,22) and the department store (24).
    const int TrailDuff=26,TrailLitter=27;
    static int TrailMaterial(int k)=>k switch{1=>TrailLitter,2=>TrailDuff,3=>Grass,4=>Stone,5=>Road,6=>Road,7=>0,_=>0};

    void BuildVrsavaTrail(){
        if(vrsava==null)return;
        LoadWoodlandFlora();
        var rng=Random.state;
        try{
            Random.InitState(991716);
            foreach(var tile in vrsava.tiles){
                tile.art=new GameObject($"Vršava / {tile.x} {tile.z}").transform;
                var floor=new Forms();
                for(int k=0;k<tile.ground.Length;k++){
                    int kind=k;
                    var m=tile.ground[k];
                    int Tint(V p)=>TrailTint(kind,p);
                    for(int i=0;i<m.Length;i+=3)
                        floor.TrailFacet(Ground(m[i]),Ground(m[i+1]),Ground(m[i+2]),TrailMaterial(k),Tint);
                }
                if(floor.VertexCount>0)floor.Finish("Terén • DMR 5G",tile.art,false,false);
                var houses=new Forms();
                foreach(var home in tile.homes)TrailBuilding(home,houses);
                if(houses.VertexCount>0)houses.Finish("Obrysy • veřejná kulisa",tile.art);
                var grove=new Forms();
                foreach(var t in tile.trees){
                    TrailCrown(t,grove,false);
                    if(t.hit){
                        trees.Add(new(t.p.x,t.height/6.8f,t.p.y));
                        if(OnVrsavaTrail(t.p))RoundBase(t.p,.132f+t.height*.0125f);
                    }
                }
                if(grove.VertexCount>0)tile.far=grove.Finish("Porost • siluety",tile.art,false,false);
            }
            TrailFurniture();
        }finally{Random.state=rng;}
    }
    void TrailBuilding(TrailHouse h,Forms g){
        V a=h.ring[^1],root=V.zero;
        float low=1000,high=-1000;
        bool accessible=false;
        foreach(V pt in h.ring){
            float ground=Grade(pt.x,pt.y);
            low=Min(low,ground);high=Max(high,ground);root+=pt;
            if(OnVrsavaTrail(pt))accessible=true;
        }
        if(accessible)parcels.Add(h.ring);
        root/=h.ring.Length;
        float top=Max(h.top,high+2.55f);
        float tw=Sin(h.id%1000)*.5f+.5f;
        int palette=h.kind==0?TrailBlend(0xa6aca1,0xc5c2af,tw):TrailBlend(0xac927b,0xd1c2a8,tw);
        int roofTint=h.kind==1?TrailBlend(0x66544c,0x80503f,tw):0x74756e;
        foreach(V end in h.ring){
            V d=end-a;
            float length=d.magnitude;
            if(length<.012f){a=end;continue;}
            V axis=d/length,n=-Right(axis);
            g.Elevation(P(a,low-.46f),P(end,low-.46f),top-low+.46f,palette,Stone);
            g.Elevation(P(a+.048f*n,top-.24f),P(end+.048f*n,top-.24f),.24f,0xb2ad9b,Stone);
            int cols=Min(22,Max(1,RoundToInt(length/(h.kind==0?3.7f:4.7f))));
            float bay=length/cols,drop=(top-high-.36f)/h.levels;
            if(length>2.65f&&drop>.82f){
                for(int layer=0;layer<h.levels;layer++){
                    float y=top-.29f-drop*(layer+.82f);
                    for(int k=0;k<cols;k++){
                        V c=a+axis*bay*(k+.5f)+n*.06f;
                        float w=Min(bay*.29f,.92f);
                        g.Elevation(P(c-axis*w,y),P(c+axis*w,y),drop*.56f,0x4c6066,Window);
                    }
                }
            }
            a=end;
        }
        if(h.kind==1&&h.ring.Length<=8){
            // A distinct pitched silhouette only on small detached homes.
            // A clipped historic ring or tall panel block remains the measured shell.
            bool convex=true;
            for(int k=0;k<h.ring.Length;k++){
                V p=h.ring[k],u=h.ring[(k+1)%h.ring.Length]-p,q=h.ring[(k+2)%h.ring.Length]-p;
                if(u.x*q.y-u.y*q.x>.024f)convex=false;
            }
            if(convex){
                foreach(var p in h.ring){g.Triangle(P(a,top-.035f),P(p,top-.035f),P(root,top+1.35f),roofTint,Roof);a=p;}
                return;
            }
        }
        for(int i=0;i<h.facets.Length;i+=3)
            g.Triangle(P(h.facets[i],top),P(h.facets[i+1],top),P(h.facets[i+2],top),roofTint,Roof);
    }

    static V TrailShift(V p,float d,float degrees)=>p+d*F(degrees);
    void TrailCrown(TrailTree t,Forms g,bool detail){
        V p=t.p;
        float h=t.height,b=Grade(p.x,p.y)+.08f;
        Vector3 Pos(V q,float lift)=>new(q.x,b+lift,q.y);
        // Dark ash branches, chalk-grey fork and an occasional larch silhouette.
        // Texture is color and geometry, not imagegen foliage or a photo plane.
        float lean=t.kind==2?.025f:.098f;
        V bend=TrailShift(p,h*lean,t.seed*862f);
        int bark=t.kind==0?0x72695a:t.kind==1?0x52483d:0x5d493b;
        int crown=t.kind==0?TrailBlend(0x354c36,0x717e49,t.seed):
            t.kind==1?TrailBlend(0x5a5f39,0x948447,t.seed):TrailBlend(0x2d483b,0x486454,t.seed);
        float radius=h*(t.hit?.143f:t.kind==1?.205f:.165f);
        float stem=.12f+h*.014f;
        if(detail&&t.hit&&t.kind!=2&&t.seed<.56f){
            for(int j=0;j<3;j++){
                V direction=F(t.seed*169f+j*133f);
                V q=p+direction*Min(1.45f,.79f+.049f*h);
                if(TrailInk(q) is not (27 or 50))continue;
                V kink=V.Lerp(p,q,.52f)+Right(direction)*.11f;
                g.Rod(Ground(p,.17f),Ground(kink,.165f),stem*.44f,0x645443,0,5,.64f);
                g.Rod(Ground(kink,.165f),Ground(q,.11f),stem*.27f,0x71614a,0,5,.25f);
            }
        }
        g.Rod(Pos(p,0),Pos(detail?V.Lerp(p,bend,.36f):bend,h*(detail?.47f:.73f)),stem,bark,0,detail?7:4,detail?.61f:.28f);
        if(t.kind==2){
            for(int i=0;i<(detail?4:2);i++){
                float h0=h*Lerp(.30f,.82f,i/(detail?3f:1f)),h1=h*.98f;
                V q=V.Lerp(p,bend,h0/h);
                g.Rod(Pos(q,h0),Pos(bend,h1),radius*(detail?Lerp(1.0f,.59f,i/3f):Lerp(1.13f,.64f,i)),
                    TrailBlend(crown,0x94a16a,.115f*i),0,detail?7:5,.083f);
            }
            return;
        }
        if(!detail){
            g.Orb(bend.x,b+h*.79f,bend.y,radius,h*.236f,radius*.91f,crown,Leaf,0,6,3,.22f);
            return;
        }
        var joint=Pos(V.Lerp(p,bend,.36f),h*.47f);
        g.Rod(joint,Pos(bend,h*.91f),stem*.56f,bark,0,6,.24f);
        for(int layer=0;layer<4;layer++){
            float s=t.seed*628+137f*layer;
            float spread=(layer==3?.35f:.76f+.17f*Sin(s))*radius;
            V limb=TrailShift(bend,spread,s);
            float y=h*(layer==3?.855f:.636f+layer*.070f);
            int color=TrailBlend(crown,layer%2==0?0xa9a365:0x556740,.10f+.058f*layer);
            g.Rod(joint,Pos(limb,y),stem*(.52f-.065f*layer),bark,0,5,.27f);
            g.Orb(limb.x,b+y,limb.y,radius*(.64f+.095f*Sin(s)),h*.148f,radius*.57f,color,Leaf,0,9,6,.22f);
            if(layer<3){
                V fork=TrailShift(limb,radius*(.26f+.18f*t.seed),s+29);
                g.Rod(Pos(limb,y-.16f*h),Pos(fork,y-.064f*h),.24f*stem,bark,0,5,.31f);
                g.Orb(fork.x,b+y-.067f*h,fork.y,radius*.35f,h*.079f,radius*.33f,
                    TrailBlend(color,0x727748,.22f),Leaf,0,8,4,.25f);
            }
        }
    }

    V trailLodLast=new(float.MinValue,0);
    void VrsavaLod(){
        var v=vrsava;
        if(v==null)return;
        UpdateFloraLods();
        if(D(trailLodLast,Target)<7.5f)return;
        trailLodLast=Target;
        var rng=Random.state;
        try{
            foreach(var tile in v.tiles){
                if(tile.far==null)continue;
                float d=D(tile.Centre,Target);
                if(tile.near==null&&d<68){
                    // Local fine silhouettes only. They are never all built
                    // at once; leave a bit of hysteresis before retiring.
                    var g=new Forms();
                    Random.InitState(6179+31*tile.x+521*tile.z);
                    var study=MountFloraNear(tile);
                    // The discarded original still advances the legacy RNG
                    // exactly once. Neighbouring crowns and verge details
                    // must not change when substituting a single renderer.
                    foreach(var t in tile.trees)
                        TrailCrown(t,study!=null&&t.p.Equals(study.stock.p)?new Forms():g,true);
                    TrailVerges(tile,g);
                    tile.near=g.Finish("Porost • kmeny a podrost",tile.art,false,true);
                    tile.far.gameObject.SetActive(false);
                }else if(tile.near!=null&&d>94){
                    // Destroy the uploaded runtime mesh with its renderer;
                    // a long out-and-back must not keep retired close LODs.
                    var filter=tile.near.GetComponent<MeshFilter>();
                    if(filter&&filter.sharedMesh)UnityEngine.Object.Destroy(filter.sharedMesh);
                    RetireFlora(FloraCell(tile));
                    UnityEngine.Object.Destroy(tile.near.gameObject);
                    tile.near=null;tile.far.gameObject.SetActive(true);
                }
            }
        }finally{Random.state=rng;}
    }
    void TrailVerges(TrailTile tile,Forms g){
        if(tile.x<1920)return;
        // Actual trail-edge transects, rather than uniform grass scattered
        // over the path. Blank patches, small ferns and patches of crumbled
        // litter use the same material semantics as the trail mesh.
        bool Local(V p)=>p.x>=tile.x&&p.x<tile.x+TrailCell&&p.y>=tile.z&&p.y<tile.z+TrailCell;
        void Frond(V p,float size,int ink){
            for(int j=0;j<7;j++){
                V a=F(j*137f+R(-31,31)),n=Right(a);
                float r=size*R(.38f,.76f);
                Vector3 stem=Ground(p,.14f);
                Vector3 bend=Ground(p+a*r*.45f,.13f+size*R(.48f,.78f));
                V side=.11f*size*n;
                Vector3 tip=Ground(p+a*r,.131f+size*R(.34f,.52f));
                Vector3 l=bend+P(side),h=bend-P(side);
                g.Triangle(stem,l,bend,ink,Leaf);
                g.Triangle(stem,bend,h,ink,Leaf);
                g.Triangle(l,tip,bend,ink,Leaf);
                g.Triangle(bend,tip,h,ink,Leaf);
            }
        }
        foreach(var leg in vrsava.legs){
            if(leg.id!=178943506&&leg.id!=58723862&&leg.id!=111734652)continue;
            if(leg.bounds.xMax<tile.x||leg.bounds.xMin>tile.x+TrailCell||
               leg.bounds.yMax<tile.z||leg.bounds.yMin>tile.z+TrailCell)continue;
            float half=leg.id==111734652?1.55f:.66f;
            for(int j=1;j<leg.keys.Length;j++){
                V a=leg.keys[j-1],b=leg.keys[j],d=(b-a).normalized;
                float length=D(a,b);
                for(float x=1.3f;x<length;x+=2.55f)
                for(int side=-1;side<=1;side+=2){
                    V p=a+d*x+side*Right(d)*(half+R(.31f,1.35f));
                    if(!Local(p)||TrailInk(p) is not (27 or 50))continue;
                    float patch=Grain(p,.26f);
                    if(patch>.38f)
                        Frond(p,R(.20f,.57f),TrailBlend(0x687855,0xa4a05e,patch));
                    for(int k=0;k<6;k++){
                        V q=p+Random.insideUnitCircle*.8f,n=F(R(0,360));
                        if(!Local(q)||TrailInk(q) is not (27 or 36 or 50))continue;
                        float length0=R(.042f,.143f);
                        V l=n*length0*.51f,r=Right(n)*length0*.28f;
                        g.Triangle(Ground(q-r,.122f),Ground(q+l,.138f),Ground(q+r,.122f),
                            TrailBlend(0x796247,0xa69466,R(0,1)),TrailDuff);
                    }
                }
            }
        }
    }
    void TrailFurniture(){
        // Original in-game orientation boards, no real trail insignia,
        // fake roadblocks, logos or exact duplicate of public artworks.
        // Stock lettering runs parallel to the usual gameplay approach.
        var art=new Forms();
        var checkpoints=new[]{
            (new V(912.715f,1040.575f),"CENTRÁLNÍ PARK"),
            (new V(1985.078f,1476.948f),"PĚŠÍ TRASA · VRŠAVA"),
            (new V(2599.7f,1260.4f),"HORNÍ VRŠAVA IV"),
        };
        foreach(var (where,title) in checkpoints){
            V p=where;
            // Shift into the measured verge, never through an obstacle or
            // under a public vehicle path. Fallback is no sign, not an as-if.
            if(Abs(TrailEdge(p))>10||TrailEdge(p)>5.0f||TrailInk(p)==137||Solid(p,.36f))continue;
            float y=Grade(p.x,p.y);
            art.Box(p.x,y+.616f,p.y,.118f,1.27f,.119f,0x524e3e,Wood);
            art.Box(p.x,y+1.44f,p.y,2.01f,.445f,.102f,0x4a5344,Wood);
            art.Box(p.x,y+1.655f,p.y,2.04f,.074f,.136f,0x818266,Wood);
            Letter(title,p.x,y+1.451f,p.y-.059f,.114f);
            RoundBase(p,.108f);
        }
        if(art.VertexCount>0)art.Finish("Jižní Svahy • orientace stezky");
    }
}
