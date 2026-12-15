#ifndef ZLIN_SKY_WEATHER_INCLUDED
#define ZLIN_SKY_WEATHER_INCLUDED

// Optional, camera-colour linear background. A single authored mipmapped
// field (RGB density channels) and no framebuffer, depth or scene textures.
TEXTURE2D(_SkyWeatherField);
SAMPLER(sampler_SkyWeatherField);
float4 _SkyWeatherParams; // cloud, rain, daylight, enabled
float4 _SkyWeatherSolar;  // world direction to actual sun, elevation degrees
float4 _SkyWeatherFlow;   // periodic UV translations; never camera position
float4 _SkyWeatherFlight; // unit flight origin, age seconds plus one (0 means off)
float4 _SkyWeatherCourse; // tangent axis, pattern seed
float4 _SkyWeatherAcross; // up axis in flight plane

bool SkyWeatherActive() { return _SkyWeatherParams.w > .5; }

// NDC from the **current** eye (before ComputeScreenPos). Retains the sign
// of the render-target GPU projection and ignores all camera translation.
float3 SkyWeatherWorldRay(float2 ndc) {
    float3 ray=mul(UNITY_MATRIX_I_P,float4(ndc,UNITY_NEAR_CLIP_VALUE,1)).xyz;
    return normalize(mul((float3x3)UNITY_MATRIX_I_V,ray));
}

float3 SkyWeatherContrail(float3 ray,float3 color,float transmittance) {
    float age=_SkyWeatherFlight.w-1;
    float f=dot(ray,_SkyWeatherFlight.xyz);
    if(age<0 || age>=124) return color;
    float face=smoothstep(.90,.935,f);
    float x=dot(ray,_SkyWeatherCourse.xyz)/max(.4,f);
    float y=dot(ray,_SkyWeatherAcross.xyz)/max(.4,f);
    // Emission time solved in the moving trail's frame; widely spread old
    // ice is not stuck to the aircraft. Both ends are continuously tapered.
    const float x0=-.264, speed=.00825, wind=.00015;
    float made=(x-x0-wind*age)/(speed-wind);
    float elapsed=clamp(age-made,0,124);
    float wander=.0028*sin(made*.213+_SkyWeatherCourse.w*17)*smoothstep(8.,54.,elapsed);
    float drift=elapsed*.00040+wander;
    float width=.00083+.0049*smoothstep(4.,60.,elapsed);
    float aa=clamp(fwidth(y)*.58,.00008,.003);
    float trailCore=1-smoothstep(max(0.,width-aa),width+aa,abs(y-drift));
    float lifetime=smoothstep(0.,6.,made)*(1-smoothstep(59.,64.,made))
                 *smoothstep(.75,5.5,age-made)*(1-smoothstep(22.,59.,age-made));
    float density=trailCore*lifetime*(width/(width+aa))*(.35+.65*(1-smoothstep(0.,63.,elapsed)));
    float px=x-(x0+speed*age);
    float size=clamp(.43*max(fwidth(x),fwidth(y)),.00049,.003);
    float dotLight=(1-smoothstep(size*.31,size*1.65,length(float2(px*.7,y))))
        *smoothstep(0.,4.,age)*(1-smoothstep(59.,64.,age));
    float3 airframe=lerp(color,float3(.88,.9,.92),.55);
    return lerp(lerp(color,float3(.91,.929,.951),.40*density*transmittance*face),
                airframe,.88*dotLight*transmittance*face);
}

float SkyWeatherStars(float3 ray) {
    // At dark clear altitude only. Directional plane contains no wrap seam
    // and lights smaller than one pixel are coverage-filtered.
    float2 g=ray.xz/(ray.y+.48)*91;
    float2 cell=floor(g);
    float k=frac(dot(cell,float2(.1031,.11369)));
    k=frac(k*(k+19.19)*17.17);
    float2 centre=.21+.58*frac(k*float2(519.29,306.79));
    float aa=max(length(fwidth(g))*.56,.012);
    float a=length(frac(g)-centre);
    float starDisc=1-smoothstep(.014,.032+aa,a);
    return step(.948,k)*starDisc*(.045/(.045+aa))*(.45+.55*frac(k*13.97));
}

// Safe to call at every pixel; returns exactly the supplied clear color if
// no director publishes the study. Horizon veil stays behind scene geometry.
float3 SkyWeatherColor(float3 ray,float3 cameraClear) {
    if(!SkyWeatherActive() || ray.y<=-.12) return cameraClear;
    float altitude=saturate(ray.y);
    float clouds=saturate(_SkyWeatherParams.x), rain=saturate(_SkyWeatherParams.y);
    float daylight=saturate(_SkyWeatherParams.z);
    float elevation=_SkyWeatherSolar.w;
    float night=1-smoothstep(-13.,-4.,elevation);
    float skyGate=smoothstep(-.096,.036,ray.y);
    float veil=1-smoothstep(.015,.39,altitude);
    float cool=smoothstep(0.,37.,elevation);
    float3 zenith=lerp(cameraClear*float3(.74,.77,.91),float3(.052,.226,.503),.72*cool*(1-clouds));
    zenith=lerp(zenith,lerp(float3(.011,.016,.034),float3(.224,.259,.303),daylight),clouds*.65);
    float3 horizon=lerp(cameraClear,lerp(float3(.392,.452,.59),float3(.563,.711,.843),cool),(.34+.2*cool)*daylight);
    horizon=lerp(horizon,lerp(float3(.044,.045,.068),float3(.384,.436,.498),daylight),.62*clouds);
    float3 color=lerp(zenith,horizon,veil);

    // Angular rather than planar projection: clouds on the horizon do not
    // stretch into spokes. Periodic samples and explicit mips at +/- pi.
    float az=atan2(ray.x,ray.z)*.159154943;
    float bend=sin(az*6.283185307);
    float2 lowUv=float2(az,.81*altitude+.06*bend)+float2(.292,.361)+_SkyWeatherFlow.xy;
    float2 highUv=float2(az*2,1.14*altitude-.091*bend)+float2(.228,.608)+_SkyWeatherFlow.zw;
    float2 loDx=ddx(lowUv),loDy=ddy(lowUv),hiDx=ddx(highUv),hiDy=ddy(highUv);
    loDx.x=frac(loDx.x+.5)-.5;loDy.x=frac(loDy.x+.5)-.5;
    hiDx.x=frac(hiDx.x+.5)-.5;hiDy.x=frac(hiDy.x+.5)-.5;
    float3 low=SAMPLE_TEXTURE2D_GRAD(_SkyWeatherField,sampler_SkyWeatherField,lowUv,loDx,loDy).rgb;
    float3 high=SAMPLE_TEXTURE2D_GRAD(_SkyWeatherField,sampler_SkyWeatherField,highUv,hiDx,hiDy).rgb;

    float pole=1-smoothstep(.96,.998,altitude);
    float nearSky=smoothstep(.025,.176,altitude)*pole;
    float highSky=smoothstep(.015,.195,altitude)*pole;
    float coverage=smoothstep(.52-.243*clouds,.628-.159*clouds,low.r);
    float lightAir=smoothstep(.560-.13*clouds,.725-.014*clouds,high.g);
    float highOpacity=lightAir*highSky*(.31+.25*clouds);
    float planeOpacity=coverage*nearSky*lerp(.87,.982,clouds);
    float toSun=saturate(dot(ray,_SkyWeatherSolar.xyz));
    float light=smoothstep(-1.5,4.7,elevation)*(1-rain)*(1-.92*clouds);
    float scattering=pow(toSun,11)*light;
    float forward=pow(toSun,38)*light;
    float alphaHigh=1-highOpacity,alphaNear=1-planeOpacity;
    float trans=alphaHigh*alphaNear;
    float3 tint=lerp(float3(1,.70,.42),float3(1,.92,.79),smoothstep(4.,34.,elevation));
    float blend=lerp(.35,1.,skyGate);
    color+=tint*(.046*scattering+.092*forward)*blend;
    if(night>.001&&clouds<.995&&rain<.995)
        color+=float3(.18,.22,.33)*(SkyWeatherStars(ray)*night*(1-clouds)*(1-rain)*trans*highSky);

    // High veils are cooler than the lower, sun-facing billows. Lighten the
    // thin edge, shade the middle, but do not paint sun rays onto the city.
    float3 cirrus=lerp(float3(.029,.044,.086),float3(.697,.757,.837),daylight);
    cirrus=lerp(cirrus,lerp(float3(.029,.032,.051),float3(.395,.449,.507),daylight),clouds);
    color=lerp(color,cirrus+tint*(.079*forward),highOpacity);

    float shift=(_SkyWeatherSolar.x*ray.z-_SkyWeatherSolar.z*ray.x)*.021;
    float diff=low.r-SAMPLE_TEXTURE2D_GRAD(_SkyWeatherField,sampler_SkyWeatherField,
        lowUv+float2(shift,.021),loDx,loDy).r;
    float ridge=saturate(.57-5.3*diff-.72*(low.r-.51)+.19*(low.b-.48));
    float bright=smoothstep(0.,1.,ridge);
    float3 lowDay=lerp(float3(.57,.633,.701),float3(.927,.946,.965),bright);
    lowDay+=tint*(light*.052+.065*forward)*(1-.65*coverage);
    float3 lowNight=lerp(float3(.029,.035,.068),float3(.073,.073,.102),veil);
    float3 billow=lerp(lowNight,lowDay,daylight);
    float3 storm=lerp(float3(.026,.031,.048),lerp(float3(.169,.202,.253),float3(.420,.459,.510),saturate(.46+(low.b-.48)*1.8)),daylight);
    color=lerp(color,lerp(billow,storm,clouds),planeOpacity);

    // A compact analytic disc and forward scatter only; maximum luminance is
    // deliberately below strong bloom/lens flares already used by the game.
    float grad=1-toSun;
    float edge=max(fwidth(grad),.000003);
    float sunDisc=1-smoothstep(.000031-edge,.000036+edge,grad);
    color+=tint*(.38*sunDisc+.13*exp(-grad*218.))*light*trans;

    float visibility=smoothstep(.012,.19,altitude)*smoothstep(-.5,12.,elevation)*
        (1-smoothstep(.31,.77,clouds))*(1-smoothstep(.01,.35,rain))*trans;
    if(_SkyWeatherFlight.w>.5)color=SkyWeatherContrail(ray,color,visibility);
    return lerp(cameraClear,saturate(color),skyGate);
}
#endif
