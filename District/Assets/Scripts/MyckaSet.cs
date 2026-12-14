using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;
using WashBeat=Zlin.Story.Mycka.Beat;

public partial class District {
    Transform archiveSet,archiveCurtain,archiveFolderProp,archiveEvidence,archiveAmber,archiveStrip;
    float archivePaperOffset;
    readonly Transform[] archiveBrushes=new Transform[2];
    Figure archiveVisitor;

    void ShowArchive(bool value){
        if(value&&!archiveSet)BuildArchive();
        if(archiveSet)archiveSet.gameObject.SetActive(value);
        if(value)archivePaperOffset=0;
    }

    void BuildArchive(){
        var old=Random.state;
        try{
            Random.InitState(231126);
            const int alloy=0x465659,clay=0x173b40,red=0xa44938,yellow=0xd6ac60,pale=0xd7d3b6,glass=0x527275;
            archiveSet=new GameObject("Myčka · kontrola inventury").transform;
            var b=new Forms();var glow=new Forms();
            void Box(float x,float h,float z,float w,float y,float l,int tint,int material=0,float emit=0)
                =>b.Box(x,h,z,w,y,l,tint,material,emit);
            void Plate(string s,float x,float y,float z,float size,int colour,bool floor=false){
                var text=Letter(s,x,Grade(x,z)+y,z,size);
                text.SetParent(archiveSet,true);
                text.GetComponent<TextMesh>().color=Ink(colour);
                if(floor)text.rotation=Quaternion.Euler(90,0,0);
            }
            // A guarded industrial service lane, observed across a cut-away wall.
            // No parts are replicas of actual machinery controls.
            for(int i=0;i<16;i++)
            for(int j=0;j<14;j++){
                float x=164.57f+1.195f*i,z=249.08f+1.197f*j;
                int tint=i<2||j<2?0x77746b:i>12&&j>9?0x748079:(i+j)%3==0?0x666d69:0x777d78;
                Box(x,.124f,z,1.176f,.019f,1.18f,tint,Tile);
            }
            for(int i=0;i<6;i++){
                float x=170.22f+1.49f*i;
                Box(x,.164f,255.62f,1.41f,.021f,.23f,yellow,Paint);
                Box(x,.167f,257.24f,1.40f,.023f,.20f,0x18272b,Metal);
            }
            foreach(float z in new[]{255.95f,256.7f}){
                Box(174.61f,.195f,z,9.34f,.128f,.167f,0x515e5c,Metal);
                Box(174.61f,.275f,z,9.37f,.04f,.074f,0x909a91,Metal);
                for(int i=0;i<16;i++)
                    Box(170.19f+.588f*i,.170f,z, .047f,.066f,.32f,0x272d32,Metal);
            }
            for(int i=0;i<6;i++){
                var w=archiveWalls[i];var r=w.center;
                Box(r.x,.80f,r.y,w.width,1.59f,w.height,alloy,Metal);
                Box(r.x,1.095f,r.y,w.width+.011f,.23f,w.height+.014f,clay,Paint);
                Box(r.x,1.606f,r.y,w.width+.067f,.065f,w.height+.062f,0x8e9b91,Metal);
            }
            for(int i=0;i<8;i++){
                float x=165.3f+2.35f*i;
                Box(x,1.598f,265.91f,.13f,3.19f,.17f,0x424e4c,Metal);
                Box(x,2.38f,266f,2.17f,1.02f,.091f,0x59726d,Window,.15f);
                for(int j=0;j<2;j++)Box(x-.27f+.54f*j,2.379f,265.946f,.034f,1.04f,.036f,pale,Metal);
                Box(x,2.9f,265.95f,2.17f,.076f,.108f,alloy,Metal);
            }
            foreach(float z in new[]{251.38f,254.82f}){
                Box(164.06f,1.51f,z,.18f,3.02f,.17f,red,Metal);
                Box(164.06f,.61f,z,.195f,.26f,.194f,yellow,Paint);
            }
            Box(164.04f,3.146f,253.08f,.22f,.33f,3.68f,clay,Metal);
            Box(164.08f,3.347f,253.08f,.12f,.081f,3.76f,pale,Paint,.50f);
            Plate("REVA  /  BOX 03",165.44f,.153f,253.05f,.52f,pale,true);
            Plate("PŘÍJEM INVENTURY",166.5f,.152f,249.36f,.42f,pale,true);

            // Large freestanding brush assemblies provide the silhouette. The
            // rotating material is decorative, confined to an unreachable bed.
            foreach(float x in new[]{172.85f,176.37f}){
                Box(x,1.69f,255.37f,.23f,3.38f,.227f,alloy,Metal);
                Box(x,1.69f,257.44f,.23f,3.38f,.227f,alloy,Metal);
                Box(x,3.199f,256.407f,.27f,.32f,2.24f,clay,Metal);
                Box(x,3.199f,255.629f,.379f,.09f,.242f,yellow,Paint,1.74f);
            }
            Box(174.57f,3.32f,256.41f,3.87f,.11f,.144f,alloy,Metal);

            // Filing, reference board and green/amber service lamps.
            foreach(int i in new[]{6,8,9,10}){
                var w=archiveWalls[i];V p=w.center;
                Box(p.x,.49f,p.y,w.width,.97f,w.height,i==9?0x525b50:alloy,Metal);
                Box(p.x,.999f,p.y,w.width+.04f,.081f,w.height+.04f,i==8?0x618f76:0x8d8270,i==8?Paint:Wood);
                for(int j=0;j<4;j++)Box(p.x+(j-1.5f)*w.width*.22f,.63f,p.y-.5f*w.height-.024f,w.width*.195f,.27f,.054f,0x69716a,Metal);
            }
            for(int i=0;i<7;i++){
                float x=166.57f+.307f*i;
                Box(x,1.14f,251.43f,.279f,.226f,.46f,i%3==0?0xa38a68:0x968770,Cloth);
                Box(x,1.191f,251.186f,.177f,.058f,.025f,pale,Paint);
            }
            Box(175.37f,1.082f,260.93f,1.39f,.104f,.588f,0xb4bd9e,Paint,.28f);
            Box(174.55f,1.36f,261.19f,.05f,.66f,.05f,0x5d725b,Metal);
            Box(174.75f,1.67f,261.03f,.42f,.095f,.29f,0x83a687,Paint,.72f);
            Box(179.96f,1.063f,264.29f,1.38f,.05f,.65f,pale);
            Box(182.33f,1.103f,262.55f,.39f,.155f,.48f,0x25383b,Metal);
            Box(182.41f,1.183f,262.51f,.137f,.019f,.05f,0x93bba6,Paint,.55f);
            Plate("OTLAK",175.22f,.15f,259.89f,.38f,pale,true);
            Plate("DÁRKY",179.57f,.154f,262.98f,.38f,pale,true);
            Plate("PŘEDÁNÍ",182.64f,.156f,255.57f,.37f,yellow,true);
            glow.Spot(175.56f,.154f,260.27f,4.85f,3.3f,0x76ce92,.31f);
            glow.Spot(178.93f,.154f,264.38f,5.1f,3.35f,0xffac66,.26f);
            glow.Spot(164.232f,.153f,253.12f,4.8f,4f,0xd78c59,.29f);
            b.Drape(Grade);b.Finish("Myčka · kov, karty a dráha",archiveSet);
            glow.Drape(Grade);glow.Finish("Myčka · pracovní světlo",archiveSet,true,false);

            b=new Forms();
            b.Box(0,0,0,2.39f,.158f,1.77f,glass,Metal);
            b.Box(0,-.061f,0,2.28f,.066f,1.84f,0x667065,Cloth);
            for(int i=0;i<17;i++){
                float x=-1.108f+i*.138f;
                b.Box(x,-.103f,0,.108f,.08f,1.71f,i%3==0?yellow:alloy,Cloth);
            }
            archiveCurtain=b.Finish("Výdejní roleta zastavená nad dráhou",archiveSet);
            b=new Forms();
            b.Rod(new(-.74f,0,0),new(.74f,0,0),.108f,alloy,0,12);
            for(int k=0;k<14;k++)
                b.Rod(new(-.73f+k*.11f,0,0),new(-.69f+k*.11f,0,0),.385f,k%3==0?0x3d7478:0x5b807d,0,12);
            for(int j=0;j<12;j++){
                float t=j*2*PI/12;
                b.Box(0,.375f*Sin(t),.375f*Cos(t),1.49f,.048f,.039f,j%3==0?0xd4b26d:0x4a6267,Cloth,0,0,.92f);
            }
            archiveBrushes[0]=b.Finish("Myčka · čisticí válec západ",archiveSet);
            archiveBrushes[1]=b.Finish("Myčka · čisticí válec východ",archiveSet);
            b=new Forms();
            for(int i=0;i<8;i++)b.Spot(170.45f+i*1.17f,.164f,257.46f,1.08f,1.37f,0xfab061,.34f);
            b.Drape(Grade);
            archiveAmber=b.Finish("Myčka · jantar na mokré dráze",archiveSet,true,false);
            b=new Forms();
            b.Box(0,0,0,.295f,.028f,.418f,0xb39261,Wood);
            b.Box(-.01f,.016f,.007f,.261f,.005f,.362f,pale);
            b.Box(0,.021f,.153f,.223f,.005f,.024f,red,Paint);
            archiveFolderProp=b.Finish("Myčka · čistopis",archiveSet);
            b=new Forms();
            b.Box(0,0,0,.426f,.012f,.312f,0xf0dcab);
            for(int i=0;i<6;i++)b.Box(-.015f,.008f,.1f-i*.031f,.319f,.002f,.003f,0x6a644d);
            archiveEvidence=b.Finish("Myčka · příloha v inventuře",archiveSet);
            b=new Forms();
            b.Box(0,0,0,.346f,.016f,.221f,0xe6d9ba,Wood);
            b.Box(-.062f,.009f,0,.029f,.003f,.179f,0x557c70,Paint);
            b.Box(.098f,.009f,0,.029f,.003f,.179f,0x557c70,Paint);
            archiveStrip=b.Finish("Myčka · srovnávací proužek",archiveSet);
            archiveVisitor=CastFigure(CastRole.Patrik);
            archiveVisitor.root.SetParent(archiveSet,true);
        }finally{Random.state=old;}
    }

    void ArchiveDraw(float dt){
        if(!ArchiveActive||!archiveSet)return;
        float fall=archive.Shutters?1-Ramp(.45f,2.65f,archivePulse):0;
        archiveCurtain.position=Ground(new V(174.594f,256.42f),2.86f-1.11f*fall);
        for(int i=0;i<archiveBrushes.Length;i++){
            archiveBrushes[i].SetPositionAndRotation(Ground(new V(172.85f+i*3.52f,256.42f),1.64f-.19f*fall),
                Quaternion.Euler((i==0?1:-1)*67*(archive.Shutters?2.65f-archivePulse:.18f*archiveLook),0,0));
        }
        archiveAmber.gameObject.SetActive(archive.Shutters);
        archiveFolderProp.position=archive.HasFolder&&archive.Stage<=WashBeat.Align&&hero!=null?
            hero.arm[1].TransformPoint(0,-.245f,.068f):
            Ground(archive.HasFolder?new V(175.38f,260.88f):new V(167.781f,251.61f),1.068f);
        archiveFolderProp.rotation=Quaternion.Euler(0,archive.HasFolder?facing:8,0);
        archiveEvidence.position=Ground(new V(179.43f,264.06f),1.091f);
        archiveEvidence.gameObject.SetActive(archive.Shutters&&!archive.HasProof);
        if(archive.Comparing){
            archivePaperOffset=MoveTowards(archivePaperOffset,.36f*archive.Offset,Max(Step,dt)*3.11f);
            archiveStrip.position=Ground(new V(175.35f+archivePaperOffset,260.78f),1.142f);
        }
        archiveStrip.gameObject.SetActive(archive.Comparing);
        if(archiveVisitor!=null)
            StepPose(archiveVisitor,new V(181.52f,252.11f),Angle(foot-new V(181.52f,252.11f)),dt>0?dt:Step);
    }
}
