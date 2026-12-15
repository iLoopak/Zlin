using UnityEngine;
using static Forms;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

sealed partial class Forms {
    // Tiny lit face only. Enabled exclusively by the opt-in proof driver,
    // not by standing, normal free-roam or Březnická's live signal clock.
    public void SkolniLed(Vector3 a,Vector3 b,Vector3 c,int ink){
        Triangle(a,b,c,ink,0);
        props[^3]=props[^2]=props[^1]=new(0,2.4f);
    }
}

public partial class District {
    static readonly (V baseAt,V toward,V press,bool motor)[] skolniMounts={
        (new(563.7732f,-97.3429f),new(0.54845f,0.83618f),new(0.94302f,-0.33273f),true),
        (new(567.3458f,-86.9472f),new(-0.08110f,-0.99671f),new(0.94302f,-0.33273f),true),
        (new(583.1611f,-91.8042f),new(-0.10459f,-0.99452f),new(0.94825f,-0.31753f),false),
        (new(583.9407f,-104.1515f),new(0.10277f,0.99471f),new(-0.94825f,0.31753f),false)
    };
    static readonly V skolniEast=new(.94830f,-.31736f);
    static bool SkolniArg(string name)=>System.Array.IndexOf(System.Environment.GetCommandLineArgs(),name)>=0;
    static readonly bool SkolniSignalProof=SkolniArg("-skolniSignalProof");
    Transform[] skolniLenses;
    bool skolniSignalReady;
    static readonly int[] skolniGlow={0xff361b,0xffae22,0x27ec82};
    static readonly int[] skolniGlass={0x69302c,0x665131,0x295249};
    static readonly V[] skolniStops={new(570.8f,-86.9f),new(568.0758f,-92.85f),new(566.17f,-98.6f),
        new(585.9f,-92.03f),new(583.5365f,-98.025f),new(581.52f,-104.2f)};

    bool TrySkolniSignalArt(){
        if(referenceDistrict||!SkolniArg("-skolniTrafficArt")||chartBytes==null)return false;
        foreach(var m in skolniMounts)if(Surface(m.baseAt) is not (27 or 54)){
            Debug.LogWarning("ŠKOLNÍ art: curb sample changed; using original crossing art.");return false;
        }
        if(!Forms.LoadKit("SkolniSSZPaint",false))return false;
        var props=new Forms();
        // Static non-emitting heads in a playtest. No fake green, controller
        // tick, additional patrol routes, buttons or phantom collisions.
        Forms[] lamps=SkolniSignalProof?new[]{new Forms(),new Forms(),new Forms(),new Forms(),new Forms()}:null;
        foreach(var (where,face,button,motor) in skolniMounts){
            float floor=Ground(where).y;
            SkolniPost(props,where,floor,motor?3.77f:2.96f);
            SkolniButton(props,where,button,floor);
            SkolniHousing(props,lamps,where,face,floor,2.52f,true);
            if(motor)SkolniHousing(props,lamps,where,-skolniEast,floor,3.23f,false);
        }
        props.Finish("Školní SSZ 15 · original heads and buttons",null,false,true);
        if(lamps!=null){
            skolniLenses=new Transform[lamps.Length];
            for(int i=0;i<lamps.Length;i++){
                skolniLenses[i]=lamps[i].Finish($"Školní static optical proof {i}",null,false,false);
                skolniLenses[i].gameObject.SetActive(false);
            }
        }
        skolniSignalReady=true;
        return true;
    }

    static void SkolniQuad(Forms g,Vector3 a,Vector3 b,Vector3 c,Vector3 d,int ink,int kind=0){
        g.Triangle(a,b,c,ink,kind);g.Triangle(a,c,d,ink,kind);
    }
    static void SkolniPost(Forms g,V at,float floor,float height){
        void Tube(float y0,float y1,float r0,float r1,int ink){
            for(int i=0;i<12;i++){
                float u=i*PI/6,v=(i+1)*PI/6;
                V a=new(Cos(u),Sin(u)),b=new(Cos(v),Sin(v));
                SkolniQuad(g,P(at+a*r0,floor+y0),P(at+a*r1,floor+y1),P(at+b*r1,floor+y1),P(at+b*r0,floor+y0),ink,Metal);
                g.Triangle(P(at,floor+y1),P(at+b*r1,floor+y1),P(at+a*r1,floor+y1),ink,Metal);
            }
        }
        Tube(-.015f,.075f,.112f,.09f,0x797970);
        Tube(.070f,.28f,.071f,.062f,0x717978);
        Tube(.265f,height,.061f,.061f,0x9ca5a3);
    }
    static void SkolniShell(Forms g,V p,V front,float y,float w,float h,float z0,float z1,int ink,int back){
        V right=Right(front);
        Vector3 Pos(V t,float z)=>P(p+t.x*right+z*front,y+t.y);
        float x=w*.5f,t=h*.5f,bevel=Min(x*.29f,.048f);
        var ring=new V[]{new(-x+bevel,-t),new(x-bevel,-t),new(x,-t+bevel),new(x,t-bevel),
                        new(x-bevel,t),new(-x+bevel,t),new(-x,t-bevel),new(-x,-t+bevel)};
        for(int i=0;i<ring.Length;i++){
            V a=ring[i],b=ring[(i+1)%ring.Length];
            g.Triangle(Pos(V.zero,z1),Pos(a,z1),Pos(b,z1),ink,Metal);
            g.Triangle(Pos(V.zero,z0),Pos(b,z0),Pos(a,z0),back,Metal);
            SkolniQuad(g,Pos(b,z1),Pos(a,z1),Pos(a,z0),Pos(b,z0),back,Metal);
        }
    }
    static void SkolniButton(Forms g,V pole,V face,float floor){
        float y=floor+1.12f;
        SkolniShell(g,pole,face,y,.145f,.222f,.029f,.117f,0xad842d,0x43504f);
        SkolniShell(g,pole,face,y,.096f,.121f,.117f,.131f,0xdeb54b,0x6e5526);
        SkolniShell(g,pole,face,y-.019f,.049f,.052f,.13f,.145f,0x2d3536,0x41494b);
    }
    static void SkolniHousing(Forms body,Forms[] bulbs,V pole,V face,float floor,float height,bool ped){
        V normal=face.normalized,right=Right(normal);
        float size=ped?.102f:.133f,spacing=ped?.246f:.301f,h=ped?.626f:.984f,w=ped?.309f:.391f,cy=floor+height;
        // Real hardware class, originally modelled here: warm grey back
        // panel, edge seam, short arced visors and recessed optical discs.
        SkolniShell(body,pole,normal,cy,w*.63f,h*.52f,.022f,.099f,0x56605e,0x525b59);
        SkolniShell(body,pole,normal,cy,w,h,.067f,.238f,0x252d2d,0x414a49);
        SkolniShell(body,pole,normal,cy,w-.034f,h-.054f,.235f,.252f,0x1d2426,0x68706d);
        Vector3 At(float x,float y,float z)=>P(pole+x*right+z*normal,y);
        void Disc(Forms g,float y,float depth,float r,int ink,bool lit){
            const int segments=20;
            for(int segment=0;segment<segments;segment++){
                float a=segment*2*PI/segments,b=(segment+1)*2*PI/segments;
                var u=At(r*Cos(a),y+r*Sin(a),depth);var v=At(r*Cos(b),y+r*Sin(b),depth);
                if(lit)g.SkolniLed(At(0,y,depth),u,v,ink);else g.Triangle(At(0,y,depth),u,v,ink,0);
            }
        }
        int count=ped?2:3;
        for(int i=0;i<count;i++){
            int color=ped&&i==1?2:i;
            float y=cy+((count-1)*.5f-i)*spacing;
            Disc(body,y,.256f,size+.012f,0x535f5d,false);
            Disc(body,y,.262f,size,0x171d1e,false);
            Disc(body,y,.266f,size*.88f,skolniGlass[color],false);
            Disc(body,y-.003f,.267f,size*.69f,skolniGlass[color]-0x0b0b09,false);
            for(int k=0;k<12;k++){
                float a=k*PI/12,b=(k+1)*PI/12;
                Vector3 Rim(float t,float r,float setback)=>At(r*Cos(t),y+r*Sin(t),.262f+setback);
                float aTip=.047f+.099f*Sin(a),bTip=.047f+.099f*Sin(b);
                var q=Rim(a,size+.009f,0);var r=Rim(b,size+.009f,0);
                var s=Rim(b,size+.009f,bTip);var t=Rim(a,size+.009f,aTip);
                SkolniQuad(body,q,t,s,r,0x303838,Metal);
                SkolniQuad(body,t,q,r,s,0x192022);
            }
            if(bulbs==null)continue;
            var lamp=bulbs[ped?3+i:i];
            if(!ped){Disc(lamp,y,.280f,size*.84f,skolniGlow[i],true);continue;}
            // Avoid a generic coloured traffic dot for the actual crossing
            // heads. Red figure stands upright; green has a readable stride.
            float z=.281f;int led=skolniGlow[color];
            for(int j=0;j<12;j++){
                float a=j*PI/6,b=(j+1)*PI/6;
                lamp.SkolniLed(At(0,y+.056f,z),At(.020f*Cos(a),y+.056f+.020f*Sin(a),z),At(.020f*Cos(b),y+.056f+.020f*Sin(b),z),led);
            }
            void Line(V a,V b,float r){
                V s=new V(a.y-b.y,b.x-a.x).normalized*r;
                Vector3 L(V v)=>At(v.x,y+v.y,z);
                lamp.SkolniLed(L(a+s),L(a-s),L(b-s),led);lamp.SkolniLed(L(a+s),L(b-s),L(b+s),led);
            }
            Line(new(0,.026f),new(0,-.013f),.016f);
            if(color==0){
                Line(new(-.01f,-.002f),new(-.025f,-.060f),.007f);Line(new(.01f,-.002f),new(.025f,-.060f),.007f);
                Line(new(-.014f,.026f),new(-.033f,-.012f),.006f);Line(new(.014f,.026f),new(.033f,-.012f),.006f);
            }else{
                Line(new(-.003f,-.009f),new(-.051f,-.058f),.007f);Line(new(.004f,-.008f),new(.050f,-.051f),.007f);
                Line(new(-.011f,.027f),new(-.045f,.004f),.006f);Line(new(.011f,.029f),new(.043f,.015f),.006f);
            }
        }
    }

    // Proof only. A swept landing is not a pedestrian route. Count each
    // actor once, even when it shares its entire path with other cars.
    void ReportSkolniCoverage(){
        int motors=0,walkers=0,east=0,west=0,other=0,localFoot=0;
        V origin=skolniStops[1],axis=skolniStops[4]-origin;
        float length=axis.magnitude;
        V along=axis.normalized,across=Right(along);
        foreach(var a in crowd){
            if(a.person)walkers++;else motors++;
            float span=a.boulevard||a.bus||a.hill!=null?a.Span:a.length;
            float lo=999,hi=-999;
            bool forward=true,backward=true;
            for(float q=0;q<span;q+=.10f){
                V delta=a.At(q)-origin;
                float s=V.Dot(along,delta),offset=Abs(V.Dot(across,delta));
                if(s< -23||s>39||offset>18)continue;
                lo=Min(lo,s);hi=Max(hi,s);
                if(a.person)continue;
                V dir=(a.At(q+.1f)-a.At(q-.1f)).normalized;
                float heading=V.Dot(dir,along)*Sign(a.rate);
                forward&=offset<=5&&heading>.98f;
                backward&=offset<=5&&heading< -.98f;
            }
            if(lo>hi)continue;
            if(a.person)localFoot++;
            else if(forward&&lo<=-10&&hi>=length+10)east++;
            else if(backward&&lo<=-10&&hi>=length+10)west++;
            else other++;
        }
        Debug.Log($"ŠKOLNÍ SSZ 15: motor actors east={east} west={west} other={other} of {motors}; local walkers={localFoot}/{walkers}; landing probes are not NPCs. No local controller.");
    }

    void SkolniSignalFrames(){
        if(delay-->0)return;
        bool expected=SkolniArg("-skolniTrafficArt")&&!referenceDistrict;
        void Fail(string why){Debug.LogError("ŠKOLNÍ SSZ 15: "+why);Application.Quit(2);}
        if(stage==0){
            if(skolniSignalReady!=expected||expected&&skolniLenses==null){Fail("wrong paint/heads or missing fit");return;}
            foreach(var m in skolniMounts)if(Solid(m.baseAt,.12f)||Occupied(m.baseAt,.12f)){
                Fail("existing fixture overlaps surveyed mount "+m.baseAt);return;
            }
            for(int n=0;n<6;n+=3)for(int k=0;k<2;k++)for(int s=0;s<=30;s++){
                V p=V.Lerp(skolniStops[n+k],skolniStops[n+k+1],s/30f);
                if(Solid(p,.42f)){Fail("existing pedestrian line obstructed "+p);return;}
            }
            ReportSkolniCoverage();
        }
        if(stage>=3){
            if(skolniLenses!=null)foreach(var x in skolniLenses)x.gameObject.SetActive(false);
            Debug.Log("ROUTE PASS – ŠKOLNÍ SSZ 15: 4 grounded mounts; 2 landing sweeps; original motion and signal clock untouched; static optical proof only.");
            Application.Quit();return;
        }
        if(skolniLenses!=null){
            for(int i=0;i<skolniLenses.Length;i++)skolniLenses[i].gameObject.SetActive(stage switch{
                0=>i is 0 or 4, // parked proof: vehicle red and pedestrians green
                1=>i is 2 or 3, // through proof: vehicle green and pedestrians red
                _=>false          // actual ordinary mode: neutral, no false control
            });
        }
        driving=below=false;hideHud=true;velocity=walkMotion=V.zero;
        foot=focus=stage==2?new(561.8f,-97.4f):new(569.85f,-87.5f);
        if(stage==2){
            // This third frame uses the ordinary play camera (no override).
            facing=68;Orbit(0,0,true);Orbit(34,0,false);Draw(2);
            Checkpoint("03-volna-jizda");return;
        }
        var (name,where,h,look,g)=stage==0?
            ("01-vjezd-a-pricna-cara",new V(551.3f,-87.9f),1.46f,new V(570.0f,-93.55f),1.14f):
            ("02-skolni-prechod-pesinde",new V(584.76f,-91.02f),1.59f,new V(582.75f,-102.3f),1.56f);
        Draw(2);
        Vector3 eye=Ground(where,h),aim=Ground(look,g);
        cam.fieldOfView=stage==0?48:53;cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye,Vector3.up));
        Checkpoint(name);
    }
}
