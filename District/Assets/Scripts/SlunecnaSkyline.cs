using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    const string SkylineLayerName="SkylineContext";
    const float SkylineNear=96, SkylineFar=2440;
    bool skylineEnabled,skylineCheck,skylinePlanned,skylineVisible,skylineTargetNotSupported;
    int skylineLayer,skylineOriginalMask,skylineTriangles;
    CameraClearFlags skylineOriginalClear;
    Camera skylineCamera;
    Skybox skylineSkybox;
    GameObject skylineRoot;
    Material skylineMaterial,skylineBackdrop;
    RenderTexture skylineTarget;
    UniversalRenderPipeline.SingleCameraRequest skylineRequest;
    readonly List<Mesh> skylineMeshes=new();
    static readonly int SkylineClearId=Shader.PropertyToID("_SkylineClear"),
        SkylineImageId=Shader.PropertyToID("_SkylineImage"), SkylineMixId=Shader.PropertyToID("_SkylineMix");

    void ConfigureSkyline(string[] args) {
        skylineCheck=Array.IndexOf(args,"-streetTest")>=0&&Array.IndexOf(args,"-skylineCheck")>=0;
        skylineEnabled=!Application.isMobilePlatform&&Array.IndexOf(args,"-skyline")>=0;
    }

    // One south-facing hill pilot. Fade before leaving the surveyed viewpoint
    // or swinging away from the valley, never change the normal near/far clip.
    static float SkylineWeight(V p,float heading) {
        float border=Min(Min(p.x-602,900-p.x),Min(p.y-904,1112-p.y));
        return Ramp(0,30,border)*Ramp(60,40,Abs(DeltaAngle(206,heading)));
    }

    void FollowSkyline() {
        if(!skylineEnabled||!threeQuarter||!shoulderLive||!ShoulderView||ShoulderModal||
           !slunecnaBlock||Inside||viewedRoom!=null||PlayerUnderpass||TowerElevated||DepartmentRaised||
           cam.orthographic||cam.farClipPlane<169.9f||cam.farClipPlane>170.1f){
            SetSkylineVisible(false);return;
        }
        float weight=SkylineWeight(foot,shoulderYaw);
        if(weight<=.001f){SetSkylineVisible(false);return;}
        if(!skylinePlanned){skylinePlanned=true;BuildSkyline();}
        if(!skylineCamera||!SetSkylineTarget()){SetSkylineVisible(false);return;}
        skylineCamera.transform.SetPositionAndRotation(cam.transform.position,cam.transform.rotation);
        skylineCamera.fieldOfView=cam.fieldOfView;skylineCamera.aspect=cam.aspect;
        skylineBackdrop.SetFloat(SkylineMixId,weight);
        SetSkylineVisible(true);
    }

    void SetSkylineVisible(bool value) {
        if(skylineVisible==value)return;
        skylineVisible=value;
        if(skylineCamera)skylineCamera.enabled=value&&!Application.isBatchMode;
        if(skylineRoot)skylineRoot.SetActive(value);
        if(skylineSkybox)skylineSkybox.enabled=value;
        if(value) {
            skylineOriginalClear=cam.clearFlags;skylineOriginalMask=cam.cullingMask;
            cam.clearFlags=CameraClearFlags.Skybox;cam.cullingMask&=~(1<<skylineLayer);
        } else if(cam) {
            cam.clearFlags=skylineOriginalClear;cam.cullingMask=skylineOriginalMask;
        }
    }

    bool SetSkylineTarget() {
        float aspect=cam.aspect;
        if(skylineTargetNotSupported||!(aspect>=.20f&&aspect<=5))return false;
        int w=Max(1,Min(640,RoundToInt(360*aspect))),h=Max(1,Min(360,RoundToInt(640/aspect)));
        if(skylineTarget&&skylineTarget.width==w&&skylineTarget.height==h&&skylineTarget.IsCreated())
            return true;
        ReleaseSkylineTarget();
        skylineTarget=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB) {
            name="Slunečná · vzdálený výhled",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,
            antiAliasing=1,useMipMap=false,autoGenerateMips=false,useDynamicScale=false
        };
        if(!skylineTarget.Create()){
            Debug.LogWarning("SKYLINE: optional offscreen target could not be created");
            skylineTargetNotSupported=true;ReleaseSkylineTarget();return false;
        }
        skylineCamera.targetTexture=skylineTarget;
        skylineBackdrop.SetTexture(SkylineImageId,skylineTarget);
        return true;
    }

    void ReleaseSkylineTarget() {
        if(!skylineTarget)return;
        if(skylineCamera)skylineCamera.targetTexture=null;
        skylineRequest=null;
        skylineTarget.Release();Destroy(skylineTarget);skylineTarget=null;
    }

    // URP renders targetTexture cameras first. Refresh after Atmosphere's
    // LateUpdate without changing the existing main color, time or lights.
    void SkylineTint(ScriptableRenderContext _,Camera rendering) {
        if(skylineVisible&&rendering==skylineCamera)
            SyncSkylineTint();
    }
    void SyncSkylineTint() {
        var clear=cam.backgroundColor;
        skylineCamera.backgroundColor=new Color(clear.r,clear.g,clear.b,0);
        skylineMaterial.SetColor(SkylineClearId,clear);
        skylineBackdrop.SetColor(SkylineClearId,clear);
    }
    bool SubmitSkylineCapture() {
        if(!skylineVisible)return true;
        SyncSkylineTint();
        skylineRequest??=new UniversalRenderPipeline.SingleCameraRequest{destination=skylineTarget};
        if(!RenderPipeline.SupportsRenderRequest(skylineCamera,skylineRequest)){
            Debug.LogError("SKYLINE: URP does not support the offscreen check");Application.Quit(2);return false;
        }
        RenderPipeline.SubmitRenderRequest(skylineCamera,skylineRequest);
        return true;
    }

    void DisposeSkyline() {
        RenderPipelineManager.beginCameraRendering-=SkylineTint;
        SetSkylineVisible(false);ReleaseSkylineTarget();
        if(skylineCamera)Destroy(skylineCamera.gameObject);
        if(skylineRoot)Destroy(skylineRoot);
        if(skylineSkybox)Destroy(skylineSkybox);
        if(skylineMaterial)Destroy(skylineMaterial);
        if(skylineBackdrop)Destroy(skylineBackdrop);
        foreach(var mesh in skylineMeshes)if(mesh)Destroy(mesh);
        skylineMeshes.Clear();
    }

    const int SkyX=-1120,SkyZ=-1248,SkyStep=32,SkyWidth=85,SkyHeight=77,SkyChunk=14;
    static readonly Color32[] skylinePaint={
        new(141,114,97,255),new(156,145,127,255),new(139,139,133,255),
        new(160,139,111,255),new(157,129,114,255),new(133,143,128,255)
    };
    static readonly Color32[] skylineRoof={
        new(113,81,69,255),new(106,110,111,255),new(98,107,116,255),
        new(130,87,68,255),new(119,94,83,255),new(94,103,109,255)
    };
    sealed class SkylineChunk {
        readonly List<Vector3> pos=new(),normal=new();
        readonly List<Color32> ink=new();
        readonly List<int> indices=new();
        int Vertex(Vector3 p,Vector3 n,Color32 c) {int i=pos.Count;pos.Add(p);normal.Add(n);ink.Add(c);return i;}
        void Face(int a,int b,int c) {indices.Add(a);indices.Add(b);indices.Add(c);}
        public void Tri(Vector3 a,Vector3 b,Vector3 c,Color32 tint) {
            var n=Vector3.Cross(b-a,c-a).normalized;
            Face(Vertex(a,n,tint),Vertex(b,n,tint),Vertex(c,n,tint));
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 tint) {
            var n=Vector3.Cross(b-a,d-a).normalized;
            int i=Vertex(a,n,tint),j=Vertex(b,n,tint),k=Vertex(c,n,tint),l=Vertex(d,n,tint);
            Face(i,j,k);Face(i,k,l);
        }
        public void Ground(int u,int v,int e,int n,short[,] levels,Color32[,] shade) {
            int row=e-u+1,offset=pos.Count;
            for(int j=v;j<=n;j++)
                for(int i=u;i<=e;i++) {
                    int a=Max(0,i-1),b=Min(SkyWidth-1,i+1),c=Max(0,j-1),d=Min(SkyHeight-1,j+1);
                    float dx=(levels[j,b]-levels[j,a])*.01f/((b-a)*SkyStep);
                    float dz=(levels[d,i]-levels[c,i])*.01f/((d-c)*SkyStep);
                    // The two copied chunk-edge vertices use the same
                    // full-grid normal: no menu-sized rectangular shading seams.
                    Vertex(new Vector3(SkyX+i*SkyStep,levels[j,i]*.01f,SkyZ+j*SkyStep),
                        new Vector3(-dx,1,-dz).normalized,shade[j,i]);
                }
            for(int j=0;j<n-v;j++)
                for(int i=0;i<e-u;i++) {
                    int a=offset+i+row*j,b=a+row,c=a+1,d=b+1;
                    Face(a,b,c);Face(b,d,c);
                }
        }
        public int Count=>indices.Count/3;
        public Mesh Bake() {
            var mesh=new Mesh{name="Skyline context chunk"};
            mesh.SetVertices(pos);mesh.SetNormals(normal);mesh.SetColors(ink);mesh.SetTriangles(indices,0);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }

    static float SkylineGround(short[,] grid,V point) {
        float i=(point.x-SkyX)/SkyStep,j=(point.y-SkyZ)/SkyStep;
        int a=Clamp((int)i,0,SkyWidth-2),b=Clamp((int)j,0,SkyHeight-2);
        float u=Clamp01(i-a),v=Clamp01(j-b);
        return .01f*(u+v<=1?grid[b,a]*(1-u-v)+grid[b,a+1]*u+grid[b+1,a]*v:
            grid[b+1,a+1]*(u+v-1)+grid[b,a+1]*(1-v)+grid[b+1,a]*(1-u));
    }

    static void SkylineHouse(SkylineChunk mesh,short[,] level,V center,float width,float depth,
                             float angle,float rise,float peak,int tone) {
        float a=angle*Deg2Rad;
        V along=new(Cos(a),Sin(a)), left=new(-along.y,along.x);
        V aa=center-width*.5f*along-depth*.5f*left,bb=center+width*.5f*along-depth*.5f*left,
          cc=center+width*.5f*along+depth*.5f*left,dd=center-width*.5f*along+depth*.5f*left;
        float g0=SkylineGround(level,aa),g1=SkylineGround(level,bb),g2=SkylineGround(level,cc),g3=SkylineGround(level,dd);
        float top=Max(Max(g0,g1),Max(g2,g3))+rise;
        Vector3 Pos(V p,float y)=>new(p.x,y,p.y);
        Vector3 A=Pos(aa,top),B=Pos(bb,top),C=Pos(cc,top),D=Pos(dd,top);
        Color32 wall=skylinePaint[tone],roof=skylineRoof[tone];
        mesh.Quad(Pos(aa,g0-1.6f),A,B,Pos(bb,g1-1.6f),wall);
        mesh.Quad(Pos(bb,g1-1.6f),B,C,Pos(cc,g2-1.6f),wall);
        mesh.Quad(Pos(cc,g2-1.6f),C,D,Pos(dd,g3-1.6f),wall);
        mesh.Quad(Pos(dd,g3-1.6f),D,A,Pos(aa,g0-1.6f),wall);
        if(peak>.002f) {
            Vector3 L=Pos((aa+dd)*.5f,top+peak),R=Pos((bb+cc)*.5f,top+peak);
            mesh.Quad(A,L,R,B,roof);mesh.Quad(L,D,C,R,roof);
            mesh.Tri(A,D,L,wall);mesh.Tri(C,B,R,wall);
        } else mesh.Quad(A,D,C,B,roof);
    }

    void BuildSkyline() {
        skylineLayer=LayerMask.NameToLayer(SkylineLayerName);
        if(skylineLayer<0||cam.GetComponent<Skybox>()||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
        var source=Resources.Load<TextAsset>("SlunecnaSkyline");
        var finish=Resources.Load<Shader>("SkylineMassing");
        var composite=Resources.Load<Shader>("SkylineBackdrop");
        if(!source||!finish||!composite||!finish.isSupported||!composite.isSupported){
            if(source)Resources.UnloadAsset(source);return;
        }
        const int nx=(SkyWidth-2)/SkyChunk+1,nz=(SkyHeight-2)/SkyChunk+1;
        var groups=new SkylineChunk[nz,nx];
        try {
            var bytes=source.bytes;
            using var r=new BinaryReader(new MemoryStream(bytes,false));
            if(r.ReadUInt32()!=0x314b535a||r.ReadInt16()!=SkyX||r.ReadInt16()!=SkyZ||r.ReadInt16()!=SkyStep||
               r.ReadInt16()!=SkyWidth||r.ReadInt16()!=SkyHeight)
                throw new InvalidDataException("header");
            int houses=r.ReadUInt16();
            if(houses<1||houses>280||bytes.Length!=16+SkyWidth*SkyHeight*5+houses*15)
                throw new InvalidDataException("size or massing budget");
            var elevation=new short[SkyHeight,SkyWidth];var shade=new Color32[SkyHeight,SkyWidth];
            for(int j=0;j<SkyHeight;j++)
                for(int i=0;i<SkyWidth;i++) {
                    short y=r.ReadInt16();
                    if(y< -3000||y>26000)throw new InvalidDataException("height range");
                    elevation[j,i]=y;shade[j,i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),0);
                }
            for(int j=0;j<nz;j++)
                for(int i=0;i<nx;i++) {
                    var q=groups[j,i]=new SkylineChunk();
                    int u=i*SkyChunk,v=j*SkyChunk;
                    q.Ground(u,v,Min(u+SkyChunk,SkyWidth-1),Min(v+SkyChunk,SkyHeight-1),elevation,shade);
                }
            for(int i=0;i<houses;i++) {
                int x=r.ReadInt16(),z=r.ReadInt16(),width=r.ReadUInt16(),depth=r.ReadUInt16(),
                    angle=r.ReadInt16(),rise=r.ReadUInt16(),peak=r.ReadUInt16();
                int tone=r.ReadByte();
                // Match bake.py's actual quantized bounds, including the
                // up-to-3% height variation applied after the 22.5 m cap.
                if(x< -9400||x>13800||z< -10000||z>6550||width<38||width>1363||
                   depth<30||depth>570||Abs(angle)>900||rise<30||rise>232||peak>38||tone>=skylinePaint.Length)
                    throw new InvalidDataException("invalid roof bounds");
                V center=new V(x,z)*.1f;
                int u=FloorToInt((center.x-SkyX)/(SkyStep*SkyChunk)),
                    v=FloorToInt((center.y-SkyZ)/(SkyStep*SkyChunk));
                SkylineHouse(groups[v,u],elevation,center,width*.1f,depth*.1f,angle*.1f,rise*.1f,peak*.1f,tone);
            }
            foreach(var q in groups)skylineTriangles+=q.Count;
            if(skylineTriangles>16800)throw new InvalidDataException("triangle cap");
        } catch(Exception e) when (e is IOException||e is InvalidDataException) {
            Debug.LogWarning("SKYLINE: isolated vista rejected: "+e.Message);return;
        } finally {Resources.UnloadAsset(source);}

        skylineMaterial=new Material(finish);
        skylineBackdrop=new Material(composite);
        skylineRoot=new GameObject("Slunečná · pohledové pozadí");skylineRoot.SetActive(false);
        skylineRoot.transform.SetParent(transform,false);
        for(int j=0;j<nz;j++)
            for(int i=0;i<nx;i++) {
                var obj=new GameObject($"Skyline context {i}:{j}"){layer=skylineLayer};
                obj.transform.SetParent(skylineRoot.transform,false);
                var mesh=groups[j,i].Bake();skylineMeshes.Add(mesh);
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                var render=obj.AddComponent<MeshRenderer>();render.sharedMaterial=skylineMaterial;
                render.shadowCastingMode=ShadowCastingMode.Off;render.receiveShadows=false;
                render.lightProbeUsage=LightProbeUsage.Off;render.reflectionProbeUsage=ReflectionProbeUsage.Off;
                render.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            }
        skylineCamera=new GameObject("Slunečná · samotný kontext").AddComponent<Camera>();
        skylineCamera.enabled=false;
        skylineCamera.clearFlags=CameraClearFlags.SolidColor;
        skylineCamera.cullingMask=1<<skylineLayer;skylineCamera.nearClipPlane=SkylineNear;
        skylineCamera.farClipPlane=SkylineFar;skylineCamera.allowMSAA=false;skylineCamera.allowHDR=false;
        skylineCamera.allowDynamicResolution=false;skylineCamera.useOcclusionCulling=false;
        var setup=skylineCamera.GetUniversalAdditionalCameraData();
        setup.renderShadows=false;setup.renderPostProcessing=false;
        setup.requiresColorTexture=false;setup.requiresDepthTexture=false;setup.volumeLayerMask=0;
        skylineSkybox=cam.gameObject.AddComponent<Skybox>();
        skylineSkybox.material=skylineBackdrop;skylineSkybox.enabled=false;
        RenderPipelineManager.beginCameraRendering+=SkylineTint;
        Debug.Log($"SKYLINE: {groups.Length} context chunks / {skylineTriangles} triangles / no shadows, colliders or main clip change");
    }
}
