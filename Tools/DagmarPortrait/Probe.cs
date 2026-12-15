using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    void Godmother(){
        var dagmar=CastFigure(CastRole.Dagmar);
        bool isPortrait=dagmar.head.gameObject.skinned!=null;
        Check((int)SpeakerFace("DAGMAR")==4 && (int)SpeakerFace("DAGMAR   /   DRUHÁ OBÁLKA")==4,"atlas");
        var pivot=dagmar.head.localPosition;
        Check((pivot-new Vector3(0,.616f,.041f)).magnitude<.000001f,"head pivot");
        Check(dagmar.scale==1.6f/1.81f&&dagmar.build==.96f,"cast height/width");
        var renderer=dagmar.head.gameObject.skinned;
        if(isPortrait)Check(renderer.bones.Length==2&&renderer.rootBone==dagmar.chest&&
                  renderer.bones[0]==dagmar.chest&&renderer.bones[1]==dagmar.head,"wrong bone order");
        var mesh=renderer?.sharedMesh??dagmar.head.gameObject.mf.sharedMesh;
        Console.WriteLine($"Dagmar · {(isPortrait?"new":"stock")} · {(dagmar.streetCast?"street":"close")} · head {mesh.pos.Count} vertices, {mesh.indices.Count/3} triangles");
        var poses=new List<string>();
        string Position(Transform o){
            var p=o.position;
            return FormattableString.Invariant($"{p.x:F6},{p.y:F6},{p.z:F6}");
        }
        // Same actor, rotation and 70 cm desk offset as DrawRanni, on the fixture ramp.
        for(int i=0;i<240;i++){
            clock+=1/60f;
            var at=new V(0,.7f);
            float yaw=180;
            if(i>=120){
                at+=new V(.01f*(i-120),.013f*(i-120));
                yaw+=49*MathF.Sin(i*.049f);
            }
            StepPose(dagmar,at,yaw,1/60f);
            Check((dagmar.head.localPosition-pivot).magnitude<.000001f,"head pivot moved");
            poses.Add(string.Join(";",Position(dagmar.head),Position(dagmar.chest),Position(dagmar.arm[0]),
                Position(dagmar.arm[1]),Position(dagmar.boot[0]),Position(dagmar.boot[1])));
            if(i==45||i==174){
                // Recenter only for the studio; restore actor before the next pose.
                var pos=dagmar.root.localPosition;var rot=dagmar.root.localRotation;
                dagmar.root.localPosition=Vector3.zero;dagmar.root.localRotation=Quaternion.Euler(0,0,0);
                Dump(i==45?"stand":"stride",dagmar.root);
                dagmar.root.localPosition=pos;dagmar.root.localRotation=rot;
            }
        }
        File.WriteAllLines("pose-checksum.txt",poses);
        using var sha=SHA256.Create();
        using var controls=File.CreateText("controls.txt");
        void Record(Figure actor,string label){
            StepPose(actor,new V(0,0),0,.1f);
            Dump("control",actor.root);
            using var input=File.OpenRead("control.bin");
            controls.WriteLine($"{label} {Convert.ToHexString(sha.ComputeHash(input))}");
        }
        for(int i=0;i<castNames.Length;i++)
            if((CastRole)i!=CastRole.Dagmar)Record(CastFigure((CastRole)i),castNames[i]);
        foreach(int i in new[]{1,5,2,6,15,3,4,7,11})Record(Pedestrian(i,street:true),"street-"+i);
        File.Delete("control.bin");
    }
    static void Main(string[] args){
        if(args.Contains("-lineup")){
            var stage=new District();
            stage.ConfigureCapture(args);
            stage.StudioCast(new Forms());
            for(int i=0;i<80;i++)stage.StudioFrame();
            Check(Application.exiting==1,"studio did not finish");
            foreach(string name in new[]{"dagmar-portrait","dagmar-three"})
                Check(ScreenCapture.cuts.Contains(Path.Combine(".",name+".png"))==args.Contains("-dagmar-proof"),"missing or extra Dagmar shot");
            Console.WriteLine($"Lineup passed: {ScreenCapture.cuts.Count} capture paths.");
        }else new District().Godmother();
    }
}
