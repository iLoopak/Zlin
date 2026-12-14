// Atmosphere module · falling rain.
// One static mesh of quads; every drop is placed, wrapped and stretched in the vertex shader, so the
// effect is a pure function of the animation time (deterministic, no CPU simulation, nothing to pool).
// Drops wrap in a world-anchored box that follows the camera focus. Fragments inside covered rooms
// (the café, including its column while the roof is cut away) are discarded.
Shader "Zlin/Atmosphere/RainStreaks" {
 SubShader {
  Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
  Pass {
   Blend One OneMinusSrcAlpha
   ZWrite Off
   ZTest LEqual
   Cull Off
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #define ZLIN_ATMOSPHERE_ALWAYS   // rain only draws while a director runs
   #define ZLIN_ATMOSPHERE
   #include "Assets/Atmosphere/Shaders/AtmosphereHooks.hlsl"

   float4 _RainCenter;   // xyz centre of the drop box (world), w animation time (s)
   float4 _RainBox;      // xyz box size (m), w share of drops in use at full intensity
   float4 _RainShape;    // x fall speed (m/s), y streak length (m), z width (px), w minimum length (px)
   float4 _RainWind;     // x,z wind (m/s)
   float4 _RainColor;    // rgb linear colour, a peak opacity
   float4 _RainFade;     // x,y fade in from camera distance; z,w fade out with distance (m)

   struct Attributes { float3 seed : POSITION; float2 corner : TEXCOORD0; float4 rnd : TEXCOORD1; };
   struct Varyings { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float2 corner : TEXCOORD1; float fade : TEXCOORD2; };

   Varyings vert(Attributes v)
   {
      Varyings o;
      float alive = step(v.rnd.y, AtmoRain() * _RainBox.w);
      float speed = _RainShape.x * (.82 + .36 * v.rnd.x);
      float3 velocity = float3(_RainWind.x, -speed, _RainWind.z);
      float3 box = _RainBox.xyz, c = _RainCenter.xyz;
      float3 p = v.seed * box + velocity * (_RainCenter.w + v.rnd.z * 7);
      p = c + (frac((p - c) / box + .5) - .5) * box;          // world-anchored wrap around the focus
      float3 head = p, tail = p - normalize(velocity) * _RainShape.y * (.75 + .5 * v.rnd.x);

      float4 ch = TransformWorldToHClip(head), ct = TransformWorldToHClip(tail);
      float2 hs = _ScreenParams.xy * .5;
      float2 sh = ch.xy / ch.w * hs, st = ct.xy / ct.w * hs;   // pixels
      float2 axis = sh - st;
      float pixels = length(axis);
      float2 along = pixels > 1e-4 ? axis / pixels : float2(0, -1);
      if (pixels < _RainShape.w) st = sh - along * _RainShape.w;  // seen from above a drop still reads as a short dash
      float2 across = float2(-along.y, along.x) * _RainShape.z * .5;
      float2 sp = lerp(st, sh, v.corner.x) + across * v.corner.y;
      float w = lerp(ct.w, ch.w, v.corner.x);
      float z = lerp(ct.z / ct.w, ch.z / ch.w, v.corner.x);
      o.pos = float4(sp / hs * w, z * w, w);
      o.world = lerp(tail, head, v.corner.x);
      o.corner = v.corner;

      float dist = distance(head, _WorldSpaceCameraPos);
      float3 rel = abs(p - c) / (box * .5);
      float edge = 1 - smoothstep(.78, 1, max(rel.x, rel.z));
      float top = 1 - smoothstep(.7, 1, (p.y - c.y) / (box.y * .5));
      o.fade = smoothstep(_RainFade.x, _RainFade.y, dist) * (1 - smoothstep(_RainFade.z, _RainFade.w, dist))
             * edge * top * (.55 + .45 * v.rnd.w);
      if (alive < .5 || ch.w <= 0 || ct.w <= 0) o.pos = float4(0, 0, -2, 1);   // collapsed and clipped
      return o;
   }

   half4 frag(Varyings i) : SV_Target
   {
      if (AtmoShelter(i.world) > .5) discard;
      float across = 1 - i.corner.y * i.corner.y;
      float body = smoothstep(0, .6, i.corner.x);
      float a = _RainColor.a * i.fade * across * body;
      // Mostly additive, with a little occlusion so streaks also read against bright pavement by day.
      return half4(_RainColor.rgb * a, a * .3);
   }
   ENDHLSL
  }
 }
}
