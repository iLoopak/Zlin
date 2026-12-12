using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // Independent venue states. Only the player uses this staircase; the
    // city and house parcels still live on their original ground plane.
    const float MallStairX=11.26f,MallStairHalf=1.38f,MallStairLow=4.46f,MallStairHigh=12.92f,MallRise=4.22f;
    const int MallTreads=24;
    static readonly Rect MallVoid=new(-5.4f,4.38f,10.8f,5.13f);
    static readonly Rect MallShaft=new(MallStairX-MallStairHalf,MallStairLow,2*MallStairHalf,MallStairHigh-MallStairLow);
    static readonly V[] MallUpperEdge={new(-16.02f,1.08f),new(16.02f,1.08f),new(16.02f,15.14f),new(-16.02f,15.14f)};
    static readonly V MallViewPoint=new(-1.95f,10.43f);
    sealed class DepartmentSpace {
        public readonly LandmarkRoom shell;
        public readonly TowerDeck mezzanine=new(MallUpperEdge);
        public Transform upper;
        public int layer; // ground, stairs, mezzanine
        public DepartmentSpace(LandmarkRoom s){shell=s;}
    }
    DepartmentSpace department;
    bool DepartmentRaised=>department!=null&&department.layer!=0&&!driving;
    bool AtDepartmentView=>DepartmentRaised&&department.layer==2&&D(department.shell.Local(foot),MallViewPoint)<1.07f;
    static bool StairLine(V q,float margin=.32f)=>Abs(q.x-MallStairX)<MallStairHalf-margin;

    bool DepartmentWalk(V p,out bool access){
        access=false;
        if(department==null||driving||below)return false;
        var s=department.shell;int layer=department.layer;
        if(layer==0&&!s.Access(foot))return false;
        V q=s.Local(p),old=s.Local(foot);
        if(layer==1){
            access=StairLine(q)&&q.y>=MallStairLow-.09f&&q.y<=MallStairHigh+.09f;
            return true;
        }
        bool near=Abs(q.x-MallStairX)<MallStairHalf+.32f;
        if(layer==2){
            // Choose the stair entrance at this end only. Approach from
            // either side of the glass well still hits a guardrail.
            if(near&&q.y<MallStairHigh+.32f&&q.y>MallStairHigh-.30f){
                access=StairLine(q)&&old.y>=MallStairHigh-.02f;return true;
            }
            access=department.mezzanine.Walk(q,.32f);return true;
        }
        if(near&&q.y>MallStairLow-.31f&&q.y<MallStairHigh+.32f){
            access=StairLine(q)&&old.y<=MallStairLow+.024f&&q.y<MallStairLow+.12f;
            return true;
        }
        return false;
    }
    void DepartmentStep(){
        if(department==null||driving||below)return;
        V q=department.shell.Local(foot);
        if(department.layer==1){
            if(q.y>=MallStairHigh)department.layer=2;
            else if(q.y<=MallStairLow)department.layer=0;
        }else if(StairLine(q)&&q.y>MallStairLow&&q.y<MallStairHigh)department.layer=1;
    }
    float DepartmentHeight(V p){
        float rise=department.layer==2?MallRise:Clamp01((department.shell.Local(p).y-MallStairLow)/(MallStairHigh-MallStairLow))*MallRise;
        return department.shell.deck+rise+.008f;
    }
    // Mission retry uses a real respawn and can occur during a delivery
    // detour. Its camera snap must not leave the detached floor active.
    void DepartmentReanchor(){
        if(department==null||department.layer==0||department.shell.Access(foot))return;
        department.layer=0;
        if(towerCard==4)towerCard=0;
        DepartmentVisuals();
    }
    bool DepartmentUse(){
        if(!DepartmentRaised)return false;
        if(AtDepartmentView){towerCard=4;velocity=V.zero;}
        return true;
    }
    void DepartmentVisuals(){
        if(department==null)return;
        bool visible=DepartmentRaised&&(department.layer==2||department.shell.Local(foot).y>MallStairHigh-2.24f);
        if(department.upper.gameObject.activeSelf!=visible)department.upper.gameObject.SetActive(visible);
    }
    void BuildDepartment(LandmarkRoom s,Forms ground,Forms spots,Forms glasses){
        department=new DepartmentSpace(s);
        const int teal=0x45675f,oak=0x8c6b50,stone=0xc9c5b6,alloy=0x445759;
        float y=s.deck;
        void Pillar(float x,float z){
            ground.Box(x,y+1.79f,z,.47f,3.54f,.49f,stone,0,.24f);
            ground.Box(x,y+.208f,z,.515f,.397f,.534f,teal,Stone,.20f);
            RoomSolid(s,x,z,.521f,.54f);
        }
        foreach(float x in new[]{-7.5f,7.5f})foreach(float z in new[]{5.45f,10.25f})Pillar(x,z);
        ground.Box(0,y+.016f,7.40f,11.67f,.016f,5.45f,0x58766d,Stone,.14f);
        for(int i=-4;i<=4;i++){
            float x=i*1.14f;
            ground.Box(x,y+.032f,7.40f,.042f,.013f,5.38f,0xcdc0a3,0,.26f);
        }
        // A broad entrance court, with three different retail bays rather
        // than a run of repeated little stalls. All names are descriptions.
        bool reception=AddDepartmentReception(ground,spots,y);
        if(!reception){
            Counter(ground,-9.6f,y,7.72f,4.10f,1.42f,teal);
            for(int i=-2;i<=2;i++){
                float x=-9.58f+i*.67f;
                ground.Box(x,y+1.028f,7.58f,.574f,.116f,.474f,i%2==0?0xd4c4a4:0xad8460,0,.32f);
                ground.Box(x,y+1.143f,7.58f,.354f,.116f,.34f,0xab9b82,0,.23f);
            }
        }
        RoomSolid(s,-9.6f,7.72f,4.20f,1.49f);
        Counter(ground,-4.28f,y,12.68f,6.52f,1.18f,oak);
        RoomSolid(s,-4.28f,12.68f,6.57f,1.24f);
        Counter(ground,5.04f,y,12.72f,5.07f,1.61f,0x715048);
        RoomSolid(s,5.04f,12.72f,5.16f,1.67f);
        float[] bays={-12.18f,-4.25f,5.23f};
        for(int j=0;j<bays.Length;j++){
            float x=bays[j];
            ground.Box(x,y+1.54f,14.73f,5.7f,3.06f,.417f,j==0?teal:j==1?oak:0x715048,Wood,.26f);
            ground.Box(x,y+2.525f,14.48f,4.66f,.270f,.129f,alloy,0,.23f);
            RoomLetter(s,x,y+2.514f,14.371f,j==0?"INFORMACE":j==1?"DOMÁCNOST":"KNIHY A DÁRKY",.255f);
            for(int i=0;i<8;i++){
                float u=x+(i-3.5f)*.61f;
                ground.Box(u,y+.64f,14.362f,.463f,1.23f,.391f,i%3==0?0xcb9b72:0x87938b,Wood,.24f);
                ground.Box(u,y+1.27f,14.361f,.486f,.086f,.45f,stone,Wood,.28f);
            }
            RoomSolid(s,x,14.53f,5.75f,.822f);
            spots.Spot(x,y+.02f,13.43f,6.73f,3.65f,0xffd19b,.22f);
        }
        DepartmentWindows(glasses,y);

        float run=(MallStairHigh-MallStairLow)/MallTreads;
        for(int i=0;i<MallTreads;i++){
            float top=MallRise*(i+.5f)/MallTreads,z=MallStairLow+(i+.5f)*run;
            ground.Box(MallStairX,y+top*.5f,z,2*MallStairHalf,top,run+.009f,0xaaa79a,Stone,.22f);
            ground.Box(MallStairX,y+top+.007f,z-run*.45f,2*MallStairHalf-.068f,.024f,.057f,i%6==0?0xc0ad83:0x777d77,Metal,.23f);
        }
        foreach(int sign in new[]{-1,1}){
            float x=MallStairX+sign*(MallStairHalf+.035f);
            for(int i=0;i<=6;i++){
                float u=i/6f,zz=Lerp(MallStairLow,MallStairHigh,u),yy=y+MallRise*u;
                ground.Rod(new(x,yy+.035f,zz),new(x,yy+.995f,zz),.048f,alloy,.25f,8);
            }
            ground.Rod(new(x,y+.996f,MallStairLow),new(x,y+MallRise+.996f,MallStairHigh),.047f,oak,.26f,9);
            ground.Rod(new(x,y+.372f,MallStairLow),new(x,y+MallRise+.372f,MallStairHigh),.026f,alloy,.22f,7);
        }
        RoomLetter(s,MallStairX,y+2.503f,MallStairLow-.048f,"GALERIE  /  2. PODLAŽÍ",.247f);
        DressDepartmentGround(ground,spots,y,reception);
        BuildDepartmentMezzanine(y+MallRise);
    }

    static void DepartmentWindows(Forms glazing,float y){
        foreach(float side in new[]{-1f,1f}){
            float a=side*4.25f,b=side*13.72f;
            float left=Min(a,b),right=Max(a,b);
            glazing.Facet(new(left,y+.66f,1.21f),new(left,y+2.931f,1.21f),
                new(right,y+2.931f,1.21f),new(right,y+.66f,1.21f),0xffffff);
        }
    }

    static void Counter(Forms b,float x,float y,float z,float w,float l,int pigment){
        b.Box(x,y+.445f,z,w,.876f,l,pigment,Wood,.26f);
        b.Box(x,y+.932f,z,w+.117f,.117f,l+.116f,0xcac0a6,Stone,.31f);
        b.Box(x,y+.148f,z-l*.5f-.031f,w-.19f,.12f,.127f,0x536060,Metal,.24f);
        for(int i=0;i<11;i++)b.Box(x+w*((i+.5f)/11-.5f),y+.51f,z-l*.5f-.021f,.043f,.72f,.047f,0x897964,Wood,.21f);
    }

    void BuildDepartmentMezzanine(float y){
        var s=department.shell;
        var parent=new GameObject("Obchodní dům · galerie a ochoz").transform;parent.SetParent(s.group,false);
        department.upper=parent;
        var upper=new Forms();var warm=new Forms();
        const int metal=0x405c5c,oak=0xac734c,stone=0xbeb9a3;
        float[] xs={-16.02f,MallVoid.xMin,MallVoid.xMax,MallShaft.xMin,MallShaft.xMax,16.02f};
        float[] zs={1.08f,MallVoid.yMin,MallStairLow,MallVoid.yMax,MallStairHigh,15.14f};
        for(int i=1;i<xs.Length;i++)for(int j=1;j<zs.Length;j++){
            V mid=new((xs[i]+xs[i-1])*.5f,(zs[j]+zs[j-1])*.5f);
            if(MallVoid.Contains(mid)||MallShaft.Contains(mid))continue;
            upper.Box(mid.x,y-.118f,mid.y,xs[i]-xs[i-1],.239f,zs[j]-zs[j-1],stone,Stone,.13f);
        }
        department.mezzanine.Block(MallVoid.center.x,MallVoid.center.y,MallVoid.width+.111f,MallVoid.height+.105f);
        department.mezzanine.Block(MallShaft.center.x,MallShaft.center.y,MallShaft.width+.09f,MallShaft.height);
        void Guard(float ax,float az,float bx,float bz){
            upper.Rod(new(ax,y+.976f,az),new(bx,y+.976f,bz),.046f,oak,.26f,8);
            upper.Rod(new(ax,y+.427f,az),new(bx,y+.427f,bz),.026f,metal,.21f,7);
            // Thin, continuous green edge highlights the cut at gameplay zoom.
            upper.Rod(new(ax,y+.124f,az),new(bx,y+.124f,bz),.034f,metal,.18f,6);
            int n=Max(1,CeilToInt(D(new V(ax,az),new V(bx,bz))/1.18f));
            for(int i=0;i<=n;i++){
                float t=i/(float)n,x=Lerp(ax,bx,t),z=Lerp(az,bz,t);
                upper.Rod(new(x,y+.023f,z),new(x,y+.971f,z),.044f,metal,.24f,8);
            }
        }
        Guard(MallVoid.xMin,MallVoid.yMin,MallVoid.xMax,MallVoid.yMin);
        Guard(MallVoid.xMin,MallVoid.yMax,MallVoid.xMax,MallVoid.yMax);
        Guard(MallVoid.xMin,MallVoid.yMin,MallVoid.xMin,MallVoid.yMax);
        Guard(MallVoid.xMax,MallVoid.yMin,MallVoid.xMax,MallVoid.yMax);
        Guard(MallShaft.xMin,MallShaft.yMin,MallShaft.xMax,MallShaft.yMin);
        Guard(MallShaft.xMin,MallShaft.yMin,MallShaft.xMin,MallShaft.yMax);
        Guard(MallShaft.xMax,MallShaft.yMin,MallShaft.xMax,MallShaft.yMax);
        Guard(-16.02f,1.08f,16.02f,1.08f);
        Guard(-16.02f,1.08f,-16.02f,15.14f);
        Guard(16.02f,1.08f,16.02f,15.14f);
        upper.Box(0,y+1.54f,15.14f,32.10f,3.08f,.18f,stone,0,.22f);

        void Mark(float x,float height,float z,string label,float size){
            var sign=Letter(label,x,height,z,size);sign.SetParent(parent,false);
        }
        // The gallery is a seating terrace and food counter overlooking the
        // lower retail court, rather than a copy of the ground store.
        Counter(upper,-10.97f,y,13.81f,5.86f,.99f,0x93664b);
        department.mezzanine.Block(-10.97f,13.81f,5.95f,1.12f);
        upper.Box(-11.0f,y+2.223f,14.94f,6.2f,.789f,.093f,0x5c6e69,0,.28f);
        Mark(-11,y+2.233f,14.887f,"BISTRO  /  GALERIE",.356f);
        // A shop on the opposite side of the opening can be reached from
        // the wider east landing without crossing the stairs or the atrium.
        Counter(upper,8.48f,y,2.26f,4.27f,.87f,0x4b7370);
        department.mezzanine.Block(8.48f,2.26f,4.42f,1.02f);
        upper.Box(8.48f,y+1.55f,1.875f,4.32f,2.38f,.152f,0x5e7d72,Wood,.25f);
        upper.Box(8.48f,y+2.69f,1.968f,4.30f,.462f,.071f,0x355652,Metal,.25f);
        var frontMark=Letter("PAPÍR  /  DESIGN",8.48f,y+2.69f,2.012f,.300f);
        frontMark.SetParent(parent,false);frontMark.localRotation=Quaternion.Euler(0,180,0);
        for(int i=0;i<8;i++){
            float x=8.48f+(i-3.5f)*.438f;
            upper.Box(x,y+1.061f,2.23f,.291f,.132f,.347f,i%3==0?0xcad3b7:i%3==1?0xc8ae89:0xaa8667,0,.24f);
            upper.Box(x,y+1.185f,2.206f,.207f,.091f,.246f,0xdfd5bd,0,.30f);
        }
        for(int i=0;i<4;i++){
            float x=-13.63f+i*2.35f,z=8.91f;
            upper.Rod(new(x,y+.031f,z),new(x,y+.899f,z),.107f,metal,.21f,8);
            upper.Rod(new(x,y+.902f,z),new(x,y+.986f,z),.631f,oak,.26f,15);
            upper.Box(x,y+.46f,z+.89f,.54f,.131f,.513f,0x6a6f60,Wood,.22f);
            upper.Box(x,y+.775f,z+1.128f,.549f,.503f,.105f,0x6a6f60,Wood,.23f);
            upper.Rod(new(x,y+.12f,z+.89f),new(x,y+.451f,z+.89f),.103f,metal,.23f,8);
            department.mezzanine.Block(x,z,1.3f,1.28f);
            department.mezzanine.Block(x,z+.894f,.59f,.59f);
            warm.Spot(x,y+.022f,z,2.67f,2.81f,0x38332b,.37f);
        }
        upper.Box(7.46f,y+1.46f,14.94f,3.64f,2.89f,.238f,metal,Metal,.18f);
        upper.Box(7.46f,y+2.759f,14.77f,4.65f,.465f,.133f,0x746e64,0,.26f);
        Mark(7.46f,y+2.77f,14.695f,"KANCELÁŘE  /  HOTEL  /  WELLNESS",.199f);
        Mark(7.46f,y+1.61f,14.769f,"MIMO VEŘEJNÝ PROSTOR",.164f);
        department.mezzanine.Block(7.46f,14.84f,3.69f,.394f);
        for(int i=0;i<5;i++){
            float x=-11.68f+i*5.81f;
            upper.Box(x,y+.424f,15.011f,2.59f,.228f,.103f,metal,Metal,.22f);
            upper.Box(x,y+.291f,14.979f,2.46f,.036f,.097f,0xffd097,0,1.1f);
            warm.Spot(x,y+.025f,11.81f,5.32f,3.6f,0xffd19a,.21f);
        }
        DressDepartmentGallery(upper,warm,parent,y);
        upper.Finish("Obchodní dům · druhé obchodní podlaží",parent);
        warm.Finish("Obchodní dům · světlo galerie",parent,true);
        parent.gameObject.SetActive(false);
    }
}
