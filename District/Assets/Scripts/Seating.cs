using UnityEngine;
using static UnityEngine.Mathf;
public partial class District {
    readonly System.Collections.Generic.List<Figure> indoors=new();
    void CafeFigure(Look look,int fabric,float x,float z,float yaw,float height){
        // Use the same single skin variation draw per patron as the previous café.
        int variation=indoors.Count*7+1+(Random.value<.25f?1:0);
        Figure f=Dress(look,fabric,variation,height,look==Look.Server||look==Look.Guest?.91f:1);
        f.root.SetPositionAndRotation(new(x,.146f,z),Quaternion.Euler(0,yaw,0));
        f.root.SetParent(cafeGroup,false);indoors.Add(f);
        AtCafe(f);
    }
    void AtCafe(Figure f){
        bool seated=f.style!=Look.Server;
        float t=clock*(1.46f+.183f*Sin(f.seed))+f.seed;
        float nod=Sin(t),look=Cos(t*.62f);
        // Existing chairs have a cushion top of .719 m. Keep the pelvis against it at any scale.
        float pelvis=seated?.557f/f.scale+.097f:.963f;
        f.chest.localPosition=new(.011f*look,pelvis+.004f*nod,0);
        f.chest.localRotation=Quaternion.Euler((seated?8:4)+nod*1.6f,4*look,1.1f*nod);
        f.head.localRotation=Quaternion.Euler((seated?6:9)+4*nod,11*look,1.2f*nod);
        for(int i=0;i<2;i++){
            int side=i==0?-1:1;
            Plant(f,i,pelvis,seated?.392f+side*.037f:side*.049f,0,0,seated?2:0);
            float reach=(seated?-17:-11)+side*2+2*Sin(t+i);
            f.sleeve[i].localRotation=Quaternion.Euler(reach,0,side*(seated?7:4));
            f.arm[i].localRotation=Quaternion.Euler((seated?-91:-79)+side*3*nod,side*-11,0);
        }
    }
}
