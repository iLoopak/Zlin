using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // Paper, lights, painted guides and low-detail people. None enter walls,
    // Occupied, the race envelope or either objective route.
    const int rallyTeal=0x214c4b,rallyIvory=0xf2deb3,rallyGold=0xffc66a,rallyRust=0xa44939;
    static readonly int[] rallyCoats={0x693c39,0x355d64,0x514f3e,0xc07841,0x4e5057,0xb19870,0x316764,0x61505d};
    readonly List<(Transform body,V spot,float facing,float phase)> rallyOnlookers=new();

    void BuildRallyDressing(){
        var built=new Forms();
        var pooled=new Forms();
        void Box(V p,float y,float width,float height,float depth,int paint,int finish=0,float emit=0,float turn=0)
            =>built.Box(p.x,y,p.y,width,height,depth,paint,finish,emit,turn);
        void Stroke(V a,V b,float width,int ink,float level=.156f){
            if(D(a,b)<.01f)return;
            V p=(a+b)*.5f;
            Box(p,level,width,.008f,D(a,b)+.025f,ink,Paint,0,Angle(b-a));
        }
        void Text(string wording,V p,float h,float size,int ink,bool floor=false,float rotation=0){
            var t=Letter(wording,p.x,Grade(p.x,p.y)+h,p.y,size);
            t.SetParent(rallySet,true);
            t.GetComponent<TextMesh>().color=Ink(ink);
            t.rotation=Quaternion.Euler(floor?90:0,rotation,0);
        }

        // At the normal viewing spot the table is now visibly a radio van's
        // portable outside station, without making a wall across either path.
        var desk=new V(765.75f,202.41f);
        Box(desk+V.down*.42f,.66f,3.37f,1.04f,.035f,rallyTeal,Cloth);
        Box(desk+V.down*.448f,.46f,3.32f,.082f,.025f,rallyGold,Cloth);
        Box(desk+V.down*.451f,.936f,3.29f,.054f,.021f,0x939270,Metal);
        for(int i=0;i<5;i++){
            Box(new V(764.15f+.785f*i,201.978f),.65f,.059f,1.014f,.029f,0x2d5a56,Cloth);
            Box(new V(764.22f+.765f*i,202.756f),1.133f,.095f,.074f,.11f,rallyIvory,Metal,.45f);
        }
        for(int j=0;j<2;j++){
            var stack=new V(764.4f+2.7f*j,202.54f);
            Box(stack,1.278f,.52f,.36f,.42f,0x2e353b,Metal);
            Box(stack+V.down*.219f,1.276f,.43f,.27f,.021f,0x576568,Metal);
            for(int i=0;i<4;i++)Box(stack+new V(-.128f+i*.084f,-.233f),1.27f,.022f,.26f,.011f,0x26373a);
            Box(stack+V.up*.20f,1.7f,.055f,.77f,.055f,0x3a483f,Metal);
        }
        Box(desk+V.up*.334f,1.976f,3.26f,.297f,.039f,0x202c2e,Metal);
        Box(desk+V.up*.309f,2.14f,3.44f,.058f,.109f,rallyGold,Metal,.78f);
        Box(desk+V.up*.299f,1.811f,3.35f,.036f,.065f,0xa76635,Metal,.49f);
        // A shallow, chequered topper is legible even when the nearby trees
        // bring the camera nearly overhead. It is behind, not over, the mixer.
        Box(desk+V.up*.22f,2.185f,3.54f,.086f,.389f,rallyTeal,Cloth);
        for(int i=0;i<8;i++){
            Box(new V(764.21f+i*.439f,202.799f),2.225f,.424f,.014f,.113f,i%2==0?rallyGold:rallyIvory,Paint);
            Box(new V(764.21f+i*.439f,202.526f),2.226f,.424f,.014f,.085f,i%2==1?rallyGold:rallyTeal,Paint);
        }
        Text("RÁDIO",desk+V.up*.227f,2.253f,.30f,rallyIvory,true);
        Text("RÁDIO DŘEVNICE",desk+V.down*.455f,.78f,.36f,rallyIvory);
        Text("ZÁZNAM  /  DŘEVNICE",desk+V.up*.31f,1.98f,.272f,rallyIvory);
        var mast=new V(766.91f,202.695f);
        Box(mast,2.46f,.11f,.88f,.11f,0x3a4b4e,Metal);
        Box(mast,2.944f,.21f,.083f,.22f,rallyRust,Metal);
        Box(mast,3.022f,.162f,.088f,.162f,0xf89749,Paint,1.05f);
        for(int i=0;i<3;i++)Box(new V(765.713f+i*.11f,202.206f),1.268f,.077f,.077f,.10f,
            i%2==0?0xcbb087:0xc2cec0,Paint,i==0?.62f:.32f);

        // A flat mat and ground print form a visible target at gameplay angle,
        // not a curb or prop. Keep the standing area open all the way around.
        Box(new V(765.73f,199.7f),.136f,4.87f,.010f,3.15f,0x385454,Paint);
        Box(new V(765.73f,198.136f),.146f,4.88f,.011f,.069f,rallyGold,Paint);
        Box(new V(765.73f,201.264f),.146f,4.88f,.011f,.069f,rallyGold,Paint);
        Text("ODPOSLECH",new V(765.72f,199.18f),.156f,.61f,rallyIvory,true);
        for(int i=0;i<3;i++){
            float z=196.46f-.76f*i;
            V a=new(764.94f,z),b=new(765.70f,z+.38f),c=new(766.47f,z);
            Stroke(a,b,.12f,rallyGold);Stroke(b,c,.12f,rallyGold);
        }

        // Wayfinding adds colour and a foreground layer without pretending the
        // crossed stripe or arrow is a fence. Keep it off nearby trees.
        for(int i=0;i<7;i++){
            float x=757.7f+i*.73f,z=194.86f+i*.37f;
            Stroke(new V(x-.34f,z),new V(x+.35f,z+.30f),.071f,i%2==0?rallyIvory:rallyGold);
        }
        for(int i=0;i<6;i++){
            float x=771.62f+i*.99f,z=195.28f+i*.07f;
            Stroke(new V(x,z-.37f),new V(x+.19f,z+.32f),.092f,i%2==0?rallyIvory:rallyGold);
        }

        // A footprint with side skirts (inside the existing solid tabletop)
        // and tiny, warm merchandise turn Ranní back into a real programme stall.
        var rann=new V(739.25f,193.3f);
        Box(rann+V.down*.656f,.65f,3.78f,1.10f,.038f,rallyRust,Cloth);
        Box(rann+V.down*.678f,.94f,3.79f,.068f,.026f,rallyIvory,Cloth);
        Text("RANNÍ  /  KOLÁČE",rann+V.down*.7f,.62f,.34f,rallyIvory);
        for(int tray=0;tray<3;tray++){
            var at=rann+new V((tray-1)*1.13f,.20f);
            Box(at,1.124f,.72f,.043f,.39f,0x633f31,Wood);
            for(int i=0;i<8;i++){
                V p=at+new V((i%4-1.5f)*.16f,(i/4-.5f)*.15f);
                built.Orb(p.x,1.159f,p.y,.064f,.029f,.059f,0xc3894e,0,.01f,7,5,.06f);
                built.Orb(p.x,1.184f,p.y,.029f,.013f,.029f,tray==1?0x42343b:0xae5d47,0,.03f,7,5,.05f);
            }
        }

        // Colour and punctuation at the (closed) edges of the lane, outside
        // the swept car envelope and out of the street or pedestrian entries.
        for(int f=0;f<3;f++){
            var p=new V(741.7f+17.6f*f,210.56f);
            Box(p,1.47f,.069f,2.94f,.072f,0x314246,Metal);
            Box(p,.14f,.38f,.26f,.32f,rallyTeal,Metal);
            int colour=f==1?rallyRust:rallyTeal;
            built.Facet(P(p,1.68f),P(p,2.90f),P(p+V.right*.91f,2.74f),P(p+V.right*.77f,1.52f),colour);
            built.Facet(P(p+V.right*.77f,1.52f),P(p+V.right*.91f,2.74f),P(p,2.90f),P(p,1.68f),colour);
            Stroke(p+new V(.07f,-.11f),p+new V(.79f,-.11f),.16f,rallyIvory);
            for(int i=0;i<2;i++){
                Box(p+new V(.25f-i*.46f,.38f),.186f,.136f,.089f,.127f,rallyGold,Paint,.92f);
                pooled.Spot(p.x+.25f-i*.46f,.163f,p.y+.38f,1.02f,.66f,rallyGold,.26f);
            }
        }
        foreach(var (mark,p) in new[]{("14",new V(741.1f,206.13f)),("27",new V(775.1f,208.65f))}){
            Box(p,.155f,2f,.011f,1.22f,0x384044,Paint);
            Stroke(p+new V(-1f,.65f),p+new V(1f,.65f),.067f,rallyIvory,.166f);
            Text(mark,p,.178f,.9f,rallyIvory,true,90);
        }
        for(int i=0;i<6;i++)
            pooled.Spot(desk.x-1.61f+i*.62f,.161f,202.0f,.88f,1.22f,rallyGold,.18f);
        built.Drape(Grade);built.Finish("Barumka · stánek, piktogramy a program",rallySet);
        pooled.Drape(Grade);pooled.Finish("Barumka · odlesky malých lamp",rallySet,true,false);

        // Distant audience clusters use simple articulated silhouettes, not
        // another full street-cast load. Avoid scripted stand positions.
        // View-side extras are on the flank of the clear aisle; the heavy
        // rank is across the track on the north side of the existing fence.
        int seed=0;
        foreach(var centre in new V[]{
            new(744.3f,213.95f),new(752f,214.2f),new(759.2f,213.71f),new(766.17f,214.18f),
            new(771.71f,213.82f),new(777.3f,214.62f),
            new(754.9f,196.8f),new(758.3f,197.36f),new(761.06f,198.03f),
            new(771.72f,201.04f),new(774.48f,200.62f),new(780.35f,198.72f),new(782.3f,194.64f)
        }){
            bool near=centre.y<212;
            int group=near?3:5;
            for(int i=0;i<group;i++){
                V p=centre+new V((i%3-1)*.92f+Sin((seed+i)*4.129f)*.16f,
                    i/3*1.03f+Cos((seed+i)*3.11f)*.23f);
                if(Solid(p,.53f)||RallyBlocked(p,.45f))continue;
                RallyOnlooker(p,seed++);
            }
        }
    }

    void RallyOnlooker(V spot,int seed){
        var b=new Forms();
        int colour=rallyCoats[seed%rallyCoats.Length],skin=seed%5==1?0xa6694d:0xc59471,boot=0x283335;
        float h=1.39f+.32f*(.5f+.5f*Sin(seed*3.721f)),w=.95f+.1f*Cos(seed*3f);
        bool raised=seed%5 is 1 or 3;
        foreach(int s in new[]{-1,1}){
            b.Rod(new(s*.079f,.31f*h,.009f),new(s*.096f,.093f,s*.063f),.073f,0x435053,0,7,.83f);
            b.Box(s*.096f,.049f,s*.063f+.048f,.146f,.098f,.244f,boot,Leather,0,s*7,.82f);
        }
        b.Loft(colour,Cloth,(.39f*h,.148f*w,-.127f,.123f,.071f),(.51f*h,.169f*w,-.132f,.139f,.083f),
            (.70f*h,.191f*w,-.147f,.157f,.095f),(.79f*h,.161f*w,-.129f,.126f,.071f),
            (.817f*h,.096f*w,-.086f,.091f,.051f));
        b.Box(.006f,.662f*h,.154f,.023f,.29f*h,.016f,0x3f4544,Cloth);
        b.Orb(0,.852f*h,0,.082f,.07f,.076f,skin,0,0,8,7,.09f);
        b.Orb(.01f,.914f*h,.016f,.103f*w,.112f,.09f,skin,0,0,9,7,.052f);
        b.Orb(.001f,.966f*h,-.005f,.104f*w,.069f,.094f,
            seed%3==0?rallyIvory:seed%3==1?0x50342b:boot,Cloth,0,9,6,.053f);
        for(int s=-1;s<2;s+=2){
            V elbow=new(s*.228f,.54f*h);
            V palm=new(s*(raised?.172f:.229f),raised?.89f*h:.442f*h);
            b.Rod(new(s*.15f,.771f*h,-.008f),new(elbow.x,elbow.y,.041f),.065f,colour,0,8,.93f);
            b.Rod(new(elbow.x,elbow.y,.041f),new(palm.x,palm.y,raised?.239f:.088f),.049f,colour,0,8,.88f);
            b.Orb(palm.x,palm.y,raised?.244f:.095f,.045f,.055f,.037f,skin,0,0,7,5,.05f);
        }
        if(raised)
            b.Box(0,.89f*h+.074f,.24f,.206f,.103f,.04f,boot,Metal,0,8);
        else if(seed%4==0)
            b.Box(-.221f,.41f*h,.084f,.098f,.228f,.241f,0xc0ad7b,Cloth,0,14,.91f);
        var t=b.Finish("Diváci • Barumka "+seed,rallySet,false,false);
        float heading=Angle(new V(760,207.6f)-spot);
        rallyOnlookers.Add((t,spot,heading,seed*1.483f));
    }

    void PoseRallyDressing(){
        foreach(var a in rallyOnlookers){
            var toward=foot-a.spot;
            float distance=toward.magnitude;
            // Purely visual spectators naturally swivel and give a little space
            // if the player wanders out around the programmed viewing areas.
            float step=1-Ramp(.2f,1.12f,distance);
            V p=a.spot-toward.normalized*step*.75f;
            float nod=Sin(a.phase+rallyVisualTime*(rally.Pass<0?1.47f:4.39f));
            a.body.SetPositionAndRotation(Ground(p,.105f+Max(0,nod)*step*.022f),
                Quaternion.Euler(nod*(rally.Pass<0?.85f:3.76f),a.facing+nod*8.6f,step*nod*4.6f));
            bool visible=distance>.24f;
            if(a.body.gameObject.activeSelf!=visible)a.body.gameObject.SetActive(visible);
        }
    }
}
