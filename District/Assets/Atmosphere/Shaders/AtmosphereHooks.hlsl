#ifndef ZLIN_ATMOSPHERE_HOOKS_INCLUDED
#define ZLIN_ATMOSPHERE_HOOKS_INCLUDED

// Atmosphere module · hooks shared with the District shaders.
//
// District/Dusk, Pools and Cutaway pull this file in with #include_with_pragmas, which adds the global
// keyword below. AtmosphereDirector enables ZLIN_ATMOSPHERE and writes the globals every frame. Without a
// director the keyword is off and every hook below is the original blue-hour constant, so those shaders
// compile to the same code as before the module existed. RainStreaks only draws while a director
// runs, so it defines ZLIN_ATMOSPHERE_ALWAYS and ZLIN_ATMOSPHERE itself.

#ifndef ZLIN_ATMOSPHERE_ALWAYS
#pragma multi_compile _ ZLIN_ATMOSPHERE
#endif

float4 _AtmoAmbient;            // rgb ambient sky light, linear
float4 _AtmoKey;                // rgb key light: sun, twilight glow or moon, linear
float4 _AtmoHaze;               // rgb distance haze, a amount
float4 _AtmoSky;                // rgb sky tint in wet reflections, a glass reflection scale
float4 _AtmoLights;             // x street lamps, y windows, z vehicle lights, w entrances; 0 off, 1 on
float4 _AtmoWeather;            // x rain intensity, y wetness, z rain animation time (s), w haze start (m)
float4 _AtmoShelterMin[32];     // xyz lower local corner before yaw, w = sin(yaw)
float4 _AtmoShelterMax[32];     // xyz upper local corner before yaw, w = cos(yaw)
float  _AtmoShelterCount;

#if defined(ZLIN_ATMOSPHERE)

half3 AtmoAmbient()    { return (half3)_AtmoAmbient.rgb; }
half3 AtmoKey()        { return (half3)_AtmoKey.rgb; }
half3 AtmoHazeColor()  { return (half3)_AtmoHaze.rgb; }
float AtmoHazeAmount() { return _AtmoHaze.a; }
float AtmoHazeStart()  { return _AtmoWeather.w; }
half3 AtmoSkyTint()    { return (half3)_AtmoSky.rgb; }
float AtmoSkyScale()   { return _AtmoSky.a; }
float AtmoLamps()      { return _AtmoLights.x; }
float AtmoEntrances()  { return _AtmoLights.w; }
float AtmoRain()       { return _AtmoWeather.x; }
float AtmoWetness()    { return _AtmoWeather.y; }

float AtmoHash(float2 p)
{
    float3 v = frac(p.xyx * float3(.1031, .103, .0973));
    v += dot(v, v.yzx + 33.33);
    return frac((v.x + v.y) * v.z);
}

// 1 inside a covered room such as the café, 0 outdoors, with a 5 cm soft edge.
float AtmoShelter(float3 w)
{
    float inside = 0;
    [loop] for (int s = 0; s < min((int)_AtmoShelterCount, 32); s++)
    {
        float4 lo = _AtmoShelterMin[s], hi = _AtmoShelterMax[s];
        float3 q = w - (lo.xyz + hi.xyz) * .5;
        q.xz = float2(hi.w*q.x - lo.w*q.z, lo.w*q.x + hi.w*q.z);
        float3 d = (hi.xyz - lo.xyz) * .5 - abs(q);
        float e = min(d.x, min(d.y, d.z));
        inside = max(inside, saturate(e * 20 + .5));
    }
    return inside;
}

// Wetness a surface shows. Covered rooms keep their original look and never take rain.
float AtmoSurfaceWet(float3 w)  { float s = AtmoShelter(w); return AtmoWetness() * (1 - s) + s; }
// Damp film: appears early while rain starts and stays until the surface is nearly dry.
float AtmoFilm(float wet)       { return smoothstep(0, .45, wet); }
// Puddle threshold: the original puddles at full wetness, only the deepest basins while drying.
float AtmoPuddleShift(float wet){ return (1 - wet) * .34; }
// Dry asphalt and paving read lighter than the original rain-darkened look.
float AtmoDryLift(float film)   { return 1 + .12 * (1 - film); }
// Headlight reflection of the player's car on the road.
float AtmoCarBeam(float film)   { return _AtmoLights.z * (1 - .6 * (1 - film)); }

// Scale for the glow channel of District geometry. Lights in covered rooms and traffic signals keep their glow.
float AtmoGlowScale(int kind, float glow, float3 w)
{
    if (glow <= 0) return 1;
    float s;
    if (kind == 5)
    {
        // Every pane gets its own switching threshold, so windows come on and go out one by one.
        float seed = AtmoHash(float2(glow * 61.7, glow * 13.3 + 4.1));
        float level = max(_AtmoLights.y, step(1, glow) * .3);   // shop fronts stay faintly lit by day
        s = saturate((level - seed * .8) * 5);
    }
    else if (abs(glow - 2.45) < .01) s = 1;                     // traffic signals
    else if (glow > 2.9 && glow < 3.3) s = 1 - .78 * (1 - _AtmoLights.z);  // head and tail lamps, daytime running level
    else s = 1 - .82 * (1 - _AtmoLights.x);                     // lamp heads and façade lamps
    float covered = AtmoShelter(w);
    return s * (1 - covered) + covered;
}

// Lit panes carry a warm vertex colour; switched off they show the cool glass of the unlit panes.
half3 AtmoWindowBase(half3 base, float glow, float scale)
{
    float lit = saturate(glow * 2.6 - .1);
    return lerp(base, half3(.16, .26, .36), lit * (1 - scale));
}

// Expanding rings where drops hit standing water, smaller splash rings elsewhere.
float AtmoRings(float2 xz, float t, float pixel, float density)
{
    float sum = 0;
    [unroll] for (int layer = 0; layer < 2; layer++)
    {
        float scale = layer == 0 ? 1.55 : 2.35;   // cells per metre
        float2 q = xz * scale + layer * 7.31;
        float2 cell = floor(q), f = frac(q) - .5;
        float a = AtmoHash(cell + layer * 19.7), b = AtmoHash(cell.yx + 3.7), c = AtmoHash(cell + 11.3 + layer);
        float life = frac(t * (1.05 + .5 * c) + a);
        float2 centre = (float2(a, b) - .5) * .4;
        float d = length(f - centre);
        float radius = .04 + life * .32;
        float width = max(.05, pixel * scale * 1.3);
        float x = (d - radius) / width;
        sum += exp(-x * x) * (1 - life) * (1 - life) * step(c, density);
    }
    // Fade out where cells shrink to a few pixels, to avoid shimmer in the distance.
    return sum * saturate(1.7 - pixel * 10);
}

// Specular added by falling rain on open horizontal surfaces. Zero while dry or without a director.
half3 AtmoRainSpec(float3 w, float3 n, float water, float pool)
{
    float rain = AtmoRain();
    if (rain <= 0) return 0;   // uniform branch: dry weather and the legacy path skip the ring maths
    float pixel = length(fwidth(w.xz));
    float rings = AtmoRings(w.xz, _AtmoWeather.z, pixel, .25 + .7 * rain);
    float mask = rain * (1 - AtmoShelter(w)) * smoothstep(.55, .8, n.y) * (.35 + .65 * water);
    half3 tint = AtmoSkyTint() * half3(.09, .12, .16) + half3(1, .55, .2) * pool * .55;
    return tint * (rings * mask);
}

// Ground light pools fade with the street lamps; dark contact shadows and lights in covered rooms stay.
float AtmoSpotScale(half3 vertexColour, float3 w)
{
    float bright = smoothstep(.3, .6, max(vertexColour.r, max(vertexColour.g, vertexColour.b)));
    float s = 1 - bright * (1 - _AtmoLights.x);
    float covered = AtmoShelter(w);
    return s * (1 - covered) + covered;
}

// Brightness of unlit geometry (the café's removable roof) relative to the original blue hour.
half3 AtmoUnlitTint()
{
    half3 legacy = half3(.26, .357, .58) + half3(.53, .357, .26) * .6;
    half3 now = (half3)_AtmoAmbient.rgb + (half3)_AtmoKey.rgb * .6;
    return clamp(now / legacy, .15, 3);
}

#else   // No director: the original constants, folded by the compiler exactly as before.

half3 AtmoAmbient()    { return half3(.26, .357, .58); }
half3 AtmoKey()        { return half3(.53, .357, .26); }
half3 AtmoHazeColor()  { return half3(.19, .2, .29); }
float AtmoHazeAmount() { return .57; }
float AtmoHazeStart()  { return 41; }
half3 AtmoSkyTint()    { return half3(1, 1, 1); }
float AtmoSkyScale()   { return 1; }
float AtmoLamps()      { return 1; }
float AtmoEntrances()  { return 1; }
float AtmoRain()       { return 0; }
float AtmoWetness()    { return 1; }
float AtmoShelter(float3 w) { return 0; }
float AtmoSurfaceWet(float3 w) { return 1; }
float AtmoFilm(float wet) { return 1; }
float AtmoPuddleShift(float wet) { return 0; }
float AtmoDryLift(float film) { return 1; }
float AtmoCarBeam(float film) { return 1; }
float AtmoGlowScale(int kind, float glow, float3 w) { return 1; }
half3 AtmoWindowBase(half3 base, float glow, float scale) { return base; }
half3 AtmoRainSpec(float3 w, float3 n, float water, float pool) { return 0; }
float AtmoSpotScale(half3 vertexColour, float3 w) { return 1; }
half3 AtmoUnlitTint() { return half3(1, 1, 1); }

#endif
#endif
