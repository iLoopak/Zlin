Shader "Zlin/ContactDebug" {
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+100" }
        Pass {
            Name "Contact overlay"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct In { float4 positionOS : POSITION; float4 color : COLOR; };
            struct Out { float4 positionCS : SV_POSITION; half4 color : COLOR; };
            Out Vert(In i) { Out o; o.positionCS=TransformObjectToHClip(i.positionOS.xyz); o.color=i.color; return o; }
            half4 Frag(Out i) : SV_Target { return i.color; }
            ENDHLSL
        }
    }
}
