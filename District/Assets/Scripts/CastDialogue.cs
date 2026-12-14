using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;

public partial class District {
    // Row-major from the top left of BilyKunCast. The role also selects the 3D costume.
    enum CastRole { Extra=-1,Vojta,Zanka,Jindra,Patrik,Dagmar,Vlasta,Barina,Hradil }
    static readonly string[] castNames={"VOJTA","ŽANKA","JINDRA","PATRIK","DAGMAR","VLASTA","BAŘINA","HRADIL"};
    Texture2D castSheet;
    bool castSheetRequested;

    // Labels such as "JINDRA   /   ROZHLAS" and "ŽANKA · TELEFON" keep their full
    // wording. A prop, anonymous passenger or similar name must not reveal a face.
    static CastRole SpeakerFace(string speaker){
        if(!string.IsNullOrEmpty(speaker)){
            for(int i=0;i<castNames.Length;i++){
                string name=castNames[i];
                if(!speaker.StartsWith(name,System.StringComparison.Ordinal))continue;
                int n=name.Length;
                while(n<speaker.Length&&speaker[n]==' ')n++;
                if(n==speaker.Length||speaker[n]=='/'||speaker[n]=='·')return (CastRole)i;
            }
        }
        return CastRole.Extra;
    }

    void CastInset(float left,float top,float size,CastRole role){
        if(!castSheetRequested){
            castSheet=Resources.Load<Texture2D>("BilyKunCast");
            castSheetRequested=true;
        }
        if(role!=CastRole.Extra&&castSheet){
            int cell=(int)role;
            // Keep the 2:1 atlas upright (UV origin at bottom left), with a small
            // bleed margin inside each painting even when the HUD selects mip 3.
            const float edge=.018f,span=1-2*edge;
            Rect uv=new((cell%4+edge)*.25f,(1-cell/4+edge)*.5f,span*.25f,span*.5f);
            GUI.DrawTextureWithTexCoords(new(left,top,size,size),castSheet,uv,false);
            return;
        }
        // Unattributed text: the same dark factory window, no invented speaker.
        Fill(new(left,top,size,size),Ink(0x14252a));
        float unit=size/12;
        for(int col=0;col<3;col++)for(int row=0;row<3;row++){
            int tone=col==1&&row==2?0xa47645:row==0?0x34454a:0x293d42;
            Fill(new(left+(3.2f+col*1.95f)*unit,top+(2.6f+row*2.35f)*unit,1.67f*unit,2.1f*unit),Ink(tone));
        }
    }

    void CastDialogue(float w,float h,string speaker,string line,string chapter,string keys,bool special=false){
        // Keep the text, prompts and baseline in exactly the same place across a
        // change of speaker or a cut to a document. On tiny viewports text wins.
        float width=Min(720,w-54),inset=w>=926?152:0,top=h-182;
        float panel=(w-width-inset)/2,left=panel+inset;
        DispatchCard(new(panel,top,width+inset,152),special?teal:amber);
        if(inset>0)CastInset(panel,top,inset,SpeakerFace(speaker));
        Fill(new(left,top,5,152),special?teal:amber);
        Caption(new(left+22,top+11,width-44,22),speaker,14,amber,true,TextAnchor.MiddleLeft);
        Caption(new(left+width-180,top+11,158,22),chapter,12,dim,true,TextAnchor.MiddleRight);
        bool wrap=textStyle.wordWrap;
        textStyle.wordWrap=true;
        Caption(new(left+22,top+38,width-44,65),line,21,paper,false,TextAnchor.MiddleLeft);
        textStyle.wordWrap=wrap;
        Fill(new(left+22,top+108,width-44,1),Ink(0x354854));
        Caption(new(left+22,top+115,width-44,27),keys,15,special?teal:paper,true,TextAnchor.MiddleLeft);
    }
}
