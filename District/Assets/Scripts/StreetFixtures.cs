using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    const int lantern=18, graphite=0x323d43, zinc=0x838981;
    int pedestrianPosts,roadPosts,sharedPosts;

    static float LampReach(bool road)=>road?13.5f:9.66f;
    static float LampIntensity(bool road)=>road?1:.86f;
    const float RoadHead=7.92f,PedHead=4.55f;
    static void LampHalo(Forms forms,V head,bool road)=>
        forms.Halo(P(head,road?RoadHead-.09f:PedHead),road?1.83f:1.55f,road?0xffcc88:0xffae51);
    static float PostRadius(bool road)=>road?.122f:.088f;
    static void Post(Forms forms,V p,float height,bool road){
        float r=PostRadius(road);
        forms.Rod(P(p,.1f),P(p,height),r,road?0x616969:graphite,0,10,.61f);
        forms.Rod(P(p,.104f),P(p,.26f),r*1.65f,graphite,0,10,.88f);
        forms.Rod(P(p,.26f),P(p,.84f),r*1.34f,graphite,0,10,.85f);
        forms.Rod(P(p,.81f),P(p,.86f),r*1.23f,zinc,0,10);
        forms.Rod(P(p,1.22f),P(p,1.31f),r,0xcfc7ac,0,10);
    }

    // Warm diffused pedestrian lantern with a shallow metal cap and visible rim.
    void Lamp(float x,float z){pedestrianPosts++;RegisterLamp(new(x,z),false,V.zero,0);}
    static void PedLampModel(Forms forms,V p,bool lit){
        Post(forms,p,4.22f,false);
        forms.Rod(P(p,4.08f),P(p,4.32f),.095f,graphite,0,12,2.29f);
        forms.Rod(P(p,4.32f),P(p,4.38f),.232f,zinc,0,12);
        forms.Orb(p.x,4.57f,p.y,.252f,.304f,.252f,lit?0xffcf88:0x82919a,lit?lantern:0,lit?5.6f:0);
        forms.Rod(P(p,4.75f),P(p,4.826f),.306f,graphite,0,14,.91f);
        forms.Rod(P(p,4.826f),P(p,4.959f),.28f,0x596362,0,14,.23f);
        for(int j=0;j<3;j++){
            V d=F(j*120);
            forms.Rod(P(p+d*.208f,4.34f),P(p+d*.28f,4.77f),.016f,graphite,0,5);
        }
    }

    // Cable-bearing supports are not destructible: neither trolley wires nor
    // their separate posts should detach from a game car bump.
    void RoadLamp(V p,V direction,float reach=2.86f,bool shared=false){
        V d=direction.normalized;
        if(!shared){roadPosts++;RegisterLamp(p,true,d,reach);return;}
        sharedPosts++;
        RoadLampModel(town,p,d,reach,true,true);
        LampHalo(pools,p+d*reach,true);
        Dab(p+d*reach,LampReach(true),1,LampIntensity(true));
    }
    static void RoadLampModel(Forms forms,V p,V d,float reach,bool shared,bool lit){
        const float h=RoadHead;
        if(shared)forms.Rod(P(p,6.8f),P(p,h-.8f),.084f,0x59605e,0,10,.9f);
        else Post(forms,p,h-.8f,true);
        float angle=Angle(d);
        Vector3 start=P(p,h-.95f);
        for(int i=1;i<=5;i++){
            float a=i*PI/10;
            Vector3 end=P(p+d*(.86f*(1-Cos(a))),h-.95f+.9f*Sin(a));
            forms.Rod(start,end,.075f,zinc,0,8);start=end;
        }
        V head=p+d*reach;
        forms.Rod(start,P(head,h),.064f,zinc,0,8);
        forms.Rod(P(p,6.58f),P(p,6.75f),.108f,graphite);
        void Shell(float y,float width,float depth,float length,int col,int kind=0,float glow=0,float taper=1){
            forms.Box(head.x,h+y,head.y,width,depth,length,col,kind,glow,angle,taper);
        }
        Shell(.028f,.49f,.16f,1.28f,graphite,0,0,.78f);
        Shell(.123f,.365f,.063f,1.041f,zinc,0,0,.84f);
        Shell(-.06f,.49f,.068f,1.26f,lit?0xffdb9e:0x7f8e93,lit?lantern:0,lit?3.8f:0);
        Shell(-.139f,.375f,.096f,1.06f,lit?0xffe6bc:0x687a80,lit?lantern:0,lit?6.5f:0,.98f);
    }

    void InfillLighting(){
        // Authored verge positions in survey metres. These are estimates, not additional OSM nodes.
        foreach(var p in new V[]{
            new(-96,12.1f),new(-76,10.4f),new(-33,8.94f),new(5.65f,10.04f),
            new(18,10.43f),new(87,16.9f),new(130,20.23f),new(172,25.44f)
        })RoadLamp(p,V.down);
        // J. A. Bati, south side of the carriageway, clear of the parking bays.
        foreach(var p in new V[]{
            new(-117,81.4f),new(-83,81.25f),new(-54,80.8f),new(-28,80.4f),
            new(-3,79.8f),new(21,78.73f),new(49,78.9f),new(76,78.64f),
            new(96,78.5f),new(114.9f,78.78f),new(145.3f,79.06f),new(165.1f,79.06f),
            new(213.7f,79.04f),new(238,79.1f),new(263,79.57f),new(292,80.45f)
        })RoadLamp(p,V.up,3.17f);
        foreach(var p in new V[]{new(136.85f,-22),new(129.9f,-38),new(121,-56),new(107.6f,-72)})
            RoadLamp(p,new(-1,.46f),3.64f);
        foreach(var p in new V[]{new(111,-28),new(101.6f,-48),new(91.4f,-70)})
            RoadLamp(p,new(1,-.46f),3.36f);

        // Factory forecourts, pedestrian links, square and the department store.
        // The extra lamp at Práce belongs outside the southern stair retaining wall.
        foreach(var p in new V[]{
            new(-18.53f,32.19f),new(-39,33),new(-67,33.4f),new(-89,37.7f),
            new(-1.72f,59),new(15,26.8f),new(77,26.6f),new(92.6f,63),
            new(-64,95.3f),new(-42,94.9f),new(10.4f,95.5f),new(63,95.1f),
            new(192,97.3f),new(202,55.6f),new(247,51.15f),new(269,56.4f),
            new(201,38.1f),new(212.55f,-25.5f),new(201.7f,-48),new(201.7f,-68),
            new(215.8f,-81.4f),new(237,-88),new(273,-96),new(292,-102.3f),
            new(205,-97.8f),new(205,-119),new(205,-141),new(157,-91),new(174,-116)
        })Lamp(p.x,p.y);
        Debug.Log($"Street lighting: {pedestrianPosts} pedestrian, {roadPosts} road, {sharedPosts} on trolley supports");
    }
}
