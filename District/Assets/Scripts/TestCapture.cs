using System.IO;
using UnityEngine;

public partial class District {
    // A standalone -batchmode player has no window to read, even with Metal.
    // Give the existing URP camera a persistent output, not a second render.
    // IMGUI is drawn to the window and is deliberately absent in this mode.
    RenderTexture checkTarget;
    Texture2D checkPixels;
    void ConfigureCapture(string[] args){
        if(!Application.isBatchMode)return;
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null){
            Debug.LogError("CAPTURE needs a graphics device; omit -nographics.");
            Application.Quit(2);return;
        }
        int Size(string flag,int fallback){
            int i=System.Array.IndexOf(args,flag);
            return i>=0&&i+1<args.Length&&int.TryParse(args[i+1],out int n)&&n>0&&n<=8192?n:fallback;
        }
        int w=Size("-screen-width",1280),h=Size("-screen-height",720);
        checkTarget=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        if(!checkTarget.Create()){
            Debug.LogError("CAPTURE could not create offscreen target.");
            Application.Quit(2);return;
        }
        cam.targetTexture=checkTarget;
        checkPixels=new Texture2D(w,h,TextureFormat.RGB24,false);
        Debug.Log($"CAPTURE offscreen {w}x{h} camera only, no IMGUI");
    }

    void CaptureFrame(string path){
        if(checkTarget)StartCoroutine(SnapAtEnd(path));
        else ScreenCapture.CaptureScreenshot(path);
    }
    System.Collections.IEnumerator SnapAtEnd(string path){
        yield return new WaitForEndOfFrame();
        WriteCapture(path);
    }
    void WriteCapture(string path,bool jpg=false){
        var old=RenderTexture.active;
        Texture2D image=null;
        try {
            if(checkTarget){
                RenderTexture.active=checkTarget;
                image=checkPixels;
                image.ReadPixels(new Rect(0,0,checkTarget.width,checkTarget.height),0,0,false);
            }else image=ScreenCapture.CaptureScreenshotAsTexture();
            if(!image)throw new System.InvalidOperationException("No captured frame");
            File.WriteAllBytes(path,jpg?image.EncodeToJPG(90):image.EncodeToPNG());
        }catch(System.Exception e){
            Debug.LogError($"CAPTURE failed {path}: {e.Message}");
            Application.Quit(2);
        }finally{
            RenderTexture.active=old;
            if(image&&image!=checkPixels)Destroy(image);
        }
    }
    void OnDestroy(){
        if(!checkTarget)return;
        if(cam&&cam.targetTexture==checkTarget)cam.targetTexture=null;
        checkTarget.Release();Destroy(checkTarget);
        if(checkPixels)Destroy(checkPixels);
    }
}
