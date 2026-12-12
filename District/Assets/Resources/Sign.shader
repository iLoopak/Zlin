Shader "District/Lettering" {
 Properties { _MainTex("Atlas",2D)="white"{} }
 SubShader {
 Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 struct Out {float4 pos:SV_POSITION;float2 uv:TEXCOORD0; half4 col:COLOR;};
 Out vert(float4 p:POSITION,float2 uv:TEXCOORD0,half4 col:COLOR){
   Out o;o.pos=TransformObjectToHClip(p.xyz);o.uv=uv;o.col=col;return o;
 }
 half4 frag(Out i):SV_Target {
   return half4(i.col.rgb*i.col.rgb,i.col.a*SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a);
 }
 ENDHLSL
 }
 }
}
