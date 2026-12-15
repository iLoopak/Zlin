Shader "District/Slunecna skyline massing" {
 Properties { _SkylineClear("True camera background",Color)=(.48,.57,.67,1) }
 SubShader {
 Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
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
 half4 _SkylineClear;
 CBUFFER_END
 struct VertexOut { float4 clip:SV_POSITION; float3 p:TEXCOORD0; half3 n:TEXCOORD1; half4 ink:COLOR; };
 VertexOut vert(float3 p:POSITION,float3 n:NORMAL,half4 c:COLOR) {
    VertexOut o; o.clip=TransformObjectToHClip(p); o.p=TransformObjectToWorld(p);
    o.n=TransformObjectToWorldNormal(n);o.ink=half4(c.rgb*c.rgb,c.a);return o;
 }
 half4 frag(VertexOut i):SV_Target {
    // All real town shells own the 170 m street slice. Let distant terrain
    // fill blank verge sooner, but never render a replacement shell there.
    clip(lerp(1,-TransformWorldToView(i.p).z-170.01,step(.5,i.ink.a)));
    half3 n=SafeNormalize(i.n);
    half3 key=AtmoKey()*saturate(dot(n,GetMainLight().direction));
    half3 lit=i.ink.rgb*(AtmoAmbient()*(.73+.24*saturate(n.y))+key*.67);
    float d=distance(i.p,_WorldSpaceCameraPos);
    float haze=.31*AtmoHazeAmount()+smoothstep(165,2190,d)*(.33+.24*AtmoHazeAmount());
    half3 c=lerp(lit,AtmoHazeColor(),haze);
    float edge=min(min(i.p.x+1120,1568-i.p.x),min(i.p.z+1248,1184-i.p.z));
    float off=max(1-smoothstep(18,176,edge),smoothstep(1910,2390,d));
    return half4(lerp(c,_SkylineClear.rgb,off),1-off);
 }
 ENDHLSL
 }
 }
}
