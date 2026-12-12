Shader "District/Pools" {
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include_with_pragmas "Assets/Atmosphere/Shaders/AtmosphereHooks.hlsl"
 struct Out {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half halo:TEXCOORD1; half4 col:COLOR;};
 Out vert(float4 p:POSITION,float2 uv:TEXCOORD0,half4 col:COLOR){
   Out o;
   float3 world=TransformObjectToWorld(p.xyz);
   o.col=col;o.halo=step(1.1,abs(uv.x));
   if(o.halo>.5){
     float3 v=TransformWorldToView(world);
     v.xy+=uv;
     v.z+=.42;
     o.pos=mul(UNITY_MATRIX_P,float4(v,1));
     o.uv=sign(uv);
     o.col.a*=AtmoLamps();
   }else{
     o.pos=TransformWorldToHClip(world);o.uv=uv;
     o.col.a*=AtmoSpotScale(col.rgb,world);
   }
   return o;
 }
 half4 frag(Out i):SV_Target{
   if(i.halo>.5){
     half r=dot(i.uv,i.uv);
     half halo=.48*exp(-5*r)+.65*exp(-42*r);
     return half4(i.col.rgb*i.col.rgb*1.86,i.col.a*halo);
   }
   half a=saturate(1-dot(i.uv,i.uv));return half4(i.col.rgb*i.col.rgb,i.col.a*a*a*a);
 }
 ENDHLSL
 }
 }
}
