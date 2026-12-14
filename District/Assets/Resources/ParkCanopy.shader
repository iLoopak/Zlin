Shader "District/Park canopy" {
 Properties {
  _LeafAtlas("Leaf and undergrowth atlas",2D)="white"{}
  _BarkMap("Bark diffuse",2D)="white"{}
  _Cutoff("Leaf coverage",Range(0,1))=.42
 }
 SubShader {
 Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" }
 // Leaves are folded, static meshes, not rectangles facing the camera. No
 // transparency sorting. The same cutout and wind drive color/depth/shadow.
 Cull Off
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include_with_pragmas "Assets/Atmosphere/Shaders/AtmosphereHooks.hlsl"
 TEXTURE2D(_LeafAtlas); SAMPLER(sampler_LeafAtlas);
 TEXTURE2D(_BarkMap); SAMPLER(sampler_BarkMap);
 float _Lift;
 CBUFFER_START(UnityPerMaterial)
    float _Cutoff;
 CBUFFER_END
 struct In {
    float4 pos:POSITION;
    float3 normal:NORMAL;
    float2 uv:TEXCOORD0;
    half4 color:COLOR;
 };
 struct Out {
    float4 pos:SV_POSITION;
    float3 world:TEXCOORD0;
    half3 n:TEXCOORD1;
    float2 uv:TEXCOORD2;
    half4 color:COLOR;
 };
 float3 Bend(float3 p,half f) {
    // Bark and litter never slide. Small continuous movement fades far away
    // and after the atlas detail vanishes, with no CPU updates.
    float w=pow(saturate((f-.025)/.975),1.25);
    float t=_Time.y;
    float g=sin(dot(p.xz,float2(.141,.092))+t*.88);
    float wave=sin(p.x*.62-p.z*.445+t*2.15);
    float distant=1-smoothstep(56,105,length(p-_WorldSpaceCameraPos));
    p.xz+=w*distant*(.7+AtmoRain()*.48)*float2(g*.054+wave*.023,g*.039-wave*.019);
    return p;
 }
 Out CommonVertex(In i) {
    Out o;
    o.world=Bend(TransformObjectToWorld(i.pos.xyz),i.color.a);
    o.n=TransformObjectToWorldNormal(i.normal);
    o.pos=TransformWorldToHClip(o.world);
    o.uv=i.uv; o.color=i.color;
    return o;
 }
 bool IsLeaf(half x){ return x>.00195; }
 void Coverage(Out i) {
    if(IsLeaf(i.color.a))clip(SAMPLE_TEXTURE2D(_LeafAtlas,sampler_LeafAtlas,i.uv).a-_Cutoff);
 }
 ENDHLSL
 Pass {
    Name "Lichen and leaf"
    Tags {"LightMode"="UniversalForwardOnly"}
    HLSLPROGRAM
    #pragma target 3.5
    #pragma vertex CommonVertex
    #pragma fragment Colour
    #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
    #pragma multi_compile_fragment _ _SHADOWS_SOFT
    half4 Colour(Out i,FRONT_FACE_TYPE side:FRONT_FACE_SEMANTIC):SV_Target {
       bool leaf=IsLeaf(i.color.a);
       half3 tint=i.color.rgb*i.color.rgb;
       half3 albedo;
       if(leaf){
          half4 map=SAMPLE_TEXTURE2D(_LeafAtlas,sampler_LeafAtlas,i.uv);
          clip(map.a-_Cutoff);
          albedo=map.rgb*tint*1.41;
       }else{
          half3 map=SAMPLE_TEXTURE2D(_BarkMap,sampler_BarkMap,i.uv*float2(1,11.333)).rgb;
          albedo=map*lerp(half3(.66,.65,.64),half3(1.48,1.42,1.30),tint)*1.13;
       }
       half3 n=SafeNormalize((float3)i.n)*IS_FRONT_VFACE(side,1,-1);
       Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
       half ndl=dot(n,sun.direction);
       half lit=saturate(ndl)*sun.shadowAttenuation;
       half trans=leaf?saturate(-ndl)*sun.shadowAttenuation*.26:0;
       half sky=leaf?saturate(.51+.49*abs(n.y)):saturate(.51+.36*n.y);
       half3 light=max(AtmoAmbient(),half3(.13,.172,.29))*(.63+.42*sky);
       light+=AtmoKey()*(lit+trans*half3(1,.79,.43));
       float wet=AtmoFilm(AtmoWetness());
       half3 rgb=albedo*light*(1-wet*(leaf?.094:.21));
       if(leaf){
          half3 v=SafeNormalize(_WorldSpaceCameraPos-i.world);
          half gloss=pow(saturate(dot(reflect(-sun.direction,n),v)),18);
          rgb+=gloss*lit*(.014+.037*wet)*AtmoSkyTint();
       }
       float distance=length(_WorldSpaceCameraPos-i.world)-_Lift;
       rgb=lerp(rgb,AtmoHazeColor(),smoothstep(AtmoHazeStart(),104,distance)*AtmoHazeAmount());
       return half4(rgb,1);
    }
    ENDHLSL
 }
 Pass {
    Name "Park shadows"
    Tags {"LightMode"="ShadowCaster"}
    ZWrite On
    ColorMask 0
    HLSLPROGRAM
    #pragma target 3.5
    #pragma vertex ParkShadow
    #pragma fragment ParkShadowFrag
    #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 _LightDirection,_LightPosition;
    Out ParkShadow(In i){
       Out o=CommonVertex(i);
       float3 l=_LightDirection;
    #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
       l=normalize(_LightPosition-o.world);
    #endif
       o.pos=TransformWorldToHClip(ApplyShadowBias(o.world,o.n,l));
    #if UNITY_REVERSED_Z
       o.pos.z=min(o.pos.z,UNITY_NEAR_CLIP_VALUE*o.pos.w);
    #else
       o.pos.z=max(o.pos.z,UNITY_NEAR_CLIP_VALUE*o.pos.w);
    #endif
       return o;
    }
    half4 ParkShadowFrag(Out i):SV_Target{
       if(IsLeaf(i.color.a)&&i.color.a<.008)discard; // litter is flush with grass
       Coverage(i);
       return 0;
    }
    ENDHLSL
 }
 Pass {
    Name "Park depth"
    Tags {"LightMode"="DepthOnly"}
    ZWrite On
    ColorMask R
    HLSLPROGRAM
    #pragma target 3.5
    #pragma vertex CommonVertex
    #pragma fragment ParkDepth
    half4 ParkDepth(Out i):SV_Target{ Coverage(i); return i.pos.z; }
    ENDHLSL
 }
 }
}
