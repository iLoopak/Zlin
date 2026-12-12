using System.IO;
using UnityEngine;

// Fixed-timestep image sequence from the gameplay camera. Only enabled with -streetTest.
public partial class District {
    bool checkCast,recordCast;
    int castFrame;
    void CastFrames(){
        if(delay-->0)return;
        int n=castFrame++;
        if(n==320){
            Debug.Log($"CAST End at {foot}, speed {velocity.magnitude:F2}");
            Debug.Log("ROUTE PASS – cast capture");Application.Quit();return;
        }
        var c=new Controls();
        if(n>=18&&n<69)c.axes.x=1;
        if(n>=83&&n<134)c.axes.y=1;
        if(n>=167&&n<218)c.axes.y=-1;
        if(n>=232&&n<314){c.axes.x=-1;c.shift=true;}
        if(n==53)Orbit(0,800,false);
        if(n==211)Orbit(0,0,true);
        if(n>0){
            for(int i=0;i<3;i++)Sim(c);
            Draw(1/30f);
        }
        string name=n switch{
            0=>"spawn",39=>"walk",78=>"door",118=>"threshold",160=>"cafe",190=>"return",
            228=>"idle",255=>"run",319=>"stop",_=>null
        };
        if(name!=null){
            Debug.Log($"CAST {name} f{n} {foot} speed {velocity.magnitude:F2} heading {facing:F0} inside {Inside}");
            if(n==160&&!Inside||n==228&&Inside||n==255&&velocity.magnitude<6){
                Debug.LogError("Cast route interrupted");Application.Quit(2);return;
            }
        }
        if(recordCast)name=n.ToString("D4");
        if(name!=null)ScreenCapture.CaptureScreenshot(Path.Combine(folder,name+".png"));
    }
}
