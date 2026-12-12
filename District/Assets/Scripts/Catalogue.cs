using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
using static Forms;
public partial class District {
    bool showroom;
    int photoFrame;
    bool Showroom(){
        var args=System.Environment.GetCommandLineArgs();int i=System.Array.IndexOf(args,"-streetTest");
        bool people=System.Array.IndexOf(args,"-lineup")>=0;
        if(i<0||(!people&&System.Array.IndexOf(args,"-fleet")<0))return false;
        showroom=true;folder=args[i+1];Directory.CreateDirectory(folder);
        ConfigureCapture(args); // Studio returns from BuildWorld before BeginTest.
        Shader.SetGlobalFloat("_Studio",1);
        RenderSettings.sun.transform.rotation=Quaternion.Euler(49,141,0);
        var stageFloor=new Forms();
        if(people){StudioCast(stageFloor);return true;}
        stageFloor.Box(0,-.059f,0,310,.22f,310,0x939ca4,3);
        for(int j=0;j<6;j++){
            float x=(j%3-1)*4.62f,z=j<3?3.41f:-3.41f;
            Vehicle(j,colors[j]).SetPositionAndRotation(new(x,.076f,z),Quaternion.Euler(0,151,0));
            stageFloor.Box(x,.057f,z-2.95f,1.32f,.009f,.061f,0xe4ddca);
        }
        Solaris(false).Place(new(-25,14),false);
        Solaris(true).Place(new(25,-14),false);
        stageFloor.Finish("Kontrolní plocha");
        cam.fieldOfView=28;
        return true;
    }
    void Catalogue(){
        if(castStudio){StudioFrame();return;}
        void Frame(Vector3 point,Vector3 offset,string name){
            cam.transform.position=point+offset;cam.transform.LookAt(point);
            CaptureFrame(Path.Combine(folder,name+".png"));
        }
        switch(++photoFrame){
            case 12:Frame(new(0,.71f,-.41f),new(0,23.1f,-14.5f),"fleet");break;
            case 24:Frame(new(-25,1.78f,14.51f),new(11.72f,5.16f,11.72f),"26Tr");break;
            case 36:Frame(new(25,1.88f,-13),new(19,8.6f,12.58f),"27Tr");break;
            case 46:Frame(new(-25,1.6f,18.998f),new(4.5f,1.28f,6.42f),"cab");break;
            case 60:Debug.Log("ROUTE PASS – fleet display");Application.Quit();break;
        }
    }
}
