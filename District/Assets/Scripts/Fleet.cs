using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using Zlin.Vehicles;
public partial class District {
    // Metres, origin directly below centre, +Z forward. Glass stations run tail to nose.
    readonly struct Body {
        public readonly string name;
        public readonly float l,w,belt,height,back,tail,brow,cowl,rear,front,r,corner;
        public Body(string name,float l,float w,float belt,float height,float back,float tail,float brow,float cowl,float rear,float front,float r,float corner){
            this.name=name;this.l=l;this.w=w;this.belt=belt;this.height=height;this.back=back;this.tail=tail;this.brow=brow;this.cowl=cowl;
            this.rear=rear;this.front=front;this.r=r;this.corner=corner;
        }
    }
    static readonly Body[] profiles={
        new("Hatchback",1.872f,.844f,.924f,1.48f,-1.79f,-1.36f,.42f,1.13f,-1.24f,1.18f,.31f,.41f),
        new("Sedan",2.347f,.9f,.895f,1.432f,-1.68f,-.89f,.45f,1.29f,-1.38f,1.44f,.327f,.32f),
        new("Kombi",2.331f,.894f,.965f,1.506f,-2.253f,-1.962f,.51f,1.32f,-1.368f,1.46f,.32f,.242f),
        new("Crossover",2.126f,.932f,1.052f,1.692f,-2.02f,-1.53f,.47f,1.213f,-1.265f,1.371f,.385f,.39f),
        new("Dodávka",2.527f,.982f,1.085f,2.218f,-2.477f,-2.427f,1.254f,1.978f,-1.564f,1.705f,.36f,.163f),
        new("Kompakt",1.91f,.807f,.842f,1.405f,-1.842f,-1.53f,.427f,.92f,-1.223f,1.227f,.298f,.122f)
    };
    static readonly int[] colors={0xd78d2a,0x487398,0x617461,0xc5291d,0xdedacc,0x8e3937};
    static readonly int[] alternate={0x8da9bf,0x722f41,0x9b9790,0x416066,0x355774,0xc9a059};
    void Axle(Forms b,float w,float z,float r,int trim,int spokes,bool arch=true,bool archOnly=false){
        foreach(int s in new[]{-1,1}){
            void Disc(float x0,float x1,float radius,int color)=>b.Rod(new(s*(w+x0),r,z),new(s*(w+x1),r,z),radius,color,0,24);
            if(!archOnly){
            Disc(-.23f,.006f,r*.998f,0x0d111a);
            Disc(-.194f,.029f,r,0x1d1d23);
            Disc(.029f,.038f,r*.67f,silver);
            Disc(.038f,.04f,r*.568f,0x2d3138);
            Vector3 hub=new((w+.045f)*s,r,z);
            for(int i=0;i<spokes;i++){
                float a=i*2*PI/spokes;
                b.Rod(hub,hub+new Vector3(0,Sin(a),Cos(a))*r*.595f,r*.078f,0xd2cfc8,0,5,.65f);
            }
            Disc(.04f,.068f,r*.29f,spokes==10?0x75797c:silver);
            }
            if(!arch)continue;
            Vector3 Edge(float a)=>new(s*(w+.006f),r+Sin(a)*r*1.13f,z+Cos(a)*r*1.13f);
            for(int i=0;i<14;i++)b.Rod(Edge(PI*i/14),Edge(PI*(i+1)/14),r*.075f,trim,0,6);
        }
    }
    Transform Vehicle(int style,int paint,bool moving=false,bool damageable=false,Transform parkedBodySource=null){
        if(!moving&&!damageable&&parkedModels.TryGetValue((style,paint),out var source)){
            var copy=Instantiate(source);
            // The authored template may itself be a parked car that was hit
            // or taken. Clone its untouched mesh, not its temporary visibility.
            copy.GetComponent<MeshRenderer>().enabled=true;
            copy.gameObject.SetActive(true);
            copy.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            return copy;
        }
        Body f=profiles[style];float w=f.w,l=f.l,y=f.belt,h=f.height,q=f.corner;
        bool van=style==4,old=style==5,suv=style==3,wagon=style==2;
        float rw=w*(van?.95f:old?.86f:suv?.795f:.776f),sw=w*.948f;
        int trim=suv||van||old?black:paint;
        // An individual damaged parking shell reuses the original contact shadow.
        // Keep it a sibling, never a child of a shared prefab source we might clone.
        var b=new Forms();Forms s=parkedBodySource?null:new Forms();
        int[] lamps=damageable?new int[8]:null;
        int panelDetail=damageable?8:0;
        s?.Spot(0,.042f,0,w*3.94f,l*3.24f,0x0b0913,.99f);
        foreach(float at in new[]{f.rear,f.front})s?.Spot(0,.039f,at,4.82f*w,1.944f,0x0b0810,.87f);
        float sill=suv?.263f:.17f;
        b.LoftStrip(black,0,panelDetail,(sill,w-.122f,-l+.148f,l-.148f,q),(sill+.095f,w,-l+.026f,l-.026f,q),(.419f,w,-l,l,q));
        b.LoftStrip(paint,12,panelDetail,(.35f,w*.973f,-l+.016f,l-.017f,q),(.454f,w,-l,l,q),(.66f,w,-l+.012f,l-.019f,q),
            (y-.12f,w*.99f,-l+.035f,l-.072f,q),(y-.036f,w*.968f,-l+.057f,l-.177f,q),(y+.013f,w*.921f,f.back+.05f,f.cowl-.06f,q*.68f));
        float cr=q*.65f;
        b.Loft(glass,13,(y,sw,f.back,f.cowl,cr),(y+.087f,sw-.014f,Lerp(f.back,f.tail,.13f),Lerp(f.cowl,f.brow,.13f),cr),
            (h-.098f,rw,f.tail,f.brow,cr*.82f));
        if(van){
            b.Loft(paint,12,(y-.062f,w*.97f,-l+.036f,.88f,.09f),(h-.082f,rw+.012f,f.tail-.016f,.84f,.115f));
            b.Box(0,1.33f,-l+.022f,.036f,1.54f,.055f,black);
            for(int k=-2;k<=2;k++)b.Box(k*.297f,h,-.476f,.067f,.024f,2.99f,0xb7b9b9,8);
        }
        b.Loft(paint,12,(h-.126f,rw+.027f,f.tail-.056f,f.brow+.045f,cr),(h-.058f,rw+.008f,f.tail-.021f,f.brow,cr),
            (h-.019f,rw-.071f,f.tail+.07f,f.brow-.067f,cr),(h,rw*.746f,f.tail+.172f,f.brow-.17f,cr));
        int bumper=old||van?black:paint;
        foreach(int end in new[]{-1,1}){
            b.Box(0,.425f,end*l,w*1.51f,.156f,.094f,bumper,0,0,0,.958f);
            b.Box(0,.462f,end*(l+.052f),.47f,.113f,.018f,0xe3e1cf);
            b.Box(-.216f,.463f,end*(l+.063f),.037f,.111f,.014f,0x2454a0);
            if(moving&&!damageable)s?.Spot(0,.039f,end*(l+.61f),3.7f,3.8f,end>0?0xffdc98:0xff3118,.14f);
        }
        b.Box(0,.649f,l-.012f,.789f,.183f,.076f,black);
        for(int j=0;j<3;j++)b.Box(0,.589f+j*.059f,l+.029f,.758f,.014f,.012f,old?iron:silver);
        foreach(int side in new[]{1,-1}){
            void Post(float low,float high,float rad,int color,float inset=0){
                b.Rod(new((sw-inset)*side,y,low),new((rw-inset)*side,h-.085f,high),rad,color,0,10);
            }
            Post(f.cowl-cr*.55f,f.brow-cr*.51f,.048f,paint,.051f);
            Post(f.back+cr*.61f,f.tail+cr*.55f,old?.054f:.093f,paint,.053f);
            if(!van)Post(-.17f,-.271f,old?.036f:.059f,old?paint:black);
            if(wagon||suv||old)Post(-1.155f,-1.079f,.043f,black);
            b.Rod(new(sw*side,y,f.back+cr),new(sw*side,y,f.cowl-cr),.022f,old?black:silver);
            b.Rod(new(w*side,.555f,-l+q),new(w*side,.555f,l-q),old||van?.034f:.012f,trim);
            b.Rod(new(sw*side,y+.035f,f.cowl-.33f),new((w+.105f)*side,y+.117f,f.cowl-.39f),.036f,black);
            b.Orb((w+.099f)*side,y+.116f,f.cowl-.39f,.127f,.071f,.086f,trim,12);
            foreach(float door in new[]{-.136f,van?.905f:-1.137f}){
                b.Orb(w*.996f*side,y-.14f,door+.165f,.021f,.029f,.109f,trim==black?black:silver);
                b.Rod(new(w*side,.395f,door),new(w*.99f*side,van?h-.18f:y-.08f,door),.009f,iron);
            }
            b.Rod(new((w-q*.84f)*side,y-.049f,l-.158f),new(sw*.69f*side,y+.024f,f.cowl),.015f,paint);
            b.Rod(new(sw*.704f*side,y+.035f,f.cowl-.007f),new(sw*.053f*side,y+.041f,f.cowl),.017f,rubber);
            float lampX=(w-q*.68f)*side;
            int lamp=side<0?BodyWear.LeftHead:BodyWear.RightHead;
            int first=b.VertexCount;
            b.Orb(lampX,.715f,l-.085f,.206f,old?.103f:.079f,.102f,0xffefcb,0,moving?3.2f:0);
            if(lamps!=null){lamps[2*lamp]=first;lamps[2*lamp+1]=b.VertexCount-first;}
            first=b.VertexCount;
            b.Orb(lampX,van?1:.752f,-l+.061f,.147f,van?.36f:wagon?.173f:.095f,.089f,0xff220f,0,moving?3:.02f);
            lamp+=2;
            if(lamps!=null){lamps[2*lamp]=first;lamps[2*lamp+1]=b.VertexCount-first;}
            if(wagon||suv){
                float x=(rw-.101f)*side;
                b.Rod(new(x,h-.04f,f.tail+.086f),new(x,h+.052f,f.tail+.284f),.041f,black);
                b.Rod(new(x,h+.052f,f.tail+.284f),new(x,h+.052f,f.brow-.31f),.036f,silver);
                b.Rod(new(x,h+.052f,f.brow-.31f),new(x,h-.048f,f.brow-.101f),.04f,black);
            }
        }
        if(!van){
            b.Rod(new(-rw*.88f,h-.076f,f.tail-.052f),new(rw*.88f,h-.076f,f.tail-.052f),.048f,black);
            b.Rod(new(-sw*.81f,y+.023f,f.back+.05f),new(sw*.81f,y+.023f,f.back+.05f),.041f,black);
            for(int j=1;j<=4;j++){
                float u=j*.183f;
                float z=Lerp(f.back,f.tail,u)-.014f,rw2=Lerp(sw,rw,u)*.81f;
                b.Rod(new(-rw2,Lerp(y,h-.1f,u),z),new(rw2,Lerp(y,h-.1f,u),z),.007f,0x654b3f);
            }
            b.Box(0,y-.197f,-l,.763f,.213f,.042f,trim);
            b.Box(0,y-.197f,-l-.03f,.51f,.124f,.023f,0xebebe3);
            b.Box(0,.334f,-l,2*(w-q),.152f,.136f,rubber);
            b.Box(0,h-.117f,f.tail-.067f,.49f,.054f,.034f,0xb5210a,0,moving?.46f:0);
        }
        if(suv)b.Box(0,h+.006f,-.42f,1.062f,.016f,.886f,glass,13);
        if(!van && !old)b.Rod(new(0,h-.014f,f.tail+.273f),new(0,h+.148f,f.tail+.141f),.049f,black,0,8,.21f);
        if(van&&paint==alternate[4]){
            for(int j=-1;j<=1;j++)b.Box(0,h+.062f,-.44f+j*1.24f,1.87f,.095f,.12f,iron);
            for(int j=0;j<2;j++)b.Box(-.71f+j*.52f,h+.161f,-.49f,.081f,.094f,3.29f,silver);
            for(int j=-4;j<=4;j++)b.Box(-.45f,h+.148f,-.49f+j*.357f,.48f,.05f,.064f,silver);
        }
        if(wagon&&paint==colors[2]){
            b.Loft(0x333943,12,(h+.08f,.32f,-1.65f,.38f,.17f),(h+.23f,.39f,-1.61f,.41f,.25f),(h+.39f,.32f,-1.44f,.13f,.26f));
            foreach(float at in new[]{-1.39f,-.11f})b.Box(0,h+.062f,at,1.32f,.06f,.087f,iron);
        }
        foreach(float at in new[]{f.front,f.rear})Axle(b,w,at,f.r,trim,style+5,true,moving);
        var t=b.Finish(f.name,parkedBodySource?parkedBodySource.parent:null,readable:damageable);
        if(parkedBodySource){
            t.SetLocalPositionAndRotation(parkedBodySource.localPosition,parkedBodySource.localRotation);
            t.localScale=parkedBodySource.localScale;
        }
        s?.Finish("Contact",t,true);
        if(damageable)t.gameObject.AddComponent<CarWearMesh>().Configure(lamps,w,l,y);
        if(moving)foreach(float at in new[]{f.front,f.rear})Rolling(t,w,at,f.r,trim,style+5);
        else if(!damageable&&!parkedBodySource)parkedModels[(style,paint)]=t;
        return t;
    }
}
