Shader "District/Pools" {
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include_with_pragmas "Assets/Atmosphere/Shaders/AtmosphereHooks.hlsl"
 struct Out {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 col:COLOR;};
 Out vert(float4 p:POSITION,float2 uv:TEXCOORD0,half4 col:COLOR){
   Out o;o.pos=TransformObjectToHClip(p.xyz);o.uv=uv;o.col=col;o.col.a*=AtmoSpotScale(col.rgb,TransformObjectToWorld(p.xyz));return o;
 }
 half4 frag(Out i):SV_Target{
   half a=saturate(1-dot(i.uv,i.uv));return half4(i.col.rgb*i.col.rgb,i.col.a*a*a*a);
 }
 ENDHLSL
 }
 }
}
