using UnityEngine;
using System.IO;
public partial class District {
    bool survey;
    void SiteFrames(){
        if(delay-->0)return;
        void Save(string key)=>ScreenCapture.CaptureScreenshot(Path.Combine(folder,key+".png"));
        void View(Vector3 eye,Vector3 aim,float angle,string key){
            cam.orthographic=false;cam.fieldOfView=angle;cam.transform.position=eye;cam.transform.LookAt(aim);Save(key);
        }
        switch(ticks++){
            case 0:
                chart=null;cam.farClipPlane=430;cam.orthographic=true;cam.orthographicSize=83.5f;
                cam.transform.SetPositionAndRotation(new(-5,135,61.5f),Quaternion.Euler(90,0,0));
                Shader.SetGlobalFloat("_Lift",150);
                roofMesh.enabled=true;roof.SetFloat("_Opacity",1);Save("plan");break;
            case 6:View(new(87,105,-69),new(20,12,53),54,"aerial");break;
            case 11:View(new(45.46f,6.13f,16.9f),new(45.46f,6.96f,39.8f),60,"front");break;
            case 16:View(new(0,37,-3),new(37,3,33),49,"square");break;
            case 20:View(new(113,28,192),new(40,29,58),38,"rear");break;
            case 25:cam.orthographic=true;cam.orthographicSize=162/cam.aspect;cam.transform.SetPositionAndRotation(new(38,135,61.5f),Quaternion.Euler(90,0,0));Save("east");break;
            case 30:Debug.Log("ROUTE PASS – site");Application.Quit();break;
        }
    }
}
