using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
public partial class District {
    void Frontage(Forms b,bool ranniArt){
        const int teal=0x18534f,linen=0xffdb9c,brass=0xc08448;
        // Narrow striped canvas runs over each bay, leaving the cutaway opening clear.
        void Awning(float x,float z,float width,int count,int dir){
            for(int i=0;i<count;i++){
                float u=x+width*((i+.5f)/count-.5f);
                int tone=i%4==0?linen:teal;
                b.Box(u,2.911f,z+.91f*dir,width/count,.426f,.082f,tone,0,.115f,0,1,-.826f*dir);
                b.Box(u,2.64f,z+.91f*dir,width/count,.167f,.084f,tone);
                b.Orb(u,2.57f,z+.91f*dir,width/count*.506f,.066f,.047f,tone);
            }
            b.Box(x,3.129f,z+.096f*dir,width+.044f,.054f,.117f,brass,8);
        }
        var glassPanels=new Forms();
        foreach(float x in new[]{13.83f,17.5f,21.17f}){
            if(!ranniArt)Awning(x,-8.836f,3.424f,17,1);
            glassPanels.Box(x,1.67f,-8.835f,3.409f,2.103f,.026f,0xffffff);
            foreach(float edge in new[]{-1.636f,1.636f})b.Box(x+edge,1.67f,-8.814f,.086f,2.109f,.14f,teal);
            b.Box(x,.614f,-8.777f,3.34f,.134f,.237f,concrete,Stone);
            b.Box(x,2.017f,-8.775f,3.24f,.071f,.066f,teal);
            for(int j=-1;j<2;j++)b.Box(x+j*.853f,1.69f,-8.769f,.065f,2.049f,.073f,teal);
            pools.Spot(x,.149f,-8.618f,5.78f,3.218f,0xffb54c,.29f);
        }
        glassPanels.Finish("Výloha",cafeGroup,false,false).GetComponent<Renderer>().sharedMaterial=new Material(Resources.Load<Shader>("Glazing"));
        if(!ranniArt){
            b.Box(11,3.247f,-8.795f,3.786f,.661f,.141f,teal);
            Letter("R A N N Í",11,3.26f,-8.7f,.448f).rotation=Quaternion.Euler(0,180,0);
        }
        foreach(int sign in new[]{-1,1}){
            float x=11+sign*1.214f;
            if(!ranniArt){
                b.Rod(new(x,2.2f,-8.792f),new(x,2.2f,-8.521f),.046f,brass);
                b.Orb(x,2.214f,-8.507f,.132f,.193f,.132f,0xffc674,0,4);
            }
            pools.Spot(x,2.235f,-8.433f,1.067f,1.362f,0xffb158,.42f,true);
        }
        // A-board beside the entrance.
        Block(13.45f,-8.08f,.741f,.483f);
        foreach(int j in new[]{-1,1}){
            b.Box(13.45f,.672f,-8.08f+j*.212f,.741f,1.111f,.059f,brass,10,0,0,1,-.194f*j);
            b.Box(13.45f,.713f,-8.08f+j*.253f,.636f,.844f,.047f,0x1d3433,0,0,0,1,-.158f*j);
        }
        if(!ranniArt)Letter("KÁVA",13.45f,.81f,-7.77f,.128f).rotation=Quaternion.Euler(0,180,0);
        pools.Spot(13.45f,.159f,-8.08f,1.98f,1.56f,0x291e1a,.85f);
        foreach(float x in new[]{8.69f,17.02f}){
            float z=-8.137f;RoundBase(new UnityEngine.Vector2(x,z),.383f);
            b.Rod(new(x,.129f,z),new(x,.751f,z),.262f,0xa65d36,0,18,1.32f);
            b.Rod(new(x,.698f,z),new(x,.788f,z),.383f,0xc58356,0,18);
            for(int j=0;j<13;j++){
                var p=new Vector3(x+.256f*Cos(j*2.39f),.938f+.177f*Sin(j),z+.256f*Sin(j*2.39f));
                b.Orb(p.x,p.y,p.z,.21f,.31f,.216f,j%2==1?0x445923:0x719038,Leaf,.027f,7,5,.24f);
                b.LeafCluster(p,0x819d43,.55f,.21f);
            }
            pools.Spot(x,.142f,z,2.27f,2.23f,0x1f1314,.91f);
        }
    }
    const int tealBin=0x243b3d;
}
