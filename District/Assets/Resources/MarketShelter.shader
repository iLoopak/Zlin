Shader "District/Market shelter" {
 Properties { _Opacity("Opacity",Float)=1 }
 SubShader {
 Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Tags { "LightMode"="UniversalForwardOnly" }
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite On
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include_with_pragmas "Assets/Atmosphere/Shaders/AtmosphereHooks.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float _Opacity;
 CBUFFER_END
 struct Out {
    float4 clip:SV_POSITION;
    float3 pos:TEXCOORD0;
    half3 n:TEXCOORD1;
    half3 ink:COLOR;
    float2 info:TEXCOORD2;
 };
 Out vert(float4 p:POSITION,float3 n:NORMAL,half4 ink:COLOR,float2 info:TEXCOORD0){
    Out o;o.clip=TransformObjectToHClip(p.xyz);o.pos=TransformObjectToWorld(p.xyz);
    o.n=TransformObjectToWorldNormal(n);o.ink=ink.rgb*ink.rgb;o.info=info;return o;
 }
 float hash(float2 p){float3 s=frac(p.xyx*float3(.1031,.103,.0973));s+=dot(s,s.yzx+33.33);return frac((s.x+s.y)*s.z);}
 float grain(float2 p){
    float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
    return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
 }
 half4 frag(Out i):SV_Target{
    float3 p=i.pos,n=SafeNormalize((float3)i.n),v=SafeNormalize(_WorldSpaceCameraPos-p);
    float2 uv=float2(.965*p.x+.26*p.z,-.26*p.x+.965*p.z);
    float width=max(length(ddx(uv)),length(ddy(uv)));
    float broad=grain(uv*.82);
    float fine=lerp(.5,grain(uv*16),1-smoothstep(.02,.09,width));
    float timber=step(9.5,i.info.x)*step(i.info.x,10.5);
    float metal=step(7.5,i.info.x)*step(i.info.x,8.5);
    float fibre=lerp(.5,grain(uv*float2(.22,24)),1-smoothstep(.015,.05,fwidth(uv.y)));
    half3 base=i.ink*(.87+.18*broad+.08*fine+.27*timber*(fibre-.5));
    float wet=AtmoFilm(AtmoWetness())*smoothstep(.2,.8,n.y);
    base*=1-wet*(.1+.2*broad);
    Light sun=GetMainLight(TransformWorldToShadowCoord(p));
    float facing=saturate(dot(n,sun.direction))*sun.shadowAttenuation;
    half3 light=max(AtmoAmbient(),half3(.13,.172,.29))*(.67+.26*n.y)+AtmoKey()*facing;
    light+=half3(.15,.089,.043)*AtmoLamps()*saturate(-n.y)*(.7+.24*broad);
    float glint=pow(saturate(dot(reflect(-sun.direction,n),v)),18)*facing;
    float rim=pow(saturate(1-dot(n,v)),4);
    half3 shine=(.018+.056*wet+.063*metal)*rim*AtmoSkyTint()+.17*glint*metal;
    half3 rgb=base*light+shine+base*i.info.y*(.12+AtmoLamps()*.91);
    rgb=lerp(rgb,AtmoHazeColor(),smoothstep(AtmoHazeStart(),104,length(_WorldSpaceCameraPos-p))*AtmoHazeAmount());
    return half4(rgb,_Opacity);
 }
 ENDHLSL
 }
 }
}
