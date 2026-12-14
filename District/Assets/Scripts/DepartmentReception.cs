using UnityEngine;

sealed partial class Forms {
    // ZCK1 is already used by the street kits. Here vertices are local to
    // the existing interior, so only the floor datum needs to be added.
    public static bool AppendReception(Forms target,float deck){
        int first=target.pos.Count;
        if(!AppendKit("DepartmentReception",target))return false;
        for(int i=first;i<target.pos.Count;i++){
            var p=target.pos[i];p.y+=deck;target.pos[i]=p;
        }
        return true;
    }
}

public partial class District {
    static bool DepartmentArtBaseline=>System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-departmentArtBase")>=0;
    bool departmentReceptionLoaded;
    bool AddDepartmentReception(Forms main,Forms spots,float y){
        if(DepartmentArtBaseline||!Forms.AppendReception(main,y))return false;
        // A low reflected glow in the existing lighting batch. The fixture
        // itself is part of the one mesh, no dynamic light or extra canopy.
        spots.Spot(-9.6f,y+.052f,7.03f,3.54f,1.30f,0xffd69a,.24f);
        departmentReceptionLoaded=true;
        return true;
    }
}
