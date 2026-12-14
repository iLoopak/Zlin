Shader "Zlin/Atmosphere/SkyWeatherStudy" {
 SubShader {
  Tags { "Queue"="Transparent-90" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  // Existing opaque depth masks it. No RT, no depth write or fabricating
  // pixels in front of other materials. Draw before ordinary transparency.
  Pass {
   Tags { "LightMode"="SRPDefaultUnlit" }
   Cull Off ZWrite Off ZTest LEqual
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Assets/Atmosphere/Shaders/SkyWeather.hlsl"
   float4 _SkyWeatherClear;
   struct Varyings { float4 clip:SV_POSITION; float2 ndc:TEXCOORD0; };
   Varyings vert(float3 p:POSITION) {
       Varyings o;
       o.ndc=p.xy;
       o.clip=float4(p.xy,UNITY_RAW_FAR_CLIP_VALUE,1);
       return o;
   }
   half4 frag(Varyings i):SV_Target {
       return half4(SkyWeatherColor(SkyWeatherWorldRay(i.ndc),_SkyWeatherClear.rgb),1);
   }
   ENDHLSL
  }
 }
}
