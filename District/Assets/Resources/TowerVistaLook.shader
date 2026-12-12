Shader "District/Tower panorama" {
 Properties { _VistaSky("Horizon",Color)=(.48,.57,.67,1) }
 SubShader {
 Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Tags { "LightMode"="UniversalForwardOnly" }
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include_with_pragmas "Assets/Atmosphere/Shaders/AtmosphereHooks.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _VistaSky;
 CBUFFER_END
 struct Out {float4 clip:SV_POSITION;float3 p:TEXCOORD0;half3 n:TEXCOORD1;half3 ink:COLOR;float kind:TEXCOORD2;};
 Out vert(float4 p:POSITION,float3 n:NORMAL,half4 ink:COLOR,float2 info:TEXCOORD0){
    Out o;o.clip=TransformObjectToHClip(p.xyz);o.p=TransformObjectToWorld(p.xyz);
    o.n=TransformObjectToWorldNormal(n);o.ink=ink.rgb*ink.rgb;o.kind=info.x;return o;
 }
 half4 frag(Out i):SV_Target{
    float3 n=SafeNormalize((float3)i.n);
    Light sun=GetMainLight();
    half3 light=max(AtmoAmbient(),half3(.13,.172,.29))*(.67+.26*n.y)+AtmoKey()*saturate(dot(n,sun.direction));
    float2 g=i.p.xz;
    float lawn=step(8.5,i.kind)*step(i.kind,9.5);
    float corner=step(-144,g.x)*step(g.x,60)*step(-176,g.y)*step(g.y,-40);
    float seam=(1-smoothstep(0,18,min(60-g.x,-40-g.y)))*corner*lawn;
    // The existing grass tint and same live haze meet the authored edge;
    // gradually tint to sky only at the far plane, NOT on the near fill.
    half3 grass=half3(.412,.451,.255);grass*=grass*.89;
    half3 c=lerp(i.ink,grass,seam)*light;
    float d=distance(i.p,_WorldSpaceCameraPos);
    c=lerp(c,AtmoHazeColor(),smoothstep(AtmoHazeStart(),104,d)*AtmoHazeAmount());
    return half4(lerp(c,_VistaSky.rgb,smoothstep(315,424,d)),1);
 }
 ENDHLSL
 }
 }
}
