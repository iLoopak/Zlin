using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;

public partial class District {
    static readonly bool MarketFabricReference=UseMarketFabricReference();
    static bool UseMarketFabricReference(){
        var args=Environment.GetCommandLineArgs();
        return Array.IndexOf(args,"-streetTest")>=0&&Array.IndexOf(args,"-interiorCheck")>=0
            &&Array.IndexOf(args,"-marketFabricBaseline")>=0;
    }
    bool marketFabricApplied;

    const int Terrazzo=21, CeramicDado=22;
    const int ThresholdStone=0x9e9587,JointCement=0x858074,SealBronze=0xab9870;
    const int RampEdge=0x8c9185,StoneCore=0xc4b8a2;

    // Layout boundaries are material joins, not decals on a second floor.
    // Subdivision follows the exact walking surface, including the vestibule slope.
    static void MarketPanels(LandmarkRoom s,Forms b,float[] x,float[] z,float spanX,float spanZ,
        Func<int,int,float,float,(int ink,int kind)> finish){
        Vector3 Point(float u,float v)=>new(u,s.Surface(s.At(u,v))+.004f,v);
        for(int i=1;i<x.Length;i++)for(int j=1;j<z.Length;j++){
            float a=x[i-1],c=x[i],g=z[j-1],h=z[j];
            if(c<=a||h<=g)continue;
            var (ink,kind)=finish(i,j,(a+c)*.5f,(g+h)*.5f);
            int nx=Max(1,CeilToInt((c-a)/spanX)),nz=Max(1,CeilToInt((h-g)/spanZ));
            for(int u=0;u<nx;u++)for(int v=0;v<nz;v++){
                float l=Lerp(a,c,u/(float)nx),r=Lerp(a,c,(u+1f)/nx);
                float lo=Lerp(g,h,v/(float)nz),hi=Lerp(g,h,(v+1f)/nz);
                var p=Point(l,lo);var q=Point(l,hi);var t=Point(r,hi);var w=Point(r,lo);
                b.Triangle(p,q,t,ink,kind);b.Triangle(p,t,w,ink,kind);
            }
        }
    }

    static (int ink,int kind) MarketRampBorder(float edge,int field){
        if(edge>2.91f)return (0x75796d,Terrazzo);
        if(edge>2.73f)return (RampEdge,Terrazzo);
        return edge>2.69f?(SealBronze,Metal):(field,Terrazzo);
    }

    static void MarketFinishGround(LandmarkRoom s,Forms b){
        // The outer granite is swept and weathered, not a continuation of the
        // inside terrazzo. The fitted mat has metal strips across the walk,
        // with no collision step or bars sticking out into the doorway.
        var throat=new List<float>{-.64f,-.21f,-.19f,.07f,.127f,.165f};
        for(int j=0;j<9;j++){
            throat.Add(.177f+j*.059f);
            throat.Add(.192f+j*.059f);
        }
        throat.AddRange(new[]{.707f,.750f,RoomThroat});
        MarketPanels(s,b,new[]{-RoomDoorHalf,-.69f,-.646f,0,.646f,.69f,RoomDoorHalf},
            throat.ToArray(),.43f,.24f,(_,_,x,z)=>{
            if(z<-.21f)return (ThresholdStone,Terrazzo);
            if(z<-.19f)return (0x726d60,0);
            if(z<.07f)return (0xb4a891,Terrazzo);
            if(z<.165f||z>.707f||(Abs(x)>.646f&&Abs(x)<.69f))return (SealBronze,Metal);
            if(Abs(x)>.69f)return (0x8a8275,Terrazzo);
            float rib=(z-.177f)% .059f;
            bool steel=rib>=0&&rib<.015f;
            return (steel?0x9c9b8e:0x514f47,steel?Metal:0);
        });

        // A wide, quiet walking surface. Full-width bronze control joins run
        // across the ramp, and one pair of replacement tiles has a closer mix.
        float[] rampX={-MarketEntryHalf,-2.91f,-2.73f,-2.69f,-2.25f,-2.232f,-.755f,0,.755f,
            1.53f,2.25f,2.268f,2.69f,2.73f,2.91f,MarketEntryHalf};
        float[] rampZ={RoomThroat,1.31f,1.327f,2.09f,2.621f,2.639f,3.54f,3.555f,4.52f,4.546f,ArcadeNear};
        MarketPanels(s,b,rampX,rampZ,.44f,.42f,(_,j,x,z)=>{
            float edge=Abs(x);
            if(j==2||j==5||j==7||j==9)return (j==9?SealBronze:JointCement,j==9?Metal:0);
            if((edge>2.25f&&edge<2.268f)||(x> -2.25f&&x< -2.232f))return (JointCement,0);
            if(x>2.268f&&x<2.69f&&z>2.09f&&z<2.621f)return (0xb1a68d,Terrazzo);
            return MarketRampBorder(edge,z<1.31f?0xb8ab96:j==6||j==10?0xc0b29d:StoneCore);
        });

        var galleryX=new SortedSet<float>{ArcadeWest,-MarketEntryHalf,-2.91f,-2.73f,-2.69f,0,
            2.69f,2.73f,2.91f,MarketEntryHalf,ArcadeEast};
        int bays=(int)((ArcadeEast-ArcadeWest)/ShopModule+.5f);
        for(int i=0;i<bays;i++){
            // Cast in half bays. Full-size panel variation stays neutral
            // under the coloured signs, not a new tile palette per tenant.
            float joint=ArcadeWest+(i+.5f)*ShopModule;
            galleryX.Add(joint-.009f);galleryX.Add(joint+.009f);
        }
        var across=new float[galleryX.Count];galleryX.CopyTo(across);
        float lo=ArcadeAxis-ArcadeAisle,hi=ArcadeAxis+ArcadeAisle;
        float[] galleryZ={ArcadeNear,6.51f,6.53f,lo-.047f,lo,lo+.21f,lo+.35f,lo+.378f,lo+1.65f,
            ArcadeAxis,hi-1.65f,hi-.378f,hi-.35f,hi-.21f,hi,14.95f,16.18f,ArcadeFar};
        MarketPanels(s,b,across,galleryZ,1.52f,1.32f,(i,_,x,z)=>{
            if(z<lo){
                // Carry the vestibule inlay through the open centre bay to
                // the T-junction. The adjoining shop slabs are not tiled over.
                if(Abs(x)>=MarketEntryHalf)return (0xb3ada0,0);
                if(z>lo-.047f)return (SealBronze,Metal);
                if(z>6.51f&&z<6.53f&&Abs(x)<2.69f)return (JointCement,0);
                return MarketRampBorder(Abs(x),StoneCore);
            }
            if(z>hi)return (0xb3ada0,0);
            float dist=Min(z-lo,hi-z);
            bool joint=across[i]-across[i-1]<.033f;
            if(dist<.21f)return (joint?0x656960:0x95978a,Terrazzo);
            if(dist<.35f)return (joint?0x536960:0x6a8377,Terrazzo);
            if(dist<.378f)return (SealBronze,Metal);
            if(joint)return (JointCement,0);
            int pour=FloorToInt((x-ArcadeWest)/ShopModule+.5f);
            return (pour%4==0?0xc0b49f:pour%4==2?0xc8bda8:StoneCore,Terrazzo);
        });
    }

    // Everything outside the clear approach is part of the existing room
    // batch: tile bottom edges, one board and one utility door, not props in the way.
    void MarketFinishVestibule(LandmarkRoom s,Forms b,Forms shade,Forms glasswork){
        float deck=s.deck;
        const int paintedWall=0xd6cdb9,guide=0x48695f,casing=0x364c47;
        foreach(int sign in new[]{-1,1}){
            // Project the glaze past the existing section plinth; keep
            // the front outside the radius cleared by the physics shell.
            float outer=sign*(MarketEntryHalf+.060f),front=sign*(MarketEntryHalf-.121f);
            float near=RoomThroat+.022f,far=ArcadeNear-.046f,z=(near+far)*.5f,l=far-near;
            b.Box(outer,deck+1.13f,z,.141f,2.4f,l+.052f,paintedWall);
            for(int i=0;i<13;i++){
                float a=Lerp(near,far,i/13f),c=Lerp(near,far,(i+1)/13f),t=(a+c)*.5f;
                float floor=s.Surface(s.At(front,t));
                b.Box(front,floor+.399f,t,.069f,.771f,c-a-.006f,
                    i==(sign<0?4:9)?0x687a6a:i%5==1?0x61776a:0x587163,CeramicDado);
                b.Box(front-sign*.020f,floor+.793f,t,.094f,.046f,c-a-.007f,0x405e54,CeramicDado);
            }
            b.Box(outer-sign*.121f,deck+2.32f,z,.128f,.117f,l+.079f,casing,Metal,.12f);
            b.Box(outer-sign*.202f,deck+2.28f,z,.087f,.038f,l-.24f,0xffddb4,0,.87f);
            shade.Spot(sign*1.52f,deck+.012f,4.52f,2.67f,.57f,0xffdbad,.128f);
        }
        // Enamel notice frame with two layered paper
        // notices under the front acrylic. The reverse wall is a service riser.
        void OnWall(int side,float height,float z,float w,float h,float depth,int color,int kind=0,float bump=0){
            float x=side*(MarketEntryHalf-.119f-bump);
            b.Box(x,deck+height,z,depth,h,w,color,kind);
        }
        OnWall(-1,1.348f,2.83f,1.37f,.73f,.102f,0x716552);
        OnWall(-1,1.348f,2.83f,1.302f,.657f,.118f,0x3c5148,0,.011f);
        OnWall(-1,1.484f,2.556f,.371f,.205f,.011f,0xd4c793,0,.093f);
        OnWall(-1,1.322f,3.022f,.407f,.446f,.014f,0xe5d7b4,0,.090f);
        OnWall(-1,1.406f,2.658f,.300f,.273f,.011f,0xf1dfb8,0,.099f);
        for(int j=0;j<5;j++)OnWall(-1,1.408f-j*.047f,3.022f,.322f,.012f,.008f,0x757d6b,0,.104f);
        OnWall(-1,1.495f,2.658f,.257f,.027f,.009f,0x8e584c,0,.112f);
        float paneX=-MarketEntryHalf+.245f;
        glasswork.Facet(new(paneX,deck+1.031f,2.204f),new(paneX,deck+1.671f,2.204f),
            new(paneX,deck+1.671f,3.456f),new(paneX,deck+1.031f,3.456f),0xffffff);
        OnWall(1,1.396f,2.134f,.67f,1.13f,.073f,0x8e9080,Metal);
        OnWall(1,1.40f,2.134f,.597f,1.041f,.076f,0xb0a792,0,.009f);
        OnWall(1,1.39f,2.336f,.056f,.108f,.064f,0x615c4c,Metal,.049f);
        for(int j=0;j<4;j++)OnWall(1,1.009f+j*.061f,2.13f,.327f,.013f,.009f,0x6c7367,0,.051f);

        // A low enamel crossbar gives the junction a clear trim line.
        // Two painted arrows sit on the same board and point along the aisle.
        float signZ=ArcadeNear+.10f;
        b.Box(0,deck+2.674f,signZ,2*MarketEntryHalf,.437f,.155f,casing,Metal,.19f);
        b.Box(0,deck+2.675f,signZ-.086f,2*MarketEntryHalf-.117f,.334f,.030f,guide,0,.33f);
        b.Box(0,deck+2.908f,signZ,2*MarketEntryHalf+.071f,.058f,.216f,paintedWall);
        b.Box(0,deck+2.448f,signZ-.063f,2*MarketEntryHalf-.211f,.043f,.108f,0xf4d9ac,0,.99f);
        RoomLetter(s,0,deck+2.680f,signZ-.107f,"TRŽNICE  /  OBCHODNÍ PASÁŽ",.269f);
        foreach(int sign in new[]{-1,1}){
            float x=sign*2.50f,z=signZ-.1075f,h=deck+2.67f;
            b.Box(x-sign*.111f,h,z,.221f,.038f,.007f,0xe1cc9a,0,.37f);
            var p=new Vector3(x+sign*.17f,h,z-.003f);
            var q=new Vector3(x-sign*.002f,h-.096f,z-.003f);
            var r=new Vector3(x-sign*.002f,h+.096f,z-.003f);
            if(sign<0)b.Triangle(p,r,q,0xe1cc9a,0);else b.Triangle(p,q,r,0xe1cc9a,0);
        }
    }
}
