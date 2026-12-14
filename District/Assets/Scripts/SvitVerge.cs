using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    bool svitVergeCheck,svitVergeWanted,svitVergeBuilt,svitVergePreservesContacts;
    // Witnesses at the ends of the five used turf bands, not points on the kerb.
    static readonly V[] SvitVergeWitnesses={
        new(249.7f,13),new(275.9f,10.12f),new(307.2f,7.24f),new(272.2f,27.64f),
        new(299,35.4f),new(313.3f,38.55f),new(267.32f,23.88f),new(308.66f,17.22f)
    };

    // Only the visual mesh path. No new terrain, blockers, lights or Random calls.
    void BuildSvitVerge(){
        var args=System.Environment.GetCommandLineArgs();
        svitVergeCheck=System.Array.IndexOf(args,"-streetTest")>=0
            &&System.Array.IndexOf(args,"-svitVergeCheck")>=0;
        svitVergeWanted=!svitVergeCheck||System.Array.IndexOf(args,"-svitVergeBaseline")<0;
        if(!svitVergeWanted&&!svitVergeCheck)return;
        var before=svitVergeCheck?SvitVergeContacts():default;
        if(svitVergeWanted){
            bool turf=true;
            foreach(var p in SvitVergeWitnesses)
                if(Surface(p)!=27||ZoneEdge(p)<1)turf=false;
            if(turf)svitVergeBuilt=Forms.LoadKit("SvitVerge",false);
            if(!svitVergeBuilt)Debug.LogWarning("SVIT VERGE: surveyed lawn witness or mesh unavailable. Existing vegetation retained.");
        }
        svitVergePreservesContacts=!svitVergeCheck||before==SvitVergeContacts();
        if(svitVergeCheck)Debug.Log($"SVIT VERGE art={svitVergeBuilt} walls={before.walls} parcels={before.parcels} contact={before.probe:x8} same={svitVergePreservesContacts}");
    }

    (int walls,int parcels,int trees,int loose,uint probe) SvitVergeContacts(){
        // Route-safe structural/state witness for native A/B, not a gameplay tick.
        // Include both travel corridors and the turf between them.
        uint probe=2166136261;
        for(int x=245;x<=317;x+=2)
        for(int z=5;z<=42;z+=2){
            V p=new(x+.24f,z+.35f);
            uint sample=(uint)Surface(p)*4u+(CanWalk(p)?1u:0u)+(CanDrive(p,95)?2u:0u);
            probe=unchecked((probe^sample)*16777619u);
        }
        return(walls.Count,parcels.Count,trees.Count,looseByWall.Count,probe);
    }

    void SvitVergeFrames(){
        if(delay-->0)return;
        if(!svitVergePreservesContacts||svitVergeBuilt!=svitVergeWanted){
            Debug.LogError("SVIT VERGE: art or contact witness failed.");
            Application.Quit(2);return;
        }
        if(stage>=3){
            Debug.Log("ROUTE PASS – Svit verge, unchanged surface and contact signature");
            Application.Quit();return;
        }
        var (label,eye,aim,height,fov)=stage switch{
            0=>("01-okraj",new V(248.5f,11.02f),new V(255.5f,13.4f),1.96f,56f),
            1=>("02-pod-korunami",new V(276.1f,16.3f),new V(282.8f,19.5f),2.09f,52f),
            _=>("03-paska",new V(274.5f,6.1f),new V(280.4f,17.6f),11.5f,56f)
        };
        foot=focus=eye;Draw(2);Shader.SetGlobalFloat("_Lift",0);
        cam.transform.position=Ground(eye,height);
        cam.transform.LookAt(Ground(aim,.57f));cam.fieldOfView=fov;
        if(atmosphere){
            atmosphere.RainSurfaceHeight=Grade(eye.x,eye.y);
            atmosphere.RainAnimationTime=7.2f;atmosphere.Refresh();
        }
        Checkpoint(label);
    }
}
