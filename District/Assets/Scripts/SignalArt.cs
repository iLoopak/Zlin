using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // Faces read across the road. Call boxes face the waiting space on
    // their OWN side, not the carriageway. Positions are in Site coordinates.
    static (V post,V wait) BrezWalkWest=>(new(117.4f,-13.6f),new(117.14f,-12.77f));
    static (V post,V wait) BrezWalkEast=>(new(140.5f,-12.335f),new(139.7f,-12.6f));

    void BreznickaSignals(){
        // Group the lit lenses by circuit, not by signal. Three/four active
        // small meshes; posts, unlit lenses and stencils stay in the town batch.
        var circuits=new Forms[signalLights.Length];
        for(int i=0;i<circuits.Length;i++)circuits[i]=new Forms();
        SignalPost(circuits,new(109,-7),new(-1,.11f),0);
        SignalPost(circuits,new(140,10.3f),new(1,.29f),0,median:true);
        SignalPost(circuits,new(141,19.2f),new(1,.03f),0);
        SignalPost(circuits,new(137.1f,-17.35f),new(-.51f,-1),3);
        // Both landing posts look INTO the crossing; the waiting pedestrian
        // reads the far face, never a miniature copy of a vehicle light.
        void WalkHead((V post,V wait) here,V opposite){
            SignalPost(circuits,here.post,opposite-here.post,6,button:here.wait-here.post);
        }
        WalkHead(BrezWalkWest,BrezWalkEast.wait);
        WalkHead(BrezWalkEast,BrezWalkWest.wait);
        for(int i=0;i<circuits.Length;i++){
            circuits[i].Drape(Grade);
            var t=signalLights[i]=circuits[i].Finish("Březnická · okruh "+i,null,false,false);
            t.gameObject.SetActive((SignalMask(0)&(1<<i))!=0);
        }
        shownLights=SignalMask(0);
        BreznickaPaint();
    }

    void SignalPost(Forms[] lights,V p,V toward,int start,bool median=false,V button=default){
        const int frame=0x172125,lip=0x475254;
        bool ped=start==6;
        V eye=toward.normalized,side=Right(eye);
        float heading=Angle(eye),h=ped?2.54f:3.58f,span=ped?.9f:1.43f;
        Vector3 At(float x,float y,float depth)=>P(p+side*x+eye*depth,y);
        void Plate(float y,float z,float w,float height,float depth,int paint){
            V q=p+z*eye;
            town.Box(q.x,y,q.y,w,height,depth,paint,Metal,0,heading);
        }
        Post(town,p,h+span/2,false);RoundBase(p,.13f);
        foreach(float y in new[]{h-span*.38f,h+span*.38f}){
            town.Rod(P(p,y-.032f),P(p,y+.032f),.096f,lip);
            Plate(y,.102f,.097f,.073f,.18f,graphite);
        }
        // Pale reveal, folded steel back, black contrast surround.
        Plate(h,.166f,.596f,span,.058f,0xebebe0);
        Plate(h,.205f,.539f,span-.056f,.032f,frame);
        Plate(h,.26f,.432f,span-.148f,.144f,0x243138);
        if(ped){
            V face=button.normalized;
            V back=p+face*.117f,cap=p+face*.2f;
            town.Box(back.x,1.11f,back.y,.232f,.335f,.153f,frame,Metal,0,Angle(face));
            town.Box(cap.x,1.11f,cap.y,.19f,.287f,.07f,0xeaab25,Metal,0,Angle(face));
            town.Rod(P(p+face*.231f,1.12f),P(p+face*.258f,1.12f),.061f,graphite);
        }else PriorityPlate(p,eye,median,start==3);

        for(int i=0;i<(ped?2:3);i++){
            int ink=i==0?0xff3420:ped||i==2?0x17ed8d:0xffae1a;
            float y=h+((ped?.5f:1)-i)*.414f;
            var live=lights[start+i];
            // Recessed, dark when off; 2.45 keeps traffic lighting powered
            // in daylight (AtmosphereHooks). Short hoods don't hide the LED
            // from the normal oblique driving camera.
            town.Rod(At(0,y,.329f),At(0,y,.362f),.185f,frame,0,14);
            town.Rod(At(0,y,.359f),At(0,y,.37f),.156f,0x101419,0,14);
            if(!ped){
                live.Rod(At(0,y,.372f),At(0,y,.41f),.153f,ink,2.45f,16,.91f);
            }else{
                // Readable stop / walking figures on the far-side discs.
                float stride=i==0?.021f:.072f;
                Vector3 Led(float x,float up)=>At(x,y+up,.388f);
                live.Rod(At(0,y+.092f,.373f),At(0,y+.092f,.4f),.031f,ink,2.45f);
                live.Rod(Led(0,.053f),Led(0,-.033f),.029f,ink,2.45f,6);
                for(int s=-1;s<=1;s+=2){
                    live.Rod(Led(0,-.019f),Led(s*stride,-.113f),.018f,ink,2.45f,6);
                    live.Rod(Led(0,.035f),Led(s*(.037f+stride*.61f),i==0?-.029f:.022f*s),.016f,ink,2.45f,6);
                }
            }
            Vector3 back=default,front=default;
            for(int j=-4;j<=4;j++){
                float angle=j*PI/8;
                float x=.185f*Sin(angle),height=y+.185f*Cos(angle);
                var a=At(x,height,.35f);
                var b=At(x,height,.406f+.081f*Cos(angle));
                if(j>-4){
                    town.Facet(back,front,b,a,lip);
                    town.Facet(back,a,b,front,frame);
                }
                back=a;front=b;
            }
        }
    }

    // Geometric sign faces: primary-road diamond, give-way triangle,
    // pass right at the splitter. No texture, text atlas or point light.
    void PriorityPlate(V p,V eye,bool median,bool giveWay){
        V side=Right(eye);
        Vector3 Face(float x,float y,float d)=>P(p+x*side+d*eye,2.15f+y);
        if(median){
            town.Rod(Face(0,0,.074f),Face(0,0,.127f),.434f,0xf5f1da,0,20);
            town.Rod(Face(0,0,.126f),Face(0,0,.139f),.404f,0x1451af,0,20);
            // Driver's right is viewer's right, opposite the plate's tangent.
            void Line(float x,float y)=>town.Rod(Face(-.188f,-.187f,.166f),Face(x,y,.166f),.048f,0xfffcf0);
            Line(.195f,.191f);Line(-.182f,.049f);Line(.057f,-.182f);
            return;
        }
        void Border(float r,float d,int ink){
            if(giveWay){
                var a=Face(-r,.55f*r,d);var b=Face(r,.55f*r,d);var c=Face(0,-1.15f*r,d);
                town.Triangle(a,b,c,ink,Metal);town.Triangle(a,c,b,ink,Metal);
            }else{
                var a=Face(0,r,d);var b=Face(-r,0,d);var c=Face(0,-r,d);var e=Face(r,0,d);
                town.Facet(a,b,c,e,ink);town.Facet(e,c,b,a,ink);
            }
        }
        Border(.49f,.095f,0x636b69);
        Border(.474f,.104f,giveWay?0xbe2c26:0xf5f3e5);
        Border(giveWay?.313f:.326f,.112f,giveWay?0xf5f3e5:0x242829);
        if(!giveWay)Border(.304f,.12f,0xf7ba24);
    }

    // Shared by rendering and the native test's wheel-to-paint check.
    static readonly (V a,V b)[] breznickaBars={
        (new(eastBar+.49f,-5.95f),new(eastBar-.17f,1.84f)),
        (new(westBar+.96f,11.06f),new(westBar-.07f,18.05f)),
        (new(126.86f,-17.22f),new(135.36f,-18.54f))
    };

    void BreznickaPaint(){
        const int white=0xe6e1d4;
        foreach(var (a,b) in breznickaBars)Stripe(a,b,.392f,white);
        // DistrictKit owns seated cycle paint and the two segregated
        // landings. Without the kit leave the lane and stop bars intact.

        // Two separators keep three game lanes inside the tapered west arm.
        for(int k=0;k<2;k++){
            V cut=new(77,-.03f-k*3.35f);
            V taper=new(97,-2.48f-k*2.49f);
            V end=new(108,-1.86f-k*2.52f);
            Stripe(cut,taper,.125f);
            Stripe(taper,end,.125f);
        }
        // Direction stencils sit between those cuts. The indicated paths
        // are for the playable layout; only through traffic is simulated.
        LaneArrow(new(92,-.65f),new(1,-.06f),0);
        LaneArrow(new(92,-3.15f),new(1,-.06f),0);
        LaneArrow(new(92,-5.96f),new(1,.04f),1);
        LaneArrow(new(155,18.95f),new(-1,-.158f),0);
        LaneArrow(new(155,14.51f),new(-1,-.158f),-1);
        LaneArrow(new(123.26f,-28.3f),new(.42f,1),-1);
        LaneArrow(new(127.45f,-30.1f),new(.42f,1),1);
        Stripe(new(121.24f,-38.7f),new(130.9f,-18.49f),.12f);
    }

    void LaneArrow(V p,V direction,int turn){
        V along=direction.normalized,side=Right(along);
        V tail=p-along*2.05f;
        V tip=p+along*2.19f;
        if(turn!=0){
            Stripe(tail,p,.24f);
            tail=p;along=(side*turn+.35f*along).normalized;
            tip=p+along*1.03f;
        }
        float length=turn==0?1.54f:.69f;
        side=Right(along)*(turn==0?.46f:.42f);
        V end=tip-along*length;
        Stripe(tail,end+along*.11f,.24f);
        // Top only: same receiver and lift as the shaft. Winding upward.
        town.Triangle(P(end-side,.136f),P(tip,.136f),P(end+side,.136f),0xdedbc9,Paint);
    }
}
