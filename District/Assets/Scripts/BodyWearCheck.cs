using UnityEngine;
using Zlin.Vehicles;
using V=UnityEngine.Vector2;

// ./drive.command -bodyWearCheck. Uses the real Bench car and its actual
// generated Unity mesh. Feed accepted contact samples directly to separate
// the visual contract from lamp/pedestrian/physics changes in other checks.
public partial class District {
    void CheckBodyWear(bool parking=false){
        enabled=false;
        var r=ride;
        var skin=r.model.GetComponent<MeshFilter>();
        Mesh clean=skin.sharedMesh;
        var clearPos=clean.vertices;
        var clearInk=clean.colors32;
        var clearUv=clean.uv;
        float hp=r.health;
        var bounds=CarShape(r).Bounds;
        var f=profiles[r.style];

        void Hit(float speed,int kind,float x,float z){
            V d=F(r.yaw);
            NoteBodyImpact(r,speed,kind,r.p+Right(d)*x+d*z);
        }
        Hit(BodyWear.ScuffAt-.05f,1,-f.w,f.l*.9f);
        Hit(11,4,-f.w,f.l*.9f);
        Expect(r.wear==null&&skin.sharedMesh==clean,"touches and pedestrian contacts leave this shell alone");

        Hit(3.2f,1,-f.w,f.l*.9f);
        Mesh scuffed=skin.sharedMesh;
        var beforeInk=scuffed.colors32;
        bool ink=false,scuffOnly=true;
        var scuffPos=scuffed.vertices;
        for(int i=0;i<clearPos.Length;i++){
            ink|=!clearInk[i].Equals(beforeInk[i]);
            scuffOnly&=clearPos[i]==scuffPos[i];
        }
        Expect(scuffed!=clean&&ink&&scuffOnly&&PlayerLamps().x==0&&PlayerLamps().y==0,"light scrape changes colour without bending the shell or switching off lamps");
        Hit(3.2f,1,-f.w,f.l*.9f);
        var again=scuffed.colors32;
        bool same=true;
        for(int i=0;i<again.Length;i++)same&=again[i].Equals(beforeInk[i]);
        Expect(same&&skin.sharedMesh==scuffed,"repeat event in the same step does not keep marking the panel");

        clock+=Step;r.yaw=101;
        var heading=r.yaw;
        Hit(10.3f,1,-f.w,f.l*.9f);
        Mesh bent=skin.sharedMesh;
        var dentPos=bent.vertices;
        var bentUv=bent.uv;
        int leftOff=0,otherOff=0;
        float frontLeft=0,otherSide=0;
        for(int i=0;i<clearPos.Length;i++){
            var orig=clearPos[i];float travel=(dentPos[i]-orig).magnitude;
            if(orig.x<0&&orig.z>f.l*.49f)frontLeft=Mathf.Max(frontLeft,travel);
            if(orig.x>f.w*.3f||orig.z<0||orig.y>f.belt+.18f)otherSide=Mathf.Max(otherSide,travel);
            if(clearUv[i].y>0&&bentUv[i].y==0){
                if(orig.x<0&&orig.z>f.l*.72f)leftOff++;else otherOff++;
            }
        }
        Expect(bent==scuffed&&frontLeft>.095f&&frontLeft<=BodyWear.MaxDent&&otherSide<.004f,"rotated car bends only its struck front-left and stays within the visual cap");
        Expect(leftOff>0&&otherOff==0&&PlayerLamps().x==1&&PlayerLamps().y==0,"only the affected lens and its projected beam go out");
        Expect(r.health==hp&&r.yaw==heading,"cosmetics never touch health or heading");

        var other=new Ride{label="druhý vůz",style=r.style,h=r.h,paint=r.paint,p=r.p+V.right*10,
            model=Vehicle(r.style,r.paint,true,damageable:true)};
        var otherSkin=other.model.GetComponent<MeshFilter>().sharedMesh;
        ride=other;driving=false;
        Expect(!PlayerLamps().Equals(new Vector4(1,0,0,0))&&other.wear==null&&otherSkin!=bent,"an identical second car is unaffected; its beams are independent");
        ride=r;driving=true;
        Expect(skin.sharedMesh==bent&&PlayerLamps().x==1,"leaving and picking the first car again keeps its local damage");

        Hit(20,1,-f.w,-f.l*.9f);
        for(int n=0;n<12;n++){clock+=Step;Hit(20,1,-f.w,f.l*.9f);}
        float extreme=0;
        var limits=skin.sharedMesh.vertices;
        for(int i=0;i<limits.Length;i++)extreme=Mathf.Max(extreme,(limits[i]-clearPos[i]).magnitude);
        Expect(extreme<=BodyWear.MaxDent+.001f&&r.wear.body.Out(BodyWear.LeftTail)&&!r.wear.body.Out(BodyWear.RightTail),
            "crush clamps under repeated heavy strikes and rear lights are separate");

        r.yaw=0;
        Expect(CarShape(r).Bounds.Equals(bounds)&&r.health==hp,"original swept footprint and mechanical condition are untouched");
        YardReset();
        Expect(skin.sharedMesh==clean&&r.wear==null&&PlayerLamps().x==0&&PlayerLamps().y==0,"reset repairs all marks and beams on this car only");
        Destroy(other.model.gameObject);
        CheckCoachwork();
        if(parking)CheckParkedWear();
        if(failures==0)Debug.Log("BODY WEAR PASS");else Debug.LogError($"BODY WEAR FAIL {failures}");
        Application.Quit(failures==0?0:2);
    }

    // Exercise every new shell through the real constructor, including
    // individual lit contours. One bank going dark must not mask its neighbour.
    void CheckCoachwork(){
        foreach(int style in cityBodies?new[]{0,1,2,3,4,5}:new[]{2,3,5}){
            Body f=profiles[style];
            int begin=axles.Count;
            var car=Vehicle(style,colors[style],true,damageable:true);
            var view=car.GetComponent<MeshFilter>();
            var shell=car.GetComponent<CarWearMesh>();
            var clean=view.sharedMesh;
            var vertices=clean.vertices;
            var lit=clean.uv;
            bool wheels=axles.Count==begin+2;
            for(int i=begin;i<axles.Count;i++){
                var wheel=axles[i];
                wheels&=wheel.spin.parent==car&&wheel.radius==f.r&&
                    wheel.spin.localPosition==new Vector3(0,f.r,i==begin?f.front:f.rear);
            }
            Expect(wheels&&vertices.Length<16000&&System.Array.TrueForAll(vertices,p=>
                Mathf.Abs(p.x)<=f.w+.22f&&Mathf.Abs(p.z)<=f.l+.056f&&p.y>=0&&p.y<=f.height+.42f),
                f.name+" shell stays within fitting envelope and preserves both axle pivots");

            bool isolated=true;
            foreach(int s in new[]{-1,1})foreach(int end in new[]{-1,1}){
                var wear=new BodyWear();
                wear.Apply(11,1,s*f.w*.87f,end*f.l*.94f,f.w,f.l);
                shell.Paint(wear);
                var finish=view.sharedMesh.uv;
                int off=0;
                for(int i=0;i<lit.Length;i++){
                    if(lit[i].y<=0)continue;
                    var p=vertices[i];
                    bool corner=p.x*s>0&&p.z*end>f.l*.72f&&p.y<f.belt;
                    isolated&=(finish[i].y==0)==corner;
                    if(corner)off++;
                }
                isolated&=off>0;
            }
            shell.Restore();
            Expect(isolated&&view.sharedMesh==clean,f.name+" independent lit corners and repair");
            axles.RemoveRange(begin,axles.Count-begin);
            Destroy(car.gameObject);
        }
    }
}
