using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;
public partial class District {
    Material letters;
    Transform Letter(string value,float x,float y,float z,float size){
        var t=new GameObject(value).AddComponent<TextMesh>();
        t.transform.position=new(x,y,z);t.text=value;t.fontSize=96;t.characterSize=size*.14f;
        t.anchor=TextAnchor.MiddleCenter;t.fontStyle=FontStyle.Bold;t.color=Ink(0xffebbd);
        var r=t.GetComponent<MeshRenderer>();
        if(!letters)letters=new Material(Resources.Load<Shader>("Sign")){mainTexture=r.sharedMaterial.mainTexture};
        r.sharedMaterial=letters;if(placing)t.transform.SetParent(cafeGroup,false);return t.transform;
    }
    void Tree(float x,float z,float size){
        trees.Add(new(x,size,z));
        Dab(new(x,z),4.4f*size,0,.75f);
        Block(x,z,.44f,.44f);
        town.Rod(new(x,.05f,z),new(x,3.8f*size,z),.2f*size,0x493227,0,9,.48f);
        pools.Spot(x,.154f,z,5*size,4*size,0x150f14,.59f);
        int[] leaves={0x52632d,0xaf6825,0x475825,0x26432a,0x70742c};
        int col=leaves[Random.Range(0,leaves.Length)];
        for(int j=0;j<12;j++){
            float dx=Sin(j*2.39f)*R(.35f,1.39f),dz=Cos(j*2.39f)*R(.35f,1.39f);
            float h=R(3.21f,5.74f);
            var p=new Vector3(x+dx*size,size*h,z+dz*size);
            plants.Rod(new(x,size*1.94f,z),p,.081f*size,0x523729,0,5,.31f);
            plants.Orb(p.x,p.y,p.z,size*.95f,size*1.18f,size*.95f,col,Leaf,R(0,.19f),8,5,.24f);
        }
        for(int i=0;i<(size<1?42:88);i++){
            float v=R(-1,1),ang=R(0,6.283f),r=Sqrt(1-v*v)*size*R(1.66f,2.2f);
            float xx=x+Cos(ang)*r,zz=z+Sin(ang)*r,yy=size*(4.4f+v*2.15f);
            float shine=R(.02f,.36f)+v*.095f;
            plants.Orb(xx,yy,zz,.288f*size,.28f*size,.31f*size,col,Leaf,shine*.36f,5,4,.26f);
            plants.LeafCluster(new(xx,yy,zz),col,size,shine+.12f);
        }
        var keep=Random.state;
        for(int i=0;i<24;i++){
            float a=i*2.39996f,v=R(-.88f,1),r=Sqrt(1-v*v)*size*R(1.7f,2.52f);
            var tip=new Vector3(x+Cos(a)*r,size*(4.56f+v*2.38f),z+Sin(a)*r);
            var fork=new Vector3(x,size*2.11f,z);
            plants.Rod(fork,tip,.059f*size,0x382f25,0,5,.164f);
            for(int j=0;j<7;j++){
                var q=tip+Random.insideUnitSphere*size*.61f;
                plants.LeafCluster(q,j%3==0?0x46592a:col,size*R(.65f,1.43f),R(.014f,.19f));
            }
        }
        Random.state=keep;
        plants.Finish("Autumn crown").position=Vector3.up*Grade(x,z);
        plants=new Forms();
        for(int i=0;i<48;i++)
            town.Box(x+R(-2,2),.16f,z+R(-2,2),.091f,.016f,.153f,col,0,0,R(0,180));
    }
    // OSM 13061367862. The mapped tree predates the authored 3.40 m walk.
    static readonly V RanniWalkTree=new(1.476335f,28.259296f);
    void RanniTreeGrate(V p){
        const float edge=.45f,rim=.405f,opening=.233f;
        // Split at the local DMR cell edge so the finish stays within a
        // centimetre of the sloped paving. No collision beyond the trunk.
        void Panel(float x0,float z0,float x1,float z1,float y,int tint,int kind){
            void Span(float from,float to){
                var a=new Vector3(p.x+x0,y,p.y+from);var b=new Vector3(p.x+x0,y,p.y+to);
                var c=new Vector3(p.x+x1,y,p.y+to);var d=new Vector3(p.x+x1,y,p.y+from);
                town.Triangle(a,b,c,tint,kind);town.Triangle(a,c,d,tint,kind);
            }
            float split=28-p.y;
            if(z0<split&&split<z1){Span(z0,split);Span(split,z1);}
            else Span(z0,z1);
        }
        Panel(-edge,-edge,edge,edge,.104f,0x514438,0); // earth under the slots
        Panel(-edge,-edge,-rim,edge,.110f,0x827a6d,Stone);
        Panel(rim,-edge,edge,edge,.110f,0x827a6d,Stone);
        Panel(-rim,-edge,rim,-rim,.110f,0x827a6d,Stone);
        Panel(-rim,rim,rim,edge,.110f,0x827a6d,Stone);
        for(int i=-5;i<=5;i++){
            float x=i*.072f;
            if(Abs(x)>=opening)Panel(x-.014f,-rim,x+.014f,rim,.109f,0x6b6d65,Metal);
            else{
                float r=Sqrt(opening*opening-x*x);
                Panel(x-.014f,-rim,x+.014f,-r,.109f,0x6b6d65,Metal);
                Panel(x-.014f,r,x+.014f,rim,.109f,0x6b6d65,Metal);
            }
        }
    }
    void Bench(float x,float z)=>RegisterBench(new(x,z));
}
