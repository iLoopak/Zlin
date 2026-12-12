using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District : MonoBehaviour
{
    const float Step=1f/90;
    static Vector3 P(V p,float y=0)=>new(p.x,y,p.y);
    static V F(float degrees)=>new(Sin(degrees*Deg2Rad),Cos(degrees*Deg2Rad));
    static V Right(V d)=>new(d.y,-d.x);
    static float Angle(V d)=>Atan2(d.x,d.y)*Rad2Deg;
    static float D(V a,V b)=>(a-b).magnitude;
    V foot=new(-13.4f,36.1f), car=new(-21.1f,27.8f), velocity, focus;
    float facing=124, yaw=180,speed,accumulator,clock,stride,steer;
    bool driving, interact;
    string warning;
    float warned;
    Camera cam;
    Transform human,auto;
    readonly List<Rect> walls=new();
    class Agent {
        public V p,d;
        public float travel,rate;
        public Figure walker;
        public int row;
        public bool person,bus,boulevard,articulated;
        public BusRig rig;
        public float half=2.14f,width=.94f;
        public Transform model;
        public V[] route;
        public float length;
        public float Span=>row==1?540:522;
        static V FactoryAxis(float u){
            if(u<=302)return new(u,Street(u,1));
            if(u<=314){
                float a=(u-302)*.1309f;
                return new(302+8.9f*Sin(a),94.5f-8.9f*Cos(a));
            }
            return new(310.9f+Max(0,u-349)*.292f,94.5f+u-314);
        }
        public V At(float s) {
            if(bus||boulevard){
                float x=Repeat(s,Span)-154;
                if(row==1){
                    var tangent=(FactoryAxis(x+.4f)-FactoryAxis(x-.4f)).normalized;
                    return FactoryAxis(x)+Right(tangent)*(rate<0?-1.77f:1.77f);
                }
                return new(x,bus?BusZ(x):EastZ(x));
            }
            s=Repeat(s,length);
            for(int i=1;i<route.Length;i++){
                float l=D(route[i],route[i-1]);
                if(s<=l){
                    V q=V.Lerp(route[i-1],route[i],s/l);

                    return q;
                }
                s-=l;
            }
            return route[0];
        }
        public void Place(){
            p=At(travel);
            d=(At(travel+.38f)-At(travel-.38f)).normalized;
            if((bus||boulevard)&&d.x<0)d=-d;
            if(rate<0)d=-d;
        }
    }
    readonly List<Agent> crowd=new();
    V Target=>driving?car:foot;
    bool Inside=>!driving && cafeRoom.Contains(foot);
    static readonly Rect cafeRoom=new(-19.7f,39.85f,15,9);
    void Block(float x,float z,float w,float h){
        if(placing){x=3.3f-x;z=30.85f-z;}
        walls.Add(new(x-w/2,z-h/2,w,h));
    }
    static bool Hits(V p, float r,Rect b){
        float x=Clamp(p.x,b.xMin,b.xMax)-p.x,z=Clamp(p.y,b.yMin,b.yMax)-p.y;
        return x*x+z*z<r*r;
    }
    static bool HitsCar(V p,float r,V q,V d,float half=2.14f,float width=.94f){
        var v=p-q;
        float x=Max(0,Abs(V.Dot(v,Right(d)))-width),z=Max(0,Abs(V.Dot(v,d))-half);
        return x*x+z*z<r*r;
    }
    bool Solid(V p,float r){
        if(p.x< -124+r || p.x>334-r || p.y< -150+r || (p.x<86+r&&p.y< -22+r) || p.y>145-r)return true;
        foreach(var ring in parcels)if(Touches(p,r,ring))return true;
        foreach(var b in walls)if(Hits(p,r,b))return true;
        return false;
    }
    bool Occupied(V p,float r,Agent skip=null){
        foreach(var a in crowd)if(a!=skip){
            if(a.person ? D(a.p,p)<r+.31f : HitsCar(p,r,a.p,a.d,a.half,a.width))return true;
        }
        return false;
    }
    bool CanWalk(V p,float r=.32f){
        if(!PassageClear(p,r))return false;
        if(below&&Slot(p)&&!Mouth(p))return true;
        return !Solid(p,r)&&!HitsCar(p,r,car,F(yaw))&&!Occupied(p,r);
    }
    bool CanDrive(V p,float heading){
        V d=F(heading);
        for(int i=-1;i<=1;i++){
            V q=p+d*(i*1.23f);
            if((Slot(q,1.1f)&&Mouth(q))||(Abs(q.x-204.5f)<3&&q.y>60&&q.y<76)||Hits(q,1.1f,cafeRoom)||Solid(q,1.04f)||Occupied(q,1.04f))return false;
        }
        return true;
    }
    bool NearCar=>!below&&HitsCar(foot,1.48f,car,F(yaw));
    void Warn(string s){warning=s; warned=clock+1.6f;}
    void Use(){
        if(!driving){
            if(!NearCar)return;
            if(!rode){drivingIntro=clock+6;rode=true;}
            BeginDoor(foot);driving=true;velocity=V.zero;stride=0;
        }else{
            if(Abs(speed)>1.3f){Warn("Nejdřív zabrzdi");return;}
            V d=F(yaw);
            foreach(float side in new[]{1,-1,1.35f,-1.35f,0f})
            foreach(float offset in new[]{.25f,-.7f,1.3f,-1.5f,-3f,3f}){
                V p=car+Right(d)*side*1.73f+d*offset;
                if(!CanWalk(p,.44f))continue;
                if(Solid(V.Lerp(car,p,.68f),.34f))continue;
                if(Slot(p)&&Mouth(p))continue;
                BeginDoor(p);foot=p;facing=Angle(p-car);driving=false;speed=steer=0;return;
            }
            Warn("U dveří není místo");
        }
    }
    struct Controls {public V axes; public bool shift,brake,use;}
    void Sim(Controls c){
        clock+=Step;
        if(c.use)Use();
        if(driving){
            float gas=c.axes.y;
            float target=gas>0?15:gas<0?-6:0;
            float accel=c.brake?20:gas*speed<0?14:gas==0?4.7f:7.6f;
            speed=MoveTowards(speed,c.brake?0:target,accel*Step);
            steer=MoveTowards(steer,c.axes.x,Step*8);
            float next=yaw+steer*Sign(speed)*Min(110,Abs(speed)*22)*Step;
            V p=car+F(next)*speed*Step;
            if(CanDrive(p,next)){car=p;yaw=next;}
            else if(CanDrive(car+F(yaw)*speed*Step,yaw))car+=F(yaw)*speed*Step;
            else speed=0;
        }else{
            velocity=V.MoveTowards(velocity,c.axes.normalized*(c.shift?6.4f:3.35f),Step*32);
            V start=foot;
            var dx=new V(velocity.x*Step,0);var dz=new V(0,velocity.y*Step);
            if(CanWalk(foot+dx))foot+=dx;
            if(CanWalk(foot+dz))foot+=dz;
            below=Slot(foot)&&(below||Mouth(foot));
            if(velocity.sqrMagnitude>.02f)facing=MoveTowardsAngle(facing,Angle(velocity),Step*720);
            stride+=D(start,foot)*4.3f;
        }
        foreach(var a in crowd){
            bool blocked=false;
            for(int i=0;i<3;i++){
                float lead=a.person?.35f:a.half-.16f;
                V ahead=a.At(a.travel+(a.rate<0?-1:1)*(lead+i*(a.person?.21f:.88f)));
                float margin=a.person?.38f:a.width+.08f;
                if((!driving&&!below && D(ahead,foot)<margin+.45f)||HitsCar(ahead,margin,car,F(yaw))||Occupied(ahead,margin,a)){blocked=true;break;}
            }
            if(!blocked){V prev=a.p;a.travel+=a.rate*Step;a.Place();if(linkTest)CheckCrossing(a,prev);}
        }
    }
    void AddRoute(float x,float z,float width,float depth,int count,bool walk,bool reverse=false){
        float radius=walk?Min(1.2f,Min(width,depth)*.48f):5.5f;
        var points=new List<V>();
        for(int k=0;k<4;k++){
            V corner=new(x+(k<2?1:-1)*(width/2-radius),z+(k==0||k==3?-1:1)*(depth/2-radius));
            for(int j=0;j<=10;j++)points.Add(corner+F(180-k*90-j*9)*radius);
        }
        points.Add(points[0]);if(reverse)points.Reverse();
        float length=0;
        for(int i=1;i<points.Count;i++)length+=D(points[i-1],points[i]);
        for(int i=0;i<count;i++){
            var a=new Agent{travel=length*(i+.22f)/count,route=points.ToArray(),length=length,person=walk,rate=walk?1.23f:6.1f};
            a.Place();crowd.Add(a);
        }
    }
    void Start(){
        Application.targetFrameRate=60;
        cam=new GameObject("Follow").AddComponent<Camera>();cam.tag="MainCamera";
        cam.gameObject.AddComponent<AudioListener>();
        cam.nearClipPlane=.5f;cam.farClipPlane=170;
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-link")>=0){foot=new(141.3f,89.3f);car=new(139.5f,89.3f);}
        focus=foot;
        AddRoute(-64,73.94f,31,1.52f,4,true);
        AddRoute(1.45f,51,1.67f,48,6,true);
        AddRoute(88.3f,48,1.62f,52,5,true,true);
        AddRoute(46,93.94f,76,.93f,6,true);
        AddRoute(198,94.03f,168,1.02f,12,true,true);
        AddRoute(227,53,60,2.7f,5,true);
        AddRoute(304.5f,116,1.54f,29,3,true);
        AddRoute(-25,12.59f,35,1.47f,5,true);
        AddRoute(-12,34,13,1.76f,3,true,true);
        AddRoute(45.4f,22.94f,4.7f,11.3f,3,true);
        AddRoute(214.4f,-39,1.22f,51,4,true);
        AddRoute(238,-66,22,1.6f,3,true,true);
        foreach(float t in new[]{60,185,268,362,475}){
            var through=new Agent{travel=t,rate=7.6f,boulevard=true};through.Place();crowd.Add(through);
        }
        foreach(float t in new[]{84,211,313,391,489}){
            var local=new Agent{travel=t,rate=t==211||t==391?-6.2f:6.4f,boulevard=true,row=1};local.Place();crowd.Add(local);
        }
        var third=new Agent{travel=447,bus=true,rate=-6.4f};third.Place();crowd.Add(third);
        var artic=new Agent{travel=302,bus=true,articulated=true,rate=-6.4f};artic.Place();crowd.Add(artic);
        var bus=new Agent{travel=148,bus=true,rate=-6.4f};bus.Place();crowd.Add(bus);
        BuildWorld();if(showroom)return;BakeChart();BeginTest();if(!testing)InitSound();Draw(1);
    }
    void Update(){
        var k=Keyboard.current;
        if(k!=null&&k.escapeKey.wasPressedThisFrame)Application.Quit();
        if(k!=null&&k.hKey.wasPressedThisFrame)legend=!legend;
        if(k!=null&&k.mKey.wasPressedThisFrame)atlasOpen=!atlasOpen;
        if(k!=null&&k.f9Key.wasPressedThisFrame)hideHud=!hideHud;
        if(showroom){Catalogue();return;}
        if(testing){RunTest();return;}
        if(k==null)return;
        interact|=k.eKey.wasPressedThisFrame;
        var c=new Controls{axes=new((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0)),brake=k.spaceKey.isPressed,shift=k.shiftKey.isPressed};
        float dt=Min(Time.deltaTime,.09f);
        var mouse=Mouse.current;
        float turn=((k.rightArrowKey.isPressed?1:0)-(k.leftArrowKey.isPressed?1:0))*dt*94;
        if(mouse!=null && mouse.rightButton.isPressed)turn+=mouse.delta.ReadValue().x*.24f;
        Orbit(turn,mouse==null?0:mouse.scroll.ReadValue().y,k.rKey.wasPressedThisFrame);
        if(!driving)c.axes=Relative(c.axes);
        accumulator+=dt;
        while(accumulator>=Step){c.use=interact;interact=false;Sim(c);accumulator-=Step;}
        Draw(dt);Mix(dt);
    }
}
