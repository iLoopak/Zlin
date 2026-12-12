using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    bool walkingTest,recordEdge;
    int filmFrame;
    readonly V[] journey={
        new(-.5f,36),new(-.5f,92.35f),new(110,92.35f),new(184,92.35f),
        new(204.46f,92.35f),new(204.46f,77.9f),new(204.46f,54),new(205.13f,42.4f),
        new(206.4f,17),new(207.87f,-10),new(209.18f,-32.2f),new(211,-61),
        new(211,-73.5f),new(247,-79),new(275,-92),new(280,-99),
        new(275,-92),new(247,-79),new(211,-73.5f),new(211,-61),
        new(209.18f,-32.2f),new(207.87f,-10),new(206.4f,17),new(205.13f,42.4f),
        new(204.46f,54),new(204.46f,77.9f),new(204.46f,92.35f),new(110,92.35f),
        new(-.5f,92.35f),new(-.5f,36),new(-13.4f,36.1f)
    };
    void WalkCheck(){
        if(delay-->0)return;
        if(stage==99){Application.Quit(2);return;}
        if(stage==journey.Length){
            Debug.Log($"ROUTE PASS – spawn to department store and back {clock:F2}s");Application.Quit();return;
        }
        bool filming=recordEdge&&stage==4;
        if(filming)ScreenCapture.CaptureScreenshot(Path.Combine(folder,$"edge{filmFrame++:D4}.png"));
        int n=filming?3:18;
        for(int i=0;i<n;i++){
            V delta=journey[stage]-foot;
            if(++ticks>90*52){
                Debug.LogError($"WALK STUCK stage {stage} at {foot}, below {below}");Checkpoint("stuck");stage=99;return;
            }
            if(delta.magnitude<.22f){
                if((stage==8||stage==9||stage==21||stage==22)&&!below)throw new System.Exception("Underpass missed");
                Draw(Step);ticks=0;
                Checkpoint(stage==15?"destination":"walk"+stage);return;
            }
            var c=new Controls{shift=delta.magnitude>1.3f&&stage!=4};
            c.axes=new(Abs(delta.x)>.15f?Sign(delta.x):0,Abs(delta.y)>.15f?Sign(delta.y):0);
            if(stage>=7&&stage<=10||stage>=21&&stage<=23){
                float e=Axis(foot.y)-foot.x;
                if(Abs(delta.y)>1)c.axes.x=Abs(e)>.13f?Sign(e):0;
            }
            if(stage==14||stage==17){
                if(Abs(delta.x)>1){
                    float e=-79-(foot.x-247)*.4643f-foot.y;
                    c.axes.y=Abs(e)>.15f?Sign(e):0;
                }
            }
            Sim(c);
            if(i%3==2)Draw(3*Step);
        }
    }
}
