Shader "District/Dusk" {
 Properties { _BaseMap("White",2D)="white"{} _BaseColor("Tint",Color)=(1,1,1,1) }
 SubShader {
 Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Tags {"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include_with_pragmas "Assets/Atmosphere/Shaders/AtmosphereHooks.hlsl"
 
 float4 _Car;
 float _Lift,_Studio;
 float hash(float2 p){float3 v=frac(p.xyx*float3(.1031,.103,.0973));v+=dot(v,v.yzx+33.33);return frac((v.x+v.y)*v.z);}
 float grain(float2 p){
   float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
   return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
 }
 float seam(float2 t,float width){
    float2 d=abs(frac(t+.5)-.5)/max(fwidth(t),.0001);
    return 1-saturate(min(d.x,d.y)/width);
 }
 struct Out {float4 pos:SV_POSITION; float3 p:TEXCOORD0; half3 n:TEXCOORD1; half3 col:COLOR; float2 info:TEXCOORD2;};
 Out vert(float4 p:POSITION,float2 info:TEXCOORD0,half4 col:COLOR,float3 normal:NORMAL){
    Out o;o.p=TransformObjectToWorld(p.xyz);o.pos=TransformWorldToHClip(o.p);o.n=TransformObjectToWorldNormal(normal);
    o.col=col.rgb*col.rgb;o.info=info;return o;
 }
 half4 frag(Out i):SV_Target {
    float3 p=i.p,n=SafeNormalize((float3)i.n);
    float2 g=p.xz;
    int k=(int)round(i.info.x);
    float glow=i.info.y;
    half3 base=i.col;
    float atmoGlow=AtmoGlowScale(k,glow,p);if(k==5)base=AtmoWindowBase(base,glow,atmoGlow);glow*=atmoGlow;
    float2 uv=abs(n.y)>.65?g:float2(abs(n.z)>.65?p.x:p.z,p.y);
    // Screen-space band limit for the aggregate and the smallest mortar joints.
    float pixel=max(length(ddx(uv)),length(ddy(uv)));
    float fine=lerp(.5,grain(uv*31),1-smoothstep(.017,.077,pixel));
    float grit=grain(uv*3.4);
    float3 spec=0;
    float roadZ=g.y<46?clamp(.4+g.x*(g.x<0?.035:.046)+max(g.x-54,0)*.041+max(-g.x-30,0)*.104,-.7,14):g.y<110?83.3+saturate((10-g.x)/13)*2.3:136.7+g.x*.018;
    float side=sign(g.y-roadZ);
    float2 lamp=float2(g.x< -80?-104:g.x< -35?-57:g.x<10?-14:g.x<52?34:g.x<89?69:g.x<130?109:g.x<172?151:193,roadZ+side*(g.x<0?9:11));
    float intensity=(roadZ<40?1:0)*AtmoLamps();
    float2 delta=g-lamp;
    float pool=exp(-dot(delta,delta)*.123)*intensity;
    if(k==1||k==11){
       float edge=abs(g.y-roadZ);
       float curb=roadZ<40?lerp(6.7,10,saturate((g.x+40)/110)):3.55;
       float across=min(abs(g.x),min(abs(g.x-105.6),abs(g.x+116)));
       float horizontal=step(edge,curb+.13);
       float gutter=lerp(abs(across-4.55),abs(edge-curb),horizontal);
       float junction=step(edge,curb)*step(across,4.7);
       float trackPos=lerp(across,edge,horizontal);
       float tracks=exp(-pow(abs(abs(trackPos-2.14)-.81)*4.1,2))*(1-junction);
       float ripple=grain(uv*float2(2.4,11.8));
       float basin=grain(uv*float2(.26,.58))*.57+grain(uv*1.14)*.23+grit*.12+.08*fine;
       float drain=(1-smoothstep(.04,.48,gutter))*(1-junction);
       float wet=AtmoSurfaceWet(p),damp=AtmoFilm(wet),shift=AtmoPuddleShift(wet);
       float water=smoothstep(.64+shift,.73+shift,basin+.25*drain+.048*tracks);
       float film=saturate(water+.17*tracks*damp+.35*drain*damp);
       base*=(.87+.22*fine+.085*grit-.14*tracks*damp-.24*water-.26*drain*damp)*AtmoDryLift(damp);
       float2 r=float2(delta.x+.42*(ripple-.5),delta.y*.26);
       float streak=exp(-r.x*r.x*2.7-r.y*r.y*.77)*intensity;
       spec+=half3(.06,.094,.145)*AtmoSkyTint()*film*(.33+.36*ripple+.11*fine);
       spec+=half3(1,.48,.15)*(.72*streak+.1*pool)*(.095+film)*(.38+ripple*ripple*1.67);
       if(k==11){base*=.78+.22*grit;spec*=.32;}
       spec+=AtmoRainSpec(p,n,water,pool);
       float2 toCar=g-_Car.xy;
       float2 local=float2(dot(toCar,float2(_Car.w,-_Car.z)),dot(toCar,_Car.zw));
       spec+=half3(1,.77,.44)*exp(-pow(abs(abs(local.x)-.62)*1.1,2)-pow(abs(local.y-3.5)*.49,2))*step(2,local.y)*.19*AtmoCarBeam(damp);
    }
    if(k==2){
       float2 b=uv*float2(3.35,7.6);b.x+=.5*step(.5,frac(b.y*.5));
       base*=.68+.54*hash(floor(b))+.13*fine;
       base=lerp(base,half3(.57,.385,.31),.48*seam(b,.92));
       base*=.78+.22*saturate(p.y*.69)+.15*grain(uv*13);
    }
    if(k==3||k==4){
       float2 slab=uv*(k==3?float2(.86,1.42):float2(.36,.65));
       if(k==3)slab.x+=.5*step(.5,frac(slab.y*.5));
       base*=(.65+hash(floor(slab))*.16+fine*.21+grit*.11)*(1-.34*seam(slab,1.08));
       base*=.9+.11*grain(uv*.7)+.09*grain(uv*11);
       spec+=half3(.06,.046,.039)*pow(grain(uv*1.6),4)*pool;
       spec+=pool*half3(.205,.092,.03);
       float damp=AtmoFilm(AtmoSurfaceWet(p));base*=AtmoDryLift(damp);spec=spec*(1-.65*(1-damp))+AtmoRainSpec(p,n,0,pool);
    }
    if(k==5){
       float2 grid=uv*float2(2.1,2.5);
       base*=.56+hash(floor(grid))*.44+.26*frac(p.y*1.1);
       base*=1-.42*step(.67,hash(floor(grid*float2(.7,.44))));
       base+=half3(.18,.087,.013)*step(.72,hash(floor(grid)))*glow;
       base=lerp(base,half3(.12,.11,.105),.8*seam(grid,1.15));
       spec+=half3(.037,.048,.095)*(.25+.75*grain(uv*.6))*AtmoSkyScale();
    }
    if(k==6)base*=(.24+grit*.59+.64*fine)*(.64+grain(uv*11)*.88);
    if(k==7){
       float2 tile=float2(g.x+g.y,g.x-g.y)*2.1;
       base*=lerp(half3(.53,.32,.23),half3(1.13,1.09,1),step(.5,frac((floor(tile.x)+floor(tile.y))*.5)));
       base*=1-.38*seam(tile,.94);
    }
    if(k==8)spec+=half3(.25,.33,.45)*pow(saturate(dot(n,normalize(float3(-.25,.78,-.58)))),8);
    if(k==12||k==13||k==8){
       float3 view=normalize(_WorldSpaceCameraPos-p);
       float3 ref=reflect(-view,n);
       float fresnel=pow(1-saturate(dot(view,n)),3);
       float sky=smoothstep(-.05,.37,ref.y);
       float stripe=exp(-abs(ref.y-.22)*28);
       float az=atan2(ref.x,ref.z);
       float windows=grain(float2(az*9,ref.y*12));
       float buildings=1-smoothstep(.04,.44,ref.y-.18*grain(float2(az*3,0)));
       float3 env=lerp(half3(.027,.022,.03),half3(.33,.44,.67),sky);
       env=lerp(env,half3(.032,.068,.109)+half3(.4,.26,.165)*pow(windows,4)*.64,buildings*.82);
       env*=AtmoSkyScale();
       float3 lampDir=normalize(float3(-delta.x,4.7-p.y,-delta.y));
       float3 glint=half3(1,.65,.25)*pow(saturate(dot(ref,lampDir)),75)*3.1*pool;
       glint+=half3(.97,.88,.79)*pow(saturate(dot(ref,normalize(float3(.65,.38,.59)))),86)*.87;
       if(k==12){
          spec+=env*(.19+fresnel*.87)+glint+half3(.2,.14,.12)*stripe;
          base*=.64+.81*pow(saturate(dot(view,n)),.8);
       }else if(k==13){
          spec+=env*(.38+.54*fresnel)+.56*glint+half3(.09,.11,.14)*stripe;
          // Broad reflected sky and narrow grazing highlights across the window belt.
          float skyLine=smoothstep(.13,.74,ref.y+.26*sin(az*3));
          float veil=.5+.5*cos(ref.y*14+az*6+p.y*2.5);
          spec+=half3(.048,.094,.145)*(.46*veil+.55*skyLine);
          base*=.36;
       }else spec+=.1*env+.28*glint;
    }
    if(k==9)base*=.46+.76*grit+.62*fine;
    if(k==10)base*=.62+.54*grain(uv*float2(2,41))+.13*fine;
    Light sun=GetMainLight(TransformWorldToShadowCoord(p));
    float facing=saturate(dot(n,sun.direction))*sun.shadowAttenuation;
    half3 light=AtmoAmbient()*(.79+.21*n.y)+AtmoKey()*facing;
    light+=half3(.82,.43,.15)*pool*saturate(1-p.y*.16);
    float3 world=p; p=float3(3.3-p.x,p.y-2.4,30.85-p.z);
    float cafe=saturate(min(min(p.x-7.65,23.35-p.x),min(-8.6-p.z,p.z+18.45))*2);
    float2 lamps=float2((frac((p.x-10)/4+.5)-.5)*4,(frac((p.z+11)/4+.5)-.5)*4);
    light=lerp(light,half3(1,.57,.275)*(.52+1.02*exp(-dot(lamps,lamps)*.53))*(.8+.23*n.y),cafe*step(p.y,3.3));
    if(cafe>0&&p.y<3.3){
       float3 lampDir=normalize(float3(lamps.x,2.54-p.y,lamps.y));
       float cosLight=saturate(dot(lampDir,n));
       float nearWall=min(min(p.x-8,23-p.x),min(p.z+18,-9-p.z));
       float edge=.59+.41*saturate(nearWall*1.16);
       light*=lerp(1,edge*(.59+.69*cosLight),cafe);
       float highlight=pow(saturate(dot(normalize(_WorldSpaceCameraPos-world),reflect(-lampDir,n))),26);
       spec+=cafe*half3(1,.58,.21)*highlight*(k==10?.43:.19);
       if(k==7)base*=.81+.14*grit+.18*fine;
    }
    float2 gate=p.xz-float2(11,-8.6);p=world;
    float2 lobby=g-float2(45.45,38.67);
    light+=half3(1,.51,.19)*(.87*exp(-dot(gate,gate)*.43)+.58*exp(-dot(lobby,lobby)*.14))*saturate(1-(p.y-3)*.27)*AtmoEntrances();
    half3 rgb=base*(light+glow)+spec;
    if(k==2)rgb*=half3(1.9,1.12,.91);
    if(k==3 && p.y>.32)rgb*=half3(1.24,1.13,1.02);
    if(k==4)rgb*=half3(.76,.88,1.08);
    if(k==14)rgb*=.7+.3*grit;
    if(k==8)rgb+=half3(.21,.17,.13)*pow(saturate(dot(n,normalize(float3(.41,.78,-.31)))),14);
    if(k==3&&p.y<.2)rgb*=.84;
    rgb*=.92+.08*grit;
    rgb=lerp(rgb,AtmoHazeColor(),smoothstep(AtmoHazeStart(),104,length(_WorldSpaceCameraPos-p)-_Lift)*AtmoHazeAmount());
    if(_Studio>0){
        rgb=base*(half3(.57,.61,.68)*(.86+.14*n.y)+half3(.68,.61,.48)*facing+glow)+spec*.58;
    }
    if(k>=15 && k<=17){
        float3 v=normalize(_WorldSpaceCameraPos-p);
        float rim=pow(1-saturate(dot(n,v)),3);
        float sheen=pow(saturate(dot(n,normalize(sun.direction+v))),18)*sun.shadowAttenuation;
        if(k==15)rgb=rgb*(.95+.09*fine)+base*(.09+.18*rim)+half3(.047,.051,.07)*rim;
        if(k==16)rgb+=half3(.26,.21,.17)*(.32*rim+.53*sheen);
        if(k==17)rgb+=base*half3(.19,.132,.093)+.046*rim;
    }
    return half4(rgb,1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
