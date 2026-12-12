using UnityEngine;
using UnityEngine.Profiling;
using System.IO;
using System.Collections.Generic;
using V=UnityEngine.Vector2;

public partial class District {
    bool benchmark,routeFilm,hideHud,proof;
    int sample,zone;
    long allocated,reserved;
    readonly (string title,V position,float scale)[] views={
        ("Svit",new(-13.4f,36.1f),1), ("Atlas",new(-89,13),1), ("Doprava",new(45,18),1),
        ("Tovarna",new(146,92.4f),1.35f), ("Prace",new(211,-73.5f),1),
        ("Obchod",new(280,-99),1), ("Kavarna",new(-7.7f,43.1f),1),
        ("Prechod",new(-91,10),.88f), ("Trznice",new(229,-64),.8f), ("Zastavka",new(238,-9),1),
        ("Lampy",new(-86.8f,15.4f),1.12f), ("Breznicka",new(131,-39),1.14f),
        ("SvitNoc",new(149,92.4f),1.21f)
    };
    void ProfileDistrict(){
        if(delay-->0)return;
        if(zone==(proof?views.Length:7)){
            Debug.Log("ROUTE PASS – visual benchmark"); Application.Quit();return;
        }
        var view=views[zone];
        if(sample==0){
            if(zone==0)Debug.Log($"DEVICE {SystemInfo.deviceModel} {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} {Screen.width}x{Screen.height} sync={QualitySettings.vSyncCount} fps={Application.targetFrameRate}");
            foot=view.position;magnification=view.scale;focus=foot;
            if(zone>=7){desiredOrbit=orbit=zone==7?122:zone==8?38:zone==10?-138:zone==11?-49:zone==12?-137:14;hideHud=true;}
            Draw(2);allocated=reserved=0;
        }
        // Identical path and animation phases even when the renderer drops frames.
        Sim(default);Sim(default);Draw(Step*2);
        if(proof&&sample==24){
            for(int step=0;step<276;step++){Sim(default);Sim(default);Draw(Step*2);}
            sample=300;
        }
        if(sample>=60 && sample<300){
            intervals.Add(Time.unscaledDeltaTime*1000);
            allocated=System.Math.Max(allocated,Profiler.GetTotalAllocatedMemoryLong());
            reserved=System.Math.Max(reserved,Profiler.GetTotalReservedMemoryLong());
        }
        if(sample==300){
            if(!proof){
                File.WriteAllLines(Path.Combine(folder,view.title+".txt"),intervals.ConvertAll(t=>t.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)));
                intervals.Sort();double sum=0;foreach(float f in intervals)sum+=f;
                Debug.Log($"PROFILE {view.title} mean={sum/240:F2} median={intervals[120]:F2} p95={intervals[227]:F2} allocated={allocated/1048576f:F1} reserved={reserved/1048576f:F1}");
                intervals.Clear();
            }
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,view.title+".png"));
        }
        if(zone==0 && sample==302){atlasOpen=true;ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Plan.png"));}
        if(zone==0 && sample==304){atlasOpen=false;legend=true;ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Help.png"));}
        if(sample==305)legend=false;
        if(proof && sample==305){
            magnification=.63f;hideHud=true;
            Draw(2);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,view.title+"-close.png"));
        }
        if(sample==306)hideHud=false;
        if(++sample>306){zone++;sample=0;}
    }
}
