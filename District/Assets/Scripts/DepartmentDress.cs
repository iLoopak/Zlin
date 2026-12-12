using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;

public partial class District {
    // Only baked dressings. Floor graphics are flat; articles and equipment
    // sit on counters or within existing blocked display areas.
    const int MallInk=0x394b48,MallOak=0x95684c,MallCopper=0xd4a365;
    static void FloorBand(Forms b,float x,float y,float z,float w,float l,int pigment,float lift=.033f){
        b.Box(x,y+lift,z,w,.017f,l,pigment,0,.14f);
    }

    static void DressDepartmentGround(Forms b,Forms light,float y,bool reception){
        // The soft atrium tile, shop circulation and stair approach have a
        // legible hierarchy without leaving any raised collision surfaces.
        foreach(float side in new[]{-1f,1f}){
            FloorBand(b,12.85f*side,y,3.73f,5.62f,.80f,0x686b55);
            FloorBand(b,8.29f*side,y,3.73f,3.52f,.80f,0x816f5d);
            FloorBand(b,9.96f*side,y,4.195f,12.05f,.12f,MallCopper);
            FloorBand(b,5.92f*side,y,7.40f,.13f,5.61f,MallCopper);
            FloorBand(b,5.84f*side,y,7.40f,.044f,5.59f,0x67776c);
        }
        FloorBand(b,0,y,10.18f,11.81f,.15f,MallCopper);
        FloorBand(b,-11.03f,y,8.14f,6.35f,4.29f,0x646952,.027f);
        FloorBand(b,-11.03f,y,5.97f,6.41f,.10f,0xa0885c,.037f);
        FloorBand(b,-11.03f,y,10.31f,6.41f,.083f,0xa0885c,.037f);
        PlateInlay(b,0,y,7.37f);
        for(int i=-5;i<=5;i++){
            float x=i*2.79f;
            FloorBand(b,x,y,10.90f,.038f,1.07f,0x827b6a);
        }
        // Three different objects on the existing steeply-readable shop
        // fronts: leaflets, bowls/ceramics, books and wrapped gifts.
        for(int j=0;j<3;j++){
            float x=j==0?-12.18f:j==1?-4.25f:5.23f;
            int accent=j==0?0x438075:j==1?0x97805e:0x9b5b4b;
            b.Box(x,y+3.103f,14.62f,5.77f,.201f,.573f,accent,Wood,.24f);
            b.Box(x,y+2.971f,14.275f,5.12f,.063f,.09f,0xffd39b,0,1.26f);
            for(int i=0;i<5;i++){
                float xx=x+(i-2)*.928f;
                b.Box(xx,y+1.929f,14.207f,.80f,.074f,.24f,MallOak,Wood,.15f);
                if(j==0){
                    b.Box(xx,y+2.034f,14.19f,.43f,.149f,.146f,0xcebe95,0,.22f);
                    b.Box(xx+.17f,y+2.072f,14.197f,.154f,.224f,.179f,0xc38159,0,.23f);
                }else if(j==1){
                    b.Rod(new(xx,y+2.009f,14.19f),new(xx,y+2.162f,14.19f),.104f,i%2==0?0xcebc9c:0xa27d58,.25f,10,.88f);
                    b.Rod(new(xx,y+2.161f,14.19f),new(xx,y+2.189f,14.19f),.071f,0x644d42,.18f,8);
                }else for(int k=-2;k<=2;k++)
                    b.Box(xx+k*.113f,y+2.113f+Abs(k)*.017f,14.17f,.083f,.260f+Abs(k)*.033f,.236f,
                        k==0?0xcaaa7f:k%2==0?0xa4604c:0x799181,0,.25f);
            }
        }
        // Existing counters already block these articles. Open paths track the
        // outlines used before dressing, not the changing visual footprints.
        for(int i=0;i<4;i++){
            float x=-5.87f+i*.96f;
            b.Rod(new(x,y+.991f,12.60f),new(x,y+1.086f,12.60f),.205f,0xcda879,.24f,10,.82f);
            b.Rod(new(x,y+1.09f,12.60f),new(x,y+1.102f,12.60f),.158f,0x8e6851,.16f,10);
        }
        for(int i=0;i<6;i++){
            float x=3.63f+i*.552f;
            b.Box(x,y+1.046f,12.57f,.388f,.094f,.55f,i%2==0?0x6c8c75:0xba7761,0,.24f);
            b.Box(x,y+1.116f,12.57f,.373f,.048f,.521f,0xd7c7a6,0,.28f);
            if(i%2==1)b.Box(x,y+1.180f,12.588f,.315f,.088f,.389f,0x7d514d,0,.22f);
        }
        if(!reception)MallTill(b,-8.22f,y+.989f,7.89f);
        MallTill(b,6.83f,y+.991f,12.83f);
        if(!reception)MallPlant(b,-11.14f,y+.992f,7.93f,.59f);
        light.Spot(-8.8f,y+.036f,7.90f,7.12f,4.30f,0xffbf89,.16f);
        light.Spot(4.4f,y+.036f,12.12f,5.1f,4.34f,0xffb983,.32f);
    }

    static void PlateInlay(Forms b,float x,float y,float z){
        // The circular foyer emblem is a generic enamel set into the floor.
        // Wide tonal blocks, no fine repetitive lines or tenant insignia.
        b.Rod(new(x,y+.033f,z),new(x,y+.056f,z),1.69f,0xccaa70,.14f,22);
        b.Rod(new(x,y+.057f,z),new(x,y+.071f,z),1.58f,0x4f645d,.14f,22);
        foreach(float side in new[]{-1f,1f}){
            for(int i=0;i<3;i++){
                float d=i*.381f;
                FloorBand(b,x+side*(.42f+d)*.54f,y,z+.45f-d,.30f,.37f,
                    i==1?0xc2a276:0x9c7658,.076f);
            }
        }
    }

    void DressDepartmentGallery(Forms b,Forms light,Transform host,float y){
        // Colour bands hug each side of the opening; the atrium and stair
        // apertures remain mathematically and visually open.
        FloorBand(b,-11.03f,y,8.94f,9.21f,3.81f,0x576a58);
        FloorBand(b,-11.03f,y,10.88f,9.22f,.073f,MallCopper);
        FloorBand(b,-11.03f,y,7.02f,9.22f,.073f,MallCopper);
        FloorBand(b,0,y,10.09f,10.73f,.53f,0x667c6e);
        FloorBand(b,0,y,9.81f,10.77f,.058f,MallCopper);
        FloorBand(b,0,y,10.36f,10.77f,.048f,0x6d6c59);
        FloorBand(b,8.48f,y,2.64f,4.69f,2.76f,0x7f6851);
        FloorBand(b,8.48f,y,4.04f,4.7f,.071f,MallCopper);
        FloorBand(b,10.78f,y,13.68f,6.68f,.13f,0xbc996d);
        FloorBand(b,10.78f,y,13.83f,6.68f,.048f,0x596c66);
        // Trim below the rail at the opening reads from across the room.
        foreach(float z in new[]{MallVoid.yMin-.071f,MallVoid.yMax+.071f})
            b.Box(0,y-.071f,z,MallVoid.width,.26f,.13f,0x3e5b54,Metal,.17f);
        foreach(float x in new[]{MallVoid.xMin-.075f,MallVoid.xMax+.075f})
            b.Box(x,y-.071f,MallVoid.center.y,.143f,.26f,MallVoid.height,0x3e5b54,Metal,.17f);
        // The narrow troughs hang from the void side of the existing rail,
        // never over the player corridor. Tables below and food displays
        // above become visible from the same orbit.
        foreach(float x in new[]{-4.25f,3.74f}){
            b.Box(x,y+.78f,MallVoid.yMax-.176f,1.47f,.23f,.334f,0xa77552,Wood,.25f);
            b.Box(x,y+.907f,MallVoid.yMax-.176f,1.39f,.033f,.288f,0x49483c,0,.24f);
            for(int i=0;i<5;i++){
                float xx=x+(i-2)*.253f,z=MallVoid.yMax-.176f;
                b.Orb(xx,y+1.00f+(i%2)*.058f,z,.141f,.144f,.117f,
                    i%2==0?0x718957:0x517759,0,.26f,8,5);
            }
        }
        float plaque=MallViewPoint.x,plaqueZ=MallVoid.yMax-.104f;
        b.Box(plaque,y+.981f,plaqueZ,.81f,.089f,.385f,0x5d6860,Metal,.30f);
        b.Box(plaque,y+1.031f,plaqueZ,.665f,.017f,.274f,0xbca476,0,.42f);
        b.Box(plaque+.06f,y+1.045f,plaqueZ,.325f,.014f,.184f,0x7d8f81,0,.26f);
        for(int i=0;i<4;i++){
            float x=-13.63f+i*2.35f,z=8.91f;
            b.Box(x,y+1.001f,z,.698f,.02f,.386f,i%2==0?0x82806a:0xaa6951,0,.18f);
            if(i%2==0)MallPlant(b,x-.22f,y+.991f,z+.036f,.38f);
            b.Rod(new(x+.122f,y+1.009f,z-.058f),new(x+.122f,y+1.041f,z-.058f),.101f,0xd3c2a1,.23f,9);
            b.Rod(new(x+.122f,y+1.041f,z-.059f),new(x+.122f,y+1.122f,z-.059f),.055f,i%2==0?0x8c5846:0xa1926b,.22f,8,.78f);
            light.Spot(x,y+.046f,z,2.17f,2.48f,0xffbd7b,.22f);
        }
        // Behind the bistro counter, coloured menu board and shelves are
        // entirely over its existing footprint.
        b.Box(-10.97f,y+2.002f,14.179f,5.62f,.27f,.27f,0x5f4638,Wood,.18f);
        b.Box(-10.97f,y+1.86f,14.012f,5.36f,.044f,.058f,0xffcf98,0,1.32f);
        for(int i=0;i<8;i++){
            float x=-12.97f+i*.49f;
            b.Box(x,y+2.253f,14.167f,.331f,.22f,.145f,i%2==0?0xad7858:0xc2a274,0,.29f);
            b.Rod(new(x,y+1.001f,13.89f),new(x,y+1.105f,13.894f),.107f,0xb47d55,.30f,9,.63f);
        }
        MallTill(b,-8.49f,y+.992f,13.77f);
        MallPlant(b,-13.43f,y+.993f,13.84f,.72f);
        MallTill(b,10.06f,y+.991f,2.49f);
        MallPlant(b,6.88f,y+.991f,2.38f,.56f);
        light.Spot(-10.97f,y+.038f,12.91f,6.56f,4.01f,0xffbd82,.38f);
        light.Spot(8.48f,y+.054f,3.54f,5.07f,3.29f,0xffce93,.31f);
        var marker=Letter("OCHOZ  /  2",0,y+.054f,10.08f,.245f);
        marker.SetParent(host,false);marker.localRotation=Quaternion.Euler(90,0,0);
    }

    static void MallPlant(Forms b,float x,float y,float z,float scale){
        b.Rod(new(x,y+.022f*scale,z),new(x,y+.193f*scale,z),.16f*scale,0xb77e59,.21f,10,.76f);
        b.Rod(new(x,y+.20f*scale,z),new(x,y+.57f*scale,z),.021f*scale,0x637b50,.18f,7);
        for(int i=0;i<6;i++){
            float a=i*2.4f,r=(.065f+i*.021f)*scale;
            b.Orb(x+Cos(a)*r,y+(.28f+i*.041f)*scale,z+Sin(a)*r,
                .119f*scale,.098f*scale,.092f*scale,i%2==0?0x78935c:0x506f4c,0,.21f,7,5);
        }
    }
    static void MallTill(Forms b,float x,float y,float z){
        b.Box(x,y+.095f,z,.432f,.187f,.338f,MallInk,Metal,.21f);
        b.Box(x,y+.261f,z+.059f,.361f,.181f,.062f,0x71857c,Metal,.23f);
        b.Box(x,y+.269f,z+.020f,.294f,.130f,.024f,0xbcad82,0,.48f);
    }
}
