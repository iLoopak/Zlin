Shader "District/Street glass" {
 SubShader {
 Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include_with_pragmas "Assets/Atmosphere/Shaders/AtmosphereHooks.hlsl"
 struct Out {float4 pos:SV_POSITION;float3 p:TEXCOORD0;half3 n:TEXCOORD1;};
 Out vert(float4 p:POSITION,float3 n:NORMAL){
    Out o;o.p=TransformObjectToWorld(p.xyz);o.pos=TransformWorldToHClip(o.p);o.n=TransformObjectToWorldNormal(n);return o;
 }
 half4 frag(Out i):SV_Target{
    float3 view=normalize(_WorldSpaceCameraPos-i.p);
    float3 dir=reflect(-view,i.n);
    float sky=smoothstep(.35,.68,dir.y);
    float fresnel=pow(1-saturate(dot(view,i.n)),3);
    float streak=pow(saturate(cos(dir.x*13+2*dir.y)),18);
    return half4(lerp(half3(.078,.105,.131),half3(.36,.5,.69),sky)*AtmoSkyScale()+.14*streak,.14+.41*fresnel+.13*streak);
 }
 ENDHLSL
 }
 }
}
