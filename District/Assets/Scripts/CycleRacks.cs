using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    bool cycleRacksProof;
    void CycleRackFrames(){
        if(delay-->0)return;
        var sites=new (string title,string key,V midpoint,V eye,int tris)[]{
            ("CycleRack 2:3","14",new(160.35f,216.28f),new(161.11f,211.5f),7128),
            ("CycleRack • UTB","utb",new(258,242.35f),new(259,237.55f),4210),
            ("CycleRack • Kongresové centrum","kongres",new(461.7f,-128.63f),new(461,-133.43f),7128),
            ("CycleRack • Sad Svobody","sad",new(506.7f,214.15f),new(506,209.35f),3722),
            ("CycleRack • Kino","kino",new(815.15f,180),new(810.35f,181),804)
        };
        if(stage>=sites.Length){
            Debug.Log("ROUTE PASS – five authored cycle-rack meshes and footprints");
            Application.Quit();return;
        }
        var site=sites[stage];
        var obj=GameObject.Find(site.title);
        var mesh=obj?obj.GetComponent<MeshFilter>()?.sharedMesh:null;
        V stand=site.key=="kino"?site.midpoint+V.right*.153f:site.midpoint;
        if(!mesh||mesh.GetIndexCount(0)!=3u*site.tris||!Solid(stand,.08f)){
            Debug.LogError($"RACK {site.title} missing mesh, unexpected triangles, or footprint");
            Application.Quit(2);return;
        }
        foot=focus=site.eye;hideHud=true;
        Draw(2);
        cam.fieldOfView=48;
        cam.transform.position=Ground(site.eye,1.66f);
        cam.transform.LookAt(Ground(site.midpoint,.55f));
        Shader.SetGlobalFloat("_Lift",0);
        Checkpoint(site.key);
    }
    void InstallCycleRacks(){
        var source=new Forms();
        if(!Forms.AppendKit("CycleRack",source))return;
        // The approved pair stays in its baked North coordinates.
        source.Finish("CycleRack 2:3");
        Block(160.35f,216.28f,4f,.64f);
        if(!source.HasRackParts){
            Debug.LogWarning("CycleRack layout changed. Check the three part ranges before reusing it.");
            return;
        }

        // Fictional forecourt details. Quarter turns keep Block axis-aligned.
        void Place(string name,float x,float z,int turn,int diamond,int step){
            V along=turn==0?V.right:turn==1?V.down:V.left;
            V back=-Right(along);
            source.RackAt(new V(x,z),along,back,diamond,step,Grade).Finish("CycleRack • "+name);
            void Footprint(float u,float v,float width,float depth){
                V p=new V(x,z)+along*u+back*v;
                if(turn==1)Block(p.x,p.y,depth,width);
                else Block(p.x,p.y,width,depth);
            }
            if(diamond!=0&&step!=0)Footprint(0,0,4,.64f);
            else if(diamond==0&&step==0)Footprint(0,.153f,3.04f,.18f);
            else {
                float side=diamond!=0?-1:1;
                Footprint(side*1.065f,0,1.87f,.64f);
                Footprint(-side*.695f,.153f,1.65f,.18f);
            }
        }
        Place("UTB",258,242.35f,2,0,0x985446);
        Place("Kongresové centrum",461.7f,-128.63f,0,0x803e51,0x719480);
        Place("Sad Svobody",506.7f,214.15f,2,0x496585,0);
        Place("Kino",815.15f,180,1,0,0);
    }
}

sealed partial class Forms {
    // AppendKit preserves Blender's first-use order. Data/CycleRack/check.py
    // verifies independent contiguous spans for the stand, diamond and step-through.
    public bool HasRackParts=>pos.Count==20244&&indices.Count==21384;

    public Forms RackAt(V site,V along,V back,int diamond,int step,System.Func<float,float,float> grade){
        var dst=new Forms();
        V origin=new(160.35f,216.28f);
        Quaternion yaw=Quaternion.LookRotation(new Vector3(back.x,0,back.y));
        for(int i=0;i<2331;i++){
            Vector3 p=pos[i];
            V q=site+(p.x-origin.x)*along+(p.z-origin.y)*back;
            dst.pos.Add(new(q.x,p.y+grade(q.x,q.y)-grade(p.x,p.z),q.y));
            dst.norm.Add(yaw*norm[i]);dst.colors.Add(colors[i]);dst.props.Add(props[i]);
        }
        for(int i=0;i<2412;i++)dst.indices.Add(indices[i]);

        // Undo the source pitch and seat each rigid bicycle between its new contacts.
        Vector3 Pivot(V mid,V axis,out float pitch){
            V a=mid-.54f*axis,b=mid+.54f*axis;
            float lo=grade(a.x,a.y),hi=grade(b.x,b.y);
            pitch=Mathf.Atan2(hi-lo,1.08f)*Mathf.Rad2Deg;
            return new(mid.x,.1f+(lo+hi)*.5f,mid.y);
        }
        void Bike(int start,int end,int first,int last,float offset,int enamel,int paint){
            if(paint==0)return;
            var from=Pivot(origin+V.right*offset,V.right,out float oldPitch);
            // At the congress centre the two front wheels face each other.
            float slot=diamond!=0&&step!=0?-offset:offset;
            var to=Pivot(site+along*slot,along,out float newPitch);
            var rotation=yaw*Quaternion.AngleAxis(newPitch-oldPitch,Vector3.forward);
            int shift=dst.pos.Count-start;
            for(int i=start;i<end;i++){
                dst.pos.Add(to+rotation*(pos[i]-from));
                dst.norm.Add(rotation*norm[i]);dst.props.Add(props[i]);
                var ink=colors[i];
                dst.colors.Add(((ink.r<<16)|(ink.g<<8)|ink.b)==enamel?Ink(paint):ink);
            }
            for(int i=first;i<last;i++)dst.indices.Add(indices[i]+shift);
        }
        Bike(2331,10610,2412,11166,-1.065f,0x207579,diamond);
        Bike(10610,20244,11166,21384,1.065f,0xd79540,step);
        return dst;
    }
}
