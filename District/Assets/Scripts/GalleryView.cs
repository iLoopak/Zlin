using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    Transform galleryRoot,projector,trace,glint;
    readonly Transform[] signs=new Transform[Signs];
    Vector3 traceStart;
    V cursor;
    bool pointing;

    void CloseGallery(){
        gallery.active=false;
        if(galleryRoot)galleryRoot.gameObject.SetActive(false);
    }

    // Use the live camera (including orbital rotation and zoom). Reproject at
    // the local terrain height instead of aiming at a flat y=0 map.
    V GalleryAim(V pixel){
        Ray ray=cam.ScreenPointToRay(pixel);
        if(ray.direction.y>=-.01f)return V.zero;
        V p=foot;
        for(int i=0;i<3;i++){
            float distance=(Grade(p.x,p.y)+1.2f-ray.origin.y)/ray.direction.y;
            if(distance<=0)return V.zero;
            var point=ray.GetPoint(distance);
            p=new(point.x,point.z);
        }
        return p-foot;
    }

    // Edge-triggered once per rendered frame, not once per Sim substep.
    void GalleryFrame(Keyboard k,Mouse mouse){
        var g=gallery;
        TickGallery();
        if(k.kKey.wasPressedThisFrame&&GalleryAllowed){
            if(g.active){CloseGallery();return;}
            if(mouse==null){Warn("Na terče potřebuješ myš");return;}
            if(!StartGallery()){Warn("Najdi otevřenější místo");return;}
            if(!galleryRoot)MakeGallery();
            galleryRoot.gameObject.SetActive(true);
            UiSound("ui.confirm");
        }
        if(!g.active)return;
        if(mouse==null){CloseGallery();return;}
        cursor=mouse.position.ReadValue();
        bool onscreen=cursor.x>=0&&cursor.y>=0&&cursor.x<Screen.width&&cursor.y<Screen.height;
        V aim=onscreen?GalleryAim(cursor):V.zero;
        pointing=aim.sqrMagnitude>.01f;
        if(pointing&&!g.Done)facing=Angle(aim);
        if(k.qKey.wasPressedThisFrame&&RechargeGallery())UiSound("ui.tick");
        if(pointing&&mouse.leftButton.wasPressedThisFrame){
            var result=Pulse(aim);
            if(result!=Flash.None){
                float pitch=result==Flash.Hit?1.45f:result==Flash.Empty?.64f:1.12f;
                Shot(result==Flash.Hit?"ui.confirm":"ui.tick",.58f,Vector3.zero,0,2,pitch);
                if(result!=Flash.Empty)traceStart=Ground(foot,1.2f)+P(aim.normalized*.42f);
            }
        }
        ShowGallery();
    }

    static Transform MakeSvitLight(Transform parent){
        var lamp=new Forms();
        lamp.Box(0,0,0,.115f,.135f,.26f,0xff893e,0,.34f);
        lamp.Box(0,0,.123f,.13f,.144f,.045f,0x153844);
        lamp.Orb(0,0,.158f,.062f,.062f,.056f,0x83ffec,0,2.4f);
        return lamp.Finish("Světelná pistolka",parent,false,false);
    }

    // Reusable luminous props, no physics components or event handlers.
    void MakeGallery(){
        galleryRoot=new GameObject("SVIT / terče").transform;
        for(int i=0;i<Signs;i++){
            var b=new Forms();
            void Ring(float depth,float size,int ink,float glow){
                b.Rod(new(0,0,depth),new(0,0,depth-.018f),size,ink,glow,32);
            }
            Ring(0,TargetRadius,0x183541,.2f);
            Ring(-.016f,.477f,0x55ffe1,1.8f);
            Ring(-.032f,.404f,0x172b38,.16f);
            Ring(-.048f,.294f,0xffd685,1.4f);
            Ring(-.064f,.229f,0x172b38,.16f);
            Ring(-.080f,.105f,0xff7648,2);
            signs[i]=b.Finish("Terč "+(i+1),galleryRoot,false,false);
        }
        projector=MakeSvitLight(galleryRoot);
        var beam=new Forms();
        beam.Box(0,0,.5f,.031f,.031f,1,0x94ffea,0,3.8f);
        trace=beam.Finish("Světelná stopa",galleryRoot,false,false);
        var star=new Forms();
        for(int i=0;i<8;i++){
            V d=F(i*45);
            star.Rod(new(d.x*.22f,d.y*.22f,0),new(d.x*.48f,d.y*.48f,0),.023f,0xffda73,3);
        }
        glint=star.Finish("Bod",galleryRoot,false,false);
    }

    void ShowGallery(){
        var g=gallery;
        for(int i=0;i<Signs;i++){
            bool show=i<g.count&&g.Lit(i)&&!g.Done;
            signs[i].gameObject.SetActive(show);
            if(show)signs[i].SetPositionAndRotation(Ground(g.markers[i],1.2f),cam.transform.rotation);
        }
        bool loading=g.reload>0||g.Done;
        human.rotation=Quaternion.Euler(0,facing,0);
        hero.sleeve[1].localRotation=Quaternion.Euler(loading?-12:-50,-8,8);
        hero.arm[1].localRotation=Quaternion.Euler(loading?-63:-40,0,-12);
        projector.SetPositionAndRotation(hero.arm[1].TransformPoint(0,-.354f,.085f),human.rotation);
        float age=clock-g.flash;
        Vector3 end=Ground(g.end,1.2f),path=end-traceStart;
        bool beam=g.result!=Flash.None&&age<.105f&&path.sqrMagnitude>.01f&&V.Dot(g.end-foot,F(facing))>.44f;
        trace.gameObject.SetActive(beam);
        if(beam){
            trace.SetPositionAndRotation(traceStart,Quaternion.LookRotation(path));
            float k=1-age/.105f;
            trace.localScale=new(k,k,path.magnitude);
        }
        bool flash=g.result==Flash.Hit&&age<.2f;
        glint.gameObject.SetActive(flash);
        if(flash){
            glint.SetPositionAndRotation(end,cam.transform.rotation);
            glint.localScale=Vector3.one*(.5f+age*5);
        }
    }

    void GalleryHud(float w,float h,float scale){
        var g=gallery;
        float x=w-314,y=h-128;
        Fill(new(x,y,292,104),dark);Fill(new(x,y,4,104),teal);
        Type(new(x+17,y+7,200,22),g.Done?"SVIT   /   KONEC":$"SVIT   /   SADA  {g.set} z {Sets}",14,teal,true);
        Type(new(x+196,y+6,78,25),$"{g.score} / {g.count*Sets}",18,paper,true,TextAnchor.MiddleRight);
        for(int i=0;i<Cells;i++)Fill(new(x+17+i*29,y+36,25,8),i<g.charge?amber:Ink(0x415055));
        Type(new(x+195,y+28,79,22),$"+ {g.spare}",15,amber,true,TextAnchor.MiddleRight);
        if(g.reload>0)Fill(new(x+17,y+48,170*Clamp01(1-(g.reload-clock)/Recharge),2),teal);
        string info=g.Done?(g.score==g.count*Sets?"Všechny terče zasaženy":"Došly náboje"):
            g.reload>0?"Přebíjím…":g.charge==0?"Prázdno · Q přebít":g.nextSet>0?"Další sada…":
            clock-g.flash<.42f&&g.result==Flash.Blocked?"Překážka":"Levá myš · výstřel";
        Type(new(x+17,y+53,264,22),info,15,paper,true);
        Type(new(x+17,y+75,264,20),g.Done?"K   Zavřít":"Q   Přebít      K   Ukončit trénink",13,dim);
        if(!pointing||g.Done)return;
        V c=new(cursor.x/scale,h-cursor.y/scale);
        Icon(disc,c,7,dark);Icon(disc,c,4,teal);
        for(int i=0;i<4;i++){
            V p=c+F(i*90)*10;
            Fill(new(p.x-(i%2==0?1:3),p.y-(i%2==0?3:1),i%2==0?2:6,i%2==0?6:2),paper);
        }
    }
}
