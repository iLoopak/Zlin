using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    void SportovniFacade(SportovniSheet pack){
        V[] ring=pack.home;
        var art=new Forms();
        float bottom=999,highest=-999;
        V centre=V.zero;
        foreach(V point in ring){
            float ground=Grade(point.x,point.y);
            bottom=Min(bottom,ground);highest=Max(highest,ground);
            centre+=point;
        }
        centre/=ring.Length;
        float top=Max(pack.top,highest+2.55f);
        const int pale=0xd7c8b7,plinth=0x797d74,edge=0x665b57,brown=0x915742,cap=0x64645b;
        for(int i=0;i<pack.roof.Length;i+=3)
            art.Triangle(P(pack.roof[i],top),P(pack.roof[i+1],top),P(pack.roof[i+2],top),cap,Roof);
        for(int i=0;i<ring.Length;i++){
            V a=ring[i],end=ring[(i+1)%ring.Length],t=(end-a).normalized,n=-Right(t);
            float len=D(a,end),turn=-Atan2(t.y,t.x)*Rad2Deg;
            void Panel(float x,float w,float y,float h,float depth,int paint,int mat=Stone,float glow=0){
                V p=a+x*t+n*depth;
                art.Elevation(P(p,y),P(p+t*w,y),h,paint,mat,glow);
            }
            void Bar(float x,float w,float y,float h,float offset,float d,int paint,int mat=Metal){
                V p=a+x*t+n*offset;
                art.Box(p.x,y,p.y,w,h,d,paint,mat,0,turn);
            }
            // One wall instead of both overlapping halves at X=668.
            Panel(0,len,bottom-1.6f,top-bottom+1.85f,0,pale);
            Bar(len*.5f,len,top+.23f,.096f,.019f,.23f,cap);
            if(len<2.8f)continue;
            Panel(0,len,top-.38f,.34f,.023f,brown,Brick);
            Panel(0,len,bottom-1.2f,Max(1f,top-8.55f-bottom)+1.2f,.032f,plinth);
            bool face=n.x<-.8f&&len>13;
            int bays=Max(1,RoundToInt(len/(face?3.68f:3.18f)));
            float bay=len/bays;
            for(int j=0;j<bays;j++){
                float mid=bay*(j+.5f);
                V at=a+mid*t;
                float floor=Grade(at.x,at.y);
                bool paneBand=face&&(j%4==1);
                for(int k=0;k<3;k++){
                    float y=top-.48f-(2-k)*2.66f;
                    float h=Min(1.48f,y-floor-.72f);
                    if(h<.43f)continue;
                    float w=bay*(paneBand?.64f:.58f);
                    float left=mid-w*.5f;
                    Panel(left-.056f,w+.112f,y-h-.053f,h+.106f,.049f,edge,Metal);
                    bool lit=((17*i+5*j+k)%11)==3;
                    Panel(left,w,y-h,h,.070f,lit?0xe9c5a0:0x436174,Window,lit?.50f:.018f);
                    Panel(mid-.034f,.068f,y-h,h,.088f,0xc0bcb2,Metal);
                    Panel(left-.11f,w+.22f,y-h-.116f,.108f,.096f,0xb5ab9d);
                    if((i*3+j+k)%5==0)Panel(left,w,y-h*.39f,h*.39f,.104f,0xbfb5ac);
                }
                if(len>18&&j%3==1)Bar(j*bay,.083f,top-2.95f,5.84f,.12f,.09f,edge);
            }
        }
        art.Box(centre.x,top+.45f,centre.y,2.4f,.90f,1.58f,plinth,Stone);
        art.Box(centre.x,top+.94f,centre.y,2.53f,.10f,1.71f,cap,Roof);
        art.Finish("Sportovní • společný plášť nad spojem");
    }
}
