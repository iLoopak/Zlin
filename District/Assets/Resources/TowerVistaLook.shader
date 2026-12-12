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
 struct Out {float4 clip:SV_POSITION;float3 p:TEXCOORD0;half3 n:TEXCOORD1;half3 ink:COLOR;};
 Out vert(float4 p:POSITION,float3 n:NORMAL,half4 ink:COLOR){
    Out o;o.clip=TransformObjectToHClip(p.xyz);o.p=TransformObjectToWorld(p.xyz);
    o.n=TransformObjectToWorldNormal(n);o.ink=ink.rgb*ink.rgb;return o;
 }
 half4 frag(Out i):SV_Target{
    float3 n=SafeNormalize((float3)i.n);
    Light sun=GetMainLight();
    half3 light=max(AtmoAmbient(),half3(.13,.172,.29))*(.67+.26*n.y)+AtmoKey()*saturate(dot(n,sun.direction));
    half3 c=i.ink*light;
    float d=distance(i.p,_WorldSpaceCameraPos);
    // Exact match at the far clip, not an abrupt gray wall. No effect on
    // existing streets, props, opaque roofs or ground materials.
    return half4(lerp(c,_VistaSky.rgb,smoothstep(106,424,d)*.99),1);
 }
 ENDHLSL
 }
 }
}
