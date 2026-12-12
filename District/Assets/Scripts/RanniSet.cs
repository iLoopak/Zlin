using UnityEngine;
using static Forms;
using V=UnityEngine.Vector2;
using Leg=Zlin.Story.Ranni.Leg;

public partial class District {
    Transform cupBag,coffeeTray;
    Figure godmother;

    static void RanniCup(Forms b,float x,float y,float z){
        b.Rod(new(x,y,z),new(x,y+.119f,z),.033f,0xffefd6,0,12,1.34f);
        b.Rod(new(x,y+.037f,z),new(x,y+.091f,z),.038f,0x18625a,0,12,1.13f);
        b.Rod(new(x,y+.119f,z),new(x,y+.132f,z),.047f,ink,0,12);
        b.Box(x+.02f,y+.132f,z,.012f,.004f,.02f,ochre);
    }

    void BuildRanni(){
        // Povidlový and one cup for Dad, then two seven-cup carriers on the cake box.
        var b=new Forms();
        b.Box(0,-.076f,0,.37f,.032f,.25f,0xc99253,Wood);
        b.Box(-.062f,-.027f,0,.18f,.067f,.19f,0xf1d1a3);
        b.Box(-.062f,.01f,0,.02f,.009f,.196f,0x18625a);
        RanniCup(b,.106f,-.06f,0);
        cupBag=b.Finish("Ranní • pro tátu");
        cupBag.gameObject.SetActive(false);
        b=new Forms();
        b.Box(0,-.056f,0,.57f,.155f,.45f,0xb98a55,Wood);
        b.Box(0,.026f,0,.58f,.018f,.46f,0xf8daa8);
        for(int s=-1;s<=1;s+=2){
            float x=.144f*s;
            b.Box(x,.052f,0,.267f,.04f,.445f,0x18625a);
            for(int j=0;j<7;j++)RanniCup(b,x+(j%2==0?-.059f:.059f),.07f,(j/2-1.5f)*.104f);
        }
        coffeeTray=b.Finish("Ranní • kontrolní den");
        coffeeTray.gameObject.SetActive(false);

        // Outdoor sign-in desk on the paved apron, clear of the crossing and the walking paths.
        // No interior, loading seam or change to the survey footprint.
        b=new Forms();
        b.Box(0,.81f,0,2.4f,.085f,.86f,0x986237,Wood);
        for(int s=-1;s<=1;s+=2){
            b.Box(s*1.04f,.39f,0,.077f,.8f,.68f,0x404552);
            b.Box(s*1.13f,1.14f,1.14f,.075f,2.36f,.07f,iron);
        }
        b.Box(0,.46f,-.34f,2.26f,.63f,.048f,0x233d4a);
        b.Box(0,.731f,-.37f,2.26f,.043f,.018f,0xee9842,0,.3f);
        b.Box(-.31f,.861f,0,1.02f,.014f,.586f,0xf2e5ce,0,0,5);
        for(int j=0;j<4;j++)b.Box(-.64f+j*.212f,.871f,.03f,.166f,.006f,.27f,0x71879b);
        RanniCup(b,.73f,.853f,-.09f);
        b.Box(0,1.61f,1.14f,2.27f,1.28f,.075f,0xe3e0cf);
        b.Box(0,2.26f,1.14f,2.36f,.33f,.092f,0x233d4a);
        for(int j=0;j<4;j++){
            float y=2.04f-j*.262f;
            b.Box(-.963f,y,1.091f,.081f,.08f,.021f,0xb8372d);
            b.Box(-.61f+j*.065f,y,1.091f,.4f+j*.13f,.032f,.021f,0x233d4a);
        }
        b.Box(.62f,1.54f,1.091f,.61f,.41f,.021f,0xf1c778,0,0,0);
        var desk=b.Finish("Dvacátá • kontrolní den");
        var label=Letter("M O D U L",0,2.26f,1.078f,.20f);
        label.SetParent(desk,false);
        desk.position=Ground(modulDesk);
        Block(modulDesk.x,modulDesk.y+.41f,2.4f,1.68f);
        godmother=Dress(Look.Trench,0xb58a5d,39,1.60f,.96f);
        godmother.root.gameObject.SetActive(false);
    }

    void DrawRanni(float dt){
        bool show=ranni.Active&&D(Target,modulDesk)<48;
        if(godmother.root.gameObject.activeSelf!=show)godmother.root.gameObject.SetActive(show);
        if(show)StepPose(godmother,modulDesk+V.up*.70f,180,dt);
        bool onFoot=!driving&&!ranni.Talking;
        bool single=onFoot&&ranni.Goal==Leg.Coffee,full=onFoot&&ranni.Goal==Leg.Site;
        if(cupBag.gameObject.activeSelf!=single)cupBag.gameObject.SetActive(single);
        if(coffeeTray.gameObject.activeSelf!=full)coffeeTray.gameObject.SetActive(full);
        if(single||full)Hold(hero,single?cupBag:coffeeTray);
    }
}
