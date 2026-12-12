using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;
using Night=Zlin.Story.Odvoz.Leg;

public partial class District {
    // Reuse the dialogue cast's world rig, not a second set of passenger skins.
    readonly Figure[] nightPeople=new Figure[4];
    Transform christeningBox,scuff;
    V exchangeFrom;

    bool NightOccupied(V p,float radius){
        if(nightCar==null)return false;
        if(odvoz.Goal is Night.Meet or Night.Board)return D(clientAt,p)<radius+.31f;
        return (odvoz.Goal is Night.Witness or Night.Proof or Night.Receipt)&&D(witnessAt,p)<radius+.31f;
    }

    void HideNightCast(){
        foreach(var f in nightPeople)if(f!=null)f.root.gameObject.SetActive(false);
        if(christeningBox)christeningBox.gameObject.SetActive(false);
        if(scuff)scuff.gameObject.SetActive(false);
    }

    V FindWitness(){
        V ahead=F(nightCar.yaw),side=Right(ahead);
        foreach(V point in new[]{nightCar.p-side*1.72f,nightCar.p+side*1.72f,nightCar.p+ahead*3.4f,nightCar.p-ahead*3.4f})
            if(CanWalk(point,.41f)&&D(foot,point)>.8f)return point;
        return nightCar.p-side*1.72f;
    }

    void DrawNight(float dt){
        if(!odvoz.Active)return;
        for(int i=0;i<nightPeople.Length;i++){
            bool witness=i==3;
            int rider=NightGoodbye?FareIndex-1:FareIndex;
            bool show=witness?odvoz.Goal is Night.Witness or Night.Proof or Night.Receipt:
                i==rider&&(odvoz.Goal is Night.Meet or Night.Board);
            if(!show){
                if(nightPeople[i]!=null)nightPeople[i].root.gameObject.SetActive(false);
                continue;
            }
            Figure actor=nightPeople[i]??=OdvozFigure(i);
            if(!actor.root.gameObject.activeSelf){actor.root.gameObject.SetActive(true);actor.ready=false;}
            V p=witness?witnessAt:clientAt;
            StepPose(actor,p,Angle(Target-p),dt);
            if(i==0){
                if(!christeningBox){
                    var b=new Forms();
                    b.Box(0,0,0,.32f,.14f,.25f,0xf5dfc6);
                    b.Box(0,.067f,0,.34f,.023f,.27f,0xfff3de);
                    b.Box(0,.081f,0,.033f,.007f,.272f,0x96404e);
                    b.Box(0,.081f,0,.344f,.006f,.034f,0x96404e);
                    christeningBox=b.Finish("Výslužka • křtiny");
                }
                christeningBox.gameObject.SetActive(true);
                Hold(actor,christeningBox);
            }
        }
        if(christeningBox&&(FareIndex!=0||driving))christeningBox.gameObject.SetActive(false);
        if(odvoz.Goal is Night.Witness or Night.Proof or Night.Receipt){
            if(!scuff){
                var b=new Forms();
                for(int i=0;i<4;i++)b.Box(-.899f,.58f+.022f*i,1.66f+.025f*i,.026f,.017f,.32f-.048f*i,i==1?0x734238:0x9d9790);
                scuff=b.Finish("Šrám • levý blatník",nightCar.model);
            }
            scuff.gameObject.SetActive(true);
        }
    }

    // Only Patrik moves the car in this beat. Never push it through a player,
    // a parked car or a route blocker when someone stops at the edge of the bay.
    void SwitchDriver(){
        float progress=Clamp01((clock-exchangeAt-.25f)/.8f);
        V d=F(nightCar.yaw);
        V p=exchangeFrom+d*(progress*.74f);
        if(Free(nightCar,p,nightCar.yaw)&&!HitsCar(foot,.4f,p,d,nightCar.half,nightCar.width))nightCar.p=p;
    }
}
