Shader "District/Dusk" {
 Properties {
    _BaseMap("White",2D)="white"{}
    _BaseColor("Tint",Color)=(1,1,1,1)
    _RoadAggregate("Binder and chips",2D)="gray"{}
    _RoadWear("Road surface",2D)="gray"{}
    _Kiln("Facing brick",2D)="gray"{}
    _KilnRelief("Facing brick, raw GL normal",2D)="bump"{}
 }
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
 #include "Assets/Resources/BrezPavers.hlsl"

 float4 _Car;
 float _Lift,_Studio,_Under,_Arch;
 float4 _StreetExtent;
 TEXTURE2D(_StreetField); SAMPLER(sampler_StreetField);
 TEXTURE2D(_StreetDirections); SAMPLER(sampler_StreetDirections);
 TEXTURE2D(_RoadAggregate); SAMPLER(sampler_RoadAggregate);
 TEXTURE2D(_RoadWear); SAMPLER(sampler_RoadWear);
 TEXTURE2D(_Kiln); SAMPLER(sampler_Kiln);
 TEXTURE2D(_KilnRelief); SAMPLER(sampler_KilnRelief);
 float4 _Beams[5];
 float4 _PlayerLampsOut; // 1 in x/y masks the affected left/right lobe only
 float hash(float2 p){float3 v=frac(p.xyx*float3(.1031,.103,.0973));v+=dot(v,v.yzx+33.33);return frac((v.x+v.y)*v.z);}
 float grain(float2 p){
   float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
   return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
 }
 float seam(float2 t,float width){
    float2 d=abs(frac(t+.5)-.5)/max(fwidth(t),.0001);
    return 1-saturate(min(d.x,d.y)/width);
 }
 // Coverage of a fixed-width joint in cell units. Measure the continuous
 // surface before offsetting alternate rows: the half-cell jump isn't a pixel.
 float2 jointAxes(float2 cell, float2 span, float2 joint){
    float2 d=abs(frac(cell+.5)-.5);
    return saturate(min(joint,.5*(joint+span)-d)/max(span,.0001));
 }
 float jointCoverage(float2 cell, float2 span, float2 joint){
    float2 cover=jointAxes(cell,span,joint);
    return cover.x+(1-cover.x)*cover.y;
 }
 // Mark-local coordinates in metres (xy), plus continuous normalised
 // offsets from its rectangular core (zw). Chipping follows an authored
 // stroke boundary instead of every mesh triangle's tessellation.
 float TrafficPaintLoss(float4 data,float strength){
    float2 s=data.xy;
    float2 metres=fwidth(s);
    float2 edgeMetres=max(0,1-abs(data.zw))*metres/max(fwidth(data.zw),.00001);
    float pixels=max(metres.x,metres.y);
    float chipAA=1-smoothstep(.018,.087,pixels);
    float wearAA=1-smoothstep(.10,.30,pixels);
    // Two faint wheel tracks per model lane, in continuous world scale.
    // Filter the unwrapped coordinate, not the step of its lane index.
    const float lanePitch=3.15;
    float wheel=abs(abs(frac(s.y/lanePitch+.5)-.5)*lanePitch-.77);
    float wander=.17*(grain(s*float2(.63,1.21)+float2(6.7,2.1))-.5);
    float track=1-smoothstep(.15,.43,max(0,wheel-wander));
    float abrasion=smoothstep(.33,.75,grain(s*float2(1.7,5.1)+float2(8.9,37.1)));
    float shallow=smoothstep(.44,.77,grain(s*float2(3.2,5.7)+float2(2.4,16.9)));
    float grainChip=smoothstep(.53,.86,grain(s*float2(37.1,52.3)+float2(17.2,4.7)));
    float rim=1-smoothstep(.008,.045,min(edgeMetres.x,edgeMetres.y));
    return min(.315,saturate(strength)*((.036*shallow+.29*track*abrasion)*wearAA+
                   (.080*track+.140*rim)*grainChip*chipAA));
 }
 struct Out {float4 pos:SV_POSITION; float3 p:TEXCOORD0; half3 n:TEXCOORD1; half3 col:COLOR; float2 info:TEXCOORD2; float3 finish:TEXCOORD3; float4 roadPaint:TEXCOORD4;};
 Out vert(float4 p:POSITION,float2 info:TEXCOORD0,float4 roadPaint:TEXCOORD1,half4 col:COLOR,float3 normal:NORMAL){
    // Kind 19 is the shallow cabin relief in Solaris. Reflect the same
    // plane across the passengers and pane, not a chrome head.
    if(info.x==19)normal=float3(sign(p.x),0,0);
    Out o;o.p=TransformObjectToWorld(p.xyz);o.pos=TransformWorldToHClip(o.p);o.n=TransformObjectToWorldNormal(normal);
    // Oblique object-space grain: no axis switch on a rotating sleeve or axle.
    o.finish=float3(.76*p.x+.65*p.z,p.y+.33*p.z-.28*p.x,p.y);
    if(info.x==21||info.x==22)o.finish=p.xzy; // local axes for the Tržnice finishes
    o.col=col.rgb*col.rgb;o.info=info;o.roadPaint=roadPaint;return o;
 }
 half4 frag(Out i):SV_Target {
    float3 p=i.p,n=SafeNormalize((float3)i.n);
    float2 g=p.xz;
    if(_Under>.5 && p.z>=-11 && p.z<=32 && abs(p.x-207.36+.055*p.z)<3 && p.y>-.18)discard;
    // 65644991: open only the skin above the covered pedestrian lane;
    // the lower floor, lamps and pedestrian below the soffit remain visible.
    if(_Under>.5 && p.x>=373.18 && p.x<=395.42 && abs(p.z-262.869-(p.x-373.4099)*.08627)<1.50 && p.y> -8.67)discard;
    if(_Arch>.5 && p.z>61 && p.z<75 && abs(p.x-204.5)<2.51 && p.y>1.17)discard;
    int k=(int)round(i.info.x);
    bool brezPavers=k==24; // BrezWalk-only finish; all other render logic still sees Stone.
    if(brezPavers)k=3;
    bool wornPaint=k==25; // opt-in, no existing Paint (11) props are remapped.
    if(wornPaint)k=11;
    float glow=wornPaint?0:i.info.y; // strength is data, never emission.
    half3 base=i.col;
    float atmoGlow=k==18?AtmoLamps():AtmoGlowScale(k,glow,p);if(k==5)base=AtmoWindowBase(base,glow,atmoGlow);glow*=atmoGlow;
    float2 uv=abs(n.y)>.65?g:float2(abs(n.z)>.65?p.x:p.z,p.y);
    if(k==0||k==8||(k>=12&&k<=17)||k==19||k==20)uv=i.finish.xy;
    if(k==21)uv=i.finish.xy;
    if(k==22)uv=float2(abs(n.x)>.7?i.finish.y:i.finish.x,i.finish.z);
    // Screen-space band limit for the aggregate and the smallest mortar joints.
    float pixel=max(length(ddx(uv)),length(ddy(uv)));
    float2 footprint=fwidth(uv);
    float3 sunNormal=n; // Geometric normals still control lamps, surface tags and rain.
    float fine=lerp(.5,grain(uv*31),1-smoothstep(.017,.077,pixel));
    float grit=grain(uv*3.4);
    float3 spec=0;
    float roofRain=0;
    float2 atlas=(g+float2(144,176))/max(_StreetExtent.xy,1.0);
    float4 site=SAMPLE_TEXTURE2D(_StreetField,sampler_StreetField,atlas);
    float4 direction=SAMPLE_TEXTURE2D(_StreetDirections,sampler_StreetDirections,atlas);
    float h=p.y-((site.a+256*direction.a)*255-16384)/128;
    float pool=site.g*AtmoLamps();
    float2 lampOffset=(direction.rg*255-128)/max(_StreetExtent.z,1.0);
    float2 sight=normalize(_WorldSpaceCameraPos.xz-g+.0001);
    float width=dot(lampOffset,float2(sight.y,-sight.x))+.38*(grit-.5);
    float along=dot(lampOffset,sight);
    float glimmer=exp(-width*width*2.7)*smoothstep(-2,1.2,-along)*sqrt(max(0,pool));
    float contact=site.r*(1-smoothstep(.15,2.4,h));
    float broad=grain(uv*.31);
    if(k==1||k==11){
       float edge=abs(g.y-(g.y>55?83.8:.4+g.x*.05));
       float tracks=exp(-pow(abs(abs(edge-2.14)-.81)*3.2,2));
       float ripple=lerp(.5,grain(uv*float2(2.4,11.8)),1-smoothstep(.034,.096,footprint.y));
       float basin=broad*.40+grain(uv*float2(.45,.96))*.26+grain(uv*1.14)*.17+grit*.12+.05*fine;
       float drain=site.b;
       float wet,rain;AtmoGroundWater(p,wet,rain);
       rain*=smoothstep(.55,.82,n.y);
       float damp=AtmoFilm(wet),shift=AtmoPuddleShift(wet);
       float water=smoothstep(.647+shift,.726+shift,basin+.25*drain+.035*tracks)*damp;
       float film=saturate(water+.14*tracks*damp+.43*drain*damp);
       // Surveyed roads and aprons are both Road: 494850 / 53515a for
       // carriageway / bridge, 666677 for parking and service drives. Tags
       // arrive as squared vertex colours. Match the binder, not a zone.
       float apron=k==1?smoothstep(.109,.154,min(base.r,base.g)):0;
       float2 detailUV=uv/lerp(2.1,2.7,apron);
       float chips=SAMPLE_TEXTURE2D(_RoadAggregate,sampler_RoadAggregate,detailUV).g;
       float gritStone=clamp(chips/.0618-1,-.38,.47);
       if(k==1){
          // The aerial map is 30 m across. Its luminance supplies faint worn
          // patches and real hairlines, not an all-over network of noise contours.
          float wear=SAMPLE_TEXTURE2D(_RoadWear,sampler_RoadWear,uv/30).g;
          float roll=clamp(wear/.1265-1,-.72,.65);
          float binder=dot(base,half3(.24,.68,.08));
          base=lerp(binder*half3(1.035,1,.975),half3(.124,.115,.104),apron);
          base*=.945+lerp(.43,.62,apron)*gritStone+lerp(.20,.12,apron)*roll;
       }else{
          // Paint wears over the aggregate, but the road's cracks do not
          // repeat over upright signs or fixtures that also use this material.
          float wearMark=smoothstep(.63,.98,fine)*saturate(n.y);
          base*=.825+.36*gritStone-.069*wearMark;
          if(wornPaint){
             float exposed=TrafficPaintLoss(i.roadPaint,i.info.y);
             // Blend down to the binder; the opaque footprint, track borders
             // and paint specular lighting remain, including in rain/night.
             half3 binder=half3(.083,.080,.076)*(.945+.43*gritStone);
             base=lerp(base,binder,exposed);
          }
       }
       base*=(1-.12*tracks*damp-.32*water-.31*drain)*AtmoDryLift(damp);
       float streak=SAMPLE_TEXTURE2D(_StreetField,sampler_StreetField,atlas+float2((ripple-.5)*.002,3.8/max(_StreetExtent.y,1.0))).g*AtmoLamps();
       float gloss=lerp(1,.66,apron);
       // Rain breaks the sky reflection in the shallow film. Let it return
       // toward the grazing view, not form white islands from overhead.
       float grazing=1-saturate(dot(n,SafeNormalize(_WorldSpaceCameraPos-p)));
       float skyFilm=lerp(1,.24+.43*grazing*grazing,rain);
       spec+=half3(.059,.078,.099)*AtmoSkyTint()*film*(.385+.36*ripple+.06*gritStone)*gloss*skyFilm;
       // Lamps still illuminate dry asphalt, but only the film carries
       // a reflection. Roll off the wettest hotspots without tinting the road.
       float lampRipple=lerp(ripple*ripple,.235,rain*.63);
       float spark=(.25*streak+.12*pool+glimmer*1.93)*(.085*damp+film)*(.13+lampRipple*1.76)*(1-.18*rain);
       spec+=half3(1,.51,.19)*(spark/(1+.58*spark));
       spec+=half3(.042,.051,.056)*saturate(gritStone+.11)*damp*(.08+film)*gloss;
       if(k==11)spec*=.32;
       // Open asphalt absorbs most impacts; standing water and the wet
       // gutter show a small moving contrast. Paint remains legible.
       float standing=(.12*damp+.88*water+.17*drain*damp)*lerp(1,.68,apron);
       float wave=AtmoRainRipple(g,n.y,standing,rain,length(fwidth(g)));
       base*=1+.105*wave;
       spec+=lerp(half3(.026,.029,.035),half3(.057,.036,.018),saturate(pool))*max(0,wave);
       // Heading-locked cones, with broken elongated hot spots toward the viewer.
       float2 towards=normalize(_WorldSpaceCameraPos.xz-g+.0001);
       float2 sideways=float2(towards.y,-towards.x);
       float beam=0;
       [unroll] for(int b=0;b<5;b++){
          float2 d=g-_Beams[b].xy,dir=_Beams[b].zw;
          float lateralSide=dot(d,float2(dir.y,-dir.x));
          float y=dot(d,dir),x=abs(lateralSide);
          float forward=smoothstep(-.24,.4,y)*(1-smoothstep(1.0,9,y));
          float cone=saturate(1-abs(x-.69)/(.55+.26*abs(y)));
          float2 spot=d-dir*sign(dot(sideways,dir))*.04;
          float lateral=abs(dot(spot,sideways))-.64*abs(dot(towards,dir));
          float vertical=dot(spot,towards);
          float trail=exp(-lateral*lateral*12-vertical*vertical*.21)*saturate(dot(towards,dir)+.21);
          float intact=b==0?1-lerp(_PlayerLampsOut.x,_PlayerLampsOut.y,smoothstep(-.075,.075,lateralSide)):1;
          beam+=intact*(.32*cone*cone*forward+trail*(.23+film)*(.22+ripple*ripple));
       }
       spec+=half3(1,.76,.49)*beam*AtmoCarBeam(damp);
    }
    if(k==2){
       // A 6 x 20 running bond fitted to a 300 x 90 mm course. Project along
       // the actual wall, not a foreshortened world axis on diagonal blocks.
       bool wall=abs(n.y)<.65;
       float3 tangent=wall?SafeNormalize(float3(n.z,0,-n.x)):float3(1,0,0);
       float2 brickUV=(wall?float2(dot(tangent,p),p.y):g)/1.8;
       float2 dx=ddx(brickUV),dy=ddy(brickUV);
       // Change the starting brick every four courses, never mid-brick.
       // Explicit gradients keep this phase jump out of the selected mip.
       float lift=floor((brickUV.y-.003)*5);
       float courseOffset=hash(float2(lift,1.2));
       brickUV.x+=floor(courseOffset*6)/6;
       brickUV.y+=floor(frac(courseOffset*7)*10)/10;
       half3 clay=SAMPLE_TEXTURE2D_GRAD(_Kiln,sampler_Kiln,brickUV,dx,dy).rgb;
       float2 incline=SAMPLE_TEXTURE2D_GRAD(_KilnRelief,sampler_KilnRelief,brickUV,dx,dy).rg*2-1;
       if(wall)sunNormal=SafeNormalize(n+.54*(tangent*incline.x+float3(0,incline.y,0)));
       // Normalize by the scan's linear mean so the authored differences
       // between factory, café and warehouse survive. No second mortar grid.
       half3 fired=clamp(clay*half3(3.61,7.25,11.68),.34,2.35);
       base*=half3(1.24,1.12,1.10)*lerp(half3(1,1,1),fired,.68);
       // Kiln red and warm terracotta; don't add red to the pale mortar.
       float firedRed=saturate((base.r-base.g)*4);
       base*=1+half3(.145,.012,-.042)*firedRed*AtmoCityColour();
       float foot=1-smoothstep(.07,.46,h+.09*(grit-.5));
       float splash=foot*AtmoWetness()*saturate(1-abs(n.y));
       base*=(1-.11*foot)*(1-half3(.32,.23,.14)*splash);
    }
    if(k==3||k==4){
       bool pavingTop=k==3 && n.y>.65 && h<.6;
       bool square=pavingTop && g.x>152 && g.y< -33;
       float2 paving=square?float2(.98*g.x+.2*g.y,.98*g.y-.2*g.x):uv;
       float2 courses=k==4 ? float2(.86,.21) : (square ? float2(2,2.5) : float2(1/.60,2.5));
       float2 slab=paving*courses;
       float2 span=fwidth(slab);
       float2 courseTangent=float2(1,0);
       bool directed=brezPavers&&pavingTop;
       if(directed){
          BrezPaverCoordinates laid=BrezPaving(g);
          slab=laid.cell;span=laid.span;courses=laid.scale;
          courseTangent=laid.tangent;base=laid.tint;
       }
       float slabAA=1-smoothstep(.31,.77,max(span.x,span.y));
       float wet,rain;AtmoGroundWater(p,wet,rain);
       float wetness=AtmoFilm(wet);
       float wave=0;
       float patch=0;
       if(pavingTop){
          // Offset concrete flags. A 9 mm gap and 8 mm chamfers on either
          // side; unlike a painted black line the shoulders catch the sun.
          slab.x+=.5*step(.5,frac(slab.y*.5));
          float2 gap=jointAxes(slab,span,.009*courses);
          float joint=gap.x+(1-gap.x)*gap.y;
          float2 bevel=jointAxes(slab,span,.025*courses)-gap;
          bevel*=sign(frac(slab)-.5)*slabAA;
          if(directed)bevel=courseTangent*bevel.x+BrezLeft(courseTangent)*bevel.y;
          else if(square)bevel=float2(.98*bevel.x-.2*bevel.y,.2*bevel.x+.98*bevel.y);
          sunNormal=SafeNormalize(n+float3(bevel.x,0,bevel.y)*.39);
          float batch=hash(floor(slab))-.5;
          // Pigment differs between pours. Fine pores and a compressed
          // rim interrupt the cast face without clouding whole streets.
          float cast=(fine-.5)*.11;
          float rim=jointCoverage(slab,span,(.046+.023*grit)*courses)*slabAA;
          base*=.913+half3(.145,.121,.105)*batch*slabAA+cast-.087*rim;
          base*=1-.56*joint*slabAA;
          // Use full darker courses, not strips across the middle of a slab.
          float2 stripe=frac(floor(slab)/(square?float2(12,15):float2(12,12)));
          float band=1-step(.055,square?min(stripe.x,stripe.y):stripe.y);
          if(!directed)base*=lerp(half3(1,1,1),half3(.83,.86,.89),band*slabAA);
          base*=1-site.b*.15;
          float wick=jointCoverage(slab,span,(.052+.034*grit)*courses)*slabAA;
          patch=smoothstep(.57,.84,.59*broad+.26*grit+.15*fine+.145*wick);
          base*=1-.19*wick*wetness;
          wave=AtmoRainRipple(g,n.y,wetness*(.10+.18*wick),rain,length(fwidth(g)));
       }else if(k==4){
          // Rolled sheets: long standing seams, very little diffuse mottling.
          float seamCover=jointCoverage(slab,span,.026*courses);
          float rim=jointCoverage(slab+float2(.023,0),span,.014*courses);
          float draw=(grain(uv*float2(12,.32))-.5)*(1-smoothstep(.03,.086,footprint.x));
          float edge=abs(frac(slab.x)-.5);
          base*=.88+.093*draw+(.072*(hash(floor(slab))-.5)-.28*seamCover
             +.13*rim-.064*smoothstep(.40,.49,edge))*slabAA;
          patch=smoothstep(.57,.84,.59*broad+.26*grit+.15*fine);
          roofRain=rain;
       }else{
          // This tag also covers render, concrete piers, sills and parapets.
          // No pavement grid or reflected pools climbing the building.
          float form=(grain(uv*float2(13,.55))-.5)*(1-smoothstep(.025,.075,footprint.x));
          float dampFoot=1-smoothstep(.04,.31,h+.058*(grit-.5));
          base*=(.915+.071*form+.041*(fine-.5))*(1-(.10+.17*wetness)*dampFoot);
       }
       base*=1+.103*wave;
       spec+=half3(.042,.054,.072)*wetness*patch*(1-.38*rain)
          +half3(.021,.024,.029)*max(0,wave);
       // The street field is projected from above: don't paint the lamps
       // onto the tops of tall buildings or up vertical concrete panels.
       float receive=saturate(1-h*.129)*smoothstep(.55,.82,n.y);
       spec+=half3(.83,.46,.17)*glimmer*(.06+patch)*wetness*(.17+.91*grit*grit)*receive;
       spec+=pool*half3(.14,.059,.02)*(.13+patch)*receive;
       base*=AtmoDryLift(wetness)*(1-.18*patch*wetness);
    }
    if(k==5){
       float2 panes=float2(2.1,2.5);
       float2 grid=uv*panes, span=footprint*panes;
       float glassAA=1-smoothstep(.28,.72,max(span.x,span.y));
       float pane=hash(floor(grid)),blinds=hash(floor(grid*float2(.33,.25)));
       float blindAA=1-smoothstep(.34,.88,max(span.x*.7,span.y*.44));
       base*=.57+lerp(.5,blinds,blindAA)*.37+.21*frac(p.y*.55)+.13*lerp(.5,pane,glassAA);
       base*=1-.42*lerp(.33,step(.67,hash(floor(grid*float2(.7,.44)))),blindAA);
       base+=half3(.18,.087,.013)*lerp(.28,step(.72,pane),glassAA)*glow;
       float shade=grain(float2(uv.x*1.4,uv.y*.42));
       float furniture=smoothstep(.57,.615,shade)*smoothstep(.18,.58,grain(uv*.63));
       base*=1-.46*furniture;
       float skyBand=smoothstep(.19,.89,grain(uv*float2(.21,.57)));
       float frame=jointCoverage(grid,span*1.18,.038*panes)*glassAA;
       // A broad skylight gradient and a soft shadow inside the mullion.
       base*=1-.33*jointCoverage(grid+float2(-.065,.104),span,.061*panes)*glassAA;
       base=lerp(base,half3(.114,.112,.105),.74*frame);
       float glass=(1-.77*frame)*(1-.65*saturate(glow))*AtmoSkyScale();
       spec+=half3(.032,.063,.112)*skyBand*glass;
       spec+=half3(.037,.048,.095)*(.25+.75*grain(uv*.6))*glass;
    }
    if(k==6)base*=(.24+grit*.59+.64*fine)*(.64+grain(uv*11)*.88);
    if(k==7){
       float2 tile=float2(g.x+g.y,g.x-g.y)*2.1;
       base*=lerp(half3(.53,.32,.23),half3(1.13,1.09,1),step(.5,frac((floor(tile.x)+floor(tile.y))*.5)));
       base*=1-.38*seam(tile,.94);
    }
    if(k==8)spec+=half3(.25,.33,.45)*pow(saturate(dot(n,normalize(float3(-.25,.78,-.58)))),8);
    if(k==12||k==13||k==19||k==20||k==8){
       float3 view=normalize(_WorldSpaceCameraPos-p);
       float3 ref=reflect(-view,n);
       float fresnel=pow(1-saturate(dot(view,n)),3);
       float sky=smoothstep(-.05,.37,ref.y);
       float stripe=exp(-abs(ref.y-.22)*28);
       // A continuous, world-locked shopfront proxy, not a second camera.
       // As the car passes, the reflected bays travel *over* fixed paint.
       float2 frontage=float2(dot(g+ref.xz*9,float2(.78,.62)),p.y+ref.y*8);
       float2 bay=frontage*float2(.46,.29);
       float2 span=fwidth(bay);
       float detail=1-smoothstep(.12,.48,max(span.x,span.y));
       float windows=lerp(.5,hash(floor(bay)),detail);
       float pier=jointCoverage(bay,span+.044,float2(.12,.29))*detail;
       float buildings=1-smoothstep(.04,.44,ref.y-.18*grain(frontage*.19));
       float3 env=lerp(half3(.027,.022,.03),half3(.33,.44,.67),sky);
       float3 front=lerp(half3(.022,.048,.081),half3(.15,.239,.36),windows);
       front=lerp(front,half3(.052,.049,.051),pier);
       env=lerp(env,front,buildings*.84);
       env*=AtmoSkyScale();
       env+=half3(.39,.21,.076)*smoothstep(.72,.99,windows)*buildings*(1-pier)*AtmoLamps();
       float3 lampDir=normalize(float3(lampOffset.x,4.7-h,lampOffset.y));
       float3 glint=half3(1,.65,.25)*pow(saturate(dot(ref,lampDir)),75)*3.1*pool;
       glint+=half3(.97,.88,.79)*pow(saturate(dot(ref,normalize(float3(.65,.38,.59)))),86)*.87;
       if(k==12||k==20){
          float clearcoat=k==20?.45:1;
          spec+=(env*(.19+fresnel*.87)+glint+half3(.2,.14,.12)*stripe)*clearcoat;
          base*=lerp(1,.64+.81*pow(saturate(dot(view,n)),.8),clearcoat);
          // Road dust along sills is local to the body, even on hills.
          float dirt=1-smoothstep(.18,.83,i.finish.z+.22*(grit-.5)+.1*(fine-.5));
          spec*=1-.49*dirt;
          base=lerp(base,half3(.129,.099,.074),.26*dirt);
       }else if(k==13||k==19){
          float skyLine=smoothstep(.13,.74,ref.y+.19*ref.x);
          float veil=.5+.5*cos(ref.y*14+ref.x*7+ref.z*3+i.finish.z*2.5);
          float belt=.58+.42*smoothstep(1.03,2.52,i.finish.z);
          spec+=env*(.25+.49*fresnel)*belt+.56*glint+half3(.09,.11,.14)*stripe;
          spec+=half3(.048,.094,.145)*(.34*veil+.49*skyLine)*AtmoSkyScale();
          base*=k==19?.89:.25;
          if(k==19)spec*=.52;
       }else spec+=.1*env+.28*glint;
    }
    // Woodland-only materials. Authored, band-limited duff and soil,
    // no city paving, atlased pools, or straight shader stripes on trails.
    if(k==26||k==27){
       float duff=grain(g*.79),leaf=grain(g*float2(6.7,8.9));
       float clusters=smoothstep(.35,.76,.53*duff+.31*grit+.16*leaf);
       float pebbles=lerp(.5,grain(g*float2(17,21)),1-smoothstep(.016,.052,pixel));
       float wet=AtmoFilm(AtmoWetness());
       base*=lerp(half3(.72,.76,.68),half3(1.19,1.09,.92),clusters);
       base*=(.92+.19*pebbles)*(1-.19*wet);
       if(k==27)base+=half3(.019,.012,.006)*smoothstep(.59,.84,leaf)*(.38+.62*duff);
       contact=0;pool=0;
    }
    if(k==9){
       // Keep variation in moss and dry grass; remove the brown cast in sunlight.
       base*=1+half3(-.052,.205,.048)*AtmoCityColour();
       float moss=grain(uv*.125)*.6+.26*broad+.14*grit;
       base*=lerp(half3(.49,.65,.68),half3(1.36,1.14,.73),moss);
       base*=(.68+.32*fine+.23*grain(uv*9))*(1-.38*site.b);
       base+=half3(.16,.064,.012)*smoothstep(.72,.86,grain(uv*6))*(.14+site.r);
    }
    if(k==10){
       float fibre=lerp(.26+.48*grit,grain(float2(uv.x*2,uv.y*41+broad*4)),1-smoothstep(.011,.043,footprint.y));
       base*=.62+.54*fibre+.13*fine;
    }
    [branch] if(k==21){
       // A little exposed marble in the cement matrix. Fade the chips to
       // their mean before the camera can resolve less than a few pixels.
       float2 field=uv*22;
       float2 chipSpan=footprint*22;
       float2 cell=floor(field);
       float2 jitter=float2(hash(cell),hash(cell+7.13))-.5;
       float2 part=abs(frac(field)-.5-.46*jitter);
       float chip=(1-smoothstep(.15,.26,part.x+.83*part.y));
       float detail=1-smoothstep(.26,.86,max(chipSpan.x,chipSpan.y));
       base*=1+detail*chip*(.26*hash(cell-.31)-.107);
       // Only the two granite sills in front of the rubber trap take
       // outside rain; the refinished terrazzo remains dry farther inside.
       float film=(1-smoothstep(-.36,.11,uv.y))*AtmoFilm(AtmoWetness());
       base*=1-.15*film;
       float grazing=1-saturate(dot(n,SafeNormalize(_WorldSpaceCameraPos-p)));
       spec+=half3(.048,.043,.039)*saturate(n.y)*grazing*grazing*(.28+.58*film)*AtmoSkyScale();
    }
    [branch] if(k==22){
       // Glazed 120 mm courses on the lobby dado; washability, not dirt.
       float course=uv.y*8.33;
       float mean=max(footprint.y*8.33,.0001);
       float mortar=1-smoothstep(.010,.010+mean,abs(frac(course+.5)-.5));
       float wall=1-smoothstep(.22,.80,abs(n.y));
       base*=1-.17*mortar*wall*(1-smoothstep(.21,.72,mean));
       float sheen=pow(saturate(dot(n,normalize(float3(-.44,.72,-.486)))),4);
       spec+=half3(.049,.05,.043)*sheen*wall;
    }
    Light sun=GetMainLight(TransformWorldToShadowCoord(p));
    float facing=saturate(dot(sunNormal,sun.direction))*sun.shadowAttenuation;
    half3 light=max(AtmoAmbient(),half3(.122,.171,.29))*(.64+.24*n.y)+AtmoKey()*facing;
    light+=half3(.075,.048,.032)*saturate(.6-n.y);
    light+=half3(.127,.049,.012)*contact*AtmoEntrances();
    if(_Under>.5 && h<-.2)light+=half3(.39,.25,.13);
    float lampFace=saturate(dot(n,normalize(float3(lampOffset.x,max(.2,5.8-h),lampOffset.y))));
    float receiver=.48+.68*lampFace;
    light+=half3(1.21,.69,.335)*pool*receiver*saturate(1-h*.129);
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
       if(k==23){
           // Only the opt-in Žanka groom uses this tag. A broad, soft
           // copper reflection replaces the sharp pinpoint carried over from cloth.
           float fibre=pow(saturate(dot(normalize(_WorldSpaceCameraPos-world),reflect(-lampDir,n))),14);
           spec+=cafe*half3(1,.54,.24)*fibre*.044;
       }else spec+=cafe*half3(1,.58,.21)*highlight*(k==10?.43:.19);
       if(k==7)base*=.81+.14*grit+.18*fine;
    }
    float2 gate=p.xz-float2(11,-8.6);p=world;
    float2 lobby=g-float2(45.45,38.67);
    light+=half3(1,.51,.19)*(.87*exp(-dot(gate,gate)*.43)+.58*exp(-dot(lobby,lobby)*.14))*saturate(1-(p.y-3)*.27)*AtmoEntrances();
    half3 rgb=base*(light+glow)+spec;

    if(k==4)rgb*=half3(.76,.88,1.08);
    if(k==14)rgb*=.7+.3*grit;
    if(k==8)rgb+=half3(.21,.17,.13)*pow(saturate(dot(n,normalize(float3(.41,.78,-.31)))),14);
    if(k==3)rgb*=half3(1.06,1.04,1.03);
    rgb*=1-.58*contact*saturate(1-glow)*(1-cafe);
    if(k==6)rgb*=.77+.34*saturate((h-2)*.27);
    // Matte Zámek mansard: no projected joints, metal glints or grit.
    // Keep the common directional light, weather lighting, shadows and haze.
    const int CastleRoof=28;
    if(k<1||(k>4&&k!=11&&k!=CastleRoof))rgb*=.88+.14*grit;
    if(k==0)rgb*=.82+.13*fine+.21*broad;
    if(k==5)rgb*=.87;
    if(k==4)rgb+=half3(.054,.074,.104)*AtmoWetness()*smoothstep(.54,.73,.68*broad+.23*grit+.09*fine)*(1-.48*roofRain);
    if(k==6)rgb+=base*max(0,n.y)*(.11+.27*grit);
    if(k==3||k==9)rgb*=.84;
    if(k==15||k==17)rgb+=base*half3(.092,.10,.138);
    if(k==23)rgb+=base*half3(.089,.078,.073);
    rgb=lerp(rgb,AtmoHazeColor(),smoothstep(AtmoHazeStart(),104,length(_WorldSpaceCameraPos-p)-_Lift)*AtmoHazeAmount());
    if(_Studio>0){
        rgb=base*(half3(.57,.61,.68)*(.86+.14*n.y)+half3(.68,.61,.48)*facing+glow)+spec*.58;
    }
    if(k==23){
        float3 v=normalize(_WorldSpaceCameraPos-p);
        float softEdge=pow(1-saturate(dot(n,v)),2.6);
        // Keep depth between the existing locks. Tint the silhouette light
        // with the pigment instead of putting a blue-grey halo on dark roots.
        rgb+=base*(.09+.13*softEdge)+half3(.012,.006,.003)*softEdge;
    }
    if(k>=15 && k<=17){
        float3 v=normalize(_WorldSpaceCameraPos-p);
        float rim=pow(1-saturate(dot(n,v)),3);
        float sheen=pow(saturate(dot(n,normalize(sun.direction+v))),18)*sun.shadowAttenuation;
        if(k==15)rgb=rgb*(.95+.09*fine)+base*(.09+.18*rim)+half3(.047,.051,.07)*rim;
        if(k==16)rgb+=half3(.28,.22,.165)*(.32*rim+.53*sheen);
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
