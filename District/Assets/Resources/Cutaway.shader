Shader "District/Cutaway" {
 Properties { _Opacity("Opacity",Float)=1 }
 SubShader {
 Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite On
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include_with_pragmas "Assets/Atmosphere/Shaders/AtmosphereHooks.hlsl"
 float _Opacity;
 struct Out {float4 pos:SV_POSITION; float3 wp:TEXCOORD0; half3 col:COLOR;};
 Out vert(float4 p:POSITION,float3 n:NORMAL,half4 col:COLOR){
   Out o;o.pos=TransformObjectToHClip(p.xyz);o.wp=TransformObjectToWorld(p.xyz);
   o.col=col.rgb*col.rgb*(.34+.22*n.y+.1*n.x)*half3(.81,.87,1.09)*AtmoUnlitTint();return o;
 }
 half4 frag(Out i):SV_Target{
   float2 tile=i.wp.xz*float2(1.34,.196);
   float2 d=abs(frac(tile+.5)-.5)/max(fwidth(tile),.0001);
   return half4(i.col*lerp(.6,1,saturate(min(d.x,d.y))),_Opacity);
 }
 ENDHLSL
 }
 }
}
