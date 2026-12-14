using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    Material roof;
    float overhead,zoom=40,opacity=1,tilt=51;
    Forms town=new(),pools=new(),plants=new();
    static readonly V[][] streets={
        new V[]{new(-172,15),new(-153.2f,11.8f),new(-116.1f,5.6f),new(-105,4.3f),new(-91.5f,2.8f),new(-79.3f,1.6f),new(-59.1f,.5f),new(-30.2f,-.7f),new(.4f,.4f),new(54.2f,2.9f),new(128.1f,9.3f),new(233.9f,26),new(284.1f,39.9f),new(318.9f,49.5f),new(375,64.1f)},
        new V[]{new(-160,87),new(-115.7f,86.2f),new(-4,85.5f),new(-2.2f,85.5f),new(9.4f,83.3f),new(105.9f,83.3f),new(207.4f,84.1f),new(250.8f,84.1f),new(267.6f,84.7f),new(301.9f,85.6f),new(307.9f,90.1f)},
        new V[]{new(-150,136),new(5.9f,136.7f),new(82.1f,138.1f),new(105.5f,138.6f),new(154,139)}
    };
    static float Street(float x,int row=0){
        var s=streets[row];
        for(int i=1;i<s.Length;i++)if(x<=s[i].x)return Lerp(s[i-1].y,s[i].y,InverseLerp(s[i-1].x,s[i].x,x));
        return s[^1].y;
    }
    // Spatial AA on the game camera, before IMGUI. No history to ghost
    // across cutaways, fast trolleybus wires, camera cuts or bench jumps.
    static void ConfigureEdgeAA(UniversalAdditionalCameraData setup){
        var args=System.Environment.GetCommandLineArgs();
        int i=System.Array.IndexOf(args,"-edgeAA");
        string option=i>=0&&i+1<args.Length?args[i+1]:null;
        bool desktop=Application.isEditor||SystemInfo.deviceType==DeviceType.Desktop;
        bool supported=SystemInfo.graphicsShaderLevel>=35;
        bool smaa=supported&&(option=="smaa"||desktop&&option!="fxaa");
        if(i>=0&&option!="fxaa"&&option!="smaa")Debug.LogWarning("AA: expected -edgeAA smaa or -edgeAA fxaa; using platform default.");
        setup.renderPostProcessing=true;
        setup.antialiasing=smaa?AntialiasingMode.SubpixelMorphologicalAntiAliasing:AntialiasingMode.FastApproximateAntialiasing;
        if(smaa)setup.antialiasingQuality=AntialiasingQuality.High;
        Debug.Log($"AA camera configured: {(smaa?"SMAA High":"FXAA")} shaderLevel={SystemInfo.graphicsShaderLevel}");
    }
    void BuildWorld(){
        Random.InitState(2106);
        solid=new Material(Resources.Load<Shader>("Dusk"));soft=new Material(Resources.Load<Shader>("Soft"));
        // One shared district material. Do not fetch textures per parcel.
        void SurfaceMap(string slot,string name){
            var map=Resources.Load<Texture2D>("Surfaces/"+name);
            if(!map)Debug.LogError("Missing surface map: "+name);
            else solid.SetTexture(slot,map);
        }
        SurfaceMap("_RoadAggregate","clean_asphalt_diff_1k");
        SurfaceMap("_RoadWear","aerial_asphalt_01_diff_1k");
        SurfaceMap("_Kiln","red_brick_diff_1k");
        SurfaceMap("_KilnRelief","red_brick_nor_gl_1k");
        roof=new Material(Resources.Load<Shader>("Cutaway"));
        var sun=new GameObject("Evening sun").AddComponent<Light>();
        sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(38,132,0);
        sun.shadows=LightShadows.Soft;sun.shadowStrength=.91f;sun.intensity=1.1f;RenderSettings.sun=sun;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Ink(0x59607c);
        ConfigureEdgeAA(cam.GetUniversalAdditionalCameraData());
        var volume=new GameObject("Dusk").AddComponent<Volume>();volume.isGlobal=true;
        var bloom=volume.profile.Add<Bloom>();bloom.intensity.Override(.122f);bloom.threshold.Override(1.02f);bloom.scatter.Override(.59f);
        var vignette=volume.profile.Add<Vignette>();vignette.intensity.Override(.171f);vignette.smoothness.Override(.54f);
        var tone=volume.profile.Add<Tonemapping>();tone.mode.Override(TonemappingMode.Neutral);
        if(driveYard){BuildYard();return;}
        if(Showroom())return;
        Survey();Streets();Prace();StreetCraft();InfillLighting();NorthernStreets();StreetLitter();RallyBoard();town.Drape(Grade);pools.Drape(Grade);
        town.Finish("Street furniture");pools.Finish("Patches of light",null,true);
        FinishLampChunks();FinishLooseProps();

        pools=new Forms();Cafe();FinishLight();
        hero=Dress(Look.Courier,ochre,0);human=hero.root;Fleet();
        int[] traffic={1,4,0,3,2,5,0};
        int j=0,k=0;
        foreach(var a in crowd){
            if(a.person)a.walker=Pedestrian(++k,street:true);
            else if(a.bus){
                a.rig=Solaris(a.articulated,a.hill!=null);a.model=a.rig.body;
                a.half=a.articulated?9:6;a.width=1.32f;
            }else{
                int style=traffic[j++%traffic.Length];
                a.trafficStyle=style;
                a.model=Vehicle(style,j>6||style==3?alternate[style]:colors[style],true);
                a.half=profiles[style].l+.05f;a.width=profiles[style].w+.06f;
            }
        }
    }
    void Draw(float dt){
        DrawFallenLamps();DrawLooseProps();
        Board(dt);
        foreach(var r in rides)PlaceRide(r,dt);
        foreach(var a in crowd){
            if(a.person)DrawStreetWalker(a,dt);
            else if(a.bus)a.rig.Place(a.p,true,a);
            else PlaceCar(a.model,a.p,a.d);
        }
        foreach(var guest in indoors)AtCafe(guest);
        RallyDraw(dt);
        ServiceDraw(dt);
        ArchiveDraw(dt);
        KilnDraw(dt);
        foreach(var pair in axles)pair.Roll();
        DrawMission(dt);DrawPatrol();
        Headlamps();Follow(dt);VrsavaLod();DrawPassengers(dt);
        if(!contactFidelity)ContactDebugView(Target,clock);
        var dir=F(yaw);Shader.SetGlobalVector("_Car",new Vector4(car.x,car.y,dir.x,dir.y));
    }
}
