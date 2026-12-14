using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    static V FloraStation(float metres,float side=0){
        var line=Array.Find(vrsava.legs,leg=>leg.id==FloraTrail).keys;
        for(int i=1;i<line.Length;i++){
            V delta=line[i]-line[i-1];
            float length=delta.magnitude;
            if(length<.00001f)continue;
            if(metres<=length){
                var d=delta/length;
                return line[i-1]+metres*d-side*Right(d);
            }
            metres-=length;
        }
        throw new ArgumentOutOfRangeException(nameof(metres));
    }

    bool FloraProofRoute(){
        uint digest=2166136261;
        void Add(uint id){unchecked{digest=(digest^id)*16777619;}}
        void Scalar(float value)=>Add((uint)BitConverter.SingleToInt32Bits(value));
        foreach(var wall in walls){
            Scalar(wall.x);Scalar(wall.y);Scalar(wall.width);Scalar(wall.height);
            Add(roundBases.Contains(wall)?1u:0);
        }
        foreach(var tree in trees){Scalar(tree.x);Scalar(tree.y);Scalar(tree.z);}
        Add((uint)parcels.Count);
        int routes=0;
        for(int s=17;s<=53;s++)for(int j=-1;j<=1;j++){
            V p=FloraStation(s,.70f*j);
            V q=FloraStation(s+.42f,.70f*j);
            bool walk=CanWalk(p,.36f), drive=CanDrive(p,Angle(q-p));
            if(!walk||drive||!OnVrsavaTrail(p)){StopTrailProof("woodland 36 m corridor clearance lost");return false;}
            Scalar(p.x);Scalar(p.y);Scalar(Grade(p.x,p.y));Scalar(TrailEdge(p));Add((uint)TrailInk(p));
            routes++;
        }
        Debug.Log($"VRŠAVA FLORA ROUTE signature={digest:x8} walk={routes} car=0 walls={walls.Count} round={roundBases.Count} trees={trees.Count}");
        return true;
    }

    static Vector3 FloraEye(V p,float height)=>Ground(p,height+.10f);
    void FloraPhotoRig(V eye,V towards,float eyeHeight,float aimHeight,float fov){
        cam.fieldOfView=fov;
        cam.nearClipPlane=.075f;
        var pos=FloraEye(eye,eyeHeight);
        cam.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(FloraEye(towards,aimHeight)-pos));
        Shader.SetGlobalFloat("_Lift",0);
        UpdateFloraLods();
    }

    bool FloraProofViews(int shot){
        var birch=new V(2165.6779785f,1542.1309814f);
        var oak=new V(2158.4279785f,1497.5059814f);
        bool active=FloraRequested();
        if(shot==0){
            if(active!=(woodlandFlora!=null)){StopTrailProof("opt-in art did not load, or unexpectedly loaded in baseline");return true;}
            if(!FloraProofRoute())return true;
        }
        if(shot<=2){
            foot=FloraStation(shot==0?17:shot==1?47:50,shot==1?-4.6f:0);
            velocity=walkMotion=V.zero;hideHud=true;
            facing=Angle((shot==0?birch:oak)-foot);
            SnapView();Draw(1);
            if(active&&Array.Exists(woodlandFlora,part=>!part.view)){
                StopTrailProof("near woodland cells have no renderers");return true;
            }
            if(shot==0)FloraPhotoRig(FloraStation(17,-1.7f),V.Lerp(birch,FloraStation(28),.18f),1.67f,3.38f,40);
            if(shot==1){
                thirdPerson=true;
                QuarterPreset(true,facing); // actual current three-quarter rig
                UpdateFloraLods();
                if(!shoulderLive){StopTrailProof("gameplay quarter rig was unavailable");return true;}
            }
            if(shot==2){
                V toward=FloraStation(48);
                FloraPhotoRig(oak+(toward-oak).normalized*3.1f,oak,1.08f,.28f,34);
            }
            if(active){
                var part=woodlandFlora[shot==0?0:1];
                Debug.Log($"VRŠAVA FLORA shot {shot} {(part.near?"near":"mid")} renderer={part.view.sharedMesh.name}");
            }
            Checkpoint(shot==0?"07-briza-od-cesty":shot==1?"08-dub-ze-hry":"09-dub-koreny");
            return true;
        }
        if(shot==3){
            if(active){
                foreach(var part in woodlandFlora){
                    void Distance(float distance){
                        cam.transform.position=P(part.stock.p+V.right*distance,cam.transform.position.y);
                        UpdateFloraLods();
                    }
                    Distance(25.95f);
                    bool near=part.near&&part.view.sharedMesh==part.closeMesh;
                    Distance(29);near&=part.near;
                    Distance(33.05f);
                    bool mid=!part.near&&part.view.sharedMesh==part.midMesh;
                    Distance(29);mid&=!part.near;
                    if(!near||!mid){StopTrailProof("art distance/geometry hysteresis failed");return true;}
                }
            }
            foot=FloraStation(180);SnapView();Draw(1);
            if(active&&Array.Exists(woodlandFlora,part=>part.view||part.closeMesh||part.midMesh)){
                StopTrailProof("retired woodland art still retains meshes");return true;
            }
            if(active){
                foot=FloraStation(25);SnapView();Draw(1);
                if(Array.Exists(woodlandFlora,part=>!part.view||!part.view.sharedMesh||part.tile.far.gameObject.activeSelf)){
                    StopTrailProof("art did not remount beside the original far slate");return true;
                }
            }
            Debug.Log($"VRŠAVA FLORA {(active?"LOD / retirement / remount verified":"baseline retained")}");
        }
        return false;
    }
}
