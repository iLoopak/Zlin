using System;
using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    readonly bool CivicVisualCheck=Array.IndexOf(Environment.GetCommandLineArgs(),"-civicVisualCheck")>=0;
    bool civicLibraryInstalled;
    void CivicVisualFrames(){
        if(delay-->0)return;
        if(stage>=3){
            bool kc=GameObject.Find("Zlín / město / 40671845");
            bool u13=GameObject.Find("Zlín / město / 40671400");
            Debug.Log($"CIVIC installed: congress={kc} u13={u13} library={civicLibraryInstalled}");
            bool ok=kc&&u13&&civicLibraryInstalled;
            if(ok)Debug.Log("ROUTE PASS – civic replacement art loaded for both Centre parcels and Library 15.");
            Application.Quit(ok?0:2);return;
        }
        var (name,anchor,eye,aim,fov)=stage switch{
            0=>("01-kongres-a-u13",new V(417,-132),new Vector3(288.225f,51.82f,-135.052f),new Vector3(447,12,-126),34f),
            1=>("02-predprostor",new V(418,-130),Ground(new V(411,-138),1.85f),new Vector3(460,6,-126),57f),
            _=>("03-vstup-knihovna-15",new V(157,256),Ground(new V(151,258),1.67f),new Vector3(159,-3.15f,276.30f),44f)
        };
        driving=below=false;foot=focus=anchor;velocity=walkMotion=V.zero;hideHud=true;
        Draw(1);cam.fieldOfView=fov;
        cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye,Vector3.up));
        Checkpoint(name);
    }
}
