using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    bool centreTest;
    int cityTarget;
    float cityStart;
    static readonly V[] centreLoop={
        new(318,-6.8f),new(349.6f,-16.4f),new(401.5f,-36.4f),new(454.4f,-54.9f),
        new(508.4f,-72.8f),new(697.6f,-136.4f),new(755,-154.9f),new(765,-157.6f),
        new(770,-157.2f),new(773.5f,-153.4f),new(785.7f,-112.2f),new(796.5f,-80.1f),
        new(814.5f,-28.6f),new(823,-9),new(839.1f,24),new(843,33),new(842,39),
        new(837,44.5f),new(815.2f,54.6f),new(714.3f,96.8f),new(660,119.8f),
        new(635.5f,126.3f),new(620,128),new(606,127.2f),new(576.2f,119.8f),
        new(416.4f,76),new(396.4f,69.6f),new(318.9f,49.5f)
    };
    // -centre -joinFrames: one deterministic view on each side of the
    // carriageway before the regular print-shop and full driving tests.
    // These are normal on-foot camera poses, not a second map renderer.
    int joinFrame;
    static readonly (string title,V p)[] joinViews={
        ("01-bati",new(333,48)),("02-stefanikova",new(334,-18)),
        ("03-south",new(334,-138)),("04-parking",new(334,109)),
        ("05-svit",new(93,143)),("06-desata",new(201,143)),
        ("07-deck-south",new(393,325)),("08-deck-north",new(380,539)),
        ("09-deck-west",new(371,542)),("10-deck-east",new(387,541)),
        ("11-approach",new(336,157))
    };
    bool CaptureJoin(){
        if(joinFrame>=joinViews.Length||System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-joinFrames")<0)return false;
        var (title,p)=joinViews[joinFrame++];
        foot=focus=p;Draw(2);
        Debug.Log($"JOINS {title} foot={foot} grade={Grade(p.x,p.y):F3}");
        CaptureFrame(System.IO.Path.Combine(folder,"join-"+title+".png"));
        delay=4;
        return true;
    }
    // -centre -joinPlay: the three reported in-game positions, using the
    // normal Follow camera. Keep the fixture separate from the driving test.
    void CapturePlayJoin(){
        switch(joinFrame++){
            case 0:
                driving=true;car=focus=new(184.1f,5.48f);yaw=79;
                break;
            case 1:
                driving=false;foot=focus=new(601.9f,202.95f);facing=13;
                break;
            case 2:
                foot=focus=new(672.3f,242.2f);facing=90;
                break;
            default:
                Application.Quit();return;
        }
        Draw(2);
        Debug.Log($"JOINS play-{joinFrame} point={Target} tilt={tilt:F1} yaw={bearing:F1} distance={zoom:F1}");
        CaptureFrame(System.IO.Path.Combine(folder,$"join-play-{joinFrame}.png"));
        delay=4;
    }
    bool skolniReady,skolniShotMode,skolniSwept;
    int skolniFrame;
    static readonly (V north,V middle,V south)[] skolniWalk={
        (new(570.8f,-86.9f),new(568.0758f,-92.85f),new(566.17f,-98.6f)),
        (new(585.9f,-92.03f),new(583.5365f,-98.025f),new(581.52f,-104.2f))
    };

    // During CentreStreets the original semantic chart is still readable;
    // the later check uses actual Solid() sweeps rather than chart colour.
    void BuildSkolniCrossings(){
        if(referenceDistrict)return;
        bool art=TrySkolniSignalArt()||Forms.LoadKit("SkolniCrossings",false);
        var args=System.Environment.GetCommandLineArgs();
        if(System.Array.IndexOf(args,"-centre")<0)return;
        skolniShotMode=System.Array.IndexOf(args,"-skolniFrames")>=0;
        skolniReady=art&&chartBytes!=null;
        if(!skolniReady)return;
        foreach(var (a,b,c) in skolniWalk)
            skolniReady&=Surface(a)==54&&Surface(b)==137&&Surface(c)==54;
        Debug.Log($"ŠKOLNÍ raw chart: separate asphalt and four paving landings = {skolniReady}");
    }
    bool CaptureSkolni(){
        if(!skolniShotMode||skolniFrame>=skolniWalk.Length)return false;
        int n=skolniFrame++;
        foot=focus=n==0?new V(575.65f,-102.45f):new V(585.9f,-92.03f);
        Orbit(0,0,true);Orbit(n==0?-5:-153,0,false);Draw(2);
        Debug.Log($"ŠKOLNÍ frame {n+1}: cam tilt={tilt:F1} bearing={bearing:F1} zoom={zoom:F1}");
        CaptureFrame(System.IO.Path.Combine(folder,$"skolni-{n+1:D2}.png"));
        delay=4;
        if(skolniFrame==skolniWalk.Length)Orbit(0,0,true);
        return true;
    }

    void CentreFrames(){
        if(delay-->0)return;
        if(stage==0&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-joinPlay")>=0){
            CapturePlayJoin();return;
        }
        if(stage==0){
            if(!referenceDistrict&&!skolniSwept){
                if(!skolniReady){Debug.LogError("ŠKOLNÍ crossing kit or raw survey missing");Application.Quit(2);return;}
                foreach(var (a,b,c) in skolniWalk)
                    if(!CheckLanding("Školní crossing",a,b,c)){Application.Quit(2);return;}
                skolniSwept=true;
            }
            if(CaptureSkolni()||CaptureJoin())return;
            if(!CheckLanding("Centrum frontage",new(609.57f,205.21f),new(607.23f,200.45f),
                new(605.41f,197),new(604.04f,189.01f))||
               !CheckLanding("Centrum forecourt",new(606.04f,217.08f),new(601.39f,209.33f),
                new(599.4f,204.95f),new(597.88f,201.2f),new(597.68f,198.24f),new(598.07f,197.12f),
                new(599,196.08f),new(600.32f,195.47f))||
               !CheckLanding("Zarámí",new(685,231.92f),new(682.93f,232.8f),new(674.13f,236.55f),
                new(658.81f,243.24f),new(655,244.9f))){
                Application.Quit(2);return;
            }
            int count=parcels.Count;
            PrintShop();
            if(count!=parcels.Count || !Solid(printCentre+printAxis*3.59f,.32f) ||
               !Solid(printCentre+printAxis*2.39f,.32f) || Solid(printCentre,.32f)){
                Debug.LogError("CENTRE print room registration or collision");Application.Quit(2);return;
            }
            float length=0;
            for(int i=1;i<centreLoop.Length;i++){
                V a=centreLoop[i-1],b=centreLoop[i];
                float len=D(a,b);length+=len;
                int steps=Mathf.CeilToInt(len/.25f);
                for(int j=0;j<=steps;j++){
                    V p=V.Lerp(a,b,j/(float)steps);
                    if(Solid(p,1.08f)){Debug.LogError($"CENTRE blocked lane {p}");Application.Quit(2);return;}
                }
            }
            Debug.Log($"CENTRE static sweep clear: {length:F1} m");
        }
        if(stage<=4){
            var v=new (string title,V p)[]{
                ("01-gahurova",new(390.5f,168.7f)),("02-zamek",new(505,201)),
                ("03-namesti",new(743,196)),("04-kongres",new(436,-48)),("05-plan",new(550,120))};
            foot=focus=v[stage].p;atlasOpen=stage==4;Draw(2);Checkpoint(v[stage].title);return;
        }
        if(stage==5){
            atlasOpen=false;foot=focus=printCentre+Right(printAxis)*7.4f;
            Draw(2);cityStart=clock;Checkpoint("06-tisk");return;
        }
        if(stage==8){
            car=focus=centreLoop[0];yaw=Angle(centreLoop[1]-car);foot=car+Right(F(yaw))*1.72f;
            cityStart=clock;cityTarget=1;
            Sim(new Controls{use=true});stage++;
            if(!driving){Debug.LogError("CENTRE could not enter");Application.Quit(2);}
            return;
        }
        for(int i=0;i<18;i++){
            if(++ticks>90*245){Debug.LogError($"CENTRE timeout {stage}/{cityTarget} foot={foot} car={car}");Application.Quit(2);return;}
            if(stage==6){
                if(D(foot,printCentre)<.18f){
                    Debug.Log($"CENTRE entered print shop in {clock-cityStart:F1} s");
                    Checkpoint("07-dilna");return;
                }
                Sim(new Controls{axes=-Right(printAxis)});
            }else if(stage==7){
                if(PrintDepth(foot)< -3.1f){Checkpoint("08-venku");return;}
                Sim(new Controls{axes=Right(printAxis)});
            }else{
                V aim=centreLoop[cityTarget];
                float dist=D(car,aim);
                if(cityTarget==centreLoop.Length-1 && dist<2){
                    Debug.Log($"CENTRE driven to {car} in {clock-cityStart:F1} s, contacts={collisions}");
                    if(collisions!=0){Debug.LogError("CENTRE route impact");Application.Quit(2);return;}
                    Debug.Log("CENTRE PASS – print shop, loop, geometry");Application.Quit();return;
                }
                if(dist<3.7f && cityTarget<centreLoop.Length-1)aim=centreLoop[++cityTarget];
                bool turn=(cityTarget>=6&&cityTarget<=9)||(cityTarget>=14&&cityTarget<=17);
                Sim(Drive(aim,turn?5.4f:dist<15?7:10.4f));
            }
            if(i%3==2)Draw(Step*3);
        }
    }
}
