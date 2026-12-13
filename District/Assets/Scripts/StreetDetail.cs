using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // Surface categories come from the same clipped polygons as the collision survey.
    int Surface(V p){
        int trail=TrailInk(p);if(trail!=0)return trail;
        V uv=Chart(p);
        if(uv.x<0||uv.x>=mapW||uv.y<0||uv.y>=mapH)return -1;
        return chartBytes[4*((int)uv.y*mapW+(int)uv.x)];
    }
    void Margins(V[] curb){
        var state=Random.state;Random.InitState(7681);
        var b=new Forms();
        float next=5;
        for(int i=0;i<curb.Length;i+=2){
            V a=curb[i],e=curb[i+1]-a;
            next-=e.magnitude;if(next>0)continue;
            next=R(13,31);
            V t=e.normalized,n=Right(t),p=a+e*.5f;
            if(Surface(p+n)!=137)n=-n;
            if(Surface(p+n)!=137)continue;
            p+=n*.42f;
            float angle=Angle(t);
            b.Box(p.x,.116f,p.y,.49f,.026f,.68f,0x262831,0,0,angle);
            for(int j=-4;j<=4;j++){
                V q=p+t*(j*.073f);
                b.Box(q.x,.137f,q.y,.468f,.019f,.029f,0x7f7973,0,0,angle);
            }
            Dab(p,1.34f,2);
            for(int j=0;j<20;j++){
                V q=p+t*R(-1.6f,1.6f)+n*R(-.26f,.19f);
                b.Box(q.x,.146f,q.y,.086f,.009f,.143f,j%2==0?0xc47724:0xa2451f,0,0,R(0,180));
            }
        }
        // Low foliage, grass tufts and seed heads stay on surveyed lawns.
        for(int row=0;row<5;row++){
            for(int j=0;j<1200;j++){
                V center=new(R(-123,333),R(-149+row*59,-90+row*59));
                if(Surface(center)!=27||Solid(center,.45f))continue;
                bool bed=(j%6)==0;
                int foliage=j%3==0?0x657236:j%3==1?0x485c34:0x777535;
                for(int k=0;k<(bed?13:5);k++){
                    V p=center+new V(R(-1.9f,1.9f),R(-.81f,.81f));
                    if(Surface(p)!=27)continue;
                    float h=bed?R(.19f,.43f):R(.09f,.19f);
                    if(bed){
                        b.Orb(p.x,h*.63f+.08f,p.y,.35f,h,.33f,foliage,Leaf,0,6,3,.18f);
                        Dab(p,1.18f,0,.68f);
                    }
                    for(int l=0;l<3;l++){
                        V q=p+Random.insideUnitCircle*.19f,t=F(R(0,360));
                        Vector3 tip=P(q+.122f*t,.12f+h*(bed?1.98f:1.28f));
                        b.Triangle(P(q+t*.072f,.12f),tip,P(q-t*.072f,.12f),l==0?0xc29c55:0x98a163,Leaf);
                        if(bed&&l==1)b.LeafCluster(tip,k%3==0?0xae371d:0xc2a04b,.31f,.1f);
                    }
                }
            }
            b.Drape(Grade);b.Finish("Podzim • pás "+row,null,false,false);b=new Forms();
        }
        Random.state=state;
    }
    void StreetCraft(){
        var state=Random.state;Random.InitState(323);
        // Rectangular tree pits, planted borders and enamel wayfinding fixed to existing fixtures.
        foreach(var p in new V[]{new(-22,33),new(31,18),new(99,46),new(97,54),new(251,16),new(284,18)}){
            town.Box(p.x,.119f,p.y,1.86f,.046f,1.86f,0x393834);
            for(int j=-6;j<=6;j++)town.Box(p.x+j*.136f,.15f,p.y,.058f,.025f,1.77f,0x666462);
            for(int j=-1;j<=1;j+=2)town.Box(p.x,.167f,p.y+j*.9f,1.89f,.075f,.079f,0xa0927d);
        }
        foreach(var p in new V[]{new(-82,18),new(-27,31.7f),new(147,96.4f),new(268,97),new(302,-53)}){
            town.Box(p.x,2.52f,p.y-.09f,.79f,.84f,.077f,concrete);
            town.Box(p.x,2.52f,p.y-.136f,.72f,.77f,.04f,0x1a4fa5);
            Letter("P",p.x,Grade(p.x,p.y)+2.53f,p.y-.172f,.56f);
        }
        foreach(var p in new V[]{new(218,-63),new(236,-71),new(258,-88),new(173,-89),new(214,98),new(31,96),new(89.9f,43),new(-94,94),new(29,25.9f),new(187,79)}){
            // The rim, not the narrow post hidden inside it, is at bumper height.
            RoundBase(p,.424f);
            town.Rod(P(p,.14f),P(p,.62f),.34f,0x684533,0,12,1.19f);
            town.Rod(P(p,.585f),P(p,.641f),.424f,iron,0,12);
            for(int j=0;j<14;j++){
                V q=p+.287f*F(j*137);
                town.Orb(q.x,R(.66f,.84f),q.y,.17f,.17f,.19f,j%4==0?0xb64321:0x526721,Leaf,.056f,6,4,.17f);
            }
        }
        foreach(var p in new V[]{new(-90.1f,16.7f),new(105.4f,95),new(120,-12),new(137,-12)}){
            if(p.x<0?atlasKit:districtKit)continue; // tactile strips follow the authored curb returns
            for(int s=-1;s<=1;s+=2){
                V q=p+V.right*(s*3.86f);
                town.Box(q.x,.143f,q.y,.62f,.029f,2.98f,0xbc8062,Stone);
                for(int j=-7;j<=7;j++)town.Box(q.x,.163f,q.y+j*.191f,.57f,.017f,.068f,0xe2bf8d);
            }
        }
        foreach(var p in new V[]{new(218,-37),new(214,98),new(222,56),new(218,-63),new(-20,94),new(98,96),new(109,19),new(57,26.8f)}){
            bool south=p.y<0;
            string text=south?"NÁMĚSTÍ PRÁCE":p.y>79?"J. A. BATI":p.y>50?"DESÁTÁ":"TŘÍDA T. BATI";
            town.Box(p.x,2.81f,p.y-.15f,2.25f,.46f,.082f,concrete);
            town.Box(p.x,2.81f,p.y-.199f,2.19f,.396f,.029f,0xa62921);
            Letter(text,p.x,Grade(p.x,p.y)+2.82f,p.y-.228f,.194f);
        }
        Random.state=state;
    }
}
