using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    bool northTest;
    static readonly V[] factoryLoop={
        new(207,133),new(207,178),new(206.8f,196),new(206.5f,284),new(206.5f,296.8f),
        new(205.3f,303.3f),new(201.5f,311.3f),new(196.9f,318.3f),new(192.5f,316.4f),
        new(187.8f,315.9f),new(110,317.2f),new(103.5f,316.1f),new(98.6f,311.4f),
        new(97.3f,306.6f),new(96.6f,200.1f),new(106,197.1f),new(105.5f,174),new(105.5f,134)
    };
    int northTarget;
    float northStart;
    void NorthTraverse(){
        // Each run starts in its own fixture, then uses only gameplay inputs.
        if(stage==6){
            foot=focus=new(97,249.6f);northStart=clock;stage++;return;
        }
        if(stage==8){
            car=focus=factoryLoop[0];yaw=0;foot=car+V.right*1.72f;
            northStart=clock;northTarget=1;
            Sim(new Controls{use=true});stage++;
            if(!driving){Debug.LogError("NORTH could not enter");Application.Quit(2);}
            return;
        }
        for(int i=0;i<18;i++){
            if(++ticks>90*180){
                Debug.LogError($"NORTH timeout {stage}/{northTarget} foot={foot} car={car}");
                Application.Quit(2);return;
            }
            if(stage==7){
                if(foot.x>=207){
                    Debug.Log($"NORTH walked 14|15 in {clock-northStart:F1} s");
                    Checkpoint("07-east-steps");return;
                }
                Sim(new Controls{axes=V.right});
            }else{
                V aim=factoryLoop[northTarget];
                float dist=D(car,aim);
                if(northTarget==factoryLoop.Length-1 && dist<2){
                    Debug.Log($"NORTH driven to {car} in {clock-northStart:F1} s, contacts={collisions}");
                    if(collisions!=0){Debug.LogError("NORTH route impact");Application.Quit(2);return;}
                    Debug.Log("NORTH PASS – walk, drive, geometry");Application.Quit();return;
                }
                if(dist<3.6f && northTarget<factoryLoop.Length-1)aim=factoryLoop[++northTarget];
                Sim(Drive(aim,northTarget>=4 && northTarget<=13?4.7f:dist<10?5.3f:7.8f));
            }
            if(i%3==2)Draw(Step*3);
        }
    }
    void NorthFrames(){
        if(delay-->0)return;
        if(stage>=6){NorthTraverse();return;}
        if(stage==0){
            // Deliberately test static clearance, not traffic luck or controller skill.
            float length=0;
            for(int i=1;i<factoryLoop.Length;i++){
                V a=factoryLoop[i-1],b=factoryLoop[i];
                float len=D(a,b);length+=len;
                int steps=Mathf.CeilToInt(len/.25f);
                for(int j=0;j<=steps;j++){
                    V p=V.Lerp(a,b,j/(float)steps);
                    if(Solid(p,1.05f)){Debug.LogError($"NORTH blocked lane {p}");Application.Quit(2);return;}
                }
            }
            for(float x=97;x<207;x+=.25f){
                V p=new(x,249.6f);
                if(Solid(p,.37f)){Debug.LogError($"NORTH blocked platform {p}");Application.Quit(2);return;}
            }
            Debug.Log($"NORTH static sweep clear: {length:F1} m lane, 110 m platform");
        }
        var views=new (string title,V p)[]{
            ("01-dvacata",new(105.5f,148)),("02-vavreckova",new(129,196.6f)),
            ("03-platforma",new(162,249.6f)),("04-travnik",new(132,316)),
            ("05-nadrazi",new(306,263)),("06-mapa",new(176,249.6f))
        };

        foot=focus=views[stage].p;atlasOpen=stage==views.Length-1;Draw(2);
        Checkpoint(views[stage].title);
    }
}
