using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    // All light marks, including fixed building/shop sources. A damaged lamp
    // removes only its own contribution; keep the next nearest warm source,
    // underlying terrain bytes, drainage and contact term exactly as before.
    readonly struct LightMark {
        readonly float x,z,r,inv,amount;
        public readonly StreetLamp owner;
        public LightMark(V p,float radius,float amount,StreetLamp owner){
            x=(p.x+144)*density-.5f;z=(p.y+176)*density-.5f;
            r=radius*density;inv=1/(r*r);this.amount=amount;this.owner=owner;
        }
        public RectInt Area{
            get {
                int l=Clamp((int)(x-r),0,sx),b=Clamp((int)(z-r),0,sz);
                int h=Clamp((int)(x+r)+1,l,sx),top=Clamp((int)(z+r)+1,b,sz);
                return new(l,b,h-l,top-b);
            }
        }
        public float Weight(int i,int j)=>1-((x-i)*(x-i)+(z-j)*(z-j))*inv;
        public void Paint(RectInt region,Color32[] values,Color32[] dirs,int originX,int originY,int stride){
            RectInt a=Area;
            for(int j=Max(a.yMin,region.yMin);j<Min(a.yMax,region.yMax);j++)
            for(int i=Max(a.xMin,region.xMin);i<Min(a.xMax,region.xMax);i++){
                float v=Weight(i,j);
                if(v<=0)continue;
                int k=(j-originY)*stride+(i-originX);
                float light=255*amount*v*v*v;
                if(light>values[k].g){
                    dirs[k]=new Color32((byte)(128+(x-i)*3),(byte)(128+(z-j)*3),(byte)(amount*255),dirs[k].a);
                    values[k].g=(byte)RoundToInt(light);
                }
            }
        }
    }
    sealed class LampPatch {
        public RectInt area;
        public Color32[] values,dirs;
        public LightMark[] nearby;
        public void Repaint(){
            for(int i=0;i<values.Length;i++){
                values[i].g=0;
                dirs[i]=new Color32(0,0,0,dirs[i].a);
            }
            foreach(var m in nearby)if(m.owner==null||!m.owner.broken)
                m.Paint(area,values,dirs,area.x,area.y,area.width);
        }
    }
    readonly List<LightMark> lampDabs=new();
    Texture2D streetField,streetDirections,lampPatchA,lampPatchB;
    bool subregionCopy;
    void BakeStreetTextures(){
        foreach(var m in lampDabs){
            if(m.owner==null)continue;
            RectInt area=m.Area;
            if(area.width==0||area.height==0)continue;
            var p=new LampPatch{area=area,values=new Color32[area.width*area.height],dirs=new Color32[area.width*area.height]};
            for(int j=0;j<area.height;j++){
                int k=(area.y+j)*sx+area.x;
                System.Array.Copy(field,k,p.values,j*area.width,area.width);
                System.Array.Copy(lampDirections,k,p.dirs,j*area.width,area.width);
            }
            p.nearby=lampDabs.FindAll(x=>area.Overlaps(x.Area)).ToArray();
            m.owner.patch=p;
        }
        lampDabs.Clear();
        subregionCopy=(SystemInfo.copyTextureSupport&CopyTextureSupport.Basic)!=0;
        streetField=new Texture2D(sx,sz,TextureFormat.RGBA32,false,true){name="Grade • lamps • drainage • occlusion",wrapMode=TextureWrapMode.Clamp};
        streetField.SetPixels32(field);streetField.Apply(false,subregionCopy);field=null;
        Shader.SetGlobalTexture("_StreetField",streetField);
        streetDirections=new Texture2D(sx,sz,TextureFormat.RGBA32,false,true){name="Local light vectors",wrapMode=TextureWrapMode.Clamp};
        streetDirections.SetPixels32(lampDirections);streetDirections.Apply(false,subregionCopy);lampDirections=null;
        Shader.SetGlobalTexture("_StreetDirections",streetDirections);
    }
    void DisposeLampLighting(){
        if(streetField)Destroy(streetField);if(streetDirections)Destroy(streetDirections);
        if(lampPatchA)Destroy(lampPatchA);if(lampPatchB)Destroy(lampPatchB);
        foreach(var c in lampChunks.Values){ReleaseLampModel(c.bodies);ReleaseLampModel(c.halos);}
        foreach(var l in brokenLamps)ReleaseLampModel(l.fallen);
    }
    void FlushLampLight(){
        if(dirtyLampLight.Count==0)return;
        if(!streetField){dirtyLampLight.Clear();return;}
        if(!subregionCopy){
            // Compatibility fallback. At most one full upload per texture per
            // changed frame, not per lamp and never as an ordinary frame cost.
            foreach(var l in dirtyLampLight)if(l.patch is LampPatch p){
                p.Repaint();RectInt r=p.area;
                streetField.SetPixels32(r.x,r.y,r.width,r.height,p.values);
                streetDirections.SetPixels32(r.x,r.y,r.width,r.height,p.dirs);
            }
            streetField.Apply(false,false);streetDirections.Apply(false,false);
        }else{
            // Same-format, non-mipmapped rectangles. Only the dirty part of
            // either atlas crosses the CPU/GPU boundary after load.
            const int tile=56,columns=8;
            int rows=Max(1,CeilToInt(dirtyLampLight.Count/(float)columns));
            int width=tile*columns,height=tile*rows;
            if(!lampPatchA||lampPatchA.height<height){
                if(lampPatchA)Destroy(lampPatchA);if(lampPatchB)Destroy(lampPatchB);
                lampPatchA=new Texture2D(width,height,TextureFormat.RGBA32,false,true){name="Light edit scratch"};
                lampPatchB=new Texture2D(width,height,TextureFormat.RGBA32,false,true){name="Light direction edit scratch"};
            }
            int i=0;
            foreach(var l in dirtyLampLight)if(l.patch is LampPatch p){
                p.Repaint();
                int x=(i%columns)*tile,y=(i/columns)*tile;
                lampPatchA.SetPixels32(x,y,p.area.width,p.area.height,p.values);
                lampPatchB.SetPixels32(x,y,p.area.width,p.area.height,p.dirs);
                i++;
            }
            lampPatchA.Apply(false,false);lampPatchB.Apply(false,false);
            i=0;
            foreach(var l in dirtyLampLight)if(l.patch is LampPatch p){
                int x=(i%columns)*tile,y=(i/columns)*tile;
                var r=p.area;
                Graphics.CopyTexture(lampPatchA,0,0,x,y,r.width,r.height,streetField,0,0,r.x,r.y);
                Graphics.CopyTexture(lampPatchB,0,0,x,y,r.width,r.height,streetDirections,0,0,r.x,r.y);
                i++;
            }
        }
        dirtyLampLight.Clear();
    }
}
