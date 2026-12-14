using UnityEngine;
using UnityEngine.Rendering;

namespace Zlin.Atmosphere
{
    public sealed partial class AtmosphereDirector
    {
        bool weatherSkyRequested,weatherSkyProof,weatherSkyUnsupported,weatherSkyLive;
        bool weatherSkyProofOn=true;
        float weatherSkyProofAge=-1;
        Material weatherSkyMaterial;
        Mesh weatherSkyMesh;
        Texture2D weatherSkyField;
        int weatherSkySubmitted=-1;

        static readonly int SkyWeatherParamsId=Shader.PropertyToID("_SkyWeatherParams"),
            SkyWeatherSolarId=Shader.PropertyToID("_SkyWeatherSolar"),
            SkyWeatherFlowId=Shader.PropertyToID("_SkyWeatherFlow"),
            SkyWeatherFlightId=Shader.PropertyToID("_SkyWeatherFlight"),
            SkyWeatherAcrossId=Shader.PropertyToID("_SkyWeatherAcross"),
            SkyWeatherCourseId=Shader.PropertyToID("_SkyWeatherCourse"),
            SkyWeatherClearId=Shader.PropertyToID("_SkyWeatherClear"),
            SkyWeatherFieldId=Shader.PropertyToID("_SkyWeatherField");

        void ConfigureWeatherSky()
        {
            weatherSkyRequested=!AtmosphereArguments.Has("-skyWeatherBaseline")&&!Application.isMobilePlatform;
            if(!weatherSkyRequested)return;
            weatherSkyProof=AtmosphereArguments.Has("-streetTest")&&AtmosphereArguments.Has("-skyWeatherProof");
        }

        // Test API only, driven by District's existing isolated capture route.
        // Held game time means clouds and rain pose are reproducible in A/B.
        public bool SetSkyWeatherProof(bool visible,float flightAge=-1)
        {
            if(!weatherSkyProof||Active!=this||!isActiveAndEnabled||StudioLightingActive())return false;
            weatherSkyProofOn=visible;
            weatherSkyProofAge=flightAge;
            DrawWeatherSky();
            return !visible||weatherSkyLive;
        }

        bool EnsureWeatherSky()
        {
            if(weatherSkyMaterial)return true;
            if(weatherSkyUnsupported)return false;
            var shader=Resources.Load<Shader>("Atmosphere/SkyWeatherStudy");
            weatherSkyField=Resources.Load<Texture2D>("Atmosphere/SkyWeatherField");
            if(!shader||!shader.isSupported||!weatherSkyField)
            {
                weatherSkyUnsupported=true;
                Debug.LogWarning("SKY WEATHER STUDY: supported shader or cloud field unavailable; using original background");
                return false;
            }
            weatherSkyMaterial=new Material(shader){name="Sky Weather Study",hideFlags=HideFlags.DontSave};
            weatherSkyMesh=new Mesh{name="Sky Weather triangle",hideFlags=HideFlags.DontSave};
            weatherSkyMesh.vertices=new[]{new Vector3(-1,-1,0),new Vector3(3,-1,0),new Vector3(-1,3,0)};
            weatherSkyMesh.triangles=new[]{0,1,2};
            weatherSkyMesh.UploadMeshData(true);
            Shader.SetGlobalTexture(SkyWeatherFieldId,weatherSkyField);
            return true;
        }

        void WithdrawWeatherSky()
        {
            if(!weatherSkyLive)return;
            Shader.SetGlobalVector(SkyWeatherParamsId,Vector4.zero);
            weatherSkyLive=false;
        }

        void DisposeWeatherSky()
        {
            WithdrawWeatherSky();
            if(weatherSkyMaterial)Destroy(weatherSkyMaterial);
            if(weatherSkyMesh)Destroy(weatherSkyMesh);
            if(weatherSkyField&&(Active==this||Active==null)&&Shader.GetGlobalTexture(SkyWeatherFieldId)==weatherSkyField)
                Shader.SetGlobalTexture(SkyWeatherFieldId,Texture2D.blackTexture);
        }

        void DrawWeatherSky()
        {
            if(!weatherSkyRequested)return;
            var cam=boundCamera;
            if(!cam||cam.cameraType!=CameraType.Game||cam.orthographic||cam.stereoEnabled||
               !weatherSkyProofOn||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null||!EnsureWeatherSky())
            {
                WithdrawWeatherSky();
                return;
            }

            // The profile is authoritative; this pass does not touch the camera,
            // rain, exposure, skylight, shadows, fog inputs or gameplay.
            weatherSkyLive=true;
            var clear=QualitySettings.activeColorSpace==ColorSpace.Linear?cam.backgroundColor.linear:cam.backgroundColor;
            Shader.SetGlobalVector(SkyWeatherClearId,new Vector4(clear.r,clear.g,clear.b,1));
            Shader.SetGlobalVector(SkyWeatherParamsId,new Vector4(look.cloud,look.rain,look.daylight,1));
            var sun=SkyBearing(look.sunAzimuth+solar.northYawDegrees,look.sunElevation);
            Shader.SetGlobalVector(SkyWeatherSolarId,new Vector4(sun.x,sun.y,sun.z,look.sunElevation));
            Shader.SetGlobalVector(SkyWeatherFlowId,new Vector4(
                SkyWeatherClock.Phase(totalHours,.091f),SkyWeatherClock.Phase(totalHours,.037f),
                SkyWeatherClock.Phase(totalHours,.052f),SkyWeatherClock.Phase(totalHours,-.016f)));
            if(look.cloud<.78f && look.rain<.35f && look.sunElevation>-.5f)
            {
                if(weatherSkyProofAge>=0 && weatherSkyProofAge<SkyWeatherClock.Duration)
                    PaintFlight(new SkyWeatherClock.Flight(weatherSkyProofAge,204,17,.035f,.312f,true));
                else if((!weatherSkyProof || weatherSkyProofAge== -1) && SkyWeatherClock.TryFlight(totalHours,out var f))PaintFlight(f);
                else Shader.SetGlobalVector(SkyWeatherFlightId,Vector4.zero);
            }
            else Shader.SetGlobalVector(SkyWeatherFlightId,Vector4.zero);

            // Skyline (or any bespoke skybox) owns its entire image when it is on.
            // Still publish the inputs so it can opt into compositing the same sky
            // under its hills; never replace the component or clear flags here.
            if(cam.clearFlags!=CameraClearFlags.SolidColor || weatherSkySubmitted==Time.frameCount)return;
            weatherSkySubmitted=Time.frameCount;
            var paint=new RenderParams(weatherSkyMaterial) {
                camera=cam,worldBounds=new Bounds(cam.transform.position+cam.transform.forward*6,Vector3.one*12),
                shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false,lightProbeUsage=LightProbeUsage.Off,
                reflectionProbeUsage=ReflectionProbeUsage.Off,motionVectorMode=MotionVectorGenerationMode.ForceNoMotion
            };
            Graphics.RenderMesh(paint,weatherSkyMesh,0,Matrix4x4.identity);
        }

        static Vector3 SkyBearing(float azimuth,float elevation)
        {
            float a=azimuth*Mathf.Deg2Rad,e=elevation*Mathf.Deg2Rad,h=Mathf.Cos(e);
            return new Vector3(Mathf.Sin(a)*h,Mathf.Sin(e),Mathf.Cos(a)*h);
        }

        static void PaintFlight(in SkyWeatherClock.Flight f)
        {
            var axis=SkyBearing(f.yaw,f.elevation);
            var side=Vector3.Cross(Vector3.up,axis).normalized;
            var up=Vector3.Cross(axis,side);
            side=(side+up*f.skew).normalized*(f.eastbound?1:-1);
            up=Vector3.Cross(axis,side);
            if(!f.eastbound)up=-up;
            Shader.SetGlobalVector(SkyWeatherFlightId,new Vector4(axis.x,axis.y,axis.z,f.age+1));
            Shader.SetGlobalVector(SkyWeatherCourseId,new Vector4(side.x,side.y,side.z,f.seed));
            Shader.SetGlobalVector(SkyWeatherAcrossId,new Vector4(up.x,up.y,up.z,f.eastbound?1:-1));
        }
    }
}
