using System;
using System.Security.Cryptography;
using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    // Surface correction only, guarded by all bytes of the exact source tile.
    // These runs are the inclusive ordinals in the grass layer, not XYZ edits.
    const string KucCentreSha="53867DC69FBECA2423A023C58A34AA1022EF8E8ADF3B7012AC6D98E2909A473D";
    const int KucGrassVertices=45467*3,KucFaceCount=237;
    static readonly (int first,int last)[] KucFaceRuns={
        (4820,4820),(4822,4843),(5186,5186),(5190,5194),(5198,5232),
        (5560,5588),(5891,5892),(5894,5918),(6237,6265),(6590,6591),
        (6594,6623),(6918,6934),(7223,7238),(7559,7572),(7939,7947)
    };
    static bool KucOriginal()=>Array.IndexOf(Environment.GetCommandLineArgs(),"-kucForecourtOriginal")>=0;
    int kucForecourtApplied;

    bool FitsKucForecourt(byte[] centre){
        kucForecourtApplied=0;
        if(referenceDistrict||KucOriginal())return false;
        using var sha=SHA256.Create();
        if(centre.Length==3467500&&BitConverter.ToString(sha.ComputeHash(centre)).Replace("-","")==KucCentreSha)
            return true;
        Debug.LogWarning("KUC: Centre survey changed; preserving its original surfaces.");
        return false;
    }
    static bool KucStoneFace(int i,ref int run){
        while(run<KucFaceRuns.Length&&i>KucFaceRuns[run].last)run++;
        return run<KucFaceRuns.Length&&i>=KucFaceRuns[run].first;
    }

    static readonly V[] KucWalk={
        new(410.4f,-137.46f),new(415.3f,-137.5f),new(430,-138),new(461,-138),new(461.2f,-149)
    };
    bool CheckKucForecourt(){
        bool installed=kucForecourtApplied==(referenceDistrict||KucOriginal()?0:KucFaceCount);
        if(!installed)Debug.LogError($"KUC: unexpected forecourt face count {kucForecourtApplied}");
        else Debug.Log($"KUC: {kucForecourtApplied} forecourt triangles selected");
        return installed&&CheckLanding("Kongresové centrum → U13 předprostor",KucWalk);
    }
}
