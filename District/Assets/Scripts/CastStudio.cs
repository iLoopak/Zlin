using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;

// Inspection only. Same wearable meshes, chair geometry and poses as the street and café.
public partial class District {
    bool castStudio;
    void StudioCast(Forms floor){
        castStudio=true;
        RenderSettings.sun.transform.rotation=Quaternion.Euler(43,-31,0);
        floor.Box(0,.039f,0,320,.186f,320,0xb7b5af);
        void Stand(Figure f,float x,float yaw){
            StepPose(f,new(x,0),yaw,1);
            f.root.position=new(x,.143f,0);
        }
        Stand(Dress(Look.Courier,ochre,0),-3.68f,157);
        Stand(Pedestrian(1),-2.69f,196);
        Stand(Pedestrian(2),-1.716f,119);
        Stand(Pedestrian(3),-.722f,167);
        CafeFigure(Look.Server,0xf5dfbe,.33f,0,195,1.731f);
        CafeFigure(Look.Guest,0x446281,1.34f,0,245,1.69f);
        CafeFigure(Look.Jersey,0x963c30,2.38f,0,119,1.827f);
        StudioChair(1.34f,245);StudioChair(2.38f,119);
        Stand(Pedestrian(4),3.982f,197);
        floor.Finish("Studio");
        cam.fieldOfView=16;
    }
    void StudioChair(float x,float yaw){
        var b=new Forms();Chair(b,0,0,1);
        var t=b.Finish("Thonet");
        t.SetPositionAndRotation(new(x,0,0),Quaternion.Euler(0,yaw+90,0));
    }
    void StudioFrame(){
        void Frame(Vector3 point,Vector3 offset,string name){
            cam.transform.position=point+offset;cam.transform.LookAt(point);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,name+".png"));
        }
        switch(++photoFrame){
            case 12:Frame(new(.21f,1.138f,0),new(0,2.77f,-12.06f),"lineup");break;
            case 20:Frame(new(.21f,1.138f,0),new(0,3.8f,11.67f),"back");break;
            case 30:Frame(new(-3.67f,1.096f,0),new(2.21f,1.08f,-7.2f),"courier");break;
            case 40:Frame(new(1.54f,.975f,0),new(.12f,.292f,-6.27f),"seating");break;
            case 50:Debug.Log("ROUTE PASS – cast lineup");Application.Quit();break;
        }
    }
}
