using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly V sportStairStart=new(668.4523f,1255.6344f);
    static readonly V sportStairAxis=(new V(672.9123f,1265.0006f)-sportStairStart).normalized;
    const int SportRisers=9;
    const float SportTreadStart=4.96f,SportTreadEnd=9.14f,SportTreadWidth=1.16f;
    static V SportStairPt(float run,float side)=>sportStairStart+run*sportStairAxis+side*Right(sportStairAxis);
    static float SportStairGrade(float run,float side){
        V p=SportStairPt(run,side);
        return Grade(p.x,p.y)+.112f;
    }
    float[] sportNosings;
    void BuildSportStairs(){
        var run=(SportTreadEnd-SportTreadStart)/SportRisers;
        // A measured downhill step_count=9 connector, not a fictional flat
        // road. Its broad landing is not split into extra shallow treads.
        sportNosings=new float[(SportRisers+2)*3];
        for(int i=0;i<SportRisers+2;i++){
            float s=i>SportRisers?9.72f:SportTreadStart+run*i;
            for(int j=0;j<3;j++)
                sportNosings[i*3+j]=SportStairGrade(s,(j-1)*SportTreadWidth)+(i>SportRisers?-.012f:.026f);
        }
        var b=new Forms();
        float Height(int row,int column)=>sportNosings[3*row+column];
        void Quad(Vector3 a,Vector3 c,Vector3 d,Vector3 e,int colour,int mat){
            b.Triangle(a,c,d,colour,mat);b.Triangle(d,e,a,colour,mat);
        }
        for(int i=0;i<=SportRisers;i++){
            float low=SportTreadStart+run*i,high=i==SportRisers?9.72f:low+run;
            for(int j=0;j<2;j++){
                float l=(j-1)*SportTreadWidth,r=j*SportTreadWidth;
                V a=SportStairPt(low,l),c=SportStairPt(high,l);
                V d=SportStairPt(high,r),e=SportStairPt(low,r);
                int step=i==SportRisers?i+1:i;
                int ink=i%2==0?0x9a9287:0xa0978c;
                Quad(P(a,Height(i,j)),P(c,Height(step,j)),P(d,Height(step,j+1)),P(e,Height(i,j+1)),ink,Stone);
                if(i==SportRisers)continue;
                Quad(P(d,Height(i,j+1)),P(c,Height(i,j)),P(c,Height(i+1,j)),P(d,Height(i+1,j+1)),0x81796f,Stone);
                // Nose follows the cross fall; no visible half-metre-thick
                // interpenetrating blocks at the bottom of the third tile.
                V h=SportStairPt(high-.064f,l),k=SportStairPt(high-.064f,r);
                Quad(P(h,Height(i,j)+.004f),P(c,Height(i,j)+.004f),P(d,Height(i,j+1)+.004f),P(k,Height(i,j+1)+.004f),
                     0xb4aa9d,Stone);
            }
            if(i==SportRisers)continue;
            // Side faces follow the ground; the bank never floats beside
            // the steps. Do not pave the existing grass outside the path.
            for(int sign=-1;sign<=1;sign+=2){
                int j=sign+1;float side=sign*SportTreadWidth;
                V a=SportStairPt(low,side),c=SportStairPt(high,side);
                var p=P(a,Height(i,j));var q=P(c,Height(i,j));
                var r=P(c,SportStairGrade(high,side)-.12f);var s=P(a,SportStairGrade(low,side)-.12f);
                if(sign==1)Quad(p,q,r,s,0x8c8275,Stone);else Quad(q,p,s,r,0x8c8275,Stone);
            }
        }
        for(int sign=-1;sign<=1;sign+=2){
            float side=sign*1.25f;
            Vector3 last=default;
            for(int i=0;i<4;i++){
                float t=4.84f+i*1.50f;
                V here=SportStairPt(t,side);float hi=SportStairGrade(t,side);
                var at=P(here,hi+.87f);
                b.Rod(P(here,hi-.07f),at,.027f,0x4c5758,0,8);
                b.Rod(P(here,hi+.006f),P(here,hi+.034f),.081f,0x6a6d68);
                if(i>0)b.Rod(last,at,.036f,0x4c5758,0,10);
                last=at;
                RoundBase(here,.047f);
            }
        }
        b.Finish("Sportovní • devět stupňů na svahu");
    }

    bool SportStairFloor(V p,out float h){
        h=0;
        if(sportNosings==null||sportovni==null||p.x<669||p.x>675||p.y<1259||p.y>1267)return false;
        V offset=p-sportStairStart;
        float t=V.Dot(offset,sportStairAxis),side=V.Dot(offset,Right(sportStairAxis));
        if(t<SportTreadStart||t>=9.72f||Abs(side)>SportTreadWidth)return false;
        int j=side<0?0:1;
        float u=Clamp01(side/SportTreadWidth-j+1);
        float Row(int k)=>Lerp(sportNosings[3*k+j],sportNosings[3*k+j+1],u);
        int i=(int)Clamp(FloorToInt((t-SportTreadStart)*SportRisers/(SportTreadEnd-SportTreadStart)),0,SportRisers);
        h=(i==SportRisers?Lerp(Row(i),Row(i+1),InverseLerp(SportTreadEnd,9.72f,t)):Row(i))+.004f;
        return true;
    }
}
