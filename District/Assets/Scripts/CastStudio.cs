using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;

// Inspection only. Same wearable meshes, chair geometry and poses as the street and café.
public partial class District {
    bool castStudio;
    static readonly bool streetLineup=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-street-lineup")>=0;
    static readonly bool zankaProof=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-zanka-proof")>=0;
    static readonly bool dagmarProof=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-dagmar-proof")>=0;
    void StudioCast(Forms floor){
        castStudio=true;
        if(streetLineup){StudioStreetPeople(floor);return;}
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
        // The curated cast is a second, independent row away from the original extras.
        // Includes speakers we only meet over the radio, without adding them to the street.
        for(int i=0;i<castNames.Length;i++){
            float yaw=i==0?153:i%2==0?164:202;
            Stand(CastFigure((CastRole)i),30+(i-3.5f)*.81f,yaw);
        }
        // A separate inspection mark keeps the neighbouring actors out of
        // the profile lens. No extra actor in the regular lineup or street.
        if(zankaProof)Stand(CastFigure(CastRole.Zanka),44,202);
        if(dagmarProof)Stand(CastFigure(CastRole.Dagmar),48,180);
        floor.Finish("Studio");
        cam.fieldOfView=16;
    }
    void StudioStreetPeople(Forms floor){
        RenderSettings.sun.transform.rotation=Quaternion.Euler(43,-31,0);
        floor.Box(0,.039f,0,320,.186f,320,0xb7b5af);
        int[] subjects={1,5,2,6,15,3,4,7,11}; // actual stable ambient selections
        for(int i=0;i<subjects.Length;i++){
            float x=(i-4)*.92f;
            var f=Pedestrian(subjects[i],street:true);
            StepPose(f,new(x,0),180+(i%3-1)*15,1/60f);
            f.root.position=new(x,.143f,0);
        }
        floor.Finish("Street inspection floor");
    }
    void StudioStreetFrame(){
        void Eye(string name,float side){
            cam.fieldOfView=28;
            cam.transform.position=new(0,1.58f,10.6f*side*Max(1,1.72f/cam.aspect));
            cam.transform.LookAt(new Vector3(0,1.079f,0));
            CaptureFrame(Path.Combine(folder,name+".png"));
        }
        switch(++photoFrame){
            case 12:Eye("01-eye-level",-1);break;
            case 24:Eye("02-eye-level-back",1);break;
            case 36:
                // Same distances, lateral offset, downward tilt and FOV as
                // the unobstructed walking lens. The row is ahead, not closer.
                cam.fieldOfView=57;
                float tilt=(QuarterPitch+QuarterLift)*Deg2Rad;
                cam.transform.SetPositionAndRotation(new(QuarterSide,.143f+StreetPivot+Sin(tilt)*QuarterArm,-3-Cos(tilt)*QuarterArm),
                    Quaternion.Euler(QuarterPitch,0,0));
                CaptureFrame(Path.Combine(folder,"03-default-three-quarter.png"));break;
            case 48:Debug.Log("ROUTE PASS – ambient people lineup");Application.Quit();break;
        }
    }
    void StudioChair(float x,float yaw){
        var b=new Forms();Chair(b,0,0,1);
        var t=b.Finish("Thonet");
        t.SetPositionAndRotation(new(x,0,0),Quaternion.Euler(0,yaw+90,0));
    }
    void StudioFrame(){
        if(streetLineup){StudioStreetFrame();return;}
        void Frame(Vector3 point,Vector3 offset,string name){
            // Keep the outside shoulders in frame at 8:3 and narrower ratios.
            float fit=Max(1,8f/(3*cam.aspect));
            if(name=="principals"||name=="principals-back")offset*=1.14f*fit;
            if(name=="lineup"||name=="back")offset*=1.04f*fit;
            cam.transform.position=point+offset;cam.transform.LookAt(point);
            CaptureFrame(Path.Combine(folder,name+".png"));
        }
        switch(++photoFrame){
            case 12:Frame(new(.21f,1.138f,0),new(0,2.77f,-12.06f),"lineup");break;
            case 20:Frame(new(.21f,1.138f,0),new(0,3.8f,11.67f),"back");break;
            case 30:Frame(new(-3.67f,1.096f,0),new(2.21f,1.08f,-7.2f),"courier");break;
            case 40:Frame(new(1.54f,.975f,0),new(.12f,.292f,-6.27f),"seating");break;
            case 50:Frame(new(30,1.105f,0),new(0,.8f,-8.14f),"principals");break;
            case 60:Frame(new(30,1.105f,0),new(0,4.52f,7.26f),"principals-back");break;
            case 64 when zankaProof:Frame(new(44,1.735f,0),new(-.219f,.125f,-1.784f),"zanka-portrait");break;
            case 67 when zankaProof:Frame(new(44,1.735f,0),new(-1.772f,.125f,.313f),"zanka-profile");break;
            case 70:Frame(new(27.17f,1.789f,-.044f),new(-.153f,.091f,-1.47f),"vojta");break;
            case 75 when zankaProof:Frame(new(44,1.182f,0),new(-1.42f,1.51f,-5.34f),"zanka-apron");break;
            case 76 when dagmarProof:Frame(new(48,1.58f,0),new(-.24f,-.08f,-1.52f),"dagmar-portrait");break;
            case 78 when dagmarProof:Frame(new(48,1.40f,0),new(-1.91f,.69f,-2.73f),"dagmar-three");break;
            case 80:Debug.Log("ROUTE PASS – cast lineup");Application.Quit();break;
        }
    }
}
