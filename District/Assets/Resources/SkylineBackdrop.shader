Shader "District/Slunecna skyline backdrop" {
 Properties {
   _SkylineImage("Offscreen scenic layer",2D)="black"{}
   _SkylineClear("Normal sky",Color)=(.48,.57,.67,1)
   _SkylineMix("Viewpoint envelope",Range(0,1))=1
 }
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
 Cull Off ZWrite Off ZTest LEqual
 Pass {
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Assets/Atmosphere/Shaders/SkyWeather.hlsl"
 TEXTURE2D(_SkylineImage); SAMPLER(sampler_SkylineImage);
 CBUFFER_START(UnityPerMaterial)
 half4 _SkylineClear;
 half _SkylineMix;
 CBUFFER_END
 struct VertexOut { float4 clip:SV_POSITION; float4 screen:TEXCOORD0; float3 rayClip:TEXCOORD1; };
 VertexOut vert(float3 p:POSITION) {
    VertexOut o; o.clip=TransformObjectToHClip(p);
    o.clip.z=o.clip.w*UNITY_RAW_FAR_CLIP_VALUE;
    o.screen=ComputeScreenPos(o.clip);o.rayClip=o.clip.xyw;return o;
 }
 half4 frag(VertexOut i):SV_Target {
    half4 scenic=SAMPLE_TEXTURE2D(_SkylineImage,sampler_SkylineImage,i.screen.xy/i.screen.w);
    half3 c=lerp(_SkylineClear.rgb,scenic.rgb,_SkylineMix);
    if(SkyWeatherActive()) {
        float3 ray=SkyWeatherWorldRay(i.rayClip.xy/i.rayClip.z);
        c+=(SkyWeatherColor(ray,_SkylineClear.rgb)-_SkylineClear.rgb)*(1-saturate(scenic.a*_SkylineMix));
    }
    return half4(c,1);
 }
 ENDHLSL
 }
 }
}
