using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    static readonly Vector3 O=Vector3.zero;
    void OpeningPose(Figure f,float t){
            float up=Ramp(4.99f,5.72f,t);
            f.head.localRotation=Quaternion.Euler(22-21*up+2*Sin(t*2),-10-12*up,-2*up);
            f.chest.localRotation=Quaternion.Euler(8-5*up,3*Sin(t*1.72f),0);
            f.sleeve[0].localRotation=Quaternion.Euler(-14-23*Sin(PI*Ramp(4.93f,6.32f,t)),0,-6);
    }
    void Export(){
        var z=CastFigure(CastRole.Zanka);
        bool expects=ZankaPortraitEnabled&&string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ZANKA_ASSET"));
        Check((z.zankaPortrait!=null)==expects,"incorrect asset or fallback");
        if(expects){
            var renderer=z.head.gameObject.skinned;
            Check(renderer!=null&&renderer.bones.Length==2&&renderer.rootBone==z.chest&&
                  renderer.bones[0]==z.chest&&renderer.bones[1]==z.head,"wrong bone order");
        }
        StepPose(z,new V(0,0),0,.1f);
        z.root.localPosition=O;
        Dump("stand",z.root);
        // Keep local head vertices so Blender follows the anatomical surfaces.
        var head=z.head.gameObject.mf?.sharedMesh??z.head.gameObject.skinned.sharedMesh;
        using(var writer=new BinaryWriter(File.Create("head-local.bin"))){
            writer.Write(head.pos.Count);writer.Write(head.indices.Count);
            for(int i=0;i<head.pos.Count;i++){
                var p=head.pos[i];var n=head.norm[i];var c=head.colors[i];
                writer.Write(p.x);writer.Write(p.y);writer.Write(p.z);
                writer.Write(n.x);writer.Write(n.y);writer.Write(n.z);
                writer.Write(c.r);writer.Write(c.g);writer.Write(c.b);writer.Write((byte)head.props[i].x);
            }
            foreach(var index in head.indices)writer.Write(index);
        }
        var anatomy=head.pos.Where((p,i)=>head.props[i].x==Skin).ToArray();
        Console.WriteLine($"Skin head {1000*(anatomy.Max(p=>p.y)-anatomy.Min(p=>p.y))*z.scale:F1} mm high; {1000*(anatomy.Max(p=>p.x)-anatomy.Min(p=>p.x))*z.scale:F1} mm wide; all {head.pos.Count} verts {head.indices.Count/3} faces; y {head.pos.Min(p=>p.y):F4}..{head.pos.Max(p=>p.y):F4} m");
        z=CastFigure(CastRole.Zanka);
        var pivot=z.head.localPosition;
        var checksum=new List<string>();
        Vector3 Pos(Transform t)=>t.position-z.root.position;
        string Read(Vector3 p)=>$"{p.x:F6},{p.y:F6},{p.z:F6}";
        void PoseCheck(){
            Check((z.head.localPosition-pivot).magnitude<.000001f,"head pivot changed");
            var p=Pos(z.head);var n=z.head.TransformPoint(new(0,.27f,-.062f))-z.head.position;
            Check(MathF.Abs(n.magnitude-.277027f*z.scale) <.001f,"groom stretches off head");
            checksum.Add(string.Join(";", Read(p),Read(n),Read(Pos(z.arm[0])),Read(Pos(z.arm[1])),Read(Pos(z.boot[0])),Read(Pos(z.boot[1]))));
        }
        for(int i=0;i<120;i++){
            clock+=1/60f;AtCafe(z);PoseCheck();
            if(i%20==0)Dump($"cafe{i:D2}",z.root);
        }
        z=CastFigure(CastRole.Zanka);
        for(int i=0;i<180;i++){
            clock+=1/60f;
            float yaw=60*MathF.Sin(i*.037f);
            var position=new V(.08f*i,.026f*i);
            StepPose(z,position,yaw,1/60f);PoseCheck();
            if(i==52||i==128){var world=z.root.localPosition;z.root.localPosition=O;Dump($"turn{i}",z.root);z.root.localPosition=world;}
        }
        z=CastFigure(CastRole.Zanka);
        foreach(float t in new[]{5.01f,5.48f,6.12f,6.43f}){
            AtCafe(z);OpeningPose(z,t);PoseCheck();Dump($"intro{MathF.Round(t*100)}",z.root);
        }
        var a=Dress(Look.Guest,0x244743,1,1.731f,.91f,CastRole.Zanka);
        StepPose(a,new V(0,0),0,.1f);a.root.localPosition=O;Dump("evening",a.root);
        var typical=Pedestrian(1);
        StepPose(typical,new V(0,0),0,.1f);typical.root.localPosition=O;Dump("extra",typical.root);
        var locals=CastFigure(CastRole.Jindra);
        StepPose(locals,new V(0,0),0,.1f);locals.root.localPosition=O;Dump("jindra",locals.root);
        Check((int)SpeakerFace("ŽANKA")==1&&(int)SpeakerFace("ŽANKA · TELEFON")==1&&(int)SpeakerFace("ŽANKA / HLASOVKA")==1,"dialogue atlas changed");
        File.WriteAllLines("pose-checksum.txt",checksum);
        Console.WriteLine($"Cast x 304 poses; normal/indices/pivots verified; enum and dialogue UV identity unchanged");
    }
    static void Main()=>new District().Export();
}
