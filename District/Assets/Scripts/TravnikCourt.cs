using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // All of this is scenery on the *lower* survey, not an intersection
    // with the playable deck. Do not feed its paint into the deck chart,
    // the contact shadow field or the player vehicle registry.
    static void TravnikGarage(float top,V[] ring,V[] triangles){
        var g=new Forms();
        for(int i=0;i<triangles.Length;i+=3)
            g.Triangle(P(triangles[i],top),P(triangles[i+1],top),P(triangles[i+2],top),0xc0bdb4,Roof);
        for(int i=0;i<ring.Length;i++){
            V a=ring[i],b=ring[(i+1)%ring.Length],d=(b-a).normalized,outward=-Right(d);
            float length=D(a,b),low=Min(TerrainHeight(a.x,a.y),TerrainHeight(b.x,b.y))-1f;
            g.Elevation(P(a,low),P(b,low),top-low,0x535b5c,Metal);
            g.Rod(P(a,top+.035f),P(b,top+.035f),.087f,0x878987,0,6);
            const int concrete=0xc9c1b2;
            if(length<3)continue;
            // Keep the ground-floor aperture for the service driveway
            // centred on the survey node shared with way 38303996.
            int bays=Max(1,RoundToInt(length/4.5f));
            float step=length/bays;
            for(int j=0;j<=bays;j++){
                V q=a+d*(step*j);
                bool doorway=D(q,new(419.7772f,376.1606f))<2.35f;
                float bottom=doorway?top-7.3f:low;
                g.Box(q.x,(bottom+top)*.5f,q.y,.32f,top-bottom,.41f,concrete,Stone,0,Angle(d));
            }
            for(int k=0;k<3;k++){
                V u=a+outward*.08f,v=b+outward*.08f;
                float e=top-k*3.23f;
                g.Elevation(P(u,e-.81f),P(v,e-.81f),.81f,concrete,Stone);
                g.Elevation(P(u,e-.98f),P(v,e-.98f),.17f,0x58808a,Metal);
                if(k==2)continue;
                for(int r=0;r<4;r++)g.Elevation(P(u,e-1.36f-.44f*r),P(v,e-1.36f-.44f*r),.11f,0x94a2a3,Metal);
            }
        }
        V door=new(419.7772f,376.1606f);
        float sill=TerrainHeight(door.x,door.y),lintel=top-7.32f;
        g.Box(door.x,(sill+lintel)*.5f,door.y,4.52f,lintel-sill,.25f,0x292f33,Metal,0,-14f);
        g.Box(door.x,lintel,door.y,4.87f,.17f,.81f,0xffe6aa,Metal,.45f,-14f);
        g.Finish("Trávník • parkovací dům 38303995");
    }

    static void LowerKerb(Forms g,V a,V b){
        Vector3 Lower(V p)=>P(p,TerrainHeight(p.x,p.y)+.154f);
        g.Rod(Lower(a),Lower(b),.085f,0xab9f90,0,6);
    }

    void TravnikCourt(){
        var ground=new Forms();
        V axis=new(400.9602f,365.0877f),up=new V(-.248f,1).normalized;
        V Bay(float dx,float dy)=>axis+Right(up)*dx+up*dy;
        void Line(V p,V q,float width=.09f){
            V middle=(q+p)*.5f;
            ground.Box(middle.x,.121f,middle.y,width,.022f,D(p,q),0xd6d0bc,Paint,0,Angle(q-p));
        }
        // Split rows on either side of the actual manoeuvring aisle;
        // the northern one opens to the dropped curb at 399.38 / 371.42.
        for(int i=0;i<=7;i++){
            float u=-5.5f+2.6f*i;
            Line(Bay(u,-7.95f),Bay(u,-3.22f));
            if(i>=3)Line(Bay(u,2.41f),Bay(u,6.86f));
        }
        void Park(int j,float v,int style,bool reverse=false){
            var model=Vehicle(style,reverse?alternate[style]:colors[style]);
            PlaceCar(model,Bay(-4.2f+2.6f*j,v),reverse?-up:up);
        }
        Park(0,-5.64f,1);Park(3,-5.64f,4,true);Park(4,-5.64f,0);
        Park(6,-5.64f,2);Park(3,4.71f,5,true);Park(5,4.71f,1,true);

        // West: leave the approach open on the south. The unbranded
        // parked coaches are a static batch, not extra passenger agents.
        V coach=new V(.44f,1).normalized;
        for(int i=0;i<7;i++){
            V p=new(342+3.69f*i,382.72f);
            Line(p-1.83f*V.right-coach*6.58f,p-1.83f*V.right+coach*6.58f,.12f);
            if(i==2||i==4||i==6)continue;
            void Part(float x,float z,float y,float w,float h,float l,int c,int k){
                V q=p+coach*z+Right(coach)*x;
                ground.Box(q.x,y,q.y,w,h,l,c,k,0,Angle(coach));
            }
            Part(0,0,.46f,2.29f,.54f,10.22f,0x353439,Metal);
            Part(0,0,1.08f,2.49f,1.05f,11.67f,0xe1dfd3,Metal);
            Part(0,0,1.54f,2.50f,.21f,11.71f,i%2==0?0x4e7380:0xb27558,Metal);
            Part(0,0,2.27f,2.48f,1.26f,11.64f,0x38474d,Window);
            for(int w=-2;w<=2;w++)Part(0,w*1.92f,2.27f,2.51f,1.26f,.11f,0x253035,Metal);
            Part(0,0,3.02f,2.49f,.31f,11.65f,0xe7e4dc,Roof);
            Part(0,1.44f,3.245f,1.71f,.21f,2.82f,0xb6b8b4,Metal);
            for(int w=-2;w<=2;w++)Part(0,1.44f+w*.4f,3.36f,1.31f,.032f,.13f,0x767b79,Metal);
            foreach(int s in new[]{-1,1}){
                foreach(float axle in new[]{-3.23f,3.04f}){
                    V Tire(float dx)=>p+coach*axle+Right(coach)*(s*dx);
                    ground.Rod(P(Tire(1f),.61f),P(Tire(1.28f),.61f),.51f,0x262733,0,10);
                    ground.Rod(P(Tire(1.28f),.61f),P(Tire(1.29f),.61f),.29f,0x838388,0,10);
                }
                Part(.97f*s,-5.85f,1.14f,.22f,.33f,.08f,0x9e4338,Metal);
                Part(.94f*s,5.85f,1.06f,.38f,.17f,.08f,0xe3c7a6,Metal);
            }
        }
        ground.Drape(TerrainHeight);
        ground.Finish("Trávník • nástupní dvory pod mostem");

        // A continuous vertical fascia and scupper drops make the 8 m
        // separation legible in the oblique play view; no surface overlay.
        var face=new Forms();
        foreach(int s in new[]{-1,1}){
            Vector3 Lip(float z,float h)=>P(new(BridgeX(z)+s*9.99f,z),Grade(BridgeX(z),z)+h);
            for(int z=346;z<402;z+=2){
                int a=s<0?z:z+2,b=s<0?z+2:z;
                GhFace(face,Lip(a,-1.03f),Lip(b,-1.03f),Lip(b,.05f),Lip(a,.05f),0xa19a8b,Stone);
                face.Rod(Lip(a,-.88f),Lip(b,-.88f),.063f,0x525b5b,0,6);
                if(z%8==0)face.Rod(Lip(z,-.87f),Lip(z,.15f),.082f,0x788881,0,6);
            }
        }
        face.Finish("Gahurova • čelo mostu nad Trávníkem");
    }
}
