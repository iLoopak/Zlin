using System.Collections.Generic;
using UnityEngine;
using Zlin.Vehicles;
using static UnityEngine.Mathf;

// Attach only to the independently driven car shell, never a shared
// parked/crowd/proxy mesh. A clone is created on the first marked panel.
[DisallowMultipleComponent]
public sealed class CarWearMesh : MonoBehaviour {
    MeshFilter surface;
    Mesh clean,patched;
    int[] lights; // four half-open vertex ranges packed as start/count
    readonly List<Vector2> baseFinish=new();
    readonly List<Vector2> finish=new();
    Vector3[] basePos,pos,baseNormal,normal;
    Color32[] baseColor,color;
    float width,half,belt;

    internal void Configure(int[] bulbRanges,float width,float half,float belt){
        surface=GetComponent<MeshFilter>();
        clean=surface.sharedMesh;
        lights=bulbRanges;this.width=width;this.half=half;this.belt=belt;
    }

    internal void Paint(BodyWear wear){
        if(!patched){
            patched=Instantiate(clean);
            patched.name=clean.name+" • panely";
            patched.MarkDynamic();
            basePos=clean.vertices;baseNormal=clean.normals;baseColor=clean.colors32;
            clean.GetUVs(0,baseFinish);
            pos=new Vector3[basePos.Length];normal=new Vector3[pos.Length];color=new Color32[pos.Length];
            finish.AddRange(baseFinish);
        }
        for(int i=0;i<pos.Length;i++){
            int material=RoundToInt(baseFinish[i].x);
            pos[i]=wear.Bend(basePos[i],width,half,belt,out float scuff,out var crease);
            normal[i]=crease.sqrMagnitude>.00001f?(baseNormal[i]+crease).normalized:baseNormal[i];
            // Body paint and the black, painted bumpers. Don't gray out panes,
            // red brake lamps or fittings everywhere near an active panel.
            color[i]=(material==12||material==0&&baseFinish[i].y==0)&&scuff>0
                ? Color32.Lerp(baseColor[i],new Color32(126,133,141,255),scuff*.86f) : baseColor[i];
            finish[i]=baseFinish[i];
        }
        for(int lamp=0;lamp<4;lamp++){
            if(!wear.Out(lamp))continue;
            int first=lights[2*lamp],end=first+lights[2*lamp+1];
            for(int i=first;i<end;i++){
                color[i]=lamp<2?new Color32(45,50,57,255):new Color32(65,30,30,255);
                finish[i]=new Vector2(baseFinish[i].x,0);
            }
        }
        patched.vertices=pos;patched.normals=normal;patched.colors32=color;patched.SetUVs(0,finish);
        // Displacement is capped and inward. Keep the clean outline for culling.
        patched.bounds=clean.bounds;
        surface.sharedMesh=patched;
    }

    internal void Restore(){
        if(!patched)return;
        surface.sharedMesh=clean;
        Destroy(patched);patched=null;
        basePos=pos=baseNormal=normal=null;baseColor=color=null;
        baseFinish.Clear();finish.Clear();
    }
    void OnDestroy(){
        if(patched)Destroy(patched);
        // Only this driveable rig ever owns its readable original.
        if(clean)Destroy(clean);
    }
}
