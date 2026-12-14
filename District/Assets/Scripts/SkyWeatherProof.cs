using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly (string label,double hour,bool rain,bool on,float age)[] skyWeatherCases={
        ("01-day-reference",14.5,false,false,-2),
        ("02-day-study",14.5,false,true,-2),
        ("03-flight-growing",14.5,false,true,21),
        ("04-flight-long",14.5,false,true,52),
        ("05-flight-dispersing",14.5,false,true,94),
        ("06-rain-reference",14.5,true,false,-2),
        ("07-rain-study",14.5,true,true,52),  // forced flight still suppresses itself
        ("08-night-reference",23,false,false,-2),
        ("09-night-study",23,false,true,52)
    };
    bool skyWeatherProof,skyWeatherProofEnded;
    Matrix4x4 weatherView,weatherProjection;
    CameraClearFlags weatherClear;
    int weatherMask;
    bool ConfigureSkyWeatherProof(string[] args){
        skyWeatherProof=Array.IndexOf(args,"-skyWeatherProof")>=0;
        return skyWeatherProof;
    }
    void SkyWeatherFrames(){
        if(skyWeatherProofEnded||delay-->0)return;
        void Fail(string detail){
            skyWeatherProofEnded=true;Debug.LogError("SKY WEATHER PROOF "+detail);Application.Quit(2);
        }
        if(!atmosphere){Fail("needs live atmosphere");return;}
        if(stage>=skyWeatherCases.Length){
            Debug.Log("ROUTE PASS – sky weather study at fixed view, compare native captures for pixels and contrast");
            skyWeatherProofEnded=true;Application.Quit();return;
        }
        // External landmarks stay in frame; the same normal walkable point
        // has already been used by the surveyed Okružní camera proofs.
        if(stage==0){
            HoldClock();threeQuarter=thirdPerson=true;shiftOpen=true;desk=DeskPage.Play;
            clock=Max(clock,doorStart+.6f);hideHud=true;
            bool withSkyline=skylineEnabled;
            skylineEnabled=false;SetSkylineVisible(false);LeaveShoulder();
            foot=new V(788.5f,982.29f);facing=202;velocity=walkMotion=V.zero;SnapView();
            ShoulderAxes(V.zero,new V(0,(QuarterPitch-3.5f)/.115f),0,0,false);
            Draw(2);
            if(!shoulderLive||Solid(foot,.34f)){Fail("walkable shoulder camera unavailable");return;}
            if(withSkyline){
                skylineEnabled=true;FollowSkyline();
                if(!skylineVisible){Fail("combined skyline not visible in established view");return;}
            }
            weatherView=cam.worldToCameraMatrix;weatherProjection=cam.projectionMatrix;
            weatherClear=cam.clearFlags;weatherMask=cam.cullingMask;
        }
        var c=skyWeatherCases[stage];
        atmosphere.paused=true;atmosphere.SetTime(c.hour);
        atmosphere.SetWeather(c.rain?Zlin.Atmosphere.WeatherKind.Rain:Zlin.Atmosphere.WeatherKind.Dry,true);
        atmosphere.SetWetness(c.rain?1:0);atmosphere.RainAnimationTime=12;
        atmosphere.Refresh();
        // Submit optional geometry in Update for the existing offscreen
        // capture manager's synchronous URP request in District.LateUpdate.
        if(!atmosphere.SetSkyWeatherProof(c.on,c.age)){Fail("study shader/resources unavailable");return;}
        if(cam.worldToCameraMatrix!=weatherView||cam.projectionMatrix!=weatherProjection||
           cam.clearFlags!=weatherClear||cam.cullingMask!=weatherMask||Abs(cam.farClipPlane-170)>.001f){
            Fail("camera changed between samples");return;
        }
        Debug.Log($"SKY WEATHER FRAME {c.label}: {atmosphere.State}");
        Checkpoint(c.label);
    }
}
