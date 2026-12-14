using UnityEngine;
using Zlin.Atmosphere;
using V=UnityEngine.Vector2;

public partial class District {
    static bool MarketReference=>System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-marketBaseline")>=0;
    bool marketLoaded,marketProbe,marketWalk,marketRoof;
    bool LoadMarketArt(Forms canopy,V p,V axis){
        if(MarketReference||!Forms.AppendKit("MarketCanopy",canopy))return false;
        marketWalk=Forms.LoadKit("MarketWalk",false);
        marketRoof=Forms.LoadKit("MarketRoofs");
        // A low wash beneath the louvres; original post locations, count,
        // solid bounds and oriented weather registration are not changed.
        foreach(float d in new[]{-9.7f,-3.23f,3.23f,9.7f}){
            V q=p+d*axis;
            Dab(q,2.52f,1,.47f);
        }
        Trace(p-axis*12,p+axis*12,1.35f,0,.33f);
        return marketLoaded=true;
    }

    void MarketFrames(){
        if(delay-->0)return;
        if(stage==0 && (!MarketReference&&(!marketLoaded||!marketWalk||!marketRoof))){
            Debug.LogError("MARKET Blender mesh not loaded");Application.Quit(2);return;
        }
        if(stage==4){
            // Walk underneath in the same scene. The imported roof may
            // never leave opaque fins behind after the shelter fades.
            foot=focus=new(589,136);
            Draw(2);
            var sheet=canopyList.Find(c=>D(c.center,foot)<.1f).sheet;
            if(!sheet || sheet.enabled || Solid(foot,.38f)){
                Debug.LogError("MARKET canopy cutaway or clear platform");Application.Quit(2);return;
            }
            Checkpoint("05-platform-cutaway");return;
        }
        if(stage>=5){
            Debug.Log($"MARKET PASS – {(MarketReference?"reference":"Blender kits")}, paired cameras and clear shelter");Application.Quit();return;
        }
        var shots=new (string title,V p,float heading,double time)[]{
            ("01-platform-day",new(588,127.6f),0,13),
            ("02-market-day",new(565.6f,135.2f),41,13),
            ("03-platform-dusk",new(588,127.6f),0,19.5),
            ("04-market-dusk",new(565.6f,135.2f),41,19.5)
        };
        var s=shots[stage];
        atmosphere.SetTime(s.time);atmosphere.SetWeather(stage<2?WeatherKind.Dry:WeatherKind.Rain,true);
        atmosphere.SetWetness(stage<2?0:1);
        Orbit(0,0,true);Orbit(s.heading,0,false);foot=focus=s.p;Draw(2);
        Checkpoint(s.title);
    }
}
