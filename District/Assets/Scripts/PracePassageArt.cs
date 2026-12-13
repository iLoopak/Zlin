using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    void BuildPracePassage(){
        var ground=new Forms();
        var sides=new Forms();
        var rails=new Forms();
        const int roadBed=0x6d7070,sidewalk=0xb3a99b,mortar=0x837d73;
        const int wrought=0x3f6b6b,stainless=0x96a7aa,rubberStrip=0x4f5653;
        Vector3 Deck(float across,float z,float lift=.1f){
            V p=OnSlot(across,z);
            return P(p,LaneGround(p.x,p.y)+lift);
        }
        Vector3 Walk(float across,float z,float add=.10f,float tread=float.NaN){
            V p=OnSlot(across,z);
            float y=float.IsNaN(tread)?LowLevel(p.x,p.y):StairHeight(across,tread);
            return P(p,y+add);
        }
        void Quad(Forms form,Vector3 a,Vector3 b,Vector3 c,Vector3 d,int finish,int mode){
            form.Triangle(a,b,c,finish,mode);
            form.Triangle(a,c,d,finish,mode);
        }
        void Strip(Forms f,float a,float b,float z,float zz,int tone,int material,float y,float fixedTread=float.NaN){
            var A=float.IsNaN(fixedTread)?Deck(a,z,y):Walk(a,z,y,fixedTread);
            var B=float.IsNaN(fixedTread)?Deck(a,zz,y):Walk(a,zz,y,fixedTread);
            var C=float.IsNaN(fixedTread)?Deck(b,zz,y):Walk(b,zz,y,fixedTread);
            var D=float.IsNaN(fixedTread)?Deck(b,z,y):Walk(b,z,y,fixedTread);
            Quad(f,A,B,C,D,tone,material);
        }

        for(float z=LowerSouth;z<LowerNorth;z+=.5f){
            float next=z+.5f;
            bool throat=z<StairSouth,steps=z>=StairSouth&&z<SouthSill;
            bool open=z<SouthSill||z>=NorthSill;
            float bound=throat?MouthBore:3;
            Strip(ground,-LowLane,LowLane,z,next,roadBed,Stone,.098f);
            float mid=(z+next)*.5f;
            V a=OnSlot(0,mid);
            // Old stair portals keep their own feet and visible treads.
            foreach(int s in new[]{-1,1}){
                float at=LowLane*s,edge=bound*s;
                float outside=edge-s*.085f;
                if(!throat){
                    float l=Min(s*(MouthBore+.019f),outside),r=Max(s*(MouthBore+.019f),outside);
                    Strip(ground,l,r,z,next,sidewalk,Stone,.10f,steps?mid:float.NaN);
                    if(steps){
                        Vector3 p=Walk(s*MouthBore+.001f*s,z,.101f,mid);
                        Vector3 q=Walk(outside,z,.101f,mid);
                        Vector3 u=Walk(s*MouthBore+.001f*s,z,.10f,mid-.5f);
                        Vector3 v=Walk(outside,z,.10f,mid-.5f);
                        // Face the descent, like the shallow contrasting tread nosing.
                        if(s==1)Quad(sides,u,p,q,v,mortar,Stone);
                        else Quad(sides,v,q,p,u,mortar,Stone);
                        sides.Rod(p+Vector3.up*.016f,q+Vector3.up*.016f,.034f,0xc0ad99,0,6);
                    }
                }
                // A formed channel separates lower cars from the narrower
                // stair floors. It lands exactly on both level floor slabs.
                float g=steps?LowLevel(Axis(mid)+s*(MouthBore+.22f),mid):LaneGround(a.x,mid);
                float y=LaneGround(Axis(mid)+at,mid);
                float cap=Max(g,y)+.14f,d=cap-y+.098f;
                V guide=OnSlot(s*(LowLane+.043f),mid);
                sides.Box(guide.x,y+d*.5f+.038f,mid,.117f,d+.042f,.511f,mortar,Stone,0,-3.148f);
                if(throat){
                    // The new centre cut is only wide enough for the lane.
                    // Its thin top lip replaces the disappearing grass edge.
                    V q=OnSlot(edge,mid);
                    float high=Max(.32f,Grade(q.x,q.y)-LaneGround(q.x,q.y)+.11f);
                    sides.Box(q.x,y+high*.5f,mid,.137f,high+.11f,.512f,mortar,Stone,0,-3.148f);
                    Strip(sides,Min(at,edge),Max(at,edge),z,next,mortar,Stone,.092f);
                }else{
                    // Close the tiny joint at the stair bank/floor. Do not
                    // place a second coplanar deck over the whole passage.
                    V p=OnSlot(s*(LowLane+.102f),mid);
                    sides.Box(p.x,cap-.045f,p.y,.174f,.123f,.51f,0xa99e8e,Stone,0,-3.148f);
                }

                float railSide=throat?s*(MouthBore-.018f):s*(MouthWalls-.237f);
                V x=OnSlot(railSide,mid),x0=OnSlot(railSide,z),x1=OnSlot(railSide,next);
                float base0=throat?Grade(x0.x,x0.y)+.148f:
                    StepSide(x0.x,z)&&steps?StairHeight(railSide,mid)+.124f:Max(LowLevel(x0.x,z),Mouth(x0)?Grade(x0.x,z)-.06f:LowLevel(x0.x,z))+.094f;
                float base1=throat?Grade(x1.x,x1.y)+.148f:
                    StepSide(x1.x,next)&&steps?StairHeight(railSide,mid)+.124f:Max(LowLevel(x1.x,next),Mouth(x1)?Grade(x1.x,next)-.06f:LowLevel(x1.x,next))+.094f;
                float vs=(base0+base1)*.5f;
                V wall=OnSlot(throat?edge:s*MouthWalls,mid);
                float floor=throat?LaneGround(wall.x,mid):LowLevel(wall.x,mid);
                float hi=Max(.46f,Grade(wall.x,mid)-floor+.32f);
                sides.Box(wall.x,floor+.038f+hi*.5f,mid,.15f,hi+.09f,.518f,mortar,Stone,0,-3.148f);
                if(open){
                    rails.Rod(P(x0,base0+1.01f),P(x1,base1+1.01f),.038f,stainless,0,7);
                    rails.Rod(P(x0,base0+.68f),P(x1,base1+.68f),.025f,wrought,0,6);
                    if(RoundToInt(z*2)%4==0)
                        rails.Rod(P(x,vs+.045f),P(x,vs+1.01f),.036f,wrought,0,7);
                }else if(RoundToInt(z*2)%8==0){
                    rails.Box(x.x,floor+1.12f,mid,.12f,.18f,.61f,0x645c4c,Metal,0,-3.148f);
                    rails.Box(x.x-s*.066f,floor+1.11f,mid,.068f,.093f,.49f,0xffd49a,0,1.64f,-3.148f);
                }
                if(open&&RoundToInt(z*2)%5==0){
                    V post=OnSlot(s*(LowLane+.088f),mid);
                    rails.Box(post.x,cap+.07f,post.y,.138f,.165f,.325f,0xc5ac78,Metal,0,-3.148f);
                    rails.Box(post.x,cap+.16f,post.y,.095f,.028f,.26f,0xd7ae72,0,.68f,-3.148f);
                }
            }

            // Lateral floor seams on the pitch, not painted zebra crossings.
            if(RoundToInt(z*2)%10==0)Strip(ground,-LowLane,LowLane,z+.046f,z+.086f,rubberStrip,Stone,.111f);
        }
        foreach(float z in new[]{LowerSouth+.26f,LowerNorth-.27f})
            for(int n=-7;n<=7;n++){
                float x=.215f*n;
                Strip(ground,x-.073f,x+.073f,z-.033f,z+.033f,0xc7ac79,Metal,.116f);
            }
        ground.Finish("Podchod • spojená podlaha a přiznané stupně",null,false,false);
        sides.Finish("Podchod • opěry a dělicí žlab",null,false,false);
        rails.Finish("Podchod • původní madla a světlo pod hranou",null,false,false);
    }
}
